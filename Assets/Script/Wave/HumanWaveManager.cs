using UnityEngine;
using System.Collections.Generic;
using Haare.Client.Routine;
using Cysharp.Threading.Tasks;
using System.Linq;
using VContainer;
using Haare.Util.Logger;

namespace GrimArchive.Wave
{
    public enum WaveState
    {
        Idle,
        Running,
        Ended
    }

    /// <summary>
    /// 인류 웨이브의 라이프사이클(발생, 목표 추적, 이탈, 종료)을 제어하는 시스템입니다.
    /// 기획 원칙에 따라 발생조건, 목적, 파티 구성, 종료 조건을 모듈화하여 관리합니다.
    /// </summary>
    public class HumanWaveManager : NativeRoutine
    {
        public static HumanWaveManager Instance { get; private set; }

        // 첫 웨이브를 포함해 항상 waveData.waveCooldown 하나로만 동작한다.
        public float waveCooldown => targetSpawner?.waveData?.waveCooldown ?? 10f;

        [Inject]
        public WaveSpawner targetSpawner; // VContainer를 통해 자동 주입

        // 웨이브 종료 때 웨이브 경계(번호·전멸 흔적 수명)를 처리하려고 쓴다 — 생존자가 한 명도 안 남아도 호출해야 해서 생존자의 Knowledge에 기대지 않는다.
        [Inject] private HumanKnowledgeBase _knowledge = null; // VContainer가 주입한다(= null은 "할당 안 됨" 컴파일러 경고 방지용)

        public WaveState currentState = WaveState.Idle;
        public float cooldownTimer = 0f;

        // 시체는 시간이 아닌 웨이브 수 단위로 소멸한다 — 스폰 시점 WaveNumber를 스냅샷하고
        // (InteractableObject.SpawnWaveNumber), "스폰 웨이브+2 <= 지금 웨이브"면 정리한다(GameSession.DespawnCorpsesForNewWave).
        public int WaveNumber { get; private set; } = 0;

        // 몬스터 처치 공통 집계(01번 2장) — 웨이브 전체로 합산하고 StartWave에서 리셋하며, 파티별 소비 여부는 Party._monsterKillQuotaConsumed가 따로 든다(공유 bool이면 먼저 본 파티가 소비해 버린다).
        public float CommonMonsterKillCount { get; private set; }
        private readonly HashSet<string> _countedKillIds = new HashSet<string>();

        // GameSession.RemoveDeadUnit이 인류에게 죽은 몬스터의 사망 시점(Destroy 전)에 호출한다. deathEventId는 그 순간 생성되는 시체 오브젝트 Id를 재사용해 사망마다 고유하게 중복 집계를 막는다.
        public void OnMonsterKilled(string deathEventId, string speciesTypeName)
        {
            if (string.IsNullOrEmpty(deathEventId) || !_countedKillIds.Add(deathEventId)) return;
            CommonMonsterKillCount += PartyGoalMath.MonsterKillWeight(speciesTypeName);
            if (!string.IsNullOrEmpty(speciesTypeName)) _killsBySpecies[speciesTypeName] = (_killsBySpecies.TryGetValue(speciesTypeName, out float n) ? n : 0f) + 1f;
        }

        // 특정 몬스터 소탕(파티 구성 v0.9 3-3)은 그 종류의 처치만 센다 — 웨이브 시작에 초기화한다.
        private readonly Dictionary<string, float> _killsBySpecies = new Dictionary<string, float>();
        public float SpeciesKillCount(string speciesTypeName) => _killsBySpecies.TryGetValue(speciesTypeName ?? string.Empty, out float n) ? n : 0f;

        // 이번 웨이브에서 추적 중인 원정 파티들 — 정규 침공은 파티 1~8개가 함께 출발한다(파티 구성 v0.9 2-5). 퇴각·문 찾기처럼 파티마다 흐르는 상태는 WaveRun이 따로 든다.
        private readonly List<WaveRun> _runs = new List<WaveRun>();
        public IReadOnlyList<WaveRun> Runs => _runs;

        private WaveRun FindRun(Party party)
        {
            foreach (var r in _runs) if (r.Party == party) return r;
            return null;
        }

        // 파티의 진행 상태를 처음 만들 때 계획·잔해 기준선을 채운다 — 사전 스폰 파티는 입구 시퀀스가 끝나거나 웨이브가 시작되는 쪽이 먼저 부른다(재호출은 무해).
        private WaveRun GetOrCreateRun(Party party, PartyPlan plan = null)
        {
            if (party == null) return null;
            var run = FindRun(party);
            if (run != null) return run;
            run = new WaveRun
            {
                Party = party, Plan = plan,
                SalvageExportsAtStart = GameSession.Instance?.Core != null ? GameSession.Instance.Core.Salvage.ExportWaves.Count : 0,
            };
            _runs.Add(run);
            return run;
        }

        // 이번(또는 다음) 웨이브의 편성 계획 — 사이클마다 한 번 만들어 게이지·사전 스폰·폴백 스폰이 같은 구성을 읽는다.
        // WaveData.parties 수동 목록은 useCompositionPlanner를 껐을 때만 쓴다. 켰는데 null이면 수동 목록으로 대신하지 않고 출발을 미룬다(IsWaitingForPlan).
        public WavePlan NextPlan { get; private set; }
        private bool _planBuiltThisCycle;
        private const float PlanRetrySeconds = 5f;
        private float _planRetryAt;
        private bool _planFailureReported;

        // 맵·방이 준비되면 GameBootstrapper가 켠다 — 그 전에는 웨이브 타이머가 흐르지 않는다. GameSession.Instance는 타이틀을 거쳐 다시 시작할 때 이전 판을 가리키므로 준비 여부를 거기서 읽지 않는다.
        private bool _sessionReady;
        public void OnSessionReady() => _sessionReady = true;

        private bool UsesPlanner => targetSpawner?.waveData != null && targetSpawner.waveData.useCompositionPlanner;

        private bool IsWaitingForPlan()
        {
            EnsureNextPlan();
            return UsesPlanner && NextPlan == null;
        }

        // 튜토리얼(1층 첫 인류 ~ 첫 점령 파티)은 기획자가 정한 회차별 편성표를 따르고, 표가 끝난 뒤 첫 정규 침공부터 위험도 기반 편성을 쓴다(파티 구성 v0.9 1-1·2-8).
        private int _tutorialIndex;
        private bool _tutorialAdvanceOnDeparture = true;
        public bool TutorialComplete { get; private set; }
        // 실제 출발한 정규 침공 횟수(튜토리얼·특수 습격 제외) — 외부 충원 주기(2회마다)와 컨셉 출발 기록의 기준이다.
        public int RegularInvasionCount { get; private set; }
        private readonly ConceptHistory _conceptHistory = new ConceptHistory();

        private WavePlan NextPlanOrBuild()
        {
            EnsureNextPlan();
            return NextPlan;
        }

        // 맵·방이 만들어지기 전에는 만들지 않고(표식도 남기지 않고) 다음 호출에서 다시 시도한다.
        public void EnsureNextPlan()
        {
            if (!_sessionReady || _planBuiltThisCycle || Time.time < _planRetryAt) return;
            var waveData = targetSpawner?.waveData;
            var session = GameSession.Instance;
            if (waveData == null || session == null) return;
            if (!waveData.useCompositionPlanner) { _planBuiltThisCycle = true; return; }
            if (session.allRooms == null || session.allRooms.Count == 0) return;

            PlannerContext ctx = PartyPlanContextBuilder.Build(session, _knowledge, WaveNumber + 1, waveData.targetFloor, retreatedSurvivors, RegularInvasionCount);
            if (!TutorialComplete && _tutorialIndex >= PartyCompositionTable.Tutorial.Count) TutorialComplete = true; // 편성표를 다 썼거나 표가 없다

            if (!TutorialComplete)
            {
                NextPlan = PartyPlanner.BuildTutorialPlan(_tutorialIndex, ctx, out _tutorialAdvanceOnDeparture);
            }
            else
            {
                PartyType? forced = waveData.useForcedMission ? waveData.forcedMission : (PartyType?)null;
                NextPlan = PartyPlanner.BuildRegularPlan(ctx, _conceptHistory, forced, () => UnityEngine.Random.value);
            }

            if (NextPlan == null)
            {
                _planRetryAt = Time.time + PlanRetrySeconds;
                if (!_planFailureReported)
                    LogHelper.Error(LogHelper.GAME, $"[HumanWaveManager] 편성 계획을 만들지 못해 웨이브 출발을 미룹니다(party_composition.json의 튜토리얼·컨셉·임무 확인). {PlanRetrySeconds}초마다 다시 시도합니다.");
                _planFailureReported = true;
                return;
            }
            _planBuiltThisCycle = true;
            _planFailureReported = false;

            var sb = new System.Text.StringBuilder();
            foreach (var p in NextPlan.Parties)
                sb.Append("\n    · ").Append(p).Append(" / 임무 ").Append(p.Mission.ToKorean()).Append(p.IsIndependent ? "(리더 없는 초기 인류)" : string.Empty)
                  .Append(p.StrongTotal > 0 ? $", 강한 유닛 {p.StrongTotal}명" : string.Empty)
                  .Append(p.Reinforcements.Count > 0 ? $", 외부 충원 {p.ReinforcementCount}인구" : string.Empty)
                  .Append(p.HasSuperiorCommander ? ", 상위 지휘관 포함" : string.Empty);
            LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 웨이브 {NextPlan.WaveNumber} {(NextPlan.IsTutorial ? "튜토리얼" : "정규 침공")} 편성 계획 — 파티 {NextPlan.Parties.Count}개(총 {NextPlan.MemberTotal}명) / 위험도 {ctx.Danger:F0}, 생존자 합류 대기 {retreatedSurvivors.Count}명{sb}");
        }

        // 웨이브가 실제로 출발하는 순간 계획의 출발 기록을 남긴다 — 튜토리얼은 회차를 올리고(첫 점령 파티가 출발하면 튜토리얼 종료), 정규 침공은 파티 컨셉을 순서대로 한 번씩 기록한다(2-6-1 ⑥).
        private void RecordPlanDeparture()
        {
            var plan = NextPlan;
            if (plan == null) return;

            if (plan.IsTutorial)
            {
                if (!_tutorialAdvanceOnDeparture) return;
                var table = PartyCompositionTable.Tutorial;
                if (_tutorialIndex < table.Count && table[_tutorialIndex].EndsTutorial) TutorialComplete = true;
                _tutorialIndex++;
                if (_tutorialIndex >= table.Count) TutorialComplete = true;
                return;
            }

            RegularInvasionCount++;
            foreach (var party in plan.Parties) _conceptHistory.RecordDeparture(party.Concept, party.ConceptWasForced);
        }

