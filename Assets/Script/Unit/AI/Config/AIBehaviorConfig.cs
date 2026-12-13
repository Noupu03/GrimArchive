using UnityEngine;

/// <summary>
/// 인류 AI FSM+BT 행동 수치 파라미터. 각 항목의 문서 근거는 Tooltip에 명시하며, 문서가 수치를 안
/// 주는 항목은 "내부 판단"으로 구분한다. 비주얼 스크립팅 전환 시 이 파일은 BTGraphAsset 로더로 대체될 예정.
/// </summary>
[CreateAssetMenu(menuName = "GrimArchive/AI/AIBehaviorConfig", fileName = "AIBehaviorConfig")]
public class AIBehaviorConfig : ScriptableObject
{
    // ── FSM 우선순위 ────────────────────────────────────────────────────────
    [Header("FSM 상태 진입 우선순위")]
    [Tooltip("플레이어 수동 명령(공격/이동) 활성 시 우선순위 — 항상 최우선(기본 200)")]
    public float playerCommandPriority = 200f;
    [Tooltip("이동 명령 혼잡 대기 최대 턴 수 — 이 턴을 초과하면 명령 포기 + 이동 불가 피드백 (내부 판단)")]
    public int playerCommandStuckTurnLimit = 8;
    [Tooltip("코어/문 자동 파괴 접근 혼잡 대기 최대 턴 수 — 초과 시 파괴를 포기하고 경계 상태로 전환 (내부 판단)")]
    public int tacticalObjectAttackStuckTurnLimit = 4;
    [Tooltip("일반 조사 대상 접근 혼잡 대기 최대 턴 수 — 초과 시 그 대상을 포기하고 경계 상태로 전환 (검증문서 01-11 6행, 내부 판단)")]
    public int investigateStuckTurnLimit = 4;
    [Tooltip("함정 접근 이동(해제·통과·파괴 공용) 혼잡 대기 최대 턴 수 — 초과 시 함정 대응을 포기하고 경계 상태로 전환 (검증문서 03-11, 내부 판단)")]
    public int trapMoveStuckTurnLimit = 4;
    [Tooltip("자유탐색(배회) 중 다음 걸음이 아군에게 막힌 혼잡 대기 최대 턴 수 — 초과 시 탐색 목표를 포기하고 경계 상태로 전환 (플레이테스트 발견, 내부 판단)")]
    public int exploreStuckTurnLimit = 4;
    [Tooltip("집결 대기·코어 보고 이동 중 혼잡 대기 최대 턴 수 — 초과 시 대기를 포기(집결은 '도착'과 동일하게 처리) (플레이테스트 발견, 내부 판단)")]
    public int waitStuckTurnLimit = 4;
    [Tooltip("코어 보고 이동 목적지에 접근하지 못해 그 종류를 일시 제외한 뒤 다시 후보로 고려하기까지의 시간(초) — 다른 후보로 넘어가고 이 시간 뒤 재시도 (검증문서 03-15, 내부 판단)")]
    public float coreReportBlockedRetrySeconds = 5f;
    [Tooltip("다음 문을 모를 때 파티원이 아는 리더 위치로부터 유지하는 거리(체비셰프 칸) — 05번 1장 '진형을 유지하며 문을 찾는다'의 근사, 진형 자리·간격은 문서가 차후로 미룸 (내부 판단)")]
    public int doorSearchFollowRadius = 3;
    [Tooltip("공동 탐색 추종이 막히거나 리더 위치를 잃어 접은 뒤 다시 추종을 배정받기까지의 시간(초) — 배정·해제 반복 방지 (내부 판단)")]
    public float doorSearchFollowRetrySeconds = 5f;
    [Tooltip("방 이동(문 앞 자리로 이동) 중 길이 막혀 더 못 다가갈 때 제자리에서 기다렸다 다시 시도하기까지의 시간(초) — 막혔다고 명령을 풀지 않는다 (검증문서 04-02, 내부 판단)")]
    public float doorApproachHoldRetrySeconds = 1f;
    [Tooltip("방 이동이 계속 막힌 채로 이 시간(초)을 넘기면 명령을 풀고 개인 행동으로 돌아간다 — 닿을 수 없는 자리에 영구히 얼어붙는 것을 막는 안전장치 (검증문서 04-02, 내부 판단)")]
    public float doorApproachMaxBlockedSeconds = 30f;
    [Tooltip("인류 문 자동 개폐(코어 점령 v0.2 5-1·6장) kill-switch — 켜면 인류가 자기 문에 접근할 때 문이 실제로 열려 문 앞·뒤 2칸에 어느 진영이든 유닛이 있는 동안 몬스터도 따라 지나갈 수 있고, 구역이 비면 닫힌다. 끄면 예전처럼 인류 문은 개폐가 연출일 뿐 보유 진영만 통과한다")]
    public bool humanDoorAutoControlEnabled = true;
    [Tooltip("점유 충돌 판단(대기 vs 우회 예상시간 비교·비켜 주기, 검증문서 04-05/04-06) 전체 kill-switch — 끄면 예전처럼 점유 타일은 곧바로 벽으로 보고 우회한다 (내부 판단)")]
    public bool occupancyArbitrationEnabled = true;
    [Tooltip("좁은 통로(게이트 문 타일) 통과 순서·마주 막힘 양보(검증문서 04-07) kill-switch — 끄면 통과 순서 대기를 하지 않는다 (내부 판단)")]
    public bool gatePassOrderEnabled = true;
    [Tooltip("집결 중 집결지(리더 자리)에 못 서면 근처 자리를 따로 배정하고, 도착한 파티원도 전원이 모일 때까지 자리에서 기다린다. 끄면 예전처럼 전원이 리더 자리로 몰리고 4틱 정체 시 도착으로 간주한다 (내부 판단)")]
    public bool rallyGatherNearbyEnabled = true;
    [Tooltip("집결 자리 배정·도착 판정을 널널하게 한다(2026-10-03 플레이 로그: 집결지 근처에서 자리 재선택과 6초 점유 대기가 반복돼 집결이 길어졌다). 켜면 ① 자리에서 rallyArrivalRadius칸 안이면 도착으로 보고 ② 막혀 못 가는데 이미 집결 구역 안이면 자리를 바꾸지 않고 선 자리에서 바로 인정하며 ③ 이미 자리에 서 있는 같은 파티원을 기다리지 않고 ④ 처음 자리는 지금 비어 있는 칸을 먼저 고른다. 끄면 예전(도착 반경 1·재선택 우선·점유 대기) (내부 판단)")]
    public bool rallyLenientSlotEnabled = true;
    [Range(1, 4), Tooltip("rallyLenientSlotEnabled가 켜졌을 때 집결 자리 도착으로 보는 체비셰프 반경(칸). 예전 값은 1 (내부 판단)")]
    public int rallyArrivalRadius = 2;
    [Tooltip("집결 완료 뒤 문 앞 진형 → 리더 지시 문 파괴 → 랭크 순 입장으로 다음 방에 들어간다. 끄면 예전처럼 문 앞 자리로 흩어져 이동한 뒤 개인 행동으로 풀린다 (내부 판단)")]
    public bool partyAdvanceFormationEnabled = true;
    [Tooltip("집결 완료 판정이 명령을 받지 못한 생존 구성원과 리더가 모르는 사망까지 \"미집결자\"로 보고 기다린다(05번 5장 295~307줄, 검증 05-05). 시간 상한(집결 시작 후 doorApproachMaxBlockedSeconds×2)에 닿으면 포기하고 이후 집결에서 다시 기다리지 않는다. 끄면 예전처럼 대기가 있는 구성원만 확인한다")]
    public bool rallyAbsenteeWaitEnabled = true;
    [Tooltip("문 먼 쪽(다음 방) 입장 자리를 실제 지형이 아니라 리더·본인의 개인 지도로 바닥이 확인된 타일에서만 고른다(04번 0장 12~14줄, 검증 05-06 관찰 4). 끄면 예전처럼 실제 지형으로 고른다")]
    public bool entrySlotKnowledgeEnabled = true;
    [Tooltip("인류 개인의 탐색·조사 후보를 지금 있는 방 안으로 제한한다 — 개인이 임의로 다음 방에 들어가지 않는다(04번 10장 578줄·05번 1장 53줄·01번 585줄, 검증 05-01). 끄면 예전처럼 층 전체")]
    public bool roomBoundExplorationEnabled = true;
    [Tooltip("인류가 리더 지시 이동(집결·방 이동·퇴각)·낙오자 합류·계단·던전 입구 시퀀스 외에는 지금 있는 방을 떠나지 못하게 이동 자체를 막는다(2026-10-05, 몬스터 RoomConfinedMovement와 같은 규칙). 리더 없음·사망·파티 없음은 제한 없음. 공황·도주 문서가 나오면 재고. 끄면 예전처럼 탐색·조사 후보만 방 안으로 제한 (내부 판단)")]
    public bool humanRoomConfinementEnabled = true;
    [Tooltip("보스가 아직 살아 있는 보스방에는 인류가 들어갈 수 없다(2026-10-26 사용자 확정) kill-switch — 이동 실행·A*·회피/점멸 후보가 같은 판정을 쓰고, 리더 경로(LeaderRoutePlanner)는 그 방을 제외하며 일반 방이 더는 없으면 정상 귀환을 고른다. 보스를 처치하면 풀린다. 끄면 예전처럼 웨이브가 보스방으로 직행")]
    public bool bossRoomEntryBanEnabled = true;
    [Tooltip("걸음이 정적 벽·구조물에 막히면 그 칸을 벽으로 학습한다(접촉 학습, 2026-10-17 후퇴도주 검증 D1). A*는 미확인 칸을 계획에서 통행 가능으로 보는데 시선은 이동에 성공해야 바뀌어, 시선 밖 미확인 벽을 향한 걸음이 영원히 실패하던 문제를 막는다. 점유·닫힌 문처럼 지형이 아닌 이유로 막힌 칸은 기록하지 않는다. 끄면 예전 동작")]
    public bool bumpLearnWallEnabled = true;
    [Tooltip("집결 중 명령이 닿지 않은 미집결자를 기다리는 절대 상한(초) — 집결 시작 시각 기준이며 교전·경계 정지로 늘리지 않는다. 05번 6장은 '일정 시간 후 포기'만 규정해 기존 60초 근사값을 그대로 쓴다(2026-10-05 집결 무한대기 수정) (내부 판단)")]
    public float rallyAbsenteeMaxSeconds = 60f;
    [Tooltip("인류 유닛이 좁은 타일 몇 개를 계속 왕복하면(최근 6초 8회 이상 이동·서로 다른 타일 3개 이하) 그때의 상태·대기·경계·목표를 [진동진단] 로그 한 줄로 남긴다(유닛당 10초에 한 번). 동작은 바꾸지 않는 임시 진단 — 아처 떨림 원인 확정 뒤 지워도 된다 (2026-10-05)")]
    public bool oscillationDiagnosticsEnabled = true;
    [Tooltip("방 입장(문 파괴 뒤 Entering 단계)에서 유닛을 역할 → HP → 무작위 순(좁은 통로 통과 순서, 04번 8장)으로 이 간격(초)마다 한 명씩 출발시킨다. 앞 단계가 문을 완전히 지날 때까지 기다리는 단계 장벽이 없어 앞뒤가 겹쳐 흐른다(사용자 확정 2026-10-02 — 입장 템포가 너무 느려서). 0 이하면 예전 단계 장벽(앞 역할 단계가 전원 문을 지나야 다음 단계 출발) — 내부 판단 수치")]
    public float entryReleaseIntervalSeconds = 0.5f;
    [Tooltip("적 발견 시 전투 합류 대기(위험도 2단계 이상 + 2칸 초과 거리에서 합류 의사 응답 2초·실제 합류 최대 5초, 07-A v0.2 9장)를 쓴다. 2026-10-02부터 임시로 꺼 둠(기본 false) — 현재 문서 세트(03번 v0.12 391·419줄, 06번 설정값 표, 07번 03-08)가 이 대기를 삭제해 \"아군 응답·도착을 기다리지 않고 즉시 전투 대응\"을 요구한다. 07-A가 개정되면 코드를 지운다. 끄면 적을 정확 인지하는 즉시 전투하고 적 정보 전파는 그대로 병행된다")]
    public bool joinCombatWaitEnabled = false;
    [Tooltip("방 입장 중인 유닛이 문 통로 안·다음 방 쪽의 앞 유닛에 막히면 점유를 벽으로 본 길찾기로 길 전체를 돌아가지 않고, 구조 경로(점유 무시) 그대로 그 유닛이 지나가길 기다렸다 들어간다(사용자 확정 2026-10-02 \"앞 유닛이 완전히 들어간 후 들어가도록\"). 입장 단계 상한(doorApproachMaxBlockedSeconds×2)이 영구 대기를 끊는다. 끄면 예전 점유 판단(대기 vs 우회)")]
    public bool entryWaitForUnitAheadEnabled = true;
    [Tooltip("방 이동 때 문을 못 지난 구성원이 옛 방에 낙오되지 않게 한다(2026-10-03 플레이 로그: 주술사가 문 6칸 뒤 옛 방에서 '입장 구역 안'으로 정착하고 계획이 그대로 끝나 둘이 남았다). 켜면 ① 입장 중에는 문을 지나기 전 '구역 안' 정착을 하지 않고(30초 포기·60초 단계 상한은 유지) ② 입장 단계가 끝날 때 문을 못 지난 구성원에게 파티가 지나간 통과 지점을 마지막 확인 리더 위치로 알려 기존 합류가 문 너머로 따라가게 한다. 끄면 예전 동작 (내부 판단)")]
    public bool entryStragglerFollowEnabled = true;
    [Tooltip("방 입장(Entering 단계) 중인 파티원은 시야에 적이 있어도 전투 이동을 하지 않고 진형을 지키며 순서대로 문을 먼저 지난다(2026-10-17 플레이 로그: 원거리 유닛이 열린 문 너머 적을 보고 사거리 안에서 문 앞·통로에 서서 쏘며 뒤 유닛의 길을 막아 수동 이동 명령이 필요했다). 켜면 ① 출발 허가 전: 진형 자리에서 이미 사거리 안인 적만 쏘고 접근·후퇴·자리 이탈을 하지 않는다 ② 출발 허가 후 문 먼 쪽 줄을 지나기 전: 시전·제자리 사격 없이 통과 이동을 우선하고, 앞이 막혀 못 나아가는 틱에만 그 자리에서 사격한다 ③ 문을 지나면 일반 전투. 끄면 예전처럼 전투 상태가 입장 이동을 덮는다 (내부 판단)")]
    public bool entryPassBeforeCombatEnabled = true;
    [Tooltip("리더가 다음 이동 게이트를 알려진 방 그래프(미방문 방 우선·막다른 방 되돌이·파괴된 통로 포함)로 고른다(04번 1장, 검증 05-06 관찰 2). 끄면 예전처럼 남아 있는 문 중 목표 방에 가장 가까운 것")]
    public bool leaderRoutePlannerEnabled = true;
    [Tooltip("길찾기(A*)가 진영 공용 지도 대신 유닛 개인 지도(직접 확인했거나 전달받아 아는 지형)로 경로를 계산한다 (검증문서 04-08, 04번 0장). 끄면 예전처럼 진영 공용 discoveredMap을 쓴다 (내부 판단)")]
    public bool personalMapPathingEnabled = true;
    [Tooltip("조사 후보를 고를 때 구조 경로(점유 무시)로도 닿을 수 없다고 확인된 대상을 후보에서 제외한다 (검증문서 04-08, 04번 9장 '통행 불가 확인'). 끄면 제외하지 않고 아주 먼 거리로만 계산한다 (내부 판단)")]
    public bool unreachableCandidateExclusionEnabled = true;
    [Tooltip("탐험(RandomExplore)이 길찾기로 닿지 못한 미탐색 목표를 그 타일을 벽으로 위조해 지우는 대신 '막힘 기록'으로 남기고, 아는 정보(지형·문·함정)가 바뀔 때까지 다시 고르지 않는다 (검증문서 04-08 발견 5, 04번 9장 '막힘 기록과 재시도 조건'). 닿지 못해 막힌 프론티어는 리더의 방 탐색 완료 판정에서도 제외한다. 끄면 예전처럼 그 타일을 벽으로 기록한다 (내부 판단)")]
    public bool exploreBlockedRecordEnabled = true;
    [Tooltip("통행 불가로 판정한 대상을, 아는 정보(지형·문·함정)가 바뀌었어도 판정 직후 이 시간(초) 동안은 다시 탐색하지 않는다 — 탐험 중 아는 지형이 매 틱 바뀌어 같은 대상을 반복 탐색하는 비용 폭주를 막는 성능 장치 (내부 판단)")]
    public float routeRecheckMinSeconds = 2f;
    [Tooltip("점유자가 비워질 시간을 모르고 우회도 없는 대기가 이 시간(초)을 넘으면 대기를 풀고 기존 경로(행동별 정체 인내 → 포기)로 넘긴다. 시간을 아는 대기(상호작용 남은 시간 등)는 끊지 않는다 (내부 판단)")]
    public float occupancyWaitMaxSeconds = 6f;
    [Tooltip("점유 대기 중 같은 충돌을 다시 판정하는 간격(초) — 점유자 상태가 바뀌었는지(상호작용 종료·이동 시작) 확인한다 (내부 판단)")]
    public float occupancyRecheckSeconds = 0.5f;
    [Tooltip("원거리·지원 유닛이 위험 거리 안의 적에게서 한 걸음 물러날 때, 그 칸에서 적이 시야에서 사라지게 되면(ㄱ자 모퉁이 등) 후퇴하지 않고 그 자리에서 싸운다 — 후퇴 → 시야 상실 → 전파받은 적 위치로 접근 → 전투 → 다시 후퇴하는 왕복을 막는다 (2026-11-04 사용자 요청). 끄면 시야와 무관하게 후퇴")]
    public bool rangedRetreatKeepSightEnabled = true;
    [Tooltip("플레이어 몬스터의 클릭 이동 명령은 유닛이 시야로 아는 지형 대신 실제 지형 전체(미탐색 구역 포함)로 길을 미리 구해 명령이 끝날 때까지 보관한다 (2026-11-04 사용자 요청). 끄면 예전처럼 유닛이 아는 지형으로 계획한다")]
    public bool globalClickPathingEnabled = true;
    [Tooltip("클릭 이동 유닛은 길 계획에서 아군 유닛을 장애물로 보지 않고, 실제로 아군이 다음 칸을 막으면 clickMoveBlockerWaitSeconds 동안 기다렸다가 비키는 즉시 진행한다 — 뭉쳐 이동할 때 아군을 벽으로 보고 먼 길을 돌던 문제 (2026-11-04 사용자 요청). 끄면 예전처럼 점유를 벽으로 본 길찾기")]
    public bool clickMoveBlockerWaitEnabled = true;
    [Tooltip("클릭 이동 중 아군 유닛이 다음 칸을 연속으로 막아도 우회하지 않고 기다리는 시간(초). 넘으면 clickMoveDetourSeconds 동안 점유를 벽으로 본 길찾기로 우회한다 (사용자 '2~3초' → 2026-11-12 '3초는 너무 길다, 1.5초')")]
    public float clickMoveBlockerWaitSeconds = 1.5f;
    [Tooltip("대기 시간을 넘겨 우회로 전환한 뒤 점유를 벽으로 본 길찾기를 유지하는 시간(초) — 지나면 다시 아군을 무시한 최단 경로로 돌아간다 (내부 판단)")]
    public float clickMoveDetourSeconds = 5f;
    [Tooltip("미집결자 수색 때 리더만 나서지 않고 집결 지점에 모인 인원이 함께 관찰 지점으로 이동해 전방·우·후방·좌 방향을 나눠 수색한다 (파티 구성 명세서 8-1장 3·4, 순서도 P02 '우선 위치로 공동 이동', 2026-11-12). 끄면 예전처럼 리더만 수색 위치로 나간다")]
    public bool rallySearchGroupMoveEnabled = true;
    [Tooltip("작업 종료 뒤 자동 방어 복귀는 직접 이동 적용과 달리 전투·경계에 밀린다 — 복귀 중 같은 방에서 적을 인지하면 전투에 참여하고, 끝나면 전투 후 경계(postCombatAlertSeconds)를 마친 뒤 복귀를 재개한다 (배치모드 설계명세서 1-6 표1, 2026-11-12). 끄면 예전처럼 자동 복귀도 플레이어 이동 명령으로 고착")]
    public bool defenseReturnYieldsToCombatEnabled = true;
    [Tooltip("제자리 대기 중인 아군에게 남기는 '비켜 달라' 요청의 유효 시간(초) (내부 판단)")]
    public float yieldRequestSeconds = 2f;
    [Tooltip("전파받은 적 위치 정보가 이 시간(초)을 넘으면 낡은 정보로 보고 접근하지 않는다 (03번 v0.6 4-7은 유효 기간을 정하지 않음, 내부 판단)")]
    public float indirectEnemyInfoMaxAgeSeconds = 30f;
    [Tooltip("전파받은 적 위치로 접근하다 거리가 줄지 않는 혼잡 대기 최대 턴 수 — 초과 시 접근을 포기하고 그 정보를 버린다 (내부 판단)")]
    public int indirectEnemyApproachStuckTurns = 4;
    [Tooltip("전투 추격 중 대상까지 거리가 줄지 않는 혼잡 대기 최대 턴 수 — 초과 시 그 대상을 일시 배제 (검증문서 02-02, 내부 판단)")]
    public int combatChaseStuckTurnLimit = 4;
    [Tooltip("전투 추격 포기 후 같은 대상을 다시 후보로 고려하기까지의 최소 대기 시간(초) — 문 파괴 등으로 상황이 바뀔 시간을 준다 (검증문서 02-02, 내부 판단)")]
    public float combatChaseUnreachableCooldownSeconds = 6f;
    [Tooltip("적 인지 시 전투 상태 우선순위 (기본 100)")]
    public float combatPriority     = 100f;
    [Tooltip("전술 조건 충족 시 우선순위 (기본 50)")]
    public float tacticalPriority   = 50f;
    [Tooltip("항상 활성, 기본 탐색 우선순위 (기본 10)")]
    public float navigationPriority = 10f;
    [Tooltip("대기(IdleFSMState) 우선순위 — Tactical(50)과 Navigation(10) 사이. 오펜스/디펜스 중이 아닌 방에서 명령 없는 플레이어 몬스터/야생 몬스터가 이 상태로 들어간다 (내부 판단)")]
    public float idlePriority = 20f;

    // ── 대기 (IdleFSMState) ────────────────────────────────────────────────
    [Header("대기 (IdleFSMState, 내부 판단 — 문서 미명시)")]
    [Tooltip("1칸 이동 후 정지하는 최소 시간(초)")]
    public float idlePauseMinSeconds = 2f;
    [Tooltip("1칸 이동 후 정지하는 최대 시간(초)")]
    public float idlePauseMaxSeconds = 4f;
    [Tooltip("배회 기준점(플레이어 몬스터: 디펜스 시작 위치, 야생: 소환 위치)으로부터 벗어날 수 있는 최대 반경(칸, 체비쇼프 거리)")]
    public int idleWanderRadius = 2;

    // ── 공황 ────────────────────────────────────────────────────────────────
    [Header("공황 (내부 판단 — 문서 미명시)")]
    [Tooltip("[폐기 예정 — 켜지 말 것] 예전 공황 무작위 걸음 사용 여부(기본 false). 후퇴도주 문서(2026-10-13)에서 공황은 무작위 걸음이 아니라 전투 불이익 + 개인 도주 판정이다. 공황 임계값은 MentalMath.IsPanic(원수치 −70 미만). 정신력 감소·인지 보정·가중치 정보 오차는 이 값과 무관하게 그대로 동작")]
    public bool panicBehaviorEnabled = false;