        // 웨이브 승리 조건: 목표 방(보스방) 코어를 파괴하고 잔해를 던전 밖으로 반출한다. 잔해 운반자가 있거나 반출에 성공했으면 파티의 Retreating이 true가 되어 퇴각 로직(출구 이동)이 돈다(UpdateSalvageObjective).
        // 목표 방은 웨이브 전체가 공유하고, 퇴각·문 찾기 같은 진행 상태는 파티마다 따로다(WaveRun).
        private Room _targetRoom;
        private const float LeaderRoomExploreGiveUpSeconds = 10f; // 리더가 이 시간 동안 다음 문을 못 찾으면 개인 탐색의 방 제한을 푼다

        // 탈출 지점 영역 (임시: 던전 입구/StartRoom 기준 위치)
        public Vector2Int exitAreaPos;

        // ── 0층 사전 스폰(웨이브 시작 전 대기 연출) ── 이 상수는 DungeonEntranceSystem.PrepareNoticeLeadSeconds와 같은 값(6초)이어야 해 같이 바꿔야 한다.
        private const float PreSpawnLeadSeconds = 6f;
        private bool preSpawnTriggered = false;
        // "사전 스폰을 시도한 시점"과 실제 몬스터 소집 시점은 다를 수 있어(계단 미확보 시 사전 스폰이
        // 스킵되고 소집은 StartWave() 폴백에서 일어남), 소집이 실제로 걸린 순간에만 켜지는 전용 플래그를
        // 둔다(WaveGaugePanel 게이지 점멸이 구독).
        private bool monstersSummonedThisCycle = false;
        public bool IsMonstersSummonedThisCycle => monstersSummonedThisCycle;
        // 0층에 사전 스폰된 파티들(웨이브 시작 전 대기 연출). 입구 시퀀스는 한 번에 한 파티씩 진행한다(_entranceQueue).
        private readonly List<Party> _preSpawnedParties = new List<Party>();
        private readonly Queue<Party> _entranceQueue = new Queue<Party>();
        private readonly Dictionary<Party, PartyPlan> _prespawnPlans = new Dictionary<Party, PartyPlan>();

        // 소집 시점은 "진입 준비" 문구가 뜨는 시점(PreSpawnLeadSeconds, 위 주석 참고)과 일치시킨다.
        private bool monsterMusterTriggered = false;
        // 던전 입구 시퀀스가 아주 빨리 끝나면 preSpawnedParty가 monsterMusterTriggered 체크보다 먼저
        // null로 비워질 수 있어, "이번 사이클에 사전 스폰이 성공했다"는 사실을 별도 플래그로 고정한다.
        private bool preSpawnSucceeded = false;

        // waveCooldown을 진행 바 시간으로 쓰는 단순 비율. ComputePreSpawnTriggerSeconds()가 스폰
        // 시점을 역산해두므로, 바가 100%에 도달하는 시점과 실제 1층 진입 시작 시점이 일치한다.
        public float WaveProgress01
        {
            get
            {
                if (currentState != WaveState.Idle) return 1f;
                return Mathf.Clamp01(1f - cooldownTimer / waveCooldown);
            }
        }

        // 아직 0층에서 계단으로 걸어가는 중(=목표 층에 아직 도착 못한) 파티원 집합 — MonitorWave/
        // UpdatePartyDestination의 목표물 추적 로직이 이 유닛들을 건드리지 않도록 걸러내는 데도 쓴다.
        private readonly HashSet<Human> stagingUnits = new HashSet<Human>();
        private Vector2Int floor0StairPos;
        private Vector2Int floor1StairPos;
        private bool stairPosResolved = false;

        // 0층 숨은 스폰 청크~계단까지 파티 진형 이동 시퀀스 전담(자체 클래스로 분리해 비대화 방지).
        // PreSpawnWaveUnits가 시작시키고, 매 프레임 Update, 계단 도달 시 OnDungeonEntranceArrivedAtStairs
        // 콜백으로 stagingUnits/pendingStairTargetFloor를 넘겨받는다.
        private readonly DungeonEntranceSystem _dungeonEntrance = new DungeonEntranceSystem();

        // 이전 웨이브에서 살아남아 0층으로 퇴각한 파티원 — 새로 스폰하지 않고 이미 0층에 있는 유닛을
        // 그대로 다음 파티에 편입한다.
        private readonly List<Human> retreatedSurvivors = new List<Human>();

        // 웨이브 시작 후 이 시간이 지나도 0층에 남아있는 파티원은 강제로 목표 층으로 건너뛰게 한다
        // (A* 교착 등으로 계단 근처에서 영구히 못 넘어오는 경우의 안전장치).
        private const float StairForceCrossTimeoutSeconds = 15f;
        private float runningStateTimer = 0f;
        private bool _floorOneFirstWaveAdjusted;
        // 1층 1차는 0층 입구 연출 없이 1층 입구에 곧바로 나타난다(방별설계 2-1·5장) — 사전 스폰을 건너뛰고 StartWave가 입구 계단 도착 지점에 세운다.
        private bool _entryWavePending;

        public override async UniTask Initialize(System.Threading.CancellationToken cts)
        {
            await base.Initialize(cts);
            // WaveSpawner.Initialize()와의 NativeRoutine 실행 순서 경합 방지 — WaveSpawner.cs의
            // EnsureWaveDataLoadedAsync() 주석 참고. 로드가 끝나 cooldownTimer가 정해진 뒤에 Instance를
            // 노출한다(그 전에 웨이브 게이지가 cooldownTimer=0을 읽어 꽉 찬 게이지를 그리지 않게).
            if (targetSpawner != null) await targetSpawner.EnsureWaveDataLoadedAsync();
            if (cts.IsCancellationRequested) return;
            Instance = this;
            cooldownTimer = waveCooldown;
            currentState = WaveState.Idle;

            // Haare Framework 기준: UniTask 기반 Native Routine 루프 실행
            WaveLoop(cts).Forget();
        }

        // 타이틀로 나가면(컨테이너 해제) 루프를 멈춘다 — Haare의 Dispose는 취소 토큰을 취소하지 않아서, 두면 이전 판의 파티가 다음 판에 스폰된다.
        public override async UniTask Finalize()
        {
            _cts.Cancel();
            if (Instance == this) Instance = null;
            await base.Finalize();
        }

        private async UniTaskVoid WaveLoop(System.Threading.CancellationToken cts)
        {
            await UniTask.WaitUntil(() => _sessionReady, cancellationToken: cts);

            while (!cts.IsCancellationRequested)
            {
                if (currentState == WaveState.Idle)
                {
                    if (!_floorOneFirstWaveAdjusted && WaveNumber == 0 && FloorOneWaves.Active)
                    {
                        _floorOneFirstWaveAdjusted = true; // 1층 1차는 게임 시작과 동시에 입구로 들어온다(방별설계 5장)
                        _entryWavePending = true;
                        cooldownTimer = FloorOneWaves.FirstWaveCooldown(cooldownTimer);
                    }
                    cooldownTimer -= Time.deltaTime;
                    float preSpawnAt = ComputePreSpawnTriggerSeconds();
                    if (!_entryWavePending && !preSpawnTriggered && cooldownTimer <= preSpawnAt)
                    {
                        if (IsWaitingForPlan())
                        {
                            cooldownTimer = preSpawnAt; // 편성 계획이 나올 때까지 출발 직전에서 멈춘다
                        }
                        else
                        {
                            preSpawnTriggered = true;
                            PreSpawnWaveUnits();
                        }
                    }
                    // 몬스터 소집 배치(R키 배치모드)는 폐기됐지만, 이 타이밍 플래그는 WaveGaugePanel
                    // (게이지 점멸)/"진입 준비" 문구가 여전히 참조하므로 유지한다.
                    if (!monsterMusterTriggered && preSpawnSucceeded && cooldownTimer <= PreSpawnLeadSeconds)
                    {
                        monsterMusterTriggered = true;
                        monstersSummonedThisCycle = true;
                    }
                    if (cooldownTimer <= 0f)
                    {
                        // 입구 등장은 사전 스폰(편성 계획 대기)을 거치지 않으므로 여기서 계획이 나올 때까지 기다린다 — 옛 수동 명단으로 대신하지 않는다.
                        if (_entryWavePending && IsWaitingForPlan()) cooldownTimer = 0f;
                        else StartWave();
                    }
                }
                else if (currentState == WaveState.Running)
                {
                    UpdateStagingStairWalk();
                    MonitorWave();
                }

                // 던전 입구 구조는 cooldownTimer/currentState와 무관하게 독립 진행된다(웨이브가 Running으로
                // 넘어간 뒤에도 인간 파티는 입구를 걸어들어올 수 있음). Time.deltaTime을 그대로 써서 게임이
                // 멈추면 파티도 같이 멈춘다(notice 자체는 NoticeCenter가 unscaled 처리).
                _dungeonEntrance.Update(GameSession.Instance, Time.deltaTime, cooldownTimer, OnDungeonEntranceArrivedAtStairs);
                if (!_dungeonEntrance.IsActive && _entranceQueue.Count > 0) BeginNextEntrance(); // 앞 파티가 계단으로 떠나면 다음 파티가 입구로 나선다

                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken: cts);
            }
        }