    // ── 후퇴·도주 ───────────────────────────────────────────────────────────
    [Header("후퇴·도주 (후퇴도주 문서 2026-10-13)")]
    [Tooltip("후퇴·도주 시스템 전체 스위치(기본 켜짐 — 이상 동작이 의심될 때만 끄는 kill-switch). 켜면 정신력 감소 보정(안정 단계 ×0.95)·개인 도주 판정·파티 후퇴 시작(일반 20/15·점령 40/30, 리더 없는 개인 HP 20%)·후퇴 이동·거점 휴식·재출격·정신력 단계 전투 효과가 전부 동작한다. 끄면 정신력 범위(−100~+100) 제한과 이탈 시점 기록 전달 같은 구조 변경만 적용한다")]
    public bool retreatFleeSystemEnabled = true;
    [Tooltip("인류의 비전투 시설 공격(회의록 12.02): 탐색·회수·소탕 파티의 대원이 조사 정보를 확보한(보았거나 전파받은) 플레이어 시설을 문·코어와 같은 채널링으로 공격한다. 끄면 인류가 시설을 공격하지 않는다 (내부 판단 — kill-switch)")]
    public bool facilityAttackEnabled = true;
    [Tooltip("도감(도감 설계명세서 v0.1): 플레이어 인류 도감·인류 야전도감의 기록 수집과 저장. 끄면 아무것도 기록하지 않는다. 기록만 하며 AI 판단에는 영향이 없다 (kill-switch)")]
    public bool codexSystemEnabled = true;
    [Tooltip("파티 임무 달성 결과(설계명세서 v0.1): 파티별 임무 발급·단계 목표, 마지막 타격 처치, 반출 기준 회수, 생환 보고와 단계 보상, 파티마다 따로 임무 추첨. 끄면 예전처럼 웨이브 공통 처치 수·줍기 기준 회수·고정 수량·웨이브당 한 임무를 쓰고 루팅 직후 계단으로 간다 (kill-switch)")]
    public bool missionResultSystemEnabled = true;
    [Tooltip("운반 규칙(파티 임무 달성 결과 설계명세서 v0.1 6장): 시체·몫이 인류의 3개분, 몬스터 시체를 몫 단위로 손질, 시설 회수물이 놓인 칸 통행 차단, 사망한 운반자의 시체에 물품 보존, 교전하면 짐 내려놓기(공간 없으면 능력치 40% 감소), 도주 시 전부 놓기, 플레이어의 회수물 되찾기(20%)·시체 부수기. 끄면 시체 1구가 1개분이고 위 동작이 없다 (kill-switch)")]
    public bool missionCarryRulesEnabled = true;
    [Tooltip("플레이어 몬스터 공통 지형(지도 설계명세서 v0.1 9-1장): 플레이어 소속 몬스터의 길찾기가 유닛별 시야 기록 대신 '플레이어가 아는 방 지형'(소유 방·아군이 있는 방과 그 인접 방, 한 번 알면 영구)의 실제 벽/바닥을 쓴다. 야생은 해당 없음. 끄면 예전처럼 몬스터마다 시야로 채운 지도를 쓴다 (kill-switch — 몬스터 이동이 달라지므로 이상 동작이 의심되면 먼저 끄고 확인)")]
    public bool playerSharedTerrainEnabled = true;
    [Tooltip("0층 바깥 퇴장 걷기(지도 설계명세서 v0.1 5장): 던전에서 0층으로 돌아온 인류가 0층 대기 공간(숨은 청크)으로 걸어 들어가야 던전 바깥으로 퇴장한 것으로 보고 기록(지도 보고·수치 가중치)을 접수한다. 끄면 0층 도착 즉시 퇴장으로 보는 예전 동작이다 (내부 판단 — kill-switch)")]
    public bool outsideExitWalkEnabled = true;
    [Tooltip("던전 밖 회복(문서 미정 — 인류 성장·회복 문서 몫): 다음 침공에 합류하는 생환자의 HP·정신력을 거점 휴식 완료 기준(HP 60%·정신력 40%)까지 끌어올린다. 이미 그 이상이면 그대로. 후퇴·도주 시스템이 켜져 있을 때만 의미가 있고, 끄면 생환자는 나간 상태 그대로 합류한다 (내부 판단)")]
    public bool outsideRecoveryEnabled = true;
    [Tooltip("1층 장난감 왕국(1층관련12.13): 1층을 고정 레이아웃(Data/floor1_layout.json, 8타일 청크·6방)으로 다시 짓고 방별 배치·시작 상태·고정 공략대를 적용한다. 끄면 map.json의 예전 1층과 예전 시작 상태 (kill-switch)")]
    public bool fixedFloor1LayoutEnabled = true;
    [Tooltip("1층 장난감 왕국 전투 규칙(스킬 효과·패시브·소환·겹 구조 등, FloorOneCombat). 끄면 1층 유닛의 고유 효과가 빠지고 피해·이동·대상 선정이 기존 규칙만 따른다 (kill-switch)")]
    public bool floorOneCombatRulesEnabled = true;
    [Tooltip("1층 함정 3종(덮이는 그림책·깜짝 상자·폭발 레고, FloorOneTraps) 발동 (kill-switch)")]
    public bool floorOneTrapsEnabled = true;
    [Tooltip("개인 도주 달리기 배율 — SprintSpeed 전용 스탯이 없어 걷기 속도에 곱한다(자리표시자, 유닛 능력치 문서가 확정하면 교체)")]
    public float fleeSprintSpeedMultiplier = 1.5f;
    [Tooltip("5-2장: 후퇴·도주 중 허용하는 추가 우회 거리(칸) — 우회 경로 길이 − 기준 경로 길이 ≤ 이 값")]
    public int retreatDetourExtraTiles = 6;
    [Tooltip("6-1장: 집결 대기 기본 시간(초) — 유효한 도착 예정 정보가 없을 때 명령 발령부터")]
    public float retreatRallyWaitSeconds = 8f;
    [Tooltip("4-2장: 위험도 격차 +2 조우의 기본 정신력 감소량(일반 감소 보정 적용)")]
    public float encounterGap2MentalDamage = 20f;
    [Tooltip("후퇴·도주 이동이 기준 경로와 실제 경로를 비교해 막힘을 다시 판정하는 주기(초) — 경로 조회 2회(적·함정 무시 기준 + 실제)가 드는 판단이라 매 걸음 하지 않는다 (내부 판단)")]
    public float retreatPathCheckSeconds = 0.5f;
    [Tooltip("거점 도착 판정 반경(칸) — 휴식 자리에서 이 안이면 휴식 대상(도착·집결)이 된다 (내부 판단)")]
    public int retreatBaseArrivalRadius = 2;
    [Tooltip("2-1장 보완: 첫 도착자가 생긴 뒤 아직 걸어오는 파티원을 기다리는 최대 시간(초) — 살아 있는 비도주 파티원이 전부 도착하면 즉시 평가한다. 0 이하면 문서 그대로 도착한 인원만으로 평균을 낸다 (내부 판단, 문서 미명시)")]
    public float retreatRestStragglerGraceSeconds = 10f;
    [Tooltip("2-3장 ③ 점령 파티 재출격: 인류 지도상 \"안전한\" 진출 방의 위험도 상한 — 문서가 수치를 정하지 않았다 (자리표시자, 밸런스 미확정)")]
    public float resortieSafeRoomMaxDanger = 100f;

    // ── 리더 명령 ───────────────────────────────────────────────────────────
    [Header("리더 명령 (리더 명령 설계명세서 v0.15, 2026-11-01)")]
    [Tooltip("리더 명령 시스템 전체 스위치(기본 켜짐 — 이상 동작이 의심될 때만 끄는 kill-switch). 켜면 리더 자격·10초 승계·지휘 상실·사망/도주 충격·집중 공격·강공격·제압·보호·기본 버프·상위 공동 공격·통솔력 기반 전파 반경이 동작한다. 끄면 예전처럼 생존자 중 통솔력 최댓값을 즉시 리더로 삼는 임시 동작만 남는다")]
    public bool leaderCommandSystemEnabled = true;
    [Tooltip("11-1장: 집중 공격 이동에 적용하는 '다른 근접 적과의 접근 제한 거리'(칸) — 경로의 각 점유 위치에서 내 점유 타일 중심과 다른 근접 적 점유 타일 중심의 최소 직선거리가 이 값보다 작으면 그 경로를 제외한다(같으면 통과). 0은 이 추가 제한을 쓰지 않는다는 뜻이다. 최종 밸런스 값은 후속 콘텐츠가 정한다(문서) — 자리표시자 0")]
    public float leaderApproachLimitDistance = 0f;
    [Tooltip("5-2장: 집결 대기를 문서 규칙(명령 후 8초 / 가장 늦은 도착 예정+3초 / 기한 뒤 마지막 위치를 아는 미집결자 5초 수색 / 위치 모르면 제외)으로 판단한다. 끄면 예전 60초 근사만 남는다")]
    public bool leaderRallyRulesEnabled = true;