        // 인류 파티를 0층 숨은 스폰 청크에 미리 스폰한다 — 목표는 안 심고(NavigationFSMState가 배회), 이후 진입 시퀀스는 DungeonEntranceSystem에 넘긴다. 파티가 여럿이면 입구 시퀀스는 한 파티씩 차례로 진행한다.
        private void PreSpawnWaveUnits()
        {
            if (targetSpawner == null || targetSpawner.waveData == null || targetSpawner.waveData.parties == null) return;
            if (!ResolveStairPositions())
            {
                LogHelper.Warning(LogHelper.GAME, "[HumanWaveManager] 0층 계단 위치를 찾지 못해 사전 스폰을 건너뜁니다(즉시 스폰으로 대체됩니다).");
                return;
            }

            int rowY = floor0StairPos.y;

            // 계획이 있으면 생존자가 같은 종류 슬롯부터 파티들의 빈자리를 채우고 모자란 만큼만 새로 스폰한다(파티가 웨이브마다 불어나지 않게). 편성 계획을 껐으면 WaveData의 인류 그룹을 한 파티로.
            EnsureNextPlan();
            WavePlan plan = NextPlan;
            var spawnLists = new List<List<UnitCount>>();
            var plans = new List<PartyPlan>();
            var survivorTypes = new List<string>();
            var livingSurvivors = new List<Human>();
            foreach (var s in retreatedSurvivors)
            {
                if (s == null || s.hp <= 0 || s.unitType == null) continue;
                survivorTypes.Add(s.unitType.typeName);
                livingSurvivors.Add(s);
            }

            List<int>[] survivorsByParty;
            if (plan != null && plan.Parties.Count > 0)
            {
                var split = PartyCompositionMath.DistributeSurvivors(plan.Parties, survivorTypes);
                survivorsByParty = split.SurvivorsByParty;
                for (int i = 0; i < plan.Parties.Count; i++) { plans.Add(plan.Parties[i]); spawnLists.Add(split.Spawn[i]); }
            }
            else
            {
                var manual = new List<UnitCount>();
                foreach (var config in targetSpawner.waveData.parties)
                {
                    if (config == null || config.faction != PartyFaction.Human || config.units == null) continue;
                    foreach (var group in config.units)
                        if (!string.IsNullOrEmpty(group.unitTypeName)) manual.Add(new UnitCount(group.unitTypeName, group.count));
                }
                plans.Add(null);
                spawnLists.Add(manual);
                survivorsByParty = new[] { new List<int>() };
                for (int i = 0; i < livingSurvivors.Count; i++) survivorsByParty[0].Add(i);
            }

            int totalNew = 0, totalSurvivors = 0;
            for (int p = 0; p < plans.Count; p++)
            {
                var members = new List<Human>();
                foreach (var group in spawnLists[p])
                {
                    for (int i = 0; i < group.Count; i++)
                    {
                        Vector2Int spawnPos = FindSpawnPosInHiddenChunk(rowY);
                        Human human = targetSpawner.InstantiatePreSpawnHumanAt(group.UnitType, spawnPos, 0);
                        if (human == null) continue;

                        members.Add(human);
                        totalNew++;
                    }
                }

                // 이전 웨이브 생존자는 새로 스폰하지 않고 그대로 이번 파티에 합류시킨다(대형 시작 위치
                // 통일을 위해 숨은 스폰 청크로 다시 위치시킴 — 어차피 플레이어 시야 밖).
                foreach (int index in survivorsByParty[p])
                {
                    var survivor = livingSurvivors[index];
                    OutsideExitSystem.CompleteOutside(survivor); // 아직 퇴장하지 않았더라도 대기 공간으로 돌아가는 순간 던전 바깥이다 — 보고를 접수한다
                    RetreatSystem.RecoverOutsideDungeon(survivor); // 던전 밖에서 쉰 만큼 회복(문서 미정 — 거점 휴식 완료 기준까지)
                    Vector2Int pos = FindSpawnPosInHiddenChunk(rowY);
                    Vector2Int survivorOldPos = survivor.position;
                    GameSession.Instance.UnregisterUnitPos(survivor, survivorOldPos);
                    survivor.currentFloor = 0;
                    survivor.position = pos;
                    // 유닛끼리는 겹치면 안 되므로, 이미 다른 유닛이 그 칸에 있으면(극히 드문 스폰 혼잡)
                    // 등록을 취소하고 원래 자리로 되돌린다.
                    if (!GameSession.Instance.RegisterUnitPos(survivor, survivor.position))
                    {
                        survivor.position = survivorOldPos;
                        GameSession.Instance.RegisterUnitPos(survivor, survivorOldPos);
                    }

                    members.Add(survivor);
                    totalSurvivors++;
                }

                if (members.Count == 0) continue;

                Party party = plans[p] != null
                    ? GameSession.Instance.CreateParty(plans[p], members)
                    : GameSession.Instance.CreateParty("PreSpawnParty", members);
                // 차례를 기다리는 파티도 입구 시퀀스 중으로 둔다 — 아직 입구로 나서지 않았어도 집결·방 이동 같은 던전 안 판단이 시작되지 않게 한다(DungeonEntranceSystem.Begin이 같은 표식을 켠다).
                foreach (var m in members) if (m != null) m.isInDungeonEntranceSequence = true;
                _preSpawnedParties.Add(party);
                _prespawnPlans[party] = plans[p];
                _entranceQueue.Enqueue(party);
                LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 0층에 웨이브 파티 {members.Count}명 사전 스폰(배회 대기){(plans[p] != null ? $" — 계획 {plans[p].Name}(계획 규모 {plans[p].TargetSize}명, 임무 {plans[p].Mission.ToKorean()})" : " — 수동 편성")}.");
            }
            retreatedSurvivors.Clear();

            if (_preSpawnedParties.Count == 0) return;
            preSpawnSucceeded = true;
            LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 사전 스폰 합계 — 파티 {_preSpawnedParties.Count}개, 신규 {totalNew}명, 이전 웨이브 생존자 {totalSurvivors}명 합류.");

            // 스폰 직후 곧바로 첫 파티의 입구 진입 시퀀스(숨은 청크→입구 이동→대기→계단 이동)를 시작한다. 나머지는 앞 파티가 계단으로 떠난 뒤 차례로 나선다.
            BeginNextEntrance();
        }

        private void BeginNextEntrance()
        {
            while (_entranceQueue.Count > 0)
            {
                Party party = _entranceQueue.Dequeue();
                if (party == null || party.Members.Count == 0) continue;
                _dungeonEntrance.Begin(GameSession.Instance, party, floor0StairPos.y, DungeonEntranceRoomEntryX, floor0StairPos.x);
                return;
            }
        }

        // "웨이브 진행 바 100% = 1층 진입 시작"이 되려면 입구까지 이동(WalkingIn)이 Waiting 시간 전에 끝나야
        // 한다 — 실제 이동속도는 스폰 전엔 알 수 없어 기준 속도로 거리를 추정해 시간을 구하고 Waiting 시간을
        // 더한다(계단 위치를 못 구했으면 PreSpawnLeadSeconds 폴백).
        private const float ReferenceWalkSpeedForSpawnEstimate = 3f; // BaseStatComponent.walkSpeed 기본값과 동일.

        private float ComputePreSpawnTriggerSeconds()
        {
            if (!ResolveStairPositions()) return PreSpawnLeadSeconds;

            int walkInDistanceEstimate = Mathf.Abs(DungeonEntranceRoomEntryX - DungeonEntranceHiddenChunkCenterX);
            float stepIntervalEstimate = 1f / ReferenceWalkSpeedForSpawnEstimate;
            float estimate = walkInDistanceEstimate * stepIntervalEstimate + DungeonEntranceSystem.WaitSeconds;
            return Mathf.Max(estimate, PreSpawnLeadSeconds);
        }

        private bool ResolveStairPositions()
        {
            if (stairPosResolved) return true;
            if (GameSession.Instance == null || GameSession.Instance.cmap == null || targetSpawner.waveData == null) return false;

            // 계단 블록 자체가 아니라 그 옆 실제로 밟을 수 있는 타일(TryGetStairApproachPosition)을 쓴다 —
            // 계단 타일은 isStructureExist라 서 있을 수 없고, 퇴각 목표로 쓰면 A*가 안개 속에서 영원히
            // 도착 못 하는 버그가 있었다.
            int targetFloor = targetSpawner.waveData.targetFloor;

            // 힌트 없이 부르면 계단 블록 왼쪽 아래 칸을 반환해 대형이 청크 중앙보다 한 칸 처진다 —
            // 계단 블록 좌상단과 같은 행을 힌트로 줘서 그 행 위 칸을 고르게 한다.
            if (!GameSession.Instance.cmap.TryGetStairPosition(0, targetFloor, out Vector2Int floor0StairBlockPos)) return false;
            Vector2Int floor0RowHint = new Vector2Int(floor0StairBlockPos.x - 1, floor0StairBlockPos.y);
            if (!GameSession.Instance.cmap.TryGetStairApproachPosition(0, targetFloor, floor0RowHint, out floor0StairPos)) return false;

            if (!GameSession.Instance.cmap.TryGetStairApproachPosition(targetFloor, 0, out floor1StairPos)) return false;

            stairPosResolved = true;
            return true;
        }

        // 0층 최좌측 숨은 스폰 청크(카메라 관찰 범위 밖, CameraController.Floor0HiddenChunksX 참고) 안에서
        // 스폰 위치를 고른다(rowY는 floor0StairPos.y와 통일). 이 두 상수는 CreateMap.FloorConfigFactory의
        // Floor_0.chunkSize와 반드시 같이 맞춰야 한다.
        private const int DungeonEntranceHiddenChunkCenterX = 6; // 청크0(숨김) 로컬 중앙(12/2).
        // 청크1(가시 영역 최좌측) 중앙(18)에서 DungeonEntranceSystem 대형 최후미가 뒤로 밀리는 최대
        // 깊이(RankSpacingX(2)*랭크수(최대 2)=4)만큼 더 민 값 — 대기 포메이션이 안개에 가리지 않게.
        private const int DungeonEntranceRoomEntryX = 24;        // 청크1/2 경계 — 대형 전체가 안개에서 떨어짐.

        private const int DungeonEntranceHiddenChunkSize = 12; // Floor_0.chunkSize — 숨은 청크는 x 0~11이다.
        // 0층 "던전 바깥" = 이 숨은 청크(지도 설계명세서 v0.1 5장) — OutsideExitSystem이 퇴장 판정에 같은 크기를 쓴다(복제하지 않는다).
        public const int OutsideWaitChunkSize = DungeonEntranceHiddenChunkSize;

        // 던전 바깥(숨은 대기 청크) 안의 비어 있는 바닥 칸 — 0층으로 돌아온 대원이 걸어가는 목적지. 0층 계단 위치를 못 구하면 false.
        public bool TryGetOutsideWaitTile(out Vector2Int tile)
        {
            tile = default;
            if (targetSpawner?.waveData == null || !ResolveStairPositions()) return false;
            tile = FindSpawnPosInHiddenChunk(floor0StairPos.y);
            return true;
        }

        // 지금 출발하는 파티가 속한 웨이브 번호 — 입구 시퀀스가 StartWave(번호 증가)보다 먼저 끝날 수 있어 아직 Running이 아니면 다음 번호다.
        public int DepartingWaveNumber => currentState == WaveState.Running ? WaveNumber : WaveNumber + 1;

        // 인류 방해는 출정 전에만 쓴다(연구 명세 §10-1) — 이번 출정의 파티가 하나라도 성문을 떠났거나 웨이브가 진행 중이면 닫힌다(떠난 뒤에 쓰면 효과 없이 사용 처리만 된다).
        private int _departedWaveNumber;
        public bool CanUseDisruption => currentState == WaveState.Idle && _departedWaveNumber < DepartingWaveNumber;