    // ── 전투 ────────────────────────────────────────────────────────────────
    [Header("전투 (CombatFSMState)")]
    [Tooltip("HitRange가 이 값 이상이면 원거리 유닛으로 판정 → 키팅 활성화 (내부 판단)")]
    public int rangedSkillMinRange = 4;

    // ── 경계 ────────────────────────────────────────────────────────────────
    [Header("경계 (03문서 4장)")]
    [Tooltip("4-3장: 경계 이동속도 = 일반 이동속도 × 이 값")]
    public float alertMoveSpeedRatio           = 0.75f;
    [Tooltip("4-2장: 경계 반응속도 = 기본 반응속도 × 이 값")]
    public float alertReactionSpeedRatio        = 1.2f;
    [Tooltip("4-8장: 전투 종료 후 경계 지속 시간 (초)")]
    public float postCombatAlertSeconds         = 10f;
    [Tooltip("4-12장: 미식별 공격 수색 지속 시간 (초)")]
    public float unidentifiedAttackSearchSeconds = 15f;
    [Tooltip("4-6장: 수상한 타일 대상 이동 1회당 임시 가시성 증가량")]
    public float suspiciousVisibilityBoostPerMove = 20f;

    // ── 조사 ────────────────────────────────────────────────────────────────
    [Header("조사 (03문서 5장)")]
    [Tooltip("5-4장: 조사 중 시야·인지·반응속도 감소 비율")]
    public float investigatePenaltyRatio       = 0.5f;
    [Tooltip("5-6장: 조사 중단 시 진행량 손실 비율")]
    public float investigateInterruptLossRatio = 0.5f;
    [Tooltip("조사 기준 소요시간 (초) — 문서 미명시, 내부 판단값")]
    public float investigateDurationSeconds    = 8f;

    // ── 함정 대응 ───────────────────────────────────────────────────────────
    [Header("함정 대응 (03문서 9장)")]
    [Tooltip("9-3장: 함정 정보 전파 후 발견 유닛 응답 대기 시간 (초) — 개정 문서 공식값")]
    public float trapJoinWaitSeconds            = 2f;
    [Tooltip("03번 v0.12 8장: 담당자 도착 대기 기한 = 도착 예정 시점 + 이 여유 (초)")]
    public float trapSelectedUnitLateGraceSeconds = 3f;
    [Tooltip("담당자가 도착 예정 시점이 달라졌다고 새로 알릴 최소 변화량 (초) — 문서 미명시, 내부 판단값")]
    public float trapArrivalChangeToleranceSeconds = 0.5f;
    [Tooltip("9-4장: 기록된 함정의 예상 성공률이 이 값 초과면 직접 해제 시도")]
    [Range(0f, 1f)]
    public float trapRecordedDisarmThreshold   = 0.5f;
    [Tooltip("함정 해제 기준 소요시간 (초) — 문서 미명시, 내부 판단값")]
    public float trapDisarmDurationSeconds     = 5f;
    [Tooltip("9-7장: 해제 중단 시 진행량 손실 비율")]
    public float trapDisarmInterruptLossRatio  = 0.5f;
    [Tooltip("9-10장: 함정 통과 후 남아야 할 최소 HP 비율 (일반)")]
    [Range(0f, 1f)]
    public float trapPassMinHpRatioAfterHit    = 0.5f;
    [Tooltip("9-11장: 아군 보호 시 기록 함정 통과 후 최소 HP 비율")]
    [Range(0f, 1f)]
    public float trapRescueMinHpRatioRecorded  = 0.3f;
    [Tooltip("9-11장: 미기록 함정 보호 진입 조건 — 이동 유닛 현재 HP 비율 이상")]
    [Range(0f, 1f)]
    public float trapRescueMinHpRatioUnrecorded = 0.6f;
    [Tooltip("검증 03-13: 알려진 활성 함정 회피(일반 이동 인접 1칸 진입 금지·전투 통과 판정·긴급 보호 통과)를 켠다. 끄면 예전처럼 함정을 무시하고 이동한다")]
    public bool trapAvoidanceEnabled = true;

    // ── 포메이션 ────────────────────────────────────────────────────────────
    [Header("보호 포메이션 (03문서 6장)")]
    [Tooltip("HitRange가 이 값 이상이면 후방 원거리 배치")]
    public int   formationRangedHitRangeThreshold = 4;
    [Tooltip("6-5장: 원거리 유닛 후방 최소 거리 (칸)")]
    public float formationRangedMinBackDistance   = 2f;

    // ── 탐색 ────────────────────────────────────────────────────────────────
    [Header("탐색 (NavigationFSMState)")]
    [Tooltip("계단 도달 판정 체비쇼프 거리 반경 (내부 판단)")]
    public int stairArrivalRadius = 1;
    [Tooltip("미탐색 타일 탐색 반경 (내부 판단)")]
    public int exploreRadius      = 10;
}