        public bool TryUseDisruption(HumanDisruptionKind kind, bool featureUnlocked, out string message)
        {
            if (!CanUseDisruption) { message = "이번 출정은 이미 시작돼 방해를 쓸 수 없습니다."; return false; }
            if (!HumanDisruptionSystem.TryPlan(kind, DepartingWaveNumber, featureUnlocked, out message)) return false;
            float delay = HumanDisruptionSystem.ArrivalDelayFor(DepartingWaveNumber);
            if (delay > 0f) DelayArrival(delay);
            return true;
        }

        // 도착 지연 — 웨이브 타이머를 되돌려(게이지가 뒤로 밀린다) 사전 스폰·웨이브 시작을 늦추고, 이미 입구 시퀀스 중이면 대기도 같은 만큼 늘려 성문 출발이 함께 밀리게 한다.
        private void DelayArrival(float seconds)
        {
            cooldownTimer += seconds;
            _dungeonEntrance.Delay(seconds);
            // 소집(게이지 점멸)이 이미 켜졌으면 끄고 기준 시점에 다시 켠다.
            monsterMusterTriggered = false;
            monstersSummonedThisCycle = false;
        }

        // 이전 웨이브 생존자까지 합류해 인원이 많아져도 한 행·한 칸에 겹쳐 서지 않도록, 중심에서 반경을 넓혀 가며 비어 있는 바닥 칸을 고른다(숨은 청크 안만 — 벽 칸·다른 유닛이 선 칸 제외). 이전엔 같은 행에서 무작위 5칸만 시도하고 실패하면 중앙 한 칸에 몰렸다.
        private Vector2Int FindSpawnPosInHiddenChunk(int rowY)
        {
            var generator = GameSession.Instance.unitGenerate;
            var cmap = GameSession.Instance.cmap;
            Vector2Int center = new Vector2Int(DungeonEntranceHiddenChunkCenterX, rowY);
            bool IsFree(Vector2Int t)
                => t.x < DungeonEntranceHiddenChunkSize
                   && (cmap == null || cmap.IsStaticTileWalkable(0, t))
                   && (generator == null || generator.IsAreaClear(t, Vector2.one, 0));
            return PartyFormationMath.TryPickNearestFreeTile(center, IsFree, null, DungeonEntranceHiddenChunkSize, out Vector2Int picked) ? picked : center;
        }

        // DungeonEntranceSystem이 전원에게 계단 접근 명령을 내린 순간 호출하는 콜백 — pendingStairTargetFloor를 세팅해 개인 FSM+BT 계단이동(MoveToStairs/CrossStairs)이 이어받게 한다.
        private void OnDungeonEntranceArrivedAtStairs(List<Human> members)
        {
            if (targetSpawner?.waveData == null) return;

            int targetFloor = targetSpawner.waveData.targetFloor;
            Party arrivedParty = null;
            // 인류 방해(연구 명세 §10-1) — 체력 약화·정신력 교란은 성문을 떠난 뒤 던전에 도착하기 전 이 시점에 적용한다(도착 지연은 쓰는 순간 TryUseDisruption이 타이머를 늘린다). 인원은 그대로다.
            HumanDisruptionSystem.ApplyToDepartingMembers(members, DepartingWaveNumber);
            _departedWaveNumber = DepartingWaveNumber;
            foreach (var member in members)
            {
                if (member == null) continue;
                member.pendingStairTargetFloor = targetFloor;
                stagingUnits.Add(member);
                if (arrivedParty == null) arrivedParty = member.party;
            }

            // 지도 보고(지도 설계명세서 v0.1 11-1장): 출정 직전 접수분을 마감하고 출정 시점의 공용 지도를 지급한 뒤 출발을 확정한다.
            if (arrivedParty != null) MapSortieSystem.DepartParty(GameSession.Instance?.MapSettlement, arrivedParty, DepartingWaveNumber);

            // 입구 시퀀스가 cooldownTimer보다 먼저 끝나면 파티 진행 상태가 비어 MonitorWave()가 '전멸'로 오판하므로 StartWave()와 같이 여기서도 만든다(재호출은 무해).
            if (arrivedParty != null)
            {
                _prespawnPlans.TryGetValue(arrivedParty, out PartyPlan arrivedPlan);
                GetOrCreateRun(arrivedParty, arrivedPlan);
            }
            exitAreaPos = floor1StairPos;
        }

        // WaveState.Running 동안 매 프레임 호출 — 계단 이동은 개인 FSM+BT가 전담하고, 여기서는 목표 층 도착 파티원을 stagingUnits에서 빼는 것과 시간 초과 강제 이동만 담당한다.
        private void UpdateStagingStairWalk()
        {
            if (stagingUnits.Count == 0) return;

            runningStateTimer += Time.deltaTime;
            bool forceCross = runningStateTimer >= StairForceCrossTimeoutSeconds;
            int targetFloor = targetSpawner.waveData.targetFloor;

            var arrived = new List<Human>();
            foreach (var member in stagingUnits)
            {
                if (member == null || member.hp <= 0 || member.currentFloor == targetFloor)
                {
                    arrived.Add(member);
                    continue;
                }

                if (forceCross)
                {
                    // 도착 지점이 전부 점유돼 있으면 이번 틱은 실패로 보고 staging에 남겨 재시도한다.
                    if (ForceCrossToTargetFloor(member, targetFloor))
                        arrived.Add(member);
                }
            }

            foreach (var member in arrived) stagingUnits.Remove(member);
        }

        // 정상 이동이 못 끝낸 파티원을 목표 층 계단 지점으로 강제로 옮긴다(위치/그리드만 갱신, 나머지는 다음 틱 UpdatePartyDestination). 빈 칸이 없으면 false로 호출부가 재시도한다.
        private bool ForceCrossToTargetFloor(Human member, int targetFloor)
        {
            if (!AIMovementHelper.TryResolveUnoccupiedStairArrival(GameSession.Instance, targetFloor, 0, out Vector2Int arrivePos))
                return false;

            Vector2Int memberOldPos = member.position;
            int memberOldFloor = member.currentFloor;
            GameSession.Instance.UnregisterUnitPos(member, memberOldPos);
            member.currentFloor = targetFloor;
            member.position = arrivePos;
            // 확인 시점과 등록 시점 사이에 다른 경로가 같은 칸을 먼저 차지했을 수 있는 최종 안전망.
            if (!GameSession.Instance.RegisterUnitPos(member, member.position))
            {
                member.currentFloor = memberOldFloor;
                member.position = memberOldPos;
                GameSession.Instance.RegisterUnitPos(member, memberOldPos);
                return false;
            }

            member.pendingStairTargetFloor = null;
            member.playerMoveTarget = null;
            member.isManualMoveCommand = false;
            member.isInDungeonEntranceSequence = false; // CrossStairs를 거치지 않으므로 여기서 푼다 — 남으면 층을 건넌 뒤에도 전투·탐색이 모두 멈춘다

            LogHelper.Warning(LogHelper.GAME, $"[HumanWaveManager] {member.unitType.typeName}가 {StairForceCrossTimeoutSeconds}초 동안 계단을 못 넘어와 강제로 F{targetFloor}로 이동시켰습니다.");
            return true;
        }

        // 탈출 지점에 도착한 파티원을 게임에서 지우는 대신 0층으로 돌려보내 자유탐색으로 배회하게
        // 하고 retreatedSurvivors에 등록해 다음 웨이브에 합류시킨다. 계단 위치를 못 구하면 제거한다.
        private void RetreatMemberToFloor0(Human member)
        {
            if (member == null) return;
            // 기록 전달·파티 제외·침공 단위 상태 초기화(후퇴도주 문서 10장) — 이탈 마무리는 걸어서 나간 인원과 같은 경로다. OnMemberLeftDungeon이 다음 웨이브 합류 목록에도 올린다.
            RetreatExit.Complete(member);
            if (!ResolveStairPositions())
            {
                retreatedSurvivors.Remove(member);
                GameSession.Instance.DespawnUnit(member);
                return;
            }

            // 파티 전원이 한꺼번에 퇴각할 때 같은 칸으로 텔레포트하면 겹친다 — 점유 안 된 후보 칸을
            // 찾아 보내고, 전부 점유된 극단적 혼잡에서만 대표 좌표로 보내고 경고를 남긴다.
            int targetFloor = targetSpawner.waveData.targetFloor;
            if (!AIMovementHelper.TryResolveUnoccupiedStairArrival(GameSession.Instance, 0, targetFloor, out Vector2Int arrivePos))
            {
                LogHelper.Warning(LogHelper.GAME, $"[HumanWaveManager] {member.unitType.typeName} 퇴각 도착 지점이 전부 점유돼 대표 좌표로 보냅니다(드물게 겹칠 수 있음).");
                arrivePos = floor0StairPos;
            }

            GameSession.Instance.UnregisterUnitPos(member, member.position);
            member.currentFloor = 0;
            member.position = arrivePos;
            GameSession.Instance.RegisterUnitPos(member, member.position);

            member.pendingStairTargetFloor = null;
            member.playerMoveTarget = null;
            member.isManualMoveCommand = false;

            LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] {member.unitType.typeName}가 퇴각하여 0층으로 돌아갔습니다.");
        }

        // 걸어서 던전 밖(0층)으로 나간 인류(후퇴·도주 출구 이동, RetreatExit.Complete가 기록 전달·파티 제외까지 끝낸 뒤 호출)를 다음 웨이브 파티에 합류시킬 대기 목록에 올린다. 0층에서는 이미 계단 도착 지점에 서 있으므로 위치는 건드리지 않는다.
        public void OnMemberLeftDungeon(Human member)
        {
            if (member == null) return;
            stagingUnits.Remove(member);
            if (!retreatedSurvivors.Contains(member)) retreatedSurvivors.Add(member);
        }

        // 게이지 아이콘용 유닛 타입 이름을 최대 max개 반환한다(사전 스폰된 파티 > 편성 계획 > 계획을 껐을 때만 WaveData 수동 목록).
        // 같은 유형이 몰리지 않게 유형별로 먼저 하나씩 채우고, OnGUI가 프레임당 여러 번 부르므로 원천이 바뀔 때만 다시 만든다.
        private List<string> _gaugeNames = new List<string>();
        private object _gaugeSource;
        private int _gaugeSourceCount = -1;
        private int _gaugeMax = -1;

        public List<string> GetApproachingPartyTypeNames(int max)
        {
            object source;
            int count = 0;
            if (_preSpawnedParties.Count > 0)
            {
                source = _preSpawnedParties;
                foreach (var p in _preSpawnedParties) count += p.Members.Count;
            }
            else if (NextPlanOrBuild()?.Primary != null) { source = NextPlan; count = NextPlan.MemberTotal; }
            else source = targetSpawner != null && !UsesPlanner ? targetSpawner.waveData : null;

            if (_gaugeSourceCount == count && _gaugeMax == max && ReferenceEquals(_gaugeSource, source)) return _gaugeNames;

            var allNames = new List<string>();
            if (source is List<Party> parties)
            {
                foreach (var party in parties)
                    foreach (var member in party.Members)
                        if (member != null && member.unitType != null) allNames.Add(member.unitType.typeName);
            }
            else if (source is WavePlan plan)
            {
                foreach (var partyPlan in plan.Parties)
                    foreach (var m in partyPlan.Members)
                        for (int i = 0; i < m.Count; i++) allNames.Add(m.UnitType);
            }
            else if (source is WaveData waveData && waveData.parties != null)
            {
                foreach (var config in waveData.parties)
                {
                    if (config == null || config.faction != PartyFaction.Human || config.units == null) continue;
                    foreach (var group in config.units)
                        if (!string.IsNullOrEmpty(group.unitTypeName))
                            for (int i = 0; i < group.count; i++) allNames.Add(group.unitTypeName);
                }
            }

            _gaugeSource = source;
            _gaugeSourceCount = count;
            _gaugeMax = max;
            _gaugeNames = BuildDistinctFirstTypeNames(allNames, max);
            return _gaugeNames;
        }

        // 서로 다른 유형을 우선 하나씩 채우고, 유형 종류가 max보다 적을 때만 다시 채워 중복으로
        // 메운다. 실제 인원수보다 많은 아이콘은 만들지 않는다.
        private static List<string> BuildDistinctFirstTypeNames(List<string> allNames, int max)
        {
            int cap = Mathf.Min(max, allNames.Count);
            var result = new List<string>();

            foreach (var name in allNames)
            {
                if (result.Count >= cap) break;
                if (!result.Contains(name)) result.Add(name);
            }
            if (result.Count < cap)
            {
                foreach (var name in allNames)
                {
                    if (result.Count >= cap) break;
                    result.Add(name);
                }
            }

            return result;
        }

        // 편성 계획의 파티를 목표 층 입구 계단 도착 지점에 곧바로 세운다 — 0층 숨은 청크를 걷는 입구 연출(DungeonEntranceSystem)을 거치지 않는다. 하나도 못 세우면 false(호출부가 즉시 스폰 폴백으로 넘어간다).
        private bool TrySpawnWaveAtEntrance()
        {
            var session = GameSession.Instance;
            WavePlan plan = NextPlan;
            if (session == null || targetSpawner == null || plan == null || plan.Parties.Count == 0 || !ResolveStairPositions()) return false;

            int floor = targetSpawner.waveData.targetFloor;
            int created = 0;
            foreach (var partyPlan in plan.Parties)
            {
                var members = new List<Human>();
                foreach (var group in partyPlan.Members)
                {
                    for (int i = 0; i < group.Count; i++)
                    {
                        // 먼저 선 유닛이 칸을 차지하므로(스폰이 위치를 등록한다) 다음 유닛은 비어 있는 도착 칸을 다시 구한다.
                        if (!AIMovementHelper.TryResolveUnoccupiedStairArrival(session, floor, 0, out Vector2Int pos)) pos = floor1StairPos;
                        Human human = targetSpawner.InstantiatePreSpawnHumanAt(group.UnitType, pos, floor);
                        if (human != null) members.Add(human);
                    }
                }
                if (members.Count == 0) continue;

                Party party = session.CreateParty(partyPlan, members);
                GetOrCreateRun(party, partyPlan);
                MapSortieSystem.DepartParty(session.MapSettlement, party, WaveNumber); // 입구 연출이 없어도 출정 지도 지급은 같은 경로를 지난다
                SpeechSystem.Say(party.Leader, SpeechId.WaveStart);
                created++;
            }
            if (created == 0) return false;

            _departedWaveNumber = WaveNumber; // 출정이 끝났으니 인류 방해를 더 쓸 수 없다(OnDungeonEntranceArrivedAtStairs와 같은 표식)
            exitAreaPos = floor1StairPos;
            LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 웨이브 {WaveNumber} 파티 {created}개가 0층 연출 없이 1층 입구에 등장했습니다(1층 1차).");
            return true;
        }

        private void StartWave()
        {
            if (targetSpawner == null)
            {
                LogHelper.Error(LogHelper.GAME, "[HumanWaveManager] Target Spawner가 설정되지 않았습니다.");
                return;
            }

            LogHelper.Log(LogHelper.GAME, "[HumanWaveManager] 인류 웨이브 발생! (목표물이 생성될 때까지 대기합니다)");
            currentState = WaveState.Running;

            WaveNumber++;
            GameSession.Instance?.DespawnCorpsesForNewWave(WaveNumber);

            // 01번 문서 2장: 몬스터 처치 임무 수량은 웨이브 발급 시 고정·초기화한다.
            CommonMonsterKillCount = 0f;
            _countedKillIds.Clear();
            _killsBySpecies.Clear();

            // 문은 항상 기본적으로 닫혀있고 진영·근접 여부로 매 프레임 스스로 개폐하므로(DoorSystem.
            // UpdateProcess) 웨이브 시작 시점에 별도로 잠글 필요가 없다.
            runningStateTimer = 0f;

            bool entryWave = _entryWavePending;
            _entryWavePending = false;

            if (_preSpawnedParties.Count > 0)
            {
                // 0층에 대기시켜 둔 파티들을 그대로 쓴다 — pendingStairTargetFloor는 OnDungeonEntranceArrivedAtStairs가 세팅해야 개인 계단이동이 그 전에 끼어들지 않는다.
                foreach (var party in _preSpawnedParties)
                {
                    _prespawnPlans.TryGetValue(party, out PartyPlan prespawnPlan);
                    GetOrCreateRun(party, prespawnPlan);
                }
                SpeechSystem.Say(_preSpawnedParties[0].Leader, SpeechId.WaveStart); // 연출 — 사전 스폰된 파티가 침공을 개시한다
                exitAreaPos = floor1StairPos; // 목표 층 진입 지점을 그대로 탈출 지점으로도 사용
            }
            else if (entryWave && TrySpawnWaveAtEntrance())
            {
                // 1층 1차 — 0층 입구 연출 없이 1층 입구에 곧바로 나타났다(실패하면 아래 즉시 스폰 폴백이 받는다).
            }
            else if (monstersSummonedThisCycle)
            {
                // 입구 시퀀스가 먼저 끝나 OnDungeonEntranceArrivedAtStairs가 파티 진행 상태를 이미 만들었으면 새 파티를 만들지 않는다(안 하면 진행 상태가 비어 웨이브가 '전멸'로 즉시 끝난다).
            }
            else
            {
                // 사전 스폰 자체가 안 됐으면(0층 계단 위치를 못 찾는 등) 즉시 스폰하는 폴백 —
                // 던전 입구 연출 없이 계단 바로 옆에 즉시 등장한다.
                EnsureNextPlan();
                List<Party> spawned = targetSpawner.SpawnWave(NextPlan?.Parties);

                if (spawned.Count > 0)
                {
                    for (int i = 0; i < spawned.Count; i++)
                    {
                        GetOrCreateRun(spawned[i], NextPlan != null && i < NextPlan.Parties.Count ? NextPlan.Parties[i] : null);
                        MapSortieSystem.DepartParty(GameSession.Instance?.MapSettlement, spawned[i], WaveNumber); // 입구 연출 없이 즉시 출정하는 폴백도 같은 지급 경로를 지난다
                    }
                    if (spawned[0].Members.Count > 0) exitAreaPos = spawned[0].Members[0].position;

                    // WaveGaugePanel이 이 플래그를 참조하므로 유지한다.
                    monstersSummonedThisCycle = true;
                }
                else
                {
                    LogHelper.Warning(LogHelper.GAME, "[HumanWaveManager] 웨이브 소환 시도했으나 파티가 생성되지 않았습니다.");
                    EndWave(false);
                    return;
                }
            }

            RecordPlanDeparture();
            DispatchReinforcements();

            // 목표 방(targetFloor의 보스방)의 Room을 미리 찾아 둔다(코어 위치는 GameSession.SpawnBossCores가 채운 room.CorePosition 사용).
            _targetRoom = null;
            int salvageBaseline = GameSession.Instance?.Core != null ? GameSession.Instance.Core.Salvage.ExportWaves.Count : 0;
            foreach (var run in _runs) { run.Retreating = false; run.SalvageExportsAtStart = salvageBaseline; }
            int targetFloor = targetSpawner.waveData.targetFloor;
            if (GameSession.Instance?.unitGenerate != null)
            {
                Vector2Int bossPos = GameSession.Instance.unitGenerate.GetBossRoomPos(Vector2.one, targetFloor);
                GameSession.Instance.roomGrid.TryGetValue(new Vector3Int(bossPos.x, bossPos.y, targetFloor), out _targetRoom);
            }
            if (_targetRoom == null || _targetRoom.CoreObjectId == null)
                LogHelper.Warning(LogHelper.GAME, "[HumanWaveManager] 목표 방의 코어를 찾지 못했습니다 — 이번 웨이브는 목표 없이 진행됩니다.");
        }

        // 정규 침공 파티가 함께 데려온 외부 충원병을 던전 입구에 세운다 — 점령 병력의 현재 전방 거점으로 걸어가 도착한 순서대로 편입한다(파티 구성 v0.9 4-5).
        private void DispatchReinforcements()
        {
            if (NextPlan == null || GameSession.Instance == null) return;
            int floor = targetSpawner.waveData.targetFloor;
            foreach (var party in NextPlan.Parties)
                if (party.Reinforcements.Count > 0) ReinforcementSystem.Dispatch(GameSession.Instance, targetSpawner, party.Reinforcements, floor);
        }

        // 파티마다 전멸·귀환·코어 파괴 뒤 퇴각을 따로 지켜보고, 모든 파티가 끝나면 웨이브를 정리한다.
        private void MonitorWave()
        {
            if (_runs.Count == 0)
            {
                LogHelper.Log(LogHelper.GAME, "[HumanWaveManager] 추적 중인 파티가 없습니다. 웨이브 실패.");
                EndWave(false);
                return;
            }

            for (int i = _runs.Count - 1; i >= 0; i--)
            {
                var run = _runs[i];
                if (!run.Ended) MonitorRun(run);
            }

            bool allEnded = true, anySuccess = false;
            foreach (var run in _runs)
            {
                if (!run.Ended) allEnded = false;
                if (run.Succeeded) anySuccess = true;
            }
            if (allEnded) EndWave(anySuccess);
        }

        private void MonitorRun(WaveRun run)
        {
            var activeParty = run.Party;
            if (TryHandOffToOccupation(run)) return;
            UpdateSalvageObjective(run);

            if (activeParty == null || activeParty.IsWiped)
            {
                if (run.Retreating)
                {
                    LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 파티({activeParty?.Name})가 전멸했지만 코어는 이미 파괴되어 파티 성공.");
                    FinishRun(run, true);
                }
                else
                {
                    LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 파티({activeParty?.Name})가 전멸했습니다. 파티 실패.");
                    FinishRun(run, false);
                }
                return;
            }

            // 던전 안에 산 파티원이 더는 없는데 던전 밖으로 나간 인원이 있다 — 전원 귀환이거나, 일부 귀환 뒤 남은 인원이 죽은 경우다(죽은 유닛은 Members에 남고 IsWiped는 이탈자가 있으면 false라 위 전멸 분기를 지나친다). 코어를 못 부쉈다면 실패로 끝난다.
            if (activeParty.ExitedCount > 0 && activeParty.GetSurvivors().Count == 0)
            {
                bool anyDead = activeParty.Members.Exists(m => m == null || m.hp <= 0f); // 이탈자는 Members에서 빠지므로 남은 죽은 유닛이 곧 사망자
                LogHelper.Log(LogHelper.GAME, run.Retreating
                    ? $"[HumanWaveManager] 파티({activeParty.Name}): 코어 파괴 후 던전 안에 남은 파티원이 없어 성공적으로 종료됩니다."
                    : activeParty.NormalReturning
                        ? $"[HumanWaveManager] 파티({activeParty.Name}): 정상 귀환으로 던전 안에 남은 파티원이 없어 종료됩니다(코어 미파괴 — 실제 달성한 수량까지만 기록)."
                    : anyDead
                        ? $"[HumanWaveManager] 파티({activeParty.Name}): 일부는 던전 밖으로 후퇴·도주하고 나머지는 사망해 종료됩니다(목표 미달성)."
                        : $"[HumanWaveManager] 파티({activeParty.Name}): 전원이 던전 밖으로 후퇴·도주해 종료됩니다(목표 미달성).");
                FinishRun(run, run.Retreating);
                return;
            }

            int targetFloor = targetSpawner.waveData.targetFloor;

            // 퇴각 전환(Retreating)은 위 UpdateSalvageObjective가 이미 정했다 — 실제 코어 공격과 잔해 줍기는 TacticalFSMState/UnitFunction.OnUpdate가 담당하고, 여기선 목적지 지정과 성공 판정만 한다.
            // 목표가 이미 정해진 뒤에도 매 틱 다시 적용한다 — 계단을 막 넘어온 유닛처럼 처음엔
            // 건너뛰어졌던 유닛도 자동으로 따라잡는다(같은 값 재적용이라 매 틱 불러도 무해).
            UpdatePartyDestination(run);

            if (!run.Retreating && !activeParty.NormalReturning) return; // 아직 코어를 파괴하지 못했고 귀환도 아님 — 유닛은 자유롭게(GOAP) 방으로 접근·공격

            // 탈출 지점 체크 (퇴각 중 또는 정상 귀환 중)
            // [TODO: 향후에는 주변 유닛이 부상병을 호위하는 편대 AI 시스템을 추가해야 함]
            // 현재는 단순히 코어 파괴 후 각자 탈출 지점으로 이동하며, 탈출 지점에 도착하는 개별 유닛부터 삭제(탈출) 처리합니다.
            for (int i = activeParty.Members.Count - 1; i >= 0; i--)
            {
                var member = activeParty.Members[i];
                if (member == null || member.hp <= 0 || stagingUnits.Contains(member)) continue;
                if (member.currentFloor != targetFloor) continue;

                // 퇴각 이동(ExecuteWait Retreating)은 탈출 지점 인접 1칸에서 대기를 풀고 멈추므로 정확한 타일이 아니라 인접(반경 1)이면 탈출로 본다 — 정확한 타일만 요구하면 아무도 탈출하지 못한다.
                if (AIMovementHelper.IsAdjacent(member.position, exitAreaPos))
                {
                    LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] {member.name} 유닛 개별 탈출 성공.");

                    RetreatMemberToFloor0(member); // 기록 전달과 함께 파티 Members에서도 빠진다(RetreatExit.Complete → Party.OnMemberExited)
                }
            }

            // 모든 파티원이 탈출했거나 사망했다면 파티 종료
            if (activeParty.GetSurvivors().Count == 0)
            {
                LogHelper.Log(LogHelper.GAME, run.Retreating
                    ? $"[HumanWaveManager] 파티({activeParty.Name}): 코어 파괴 후 모든 파티원이 탈출(또는 사망)하여 성공적으로 종료됩니다."
                    : $"[HumanWaveManager] 파티({activeParty.Name}): 정상 귀환으로 모든 파티원이 탈출(또는 사망)하여 종료됩니다(코어 미파괴).");
                FinishRun(run, run.Retreating);
            }
        }

        // 파티 하나의 끝 처리 — 웨이브 종료 표시와 코어 파괴 뒤 남은 생존자의 귀환을 마친다. 웨이브 경계(번호·전멸 흔적 수명·생존자 기록)는 모든 파티가 끝난 뒤 EndWave가 한 번 처리한다.
        private void FinishRun(WaveRun run, bool success, bool handedOff = false)
        {
            if (run.Ended) return;
            run.Ended = true;
            run.Succeeded = success;
            run.HandedOff = handedOff;
            if (run.Party == null || handedOff) return; // 인수인계한 점령 파티는 던전에 그대로 남으므로 생존자 기록 반영·0층 귀환·전멸 종료 표시를 하지 않는다

            var survivors = run.Party.GetSurvivors();
            // v0.6 5-6·9-9장: 웨이브 종료 시 유지 중이던 조사·해제 진행도 제거 — 성공/실패 모두 해당한다.
            foreach (var survivor in survivors)
                if (survivor is Human survivorHuman) survivorHuman.ClearInteractionProgress();
            run.Party.WaveEnded = true; // 인수인계한 점령 파티는 계속 던전에 있어 전멸 판정(GameSession.CheckPartyWaveState)이 살아 있어야 한다
            _endedSurvivors.AddRange(survivors);

            if (success)
            {
                // 개별 탈출 루프를 거치지 않고 곧장 성공 처리된 경우, 남은 생존자도 0층으로 돌려보낸다.
                foreach (var survivor in survivors)
                    if (survivor is Human survivorHuman) RetreatMemberToFloor0(survivorHuman);
            }
        }

        // 점령 파티는 웨이브와 따로 던전에 상주한다 — 전원이 목표 층에 도착하면 OccupationSystem에 넘기고 이 웨이브는 끝낸다(다음 웨이브는 일반 사이클대로).

        private bool TryHandOffToOccupation(WaveRun run)
        {
            var activeParty = run.Party;
            if (activeParty == null || activeParty.Type != PartyType.Occupy || stagingUnits.Count > 0) return false;
            OccupationSystem occupation = GameSession.Instance?.Occupation;
            if (occupation == null) return false;

            int targetFloor = targetSpawner.waveData.targetFloor;
            bool anyAlive = false;
            foreach (var member in activeParty.Members)
            {
                if (member == null || member.hp <= 0f) continue;
                anyAlive = true;
                if (member.currentFloor != targetFloor || member.isInDungeonEntranceSequence || member.pendingStairTargetFloor.HasValue) return false;
            }
            if (!anyAlive) return false;

            LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 점령 파티 {activeParty.Name}가 {targetFloor}층에 도착 — OccupationSystem에 인수인계하고 이번 웨이브를 마칩니다.");
            occupation.Adopt(activeParty);
            FinishRun(run, true, handedOff: true);
            return true;
        }

        // debug 전용 — 점령 파티(구성은 웨이브 데이터의 첫 인류 파티)를 1층 입구에 바로 스폰해 OccupationSystem에 넘긴다. 자동 편성 로직이 아직 없다.
        public bool DebugSpawnOccupationParty()
        {
            var session = GameSession.Instance;
            if (session == null || targetSpawner?.waveData?.parties == null || session.Occupation == null || !ResolveStairPositions())
            {
                LogHelper.Warning(LogHelper.GAME, "[HumanWaveManager] 점령 파티를 스폰할 수 없습니다(웨이브 데이터·계단 위치·점령 시스템 확인).");
                return false;
            }

            int floor = targetSpawner.waveData.targetFloor;
            var members = new List<Human>();
            foreach (var config in targetSpawner.waveData.parties)
            {
                if (config == null || config.faction != PartyFaction.Human || config.units == null) continue;
                foreach (var group in config.units)
                {
                    if (string.IsNullOrEmpty(group.unitTypeName)) continue;
                    for (int i = 0; i < group.count; i++)
                    {
                        if (!AIMovementHelper.TryResolveUnoccupiedStairArrival(session, floor, 0, out Vector2Int pos)) pos = floor1StairPos;
                        Human human = targetSpawner.InstantiatePreSpawnHumanAt(group.unitTypeName, pos, floor);
                        if (human != null) members.Add(human);
                    }
                }
                if (members.Count > 0) break; // 첫 인류 파티 구성만 쓴다
            }
            if (members.Count == 0) return false;

            session.Occupation.Adopt(session.CreateParty("점령 파티", members));
            return true;
        }

        // 웨이브 목표 진행 — 잔해 운반자가 있거나 이번 웨이브에서 이미 반출했으면 퇴각 단계다. 운반자가 죽어 잔해가 다시 떨어지면 퇴각을 풀고(퇴각 대기도 걷어) 파티가 다시 줍는다.
        private void UpdateSalvageObjective(WaveRun run)
        {
            var activeParty = run.Party;
            if (activeParty == null) return;
            CoreSystem core = GameSession.Instance?.Core;
            if (core == null) return;

            bool exportedThisWave = core.Salvage.ExportWaves.Count > run.SalvageExportsAtStart;
            bool objectiveMet = exportedThisWave || CoreSalvage.PartyHasCarrier(activeParty);
            if (objectiveMet == run.Retreating) return;

            run.Retreating = objectiveMet;
            if (objectiveMet)
            {
                LogHelper.Log(LogHelper.GAME, "[HumanWaveManager] 코어 잔해 획득! 생존 파티원 퇴각 시작.");
                return;
            }

            LogHelper.Log(LogHelper.GAME, "[HumanWaveManager] 잔해 운반자가 쓰러져 잔해를 잃었습니다 — 퇴각을 풀고 잔해를 다시 줍습니다.");
            foreach (var member in activeParty.Members)
                if (member != null && member.currentWait != null && member.currentWait.Reason == WaitReason.Retreating) member.currentWait = null;
        }

        // 코어 파괴 전에는 전원을 코어 좌표로 강제 이동시키지 않고 개인 탐색/조사와 리더의 집결 판단에 맡긴다. 목적지는 집결이 막 끝난 순간(ReadyToAdvance)이나 리더가 미처리 코어를 확인한 순간(03번 3장)에만 지정하며, 코어 파괴 후 퇴각(run.Retreating)은 매 틱 강제 이동한다.
        private void UpdatePartyDestination(WaveRun run)
        {
            var activeParty = run.Party;
            if (run.Retreating)
            {
                PartyAdvanceSystem.Abort(activeParty, "퇴각 전환", retry: false);
                PartyRetreatSystem.ForceLeaving(activeParty); // 파티 후퇴 중이었다면(거점 이동·휴식) 승리 퇴각이 우선 — 곧바로 출구로 간다
                OrderRetreat(run);
                return;
            }

            // 파티 후퇴 중에는 방 이동 결정·문 앞 진형을 만들지 않는다 — 이동은 후퇴 시스템(PartyRetreatSystem)이 맡는다(후퇴도주 문서 1-2장).
            if (activeParty.Retreat.IsRetreating) return;

            // 정상 귀환(행동경로 01번 8장) — 한 번 정하면 취소하지 않고, 집결·방 이동 없이 퇴각과 같은 대기(WaitReason.Retreating)로 출구를 향한다. 전투가 나면 평소 우선순위로 싸우고 10초 경계 뒤 귀환을 이어 간다.
            if (activeParty.NormalReturning)
            {
                OrderRetreat(run);
                return;
            }

            // 집결을 마친 방을 리더가 떠났다면 그 방에서 시작한 이동 의도(ReadyToAdvance)를 소멸시킨다 — 안 그러면 새 방의 문이 알려지는 즉시 그 방의 활동을 건너뛰고 이동 명령이 발행된다.
            activeParty.TickAdvanceState();
            activeParty.TickPendingRallyRelease(); // 코어 처리로 해제된 집결을 못 받은 구성원이 전파 범위에 들어오면 그때 해제를 전달한다
            PartyAdvanceSystem.Tick(activeParty); // 문 앞 진형 → 문 파괴 → 입장 단계 전이(계획이 없으면 즉시 반환)
            // 리더가 없으면(지휘 상실 뒤 후임 선정 전, 또는 후임 없음) 집결·공동 이동 지시를 새로 내리지 않는다 — 파티원은 소속·임무를 유지한 채 개인 행동을 한다(리더 명령 1-4·17장).
            if (activeParty.Leader == null || activeParty.Leader.hp <= 0f) return;
            // 회수 파티 전원이 더 들 수 없으면 목표 미달이어도 가지고 돌아간다(임무 결과 명세 6-2항).
            if (!activeParty.NormalReturning && !activeParty.Retreat.IsRetreating && MissionSystem.ShouldReturnWithFullLoad(activeParty))
            {
                BeginNormalReturn(run, "회수 파티 생존자 전원의 소지 한도가 찼음", SpeechId.LoadFullReturn);
                return;
            }
            TryAssignLeaderDoorApproach(run);

            // 코어 처리 우선은 '가만히 있기'가 아니라 코어를 향해 이동한다는 뜻이다(03번 3장) — OnLeaderLearnsCore가 ReadyToAdvance를 꺼 버리므로 LeaderKnownCorePosition이 있어도 같은 '다음 문 찾기' 경로를 타 이동 공백을 막는다.
            bool hasPendingCore = activeParty.LeaderKnownCorePosition.HasValue;
            if (_targetRoom == null || !(activeParty.ReadyToAdvance || hasPendingCore))
            {
                ResetDoorSearch(run);
                return;
            }

            // 방 이동을 결정한 사유 — 집결 완료(ReadyToAdvance)가 실제 "결정"이고, 코어 경로는 코어 처리가 끝날 때까지 반복 발행된다.
            bool decidedByRally = activeParty.ReadyToAdvance;
            string reason = decidedByRally ? "집결 완료" : "코어 처리";

            var nextDoor = LeaderRoutePlanner.FindNextDoor(activeParty.Leader, _targetRoom, out Vector2Int doorPos, out int doorFloor);

            // 다음으로 진행할 일반 방이 없고 알려진 보스방(보스가 살아 있어 인류가 못 들어가는 방)만 남았다 — 리더가 정상 귀환을 고른다(01번 8장). 집결이 끝나 방 이동을 정하는 시점에만 고르고, 미처리 코어가 있으면 코어 처리가 먼저다(03번 3항).
            if (nextDoor == LeaderRoutePlanner.NextDoorResult.OnlyBossRoomLeft && decidedByRally && !hasPendingCore)
            {
                BeginNormalReturn(run, "다음으로 진행할 일반 방이 없고 보스가 살아 있는 보스방만 남음", SpeechId.NormalReturn);
                return;
            }

            if (nextDoor != LeaderRoutePlanner.NextDoorResult.Found)
            {
                if (!run.DoorSearchLogged)
                {
                    run.DoorSearchLogged = true;
                    LogHelper.Log(LogHelper.GAME, $"{PartyDiagnostics.TagOf(activeParty)} 방 이동 결정({reason})했으나 다음 문을 아직 모름 — 리더 {activeParty.Leader?.name}은(는) 탐색, 파티원은 리더 주변 유지");
                }
                // 다음 문을 모르면 진형을 유지하며 찾는다(05번 1장) — 리더는 자유 탐색, 나머지는 아는 리더 위치 주변을 따른다(PartyDoorSearchSystem). ReadyToAdvance는 유지해 문이 알려지면 곧바로 이동 명령이 나간다.
                // 방 안에서 문을 오래 못 찾으면 리더에 한해 개인 탐색의 방 제한을 풀어 방 밖까지 찾게 한다(영구 정지 방지).
                if (run.DoorSearchSince < 0f) run.DoorSearchSince = Time.time;
                activeParty.LeaderMayExploreBeyondRoom = Time.time - run.DoorSearchSince >= LeaderRoomExploreGiveUpSeconds;
                AssignDoorSearchFollowers(run);
                return;
            }
            ResetDoorSearch(run);

            // 집결 완료로 정한 방 이동은 문 앞 진형 → 리더 지시 문 파괴 → 랭크 순 입장(PartyAdvanceSystem)으로 진행한다. 코어 처리 경로·계획 불가·partyAdvanceFormationEnabled=false면 공동 이동으로 폴백한다.
            if (decidedByRally && TryBeginFormationAdvance(run, doorPos, doorFloor)) return;
            IssueCoMovementAdvance(run, doorPos, doorFloor, decidedByRally, reason);
        }

        // "다음 문 찾기" 추적 상태 초기화 — 로그 중복 방지 표식·찾기 시작 시각·리더의 방 제한 해제를 함께 되돌린다.
        private void ResetDoorSearch(WaveRun run)
        {
            var activeParty = run.Party;
            run.DoorSearchLogged = false;
            run.DoorSearchSince = -1f;
            activeParty.LeaderMayExploreBeyondRoom = false;
        }

        // 코어 파괴 뒤 퇴각 — WaitState 기반으로 이동한다(WaitReason.Retreating 참고. playerMoveTarget 경로는 실제로 이동을 발생시키지 않는 죽은 경로였음).
        private void OrderRetreat(WaveRun run)
        {
            var activeParty = run.Party;
            Vector2Int exitDest = exitAreaPos;
            int exitFloor = targetSpawner.waveData.targetFloor;
            foreach (var member in activeParty.Members)
            {
                if (member == null || member.hp <= 0 || stagingUnits.Contains(member)) continue;
                if (member.currentFloor != exitFloor) continue;
                if (RetreatSystem.IsBoundToRetreat(member)) continue; // 이미 후퇴·도주 이동 중(자기 출구 이동)이면 대기를 따로 주지 않는다
                if (member.isManualMoveCommand && member.playerMoveTarget.HasValue) continue;
                if (member.playerAttackTarget != null) continue;
                if (member.currentWait != null) continue; // 이미 다른 대기 사유 진행 중이면 덮어쓰지 않음.
                member.currentWait = new WaitState { Reason = WaitReason.Retreating, WaitPosition = exitDest };
            }
        }

        // 문 앞 진형 방 이동 계획을 시작한다(kill-switch 꺼짐·계획을 못 만들면 false → 호출부가 공동 이동으로 폴백).
        private bool TryBeginFormationAdvance(WaveRun run, Vector2Int doorPos, int doorFloor)
        {
            var activeParty = run.Party;
            if (!(AIConfigLoader.Behavior?.partyAdvanceFormationEnabled ?? true)) return false;
            if (!PartyAdvanceSystem.Begin(activeParty, doorPos, doorFloor, stagingUnits)) return false;
            activeParty.ReadyToAdvance = false; // 명령은 1회만 발행 — 이후 진행은 AdvancePlan이 맡는다.
            return true;
        }

        // 공동 이동 명령 발행(예전 방식) — 진형 계획을 못 쓸 때의 폴백. playerMoveTarget(PlayerCommandFSMState 전용, 전투 중에도 걷는다) 대신 currentWait(AdvancingToNextRoom)을 써서 Tactical(50)이 Combat(100)에 밀리게 한다(00번 4장).
        // 전원이 문 타일로 몰리면 통과 구간을 막으므로 파티원마다 문 주변의 다른 대기 자리를 배정한다(05번 3장, FindDoorWaitSlot).
        private void IssueCoMovementAdvance(WaveRun run, Vector2Int doorPos, int doorFloor, bool decidedByRally, string reason)
        {
            var activeParty = run.Party;
            var claimedDoorSlots = new HashSet<Vector2Int>();
            int assigned = 0;
            foreach (var member in activeParty.Members)
            {
                if (member == null || member.hp <= 0 || stagingUnits.Contains(member)) continue;
                if (member.currentFloor != doorFloor) continue;
                if (RetreatSystem.IsBoundToRetreat(member)) continue; // 도주·후퇴 중인 인원은 방 이동 명령을 따르지 않는다
                if (member.isManualMoveCommand && member.playerMoveTarget.HasValue) continue;
                if (member.playerAttackTarget != null) continue;
                // 이미 다른 대기 사유(집결·코어 보고 등) 진행 중이면 덮어쓰지 않는다. 다음 문을 찾으며 리더를 따라다니던 공동 탐색 추종(SearchingNextDoor)만 공동 이동으로 바꿔 덮어쓴다.
                if (member.currentWait != null && member.currentWait.Reason != WaitReason.SearchingNextDoor) continue;
                // 방 이동 지시도 집결 명령과 같은 전달 범위(Party.IsReachedByLeaderCommand)를 따른다 — 못 받은 구성원은 개인 행동으로 남고, 이 경로는 매 틱 다시 발행되므로 범위에 들어오면 그때 받는다.
                if (!Party.IsReachedByLeaderCommand(activeParty.Leader, member)) continue;
                member.BeginPartyMovement();
                Vector2Int slot = AIMovementHelper.FindDoorWaitSlot(member, doorPos, claimedDoorSlots);
                member.currentWait = new WaitState { Reason = WaitReason.AdvancingToNextRoom, WaitPosition = slot, DoorPosition = doorPos };
                assigned++;
            }

            // 집결 완료로 결정된 경우는 매번, 코어 경로의 반복 발행은 2초 간격으로만 로그를 남긴다.
            if (decidedByRally || (assigned > 0 && Time.time >= run.NextCoreAdvanceLogTime))
            {
                if (!decidedByRally) run.NextCoreAdvanceLogTime = Time.time + 2f;
                LogHelper.Log(LogHelper.GAME, $"{PartyDiagnostics.TagOf(activeParty)} 방 이동 명령 발행 — 사유: {reason}, 목표 문 ({doorPos.x},{doorPos.y}) [{DescribeDoor(doorPos, doorFloor)}], 이동 대상 {assigned}명"
                    + (assigned == 0 ? " ⚠ 명령을 받을 파티원이 없음(이미 다른 대기 중)" : ""));
            }
            // 명령은 1회만 발행하고 도착(또는 통행 불가) 후 개인 행동이 넘겨받는다. LeaderKnownCorePosition은 Party.TryStartRally가 코어 처리 완료를 감지해 지운다.
            activeParty.ReadyToAdvance = false;
        }

        // 소탕 파티(01번 7-1장): 집결 전에 리더가 다음 이동 문 앞까지 이동하며 확인하고, 도착하면 Party.MarkLeaderReachedNextDoor가 집결 판단 자격을 만든다. 문을 모르면 리더의 자유 탐색이 찾고 다른 파티원은 이동시키지 않는다. objectGrid 순회가 있어 0.5초 간격으로만 확인한다.
        private void TryAssignLeaderDoorApproach(WaveRun run)
        {
            var activeParty = run.Party;
            var party = activeParty;
            if (party.Type != PartyType.MopUp || _targetRoom == null) return;
            if (party.ReadyToAdvance || party.IsRallyActive || party.AdvanceFromRoom != null || party.LeaderKnownCorePosition.HasValue) return;
            var leader = party.Leader;
            if (leader == null || leader.hp <= 0 || leader.currentRoom == null) return;
            if (RetreatSystem.IsBoundToRetreat(leader)) return; // 도주 중인 리더는 문 앞 확인을 새로 시작하지 않는다
            if (party.DoorApproachRoom == leader.currentRoom) return;
            if (leader.currentWait != null || stagingUnits.Contains(leader)) return;
            if (leader.isInDungeonEntranceSequence || leader.pendingStairTargetFloor.HasValue) return;
            if (leader.isManualMoveCommand && leader.playerMoveTarget.HasValue) return;
            if (leader.playerAttackTarget != null) return;
            if (Time.time < run.NextDoorApproachCheckTime) return;
            run.NextDoorApproachCheckTime = Time.time + 0.5f;

            if (!TryFindNextDoorTowardTargetRoom(run, out Vector2Int doorPos, out int doorFloor) || doorFloor != leader.currentFloor) return;
            Vector2Int slot = AIMovementHelper.FindDoorWaitSlot(leader, doorPos, new HashSet<Vector2Int>());
            leader.currentWait = new WaitState { Reason = WaitReason.ApproachingNextDoor, WaitPosition = slot };
            LogHelper.Log(LogHelper.GAME, $"[파티] {party.Name}({party.Type.ToKorean()}) 리더 {leader.name}: 다음 이동 문 ({doorPos.x},{doorPos.y}) 앞으로 이동하며 확인 시작");
        }

        // 방 이동 명령 로그용 — 목표 문의 소유 진영과 인류 통행 가능 여부(닫힌 적 진영 문은 파괴해야 통과, 04번 10장).
        private static string DescribeDoor(Vector2Int doorPos, int doorFloor)
        {
            var session = GameSession.Instance;
            if (session == null || !session.objectGrid.TryGetValue(new Vector3Int(doorPos.x, doorPos.y, doorFloor), out InteractableObject door))
                return "문 정보 없음";
            bool humanCanPass = door.DoorHp <= 0f || door.DoorOwnerFaction == FactionType.Human;
            return $"문 소유 {door.DoorOwnerFaction}, 인류 통행 {(humanCanPass ? "가능" : "불가 — 파괴 필요")}";
        }

        // 리더 외 적격 파티원에게 공동 탐색 추종을 배정한다(이동 명령과 같은 자격 조건 + 이미 다른 대기가 없고 쿨다운이 지남).
        private void AssignDoorSearchFollowers(WaveRun run)
        {
            var activeParty = run.Party;
            var leader = activeParty.Leader;
            if (leader == null) return;
            float now = Time.time;
            foreach (var member in activeParty.Members)
            {
                if (member == null || member == leader || member.hp <= 0 || stagingUnits.Contains(member)) continue;
                if (member.currentFloor != leader.currentFloor) continue;
                if (member.isManualMoveCommand && member.playerMoveTarget.HasValue) continue;
                if (member.playerAttackTarget != null) continue;
                if (!PartyDoorSearchSystem.CanAssign(member, now)) continue;
                PartyDoorSearchSystem.Assign(member);
            }
        }

        // '알려진 문'으로만 진행한다(05번 1장) — 리더가 아는 방 그래프로 먼저 고르고(LeaderRoutePlanner), 고를 게 없으면 현재 방의 아는 문 중 목표 방에 가장 가까운 것을 좌표 거리로 근사해 고른다(리더·명령 문서가 생기면 교체).
        private bool TryFindNextDoorTowardTargetRoom(WaveRun run, out Vector2Int doorPos, out int doorFloor)
            => LeaderRoutePlanner.FindNextDoor(run.Party.Leader, _targetRoom, out doorPos, out doorFloor) == LeaderRoutePlanner.NextDoorResult.Found;

        // 정상 귀환을 시작한다(행동경로 01번 8장) — 집결·방 이동 계획을 해제하고, 집결로 남겨 둔 일반 비전투 대상은 다시 수행하러 가지 않는다. 이미 시작한 상호작용·전투·도주·후퇴는 기존 규칙대로 둔다. 실제 이동은 매 틱 OrderRetreat가 내린다.
        private void BeginNormalReturn(WaveRun run, string reason, SpeechId line)
        {
            var activeParty = run.Party;
            var party = activeParty;
            if (party == null || party.NormalReturning) return;

            party.BeginNormalReturn(Time.time);
            foreach (var member in party.Members)
            {
                if (member == null || member.hp <= 0f || stagingUnits.Contains(member)) continue;
                if (RetreatSystem.IsBoundToRetreat(member)) continue;
                member.currentFormation = null;
                member.ReleaseUnstartedInvestigation(); // 시작 전 조사는 접는다 — 대상은 개인 지도에 남아 다음 웨이브 기록으로 전달된다
                var wait = member.currentWait;
                if (wait != null && wait.Reason != WaitReason.Retreating && RoomConfinementMath.IsLeaderOrderWait(wait.Reason))
                {
                    member.currentWait = null; // 집결·방 이동·진형·문 찾기 대기를 풀어야 OrderRetreat가 귀환 대기를 줄 수 있다
                    member.waitStuckTurns = 0;
                }
            }

            LogHelper.Log(LogHelper.GAME, $"{PartyDiagnostics.TagOf(party)} 정상 귀환 시작 — 리더 {party.Leader?.name}: {reason}. 실제 달성 수량으로 종료({PartyDiagnostics.DescribeQuota(party)})");
            SpeechSystem.Say(party.Leader, line);
            OrderRetreat(run);
        }

        // 웨이브 목표 방(보스방) 중심 — 보고 이동이 "알려진 다음 이동 문"을 고를 때 쓴다. 웨이브가 없거나 목표 방이 보스가 살아 있어 인류가 못 들어가는 방이면 null(그 방 쪽 문을 고르지 않게).
        public Vector2? TargetRoomCenter => _targetRoom != null && !BossRoomAccess.IsClosedToHumans(GameSession.Instance, _targetRoom) ? _targetRoom.Bounds.center : (Vector2?)null;

        // 모든 파티가 끝난 뒤 웨이브 경계를 한 번 처리한다 — 던전 안에 남은 생존자의 기록을 반영하고 웨이브 번호·전멸 흔적 수명을 올린다. 파티별 끝 처리는 FinishRun이 이미 했다.
        private readonly List<Unit> _endedSurvivors = new List<Unit>();

        private void EndWave(bool isSuccess)
        {
            currentState = WaveState.Ended;

            // 이미 밖으로 나간 인원은 이탈 때 기록을 전달했다(후퇴도주 문서 10장). 생존자가 없어도(전원 이탈·전멸) 웨이브 번호·전멸 흔적 수명은 올라가야 하므로 항상 부른다.
            var knowledgeBase = _knowledge ?? (_endedSurvivors.Count > 0 ? _endedSurvivors[0].Knowledge : null);
            knowledgeBase?.OnWaveEnd(new List<Unit>(_endedSurvivors));
            CodexSystem.OnWaveEnd(knowledgeBase); // 던전에 남은 생존자는 보고한 것이 아니라 새 사실은 넣지 않고 이해도만 다시 본다
            _endedSurvivors.Clear();

            LogHelper.Log(LogHelper.GAME, $"[HumanWaveManager] 웨이브 정리 완료({(isSuccess ? "성공" : "실패")}). 다음 웨이브까지 {waveCooldown}초 대기.");

            _runs.Clear();
            _targetRoom = null;
            // 다음 계획은 새 사이클에서 다시 만든다.
            NextPlan = null;
            _planBuiltThisCycle = false;
            cooldownTimer = waveCooldown;
            currentState = WaveState.Idle;

            // 다음 웨이브 사이클을 위해 사전 스폰 관련 상태 초기화.
            preSpawnTriggered = false;
            monsterMusterTriggered = false;
            preSpawnSucceeded = false;
            monstersSummonedThisCycle = false;
            _preSpawnedParties.Clear();
            _entranceQueue.Clear();
            _prespawnPlans.Clear();
            stagingUnits.Clear();
        }
    }
}


