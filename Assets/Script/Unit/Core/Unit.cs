using System.Collections.Generic;
using UnityEngine;
using VContainer;
using Cysharp.Threading.Tasks;

public abstract class Unit : ScriptableObject {
    public List<IUnitComponent> Components = new List<IUnitComponent>();

    public T GetComponent<T>() where T : class, IUnitComponent
    {
        foreach (var c in Components)
        {
            if (c is T tc) return tc;
        }
        return null;
    }

    // Components 선형 탐색 비용을 없애는 캐시 — OnEnable에서 null 리셋 → 첫 접근 시 ??=로 채워져 이후 O(1).
    private HealthComponent       _healthComp;
    private CombatStateComponent  _combatStateComp;
    private CombatStatComponent   _combatStatComp;
    private PerceptionComponent   _perceptionComp;
    private VisionStatComponent   _visionStatComp;
    private BaseStatComponent     _baseStatComp;
    private StatusEffectsComponent _statusEffectsComp;
    private AIStateComponent      _aiStateComp;
    private MemoryComponent       _memoryComp;
    private PartyComponent        _partyComp;
    private PropagationComponent  _propagationComp;
    private RetreatComponent      _retreatComp;
    private LeaderComponent       _leaderComp;

    public HealthComponent       Health        => _healthComp        ??= GetComponent<HealthComponent>();
    public CombatStateComponent   CombatState   => _combatStateComp   ??= GetComponent<CombatStateComponent>();
    public CombatStatComponent    CombatStat    => _combatStatComp    ??= GetComponent<CombatStatComponent>();
    public PerceptionComponent    Perception    => _perceptionComp    ??= GetComponent<PerceptionComponent>();
    public VisionStatComponent    VisionStat    => _visionStatComp    ??= GetComponent<VisionStatComponent>();
    public BaseStatComponent      BaseStat      => _baseStatComp      ??= GetComponent<BaseStatComponent>();
    public StatusEffectsComponent StatusEffects => _statusEffectsComp ??= GetComponent<StatusEffectsComponent>();
    public AIStateComponent       AIState       => _aiStateComp       ??= GetComponent<AIStateComponent>();
    public MemoryComponent        Memory        => _memoryComp        ??= GetComponent<MemoryComponent>();

    // 길찾기(AStarMovement)가 읽는 이 유닛이 아는 지형 — 인류는 개인 지도, 몬스터는 몬스터 지도, 그 밖이면 null(진영 공용 지도로 폴백).
    // 플레이어 소속 몬스터는 유닛별 시야 기록 대신 "플레이어가 아는 지형"을 공통으로 쓴다(지도 설계명세서 v0.1 9-1장 — 신규 생산·배치 몬스터도 같은 값, 개인 탐사 이력을 다시 쌓지 않는다).
    // 야생과 스위치(AIBehaviorConfig.playerSharedTerrainEnabled)가 꺼졌을 때는 예전대로 유닛별 monsterMap이다.
    public IKnownTerrain KnownTerrain => this is Human ? (IKnownTerrain)Memory?.personalMap : this is Monster ? (UsesPlayerSharedTerrain ? (IKnownTerrain)Session?.PlayerTerrainView ?? Memory?.monsterMap : Memory?.monsterMap) : null;
    private bool UsesPlayerSharedTerrain => IsPlayerMonsterFaction && (AIConfigLoader.Behavior?.playerSharedTerrainEnabled ?? true);

    // 플레이어 몬스터가 클릭 이동 명령을 수행 중인가(2026-11-04) — 이 동안만 길찾기가 시야로 아는 지형 대신 실제 지형 전체로 길을 구해 명령이 끝날 때까지 보관한다. 별도 플래그 없이 명령 상태에서 파생해 명령이 끝나면(playerMoveTarget=null) 저절로 꺼진다. 공격·오브젝트 공격 명령(playerMoveTarget=null)과 인류(던전 입구 시퀀스 포함)는 해당 없다.
    public bool UsesGlobalClickPathing => isManualMoveCommand && playerMoveTarget.HasValue && IsPlayerMonsterFaction && (AIConfigLoader.Behavior?.globalClickPathingEnabled ?? true);
    // 클릭 이동 길 계획이 같은 편 유닛을 장애물로 보지 않는가 — 뭉쳐 이동할 때 아군을 벽으로 보고 먼 길을 돌던 문제 대응. 아군이 실제로 다음 칸을 막으면 OccupancySystem.TryClickMoveHold가 기다리고, 대기 시간을 넘겨 우회로 전환한 구간(clickDetourUntil)에는 예전처럼 점유를 벽으로 본다.
    public bool ClickPathIgnoresAllies => UsesGlobalClickPathing && (AIConfigLoader.Behavior?.clickMoveBlockerWaitEnabled ?? true) && Time.time >= clickDetourUntil;
    // AStarMovement.BeginSearch가 읽는 지형 — 클릭 이동 중이면 실제 지형(GlobalTerrain), 아니면 기존 KnownTerrain.
    public IKnownTerrain PathTerrain => UsesGlobalClickPathing ? (IKnownTerrain)(GlobalTerrain.TestTerrain ?? Session?.GlobalTerrain) ?? KnownTerrain : KnownTerrain;
    public PartyComponent         UnitParty     => _partyComp         ??= GetComponent<PartyComponent>();
    public PropagationComponent   Propagation   => _propagationComp   ??= GetComponent<PropagationComponent>();
    public RetreatComponent       Retreat       => _retreatComp       ??= GetComponent<RetreatComponent>();
    public LeaderComponent        LeaderState   => _leaderComp        ??= GetComponent<LeaderComponent>();

    // 코드 전역에서 bare 이름으로 쓰이는 필드들. 실제 데이터는 컴포넌트에 있고 여기서 위임만 한다.
    public float hp               { get => Health.hp;                          set => Health.hp = value; }
    public float maxHp            { get => Health.maxHp;                       set => Health.maxHp = value; }

	// 최대 체력 연구(연구 명세 §8-1) — 최대·현재 체력을 같은 양만 올린다. 출처별로 한 번만 받고(같은 연구를 거듭 적용하지 않는다), 실제 반영은 GameSession이 사망 판정 직전에 한다 — 같은 순간의 피해는 hp를 0 아래로도 깎으므로 "연구 효과 → 피해 차감 → 사망 판정" 순서가 그대로 성립한다.
	public readonly Dictionary<string, float> appliedMaxHpSources = new Dictionary<string, float>();
	public float pendingMaxHpBonus;

	public void ApplyResearchMaxHp(string sourceKey, float delta)
	{
		if (delta == 0f || string.IsNullOrEmpty(sourceKey) || appliedMaxHpSources.ContainsKey(sourceKey)) return;
		appliedMaxHpSources[sourceKey] = delta;
		pendingMaxHpBonus += delta;
	}

	public void ConsumePendingMaxHpBonus()
	{
		if (pendingMaxHpBonus == 0f) return;
		float bonus = pendingMaxHpBonus;
		pendingMaxHpBonus = 0f;
		Health.maxHp += bonus;
		Health.hp += bonus;
	}
    public float HPRegen          { get => BaseStat.HPRegen;                   set => BaseStat.HPRegen = value; }
    public float spotting         { get => VisionStat.spotting;                set => VisionStat.spotting = value; }
    public float physicalAttack   { get => CombatStat.physicalAttack;          set => CombatStat.physicalAttack = value; }
    public float mental           { get => BaseStat.mental;                    set => BaseStat.mental = value; }
    public float maxMental        { get => BaseStat.maxMental;                 set => BaseStat.maxMental = value; }
    public float baseDanger       { get => BaseStat.baseDanger;                set => BaseStat.baseDanger = value; }
    public bool  isHitThisTurn    { get => CombatState.State.isHitThisTurn;    set => CombatState.State.isHitThisTurn = value; }
    public float SecondsSinceLastHit => CombatState.State.lastHitTime > 0f ? Time.time - CombatState.State.lastHitTime : float.PositiveInfinity;
    public bool  oneTimeReactUsed { get => CombatState.State.oneTimeReactUsed; set => CombatState.State.oneTimeReactUsed = value; }
    public HashSet<Unit> personalSpottedEnemies => Perception.State.personalSpottedEnemies;
    public HashSet<Vector3Int> visionOnlyNonEmptyTiles => Perception.State.visionOnlyNonEmptyTiles;
    public ThreatTileData currentThreat { get => AIState.currentThreat; set => AIState.currentThreat = value; }

    private void OnEnable()
    {
        // 에디터 핫리로드나 재활성화 시 캐시가 이전 인스턴스를 물고 있지 않도록 초기화
        _healthComp = null; _combatStateComp = null; _combatStatComp = null;
        _perceptionComp = null; _visionStatComp = null; _baseStatComp = null;
        _statusEffectsComp = null; _aiStateComp = null; _memoryComp = null; _partyComp = null;
        _propagationComp = null; _retreatComp = null; _leaderComp = null;

        if (Components == null) Components = new List<IUnitComponent>();
        if (CombatStat == null) Components.Add(new CombatStatComponent(this));
        if (Health == null) Components.Add(new HealthComponent(this));
        if (VisionStat == null) Components.Add(new VisionStatComponent(this));
        if (BaseStat == null) Components.Add(new BaseStatComponent(this));
        if (Perception == null) Components.Add(new PerceptionComponent(this));
        if (Memory == null) Components.Add(new MemoryComponent(this));
        if (UnitParty == null) Components.Add(new PartyComponent(this));
        if (AIState == null) Components.Add(new AIStateComponent(this));
        if (CombatState == null) Components.Add(new CombatStateComponent(this));
        if (StatusEffects == null) Components.Add(new StatusEffectsComponent(this));
        if (Propagation == null) Components.Add(new PropagationComponent(this));
        if (Retreat == null) Components.Add(new RetreatComponent(this));
        if (LeaderState == null) Components.Add(new LeaderComponent(this));
    }
	public static FactionData humanFactionData  = new FactionData();
	public static FactionData monsterFactionData = new FactionData();

	// UnitGenerate가 ScriptableObject.CreateInstance 직후 IObjectResolver.Inject(this)로 채워준다 —
	// DI 컨테이너가 직접 닿지 않는 순수 C# 로직도 Unit을 통해 서비스에 접근한다.
	[Inject] private UnitGenerate _unitGenerate;
	[Inject] private VFXManager _vfxManager;
	[Inject] private InputManager _inputManager;
	[Inject] private GameSession _gameSession;
	[Inject] private HumanKnowledgeBase _knowledgeBase;

	public UnitGenerate Generate => _unitGenerate;
	// UIManager가 Haare ICustomPanel로 전환되며 VContainer에 등록되지 않아 [Inject] 불가 — 정적 접근으로 대체.
	public UIManager UI => UIManager.Instance;
	public VFXManager VFX => _vfxManager;
	public InputManager InputMgr => _inputManager;
	public GameSession Session => _gameSession;
	public HumanKnowledgeBase Knowledge => _knowledgeBase;

	// HAARE 프레임워크(Native Routine)와 별개로: 유닛 소속과 행동 패턴을 결정하는 인터페이스
	public IFactionBehavior FactionBehavior { get; set; }

	public virtual bool IsHumanFaction => FactionBehavior is HumanFactionBehavior;
	public virtual bool IsPlayerMonsterFaction => FactionBehavior is PlayerMonsterBehavior;
	public virtual bool IsWildMonsterFaction => FactionBehavior is WildMonsterBehavior;


	// 전략 패턴: 유닛의 이동 알고리즘을 상황에 따라 갈아끼울 수 있는 구조
	public IMovementAlgorithm MovementAlgorithm { get; set; } = new AStarMovement();

	public UnitType unitType;

	// 점유 크기(정수 타일) — position이 좌하단이다(AStarMovement.IsTileWalkable의 풋프린트 순회와 같은 관례). unitType이 없으면 1×1.
	public Vector2Int? evolvedFootprintOverride;
	public Vector2Int FootprintSize => evolvedFootprintOverride ?? (unitType == null
		? Vector2Int.one
		: new Vector2Int(Mathf.Max(1, (int)unitType.footprint.x), Mathf.Max(1, (int)unitType.footprint.y)));

	// 세부 능력치 가산 장부 단일 진입점(LeaderState.Stats 공유)
	public StatModifierLedger StatLedger => LeaderState.Stats;

	// 1층 장난감 왕국의 시한 효과·패시브 상태(FloorOneCombat이 읽고 쓴다).
	public readonly FloorOneUnitState FloorOne = new FloorOneUnitState();

	// ─── 자원 경제 · 공동 작업 · 운반 · 개체 진화 상태 (명세서 v0.2) ───
	public float workerSpeedMultiplier = 1.0f;
	public double lifeEnergyOutputBonusRatio = 0.0;

	public BuildingData assignedWorkBuilding;
	// 같은 작업을 재지시받아 작업 우선인가 - 그 일이 끝날 때까지 정지 상태로 자동 공격/추격/능동 방어를 멈춘다(건설 명세 1-5, BuildingManager만 만진다).
	public bool workPriorityActive;
	// 연속 건설 - 현재 건설(assignedWorkBuilding) 뒤에 맡은 건설 계획 순서(건설 명세 2-11). 직접 이동/다른 작업/직접 전투 명령은 현재와 이후 배정을 함께 해제한다.
	public System.Collections.Generic.List<BuildingData> workQueue;
	public Vector3Int? assignedCoreRestorePos;
	// 내부 작업(건설 명세 1-6·2-8) 상태 - 시설 안에 있는 동안은 모습·격자·시야·행동에서 빠진다(BuildingManager만 만진다).
	public bool assignedWorkIsInternal;
	public BuildingData insideFacility;
	public bool IsInsideFacility => insideFacility != null;
	public Vector2Int insideEntryTile;
	public bool insideExitRequested;
	public InternalWorkRules.ExitCause insideExitCause;
	public InternalCombatSetting internalCombatSetting = InternalCombatSetting.Respond;
	public double workResumeHoldUntil;
	// 문 확장 작업(건설 명세 2-9): 맡은 문 확장과 지금 일하는 끝(0/1). 일반 건설 배정(assignedWorkBuilding)과 별개다.
	public DoorExpansionTask assignedDoorExpansion;
	public int doorExpansionEnd;
	public double insideYieldAskedAt = double.NegativeInfinity; // 퇴장 대기 중 마지막으로 비켜 달라고 요청한 게임 시간
	public double? pickupHoldStartedAt; // 바닥 분해물에 접근한 뒤 줍기 전 기다리기 시작한 게임 시간

	public CorpseRecord carriedCorpse;
	public InteractableObject pendingCorpsePickupTarget;
	public BuildingData targetRefineryForCarry;

	public BuildingData carriedDismantledBuilding;
	public InteractableObject pendingDismantledPackagePickup;
	public bool suppressEconomyCommandHook;

	// 플레이어 몬스터가 되찾는 시설 회수물(들고 있는 것 / 주우러 갈 것)과 부수러 가는 시체.
	public readonly List<InteractableObject> carriedSalvage = new List<InteractableObject>();
	public readonly List<InteractableObject> salvagePickupQueue = new List<InteractableObject>();
	public InteractableObject corpseBreakTarget;
	public bool carryBurdened; // 짐을 내려놓지 못한 채 싸우는 중(CarrySystem)
	public double? combatDroppedAt; // 교전 때문에 짐을 내려놓은 게임 시간 — 전투·경계가 끝나야 다시 줍는다

	public int currentEvolutionTier = 0;
	public double cumulativeBaseEvolutionSoulCost = 0.0;
	public EvolutionSession activeEvolutionSession;
	public bool IsInEvolutionPresentation => activeEvolutionSession != null && activeEvolutionSession.IsActivePresentation;
	public bool IsStunnedOrEvolving => StatusEffects.State.stunDuration > 0f || IsInEvolutionPresentation;
	// 시체·분해물·회수물을 들었거나 집으러 가는 중이다.
	public bool IsHaulingCorpseOrPackage => carriedCorpse != null || pendingCorpsePickupTarget != null || carriedDismantledBuilding != null || pendingDismantledPackagePickup != null
		|| carriedSalvage.Count > 0 || salvagePickupQueue.Count > 0;
	// 작업 배정이 있거나 시체·분해물을 다루는 중이다 - 평소 대기 행동(배회)으로 작업 자리를 벗어나면 안 된다.
	public bool IsOnWorkDuty => assignedWorkBuilding != null || assignedDoorExpansion != null || assignedCoreRestorePos.HasValue || corpseBreakTarget != null || IsHaulingCorpseOrPackage;
	public bool IsFighting => fsm?.CurrentState is CombatFSMState;
	public bool IsInCombatOrAlertState { get { IFSMState s = fsm?.CurrentState; return s is CombatFSMState || s is TacticalFSMState; } }

	public SavedUnitCommandSnapshot CaptureCommandSnapshot() => new SavedUnitCommandSnapshot
	{
		HadManualMove = isManualMoveCommand && playerMoveTarget.HasValue,
		MoveTarget = playerMoveTarget ?? position,
		AttackUnitTarget = playerAttackTarget,
		AttackObjectTarget = playerAttackObjectTarget,
		WasHalted = isHalted,
		WasStandGroundAttack = isStandGroundAttack,
		WasDefenseAutoReturn = isDefenseAutoReturn && isManualMoveCommand && playerMoveTarget.HasValue,
	};

	public void RestoreSavedCommandAfterEvolution(SavedUnitCommandSnapshot snap)
	{
		// 기절 등 행동 불가 상태는 그대로 유지하며, 대상이 소멸했으면 일반 실패 규칙대로 복구하지 않는다(15-2-표1).
		suppressEconomyCommandHook = true;
		try
		{
			if (snap.AttackUnitTarget != null)
			{
				if (snap.AttackUnitTarget.hp > 0f && snap.AttackUnitTarget.currentFloor == currentFloor)
					SetAttackCommand(snap.AttackUnitTarget);
				return;
			}
			if (snap.AttackObjectTarget.HasValue)
			{
				if (PlayerCommandFSMState.IsPendingObjectAttackValid(this, snap.AttackObjectTarget.Value))
					SetObjectAttackCommand(snap.AttackObjectTarget.Value);
				return;
			}
			if (snap.HadManualMove)
			{
				SetMoveCommand(snap.MoveTarget, snap.WasHalted, snap.WasStandGroundAttack);
				isDefenseAutoReturn = snap.WasDefenseAutoReturn; // SetMoveCommand가 끈 자동 복귀 표식을 되살린다
				return;
			}
			isHalted = snap.WasHalted;
			isStandGroundAttack = snap.WasStandGroundAttack;
		}
		finally
		{
			suppressEconomyCommandHook = false;
		}
	}

	// ─── 가중치 시스템(이해도/위험도/흥미도) 관련 — 대표 가중치 연산공식 문서 v0.7 ───
	public bool isSpecialUnit = false;     // 7-1장: 보스/네메시스 등 종별+개별 이해도를 함께 쌓는 특수 유닛 여부
	public bool isInterestTarget = false;  // 6-2장/18장 IsInterestTarget 플래그(이해도 상승에 따른 흥미도 감소 미적용)

	// 방 인구수 점유량 — Room.CurrentPopulation이 IsPlayerMonsterFaction만 걸러 합산하므로 인류/야생 유닛의 값은 의미가 없다.
	public int populationCost = 1;

	// "현재 소속 방" — UnitFunction.OnUpdate가 매 프레임 실제 위치 기준으로 동기화한다. 배회 몬스터는 동기화 대상이 아니라 항상 null.
	public Room currentRoom;

	// 4장: 각 유닛(인류 관측자)이 대상별로 갖고 있는 개인 가중치 기록.
	public readonly Dictionary<string, PersonalWeightRecord> personalWeights = new Dictionary<string, PersonalWeightRecord>();

	// 02번 문서 9번 항목: 종·스킬별 예상 공격 피해량(입장 기록 근사치 또는 직접 경험 확정치).
	public readonly Dictionary<string, PersonalSkillDamageRecord> personalSkillDamage = new Dictionary<string, PersonalSkillDamageRecord>();

	// 가장 최근에 나에게 피해를 입힌 유닛 — 사망 시점에 "누가 처치했는지"를 파악해 위험도/이해도 처치 이벤트를 기록할 수 있게 해준다.
	public Unit lastAttacker;

	// 함정 피해는 Unit이 아니라 InteractableObject가 가해자라 lastAttacker로 표현할 수 없어 별도 필드로
	// 둔다 — PartyDeathSystem이 이 필드로 "몬스터 피해 vs 함정 피해"를 구분한다.
	public InteractableObject lastTrapAttacker;

	// lastAttacker는 인류-몬스터 교차 히트 전용 가드 때문에 몬스터끼리 킬에서는 항상 null이라, 진영
	// 무관하게 "마지막 피해자"가 필요한 곳(방 소속 전환/처치 보상)은 이 필드를 쓴다.
	public Unit lastDamageDealer;

	// 도감: 이 유닛(플레이어 몬스터)을 마지막으로 때린 인류의 스킬 이름 — 사망하면 그 스킬의 처치로 센다.
	public string codexLastHumanSkill;

	// "수상한 타일"로 추적 중인 적(관찰자) 수 — O(N) 순회 대신 O(1) 조회를 위해 ForceRollPerception이 증감시킨다.
	protected int _suspiciousObserverCount;
	public void IncrementSuspiciousObserverCount() => _suspiciousObserverCount++;
	public void DecrementSuspiciousObserverCount() => _suspiciousObserverCount--;

	// ─── 레벨 및 성장 속성 ───
	public int level = 1;                 // ?꾩옱 ?덈꺼
	public int killCount = 0;             // ??泥섏튂 ??

	// ─── 정규화용 속성 ───
	public float concentration = 0f; // 집중. 정규화를 통해 산출해야 함
	public float MagicPower  = 0f; // 마력. 정규화를 통해 산출해야 함
	public float resistance  = 0f; // 저항. 정규화를 통해 산출해야 함
	public float leadership => LeaderState != null ? LeaderState.CurrentLeadership : 0f; // 현재 통솔력(0~100, 일시 보정 반영) — 예전 지도범위+카리스마 정규화값을 통솔력 단일 스탯으로 대체했다(리더 명령 22-표1). 기본 통솔력은 BaseStat.leadership

	// ─── 정규화 기준값 ───
	private const float BASE_PHYSICAL_ATTACK = 20f;
	private const float BASE_MAGICAL_ATTACK  = 20f;
	private const float BASE_MAX_HP          = 120f;
	private const float BASE_MAX_MP          = 50f;
	private const float BASE_PHYSICAL_DEF    = 10f;
	private const float BASE_MAGICAL_DEF     = 10f;
	private const float BASE_HP_REGEN        = 5f;
	private const float BASE_STATUS_RES      = 100f;
	private const float BASE_ATTACK_SPEED    = 100f;
	private const float BASE_REACTION        = 100f;
	private const float BASE_WALK_SPEED      = 3.0f;
	private const float BASE_SPOTTING        = 80f;
	private const float BASE_MENTAL          = 100f;
	private const float BASE_CRIT            = 10f;
	private const float BASE_CDR             = 100f;

	// ─── 유닛 배치 시스템 롤백 완료 ───

	// 웨이브 유닛이 다른 층으로 넘어가야 할 때 HumanWaveManager가 세팅 — 있고 현재 층과 다르면 최우선으로
	// 계단을 찾아 이동한다. Action_CrossStairs가 층을 넘기면 null로 되돌린다.
	public int? pendingStairTargetFloor = null;
	public Vector2Int? currentExplorationTarget = null;

	public Vector2Int? playerMoveTarget    = null;
	public bool isManualMoveCommand        = false; // 플레이어가 직접 클릭하여 내린 이동 명령인지 여부
	// 작업 종료 뒤 자동 방어 복귀(DefensePlacementSystem)가 발행한 이동인지 — 수동 이동 명령의 방 이탈 우회·유입 인구 파생은 그대로 쓰되 전투·경계에는 밀린다(UnitCommandMath).
	// SetMoveCommand/SetAttackCommand/SetObjectAttackCommand가 끄고, 이동이 끝나거나 취소돼도 꺼진다.
	public bool isDefenseAutoReturn        = false;

	// 전투·경계가 끼어들 수 없는 플레이어 이동 명령이 걸려 있는가(자동 방어 복귀 제외) — UnitFSM의 강제 고착·Idle·전투 후 경계 세팅이 읽는다.
	public bool HasForcedPlayerMove => UnitCommandMath.HasForcedMove(playerMoveTarget.HasValue, isManualMoveCommand, isDefenseAutoReturn);

	// 지금 방 이탈 제한을 우회해도 되는가 — 수동 이동 명령이면서 자동 복귀라면 복귀 상태가 걷는 동안만.
	public bool MayLeaveRoomNow => UnitCommandMath.MayLeaveRoom(isManualMoveCommand, isDefenseAutoReturn, _fsm != null && _fsm.CurrentState is DefenseReturnFSMState);
	public Unit        playerAttackTarget   = null;

	// 플레이어가 지정한 공격 대상 오브젝트(코어/문) 위치 — playerAttackTarget과 동급이지만
	// InteractableObject는 위치 기반으로 추적한다.
	public Vector3Int? playerAttackObjectTarget = null;

	// 대기 상태(IdleFSMState)에서 야생 몬스터가 주변을 배회할 기준점 — 스폰 직후 한 번 세팅 후 불변.
	public Vector2Int? summonPosition = null;

	// IdleFSMState.OnEnter가 매번 재계산하는 배회 기준점과 다음 1칸 이동이 허용되는 시각 — 상태 전환마다 새로 계산되므로 마지막 값만 보관.
	public Vector2Int? idleAnchorPosition = null;
	public float idleNextMoveTime = 0f;

	// "집결 및 정지" 명령 — 지정 위치로 이동 후 정지. 이동이 끝나는 순간 이 플래그를 보고 isHalted로 전환한다.
	public bool pendingHaltOnArrival = false;

	// "정지"(동상) 상태 — 켜지면 UnitFSM.SelectState가 무조건 HaltFSMState로 고정, 완전 무반응(공격/
	// 스킬/회피 없음). 플레이어의 새 명령이나 "명령 취소"로만 해제된다.
	public bool isHalted = false;

	// "제자리 공격" 명령 — 이동이 걸리는 순간 함께 true가 된다. 이동 완료가 이 플래그를 보고 isStandGroundAttack으로 전환한다.
	public bool pendingStandGroundOnArrival = false;

	// 켜지면 UnitFSM.SelectState가 무조건 StandGroundAttackFSMState로 고정 — 이동은 절대 하지 않지만
	// 사거리 내 적은 공격한다(정지·완전 무반응과 다름).
	public bool isStandGroundAttack = false;

	// 유닛이 영구히 고정된 개체임을 뜻하는 플래그(보스 골렘용) — 명령 취소로 풀리지 않는 스폰 시점 고정
	// 성질이다. 효과는 isStandGroundAttack과 동일하며, walkSpeed=0은 이동 가능 여부와 무관하므로 고정 유닛은 반드시 이 플래그를 써야 한다.
	public bool isImmobile = false;

	// 전방위(360도) 시야(보스 골렘용) — 시야각/인지각 제한을 해제한다. isImmobile 유닛이 자리를 못 옮겨 등 뒤 적을 영영 인지 못하는 문제를 이걸로 우회한다.
	public bool hasOmnidirectionalVision = false;

	public Vector3Int? playerInteractTarget = null;
	public int         playerCommandStuckTurns = 0;

	// 코어/문 자동 파괴 접근 중 "인접도 못 하고 대체 자리도 없는" 상태가 몇 틱째 이어지는지 — 단 1틱
	// 실패만으로 경계로 전환하면 파괴↔경계가 매 틱 뒤집히므로, 연속 일정 틱 이상 막혀야 포기한다.
	public int tacticalObjectAttackStuckTurns = 0;
	// 일반 조사 대상 접근이 몇 틱째 막혔는지 — 도달 불가능하면(고립 구역/상대 진영 문 뒤) 포기하고 다른 후보로 넘어간다.
	public int investigateStuckTurns = 0;
	// 함정 접근 이동(MoveToTrap/TrapDestroy 공용)이 몇 틱째 막혔는지 — 도달 불가능하면 대응을 접는다.
	public int trapMoveStuckTurns = 0;
	// 이동 계층이 '알려진 함정 구역 때문에만 도달 못 한다'고 진단한 함정과 시각 — TrapPartySystem.TickBlockedPathResponse(비전투)·CombatFSMState.ChaseTarget(전투)이 소비하고 nextTrapBlockDiagTime은 진단 스로틀이다.
	public string trapBlockTrapId;
	public float  trapBlockSignalTime = float.NegativeInfinity;
	public float  nextTrapBlockDiagTime;
	// 구역 탈출(TacticalFSMState.ZoneEscape)이 막혀 못 나갈 때 잠시 시도를 끄는 시각과 정체 카운터 — 안 끄면 NeedsZoneEscape가 계속 참이라 Tactical에서 얼어붙는다.
	public float  trapZoneEscapeSuppressUntil;
	public int    trapEscapeStuckTurns;
	// 막힘 신호로 함정 대응을 다시 연 뒤 이 유닛이 또 열 수 있게 되는 시각(TrapPartySystem.TickBlockedPathResponse).
	public float  trapBlockResponseCooldownUntil;
	// 자유탐색(RandomExplore) 중 다음 걸음이 아군에게 막히는 경우도 위 필드들과 같은 패턴으로 처리한다 — 안 하면 좁은 통로 코너에서 서로 영구히 막는다.
	public int exploreStuckTurns = 0;
	// 전투 추격 중 체비셰프 거리가 줄지 않는 턴 수 — 상대 진영 문 뒤의 적처럼 도달 불가능한 대상을 무한정 추격하지 않게 한다.
	public int combatChaseStuckTurns = 0;
	// 카운터가 한도를 넘으면 combatUnreachableUntil까지 공격 후보에서 제외한다 — Combat이 Tactical보다 우선이라 그냥 놓으면 다음 틱에 재선택되므로 이 배제가 있어야 DoorAttack 등으로 넘어간다.
	public Unit  combatUnreachableTarget;
	public float combatUnreachableUntil;

	// ─── 점유 충돌 판단(OccupancySystem) ───
	// Move()가 마지막으로 성공한 시각 — 점유자가 이미 이동 중인 아군인지 가르는 근거.
	public float lastMoveTime = float.NegativeInfinity;
	// 진행 중인 대기 결정(null = 대기 아님) — GameSession.ProcessUnitAction이 ShouldHold로 읽어 대기 중이면 이번 주기 ExecuteAction을 건너뛴다.
	public OccupancyHold occupancyHold;
	// 대기시간을 모르고 우회도 없는 채로 상한을 넘겨 대기를 포기한 점유자 — 그 점유자에 대해선 그 시각까지 다시 대기하지 않는다(기존 정체 인내로 넘어감).
	public Unit  occupancyGiveUpBlocker;
	public float occupancyGiveUpUntil;
	// 제자리 대기 중인 이 유닛에게 온 "비켜 달라" 요청(요청자·만료 시각) — OccupancySystem.TryHonorYield가 소비한다.
	public Unit  yieldRequester;
	public float yieldRequestUntil;
	// 좁은 통로 통과 순서의 동률용 무작위 값 — 유닛당 처음 필요할 때 한 번만 뽑아 계속 쓴다(매 판단 재추첨하면 순서가 흔들린다, 04번 8장).
	private int _passTieBreak;
	public int PassTieBreak
	{
		get
		{
			if (_passTieBreak == 0) _passTieBreak = UnityEngine.Random.Range(1, int.MaxValue);
			return _passTieBreak;
		}
	}
	// 다른 유닛 점유를 무시하는 "구조 경로" 전용 A*(이 유닛 이동 알고리즘의 쌍둥이) — OccupancySystem이 만들고 재사용한다.
	public AStarMovement occupancyTwin;
	public IMovementAlgorithm occupancyTwinSource;
	// 함정 회피를 끈 구조 경로 쌍둥이(함정 구역 때문에만 막힌 대상 판별)와 구조 경로로도 닿을 수 없다고 판정한 대상의 메모 — 서명(층·아는 지형 개정·아는 함정 수·문 상태 개정)이 같을 때(또는 판정 직후 잠깐)만 재탐색을 생략한다.
	public AStarMovement routeTrapOffTwin;
	public IMovementAlgorithm routeTrapOffTwinSource;
	public readonly Dictionary<Vector3Int, RouteMemoEntry> unreachableRouteMemo = new();
	// 탐험(RandomExplore)이 길찾기로 닿지 못한 미탐색 목표의 막힘 기록 — 지형을 벽으로 위조하지 않고 같은 서명 규칙으로 다시 고르지 않는다(RouteAssessment.MarkExploreBlocked).
	public readonly Dictionary<Vector3Int, RouteMemoEntry> exploreBlockedTargets = new();
	// 이 프레임에 대기·비켜서기로 행동을 이미 썼는가 — 한 행동 주기에 이동 호출을 두 번 하는 리프가 방금의 물러나기를 되돌리지 않게 한다.
	public int occupancyActedFrame = -1;
	// 클릭 이동 중 아군에게 연속으로 막힌 시작 시각(-1 = 막히지 않음)과, 대기 시간을 넘겨 우회로 전환한 구간의 끝 시각(OccupancySystem.TryClickMoveHold). 새 명령·명령 종료에서 초기화한다.
	public float clickWaitSince = -1f;
	public float clickDetourUntil;
	public void ResetClickMoveHold()
	{
		clickWaitSince = -1f;
		clickDetourUntil = 0f;
	}

	// 정당한 점유 대기가 행동별 정체 인내로 포기되지 않게 대기를 시작·유지할 때 비전투 정체 카운터를 전부 0으로 되돌린다 — 대기 시작 틱에 리프가 이미 한 번 불렸을 수 있어 그 1틱도 지운다.
	public virtual void ResetNonCombatStuckCounters()
	{
		tacticalObjectAttackStuckTurns = 0;
		investigateStuckTurns = 0;
		trapMoveStuckTurns = 0;
		exploreStuckTurns = 0;
		playerCommandStuckTurns = 0;
		if (currentAlertSearch != null) currentAlertSearch.ApproachStuckTurns = 0;
	}

	public void SetMoveCommand(Vector2Int target, bool markHalt, bool markStandGround)
	{
		if (IsInEvolutionPresentation) return;
		if (!suppressEconomyCommandHook) BuildingManager.Instance?.NotifyWorkerCommandChanged(this);
		MovementAlgorithm?.ClearCache();
		isHalted = false;
		isStandGroundAttack = false;
		playerMoveTarget = target;
		isManualMoveCommand = true;
		isDefenseAutoReturn = false; // 자동 복귀는 이 호출 직후 DefensePlacementSystem이 다시 켠다 — 아래 경로 미리 계산은 방 이탈 제한 없이 구해야 한다
		playerAttackTarget = null;
		playerAttackObjectTarget = null;
		ClearAttackObjectTarget();
		pendingHaltOnArrival = markHalt;
		pendingStandGroundOnArrival = markStandGround;
		ResetClickMoveHold();
		// 클릭 순간 실제 지형으로 전체 경로를 미리 구해 보관한다(2026-11-04) — 명령 경로 시각화가 즉시 전체 경로를 그리고, 첫 걸음부터 막다른 길을 거치지 않는다. 일시정지 중 경로 미리보기가 쓰는 기존 패턴(TryGetNextStep을 한 번 불러 캐시를 채움)과 같다.
		if (UsesGlobalClickPathing && Session != null && position != target) MovementAlgorithm?.TryGetNextStep(this, target, out _);
	}

	public void SetAttackCommand(Unit target)
	{
		if (IsInEvolutionPresentation) return;
		if (!suppressEconomyCommandHook) BuildingManager.Instance?.NotifyWorkerCommandChanged(this);
		MovementAlgorithm?.ClearCache();
		playerAttackTarget = target;
		isDefenseAutoReturn = false;
		playerMoveTarget = null;
		playerAttackObjectTarget = null;
		ClearAttackObjectTarget();
		isHalted = false;
		isStandGroundAttack = false;
		// RoomConfinedMovement의 "플레이어 명령 중이면 방 경계·문 타일 제한을 우회" 예외가 오직 이
		// 플래그만 본다 — 빠지면 우클릭 공격 명령해도 자기 진영 문 타일조차 못 밟는다.
		isManualMoveCommand = true;
	}

	public void SetObjectAttackCommand(Vector3Int target)
	{
		if (IsInEvolutionPresentation) return;
		if (!suppressEconomyCommandHook) BuildingManager.Instance?.NotifyWorkerCommandChanged(this);
		MovementAlgorithm?.ClearCache();
		playerAttackObjectTarget = target;
		isDefenseAutoReturn = false;
		playerAttackTarget = null;
		playerMoveTarget = null;
		isManualMoveCommand = true;
		isHalted = false;
		isStandGroundAttack = false;
	}

	public void ClearPlayerCommand()
	{
		if (IsInEvolutionPresentation && !suppressEconomyCommandHook) return;
		if (!suppressEconomyCommandHook) BuildingManager.Instance?.NotifyWorkerCommandChanged(this);
		MovementAlgorithm?.ClearCache();
		playerMoveTarget = null;
		playerAttackTarget = null;
		playerInteractTarget = null;
		isManualMoveCommand = false;
		isDefenseAutoReturn = false;
		playerAttackObjectTarget = null;
		ClearAttackObjectTarget();
		isHalted = false;
		pendingHaltOnArrival = false;
		isStandGroundAttack = false;
		pendingStandGroundOnArrival = false;
	}

	public void FinishMoveCommand()
	{
		DefensePlacementSystem.Instance?.OnMoveFinished(this); // 방어 이동 도착 훅
		isDefenseAutoReturn = false;
		if (pendingHaltOnArrival)
		{
			pendingHaltOnArrival = false;
			isHalted = true;
		}
		if (pendingStandGroundOnArrival)
		{
			pendingStandGroundOnArrival = false;
			isStandGroundAttack = true;
		}
		playerMoveTarget = null;
		isManualMoveCommand = false;
		oneTimeReactUsed = false;
		playerCommandStuckTurns = 0;
		ResetClickMoveHold();
	}

	public void AbortMoveCommand()
	{
		DefensePlacementSystem.Instance?.OnMoveAborted(this);
		isDefenseAutoReturn = false;
		MovementAlgorithm?.ClearCache();
		playerMoveTarget = null;
		isManualMoveCommand = false;
		oneTimeReactUsed = false;
		playerCommandStuckTurns = 0;
		ResetClickMoveHold();
	}

	public bool HasActivePlayerCommand()
	{
		return playerMoveTarget.HasValue || playerAttackTarget != null || playerInteractTarget.HasValue
			|| isManualMoveCommand || isHalted || pendingHaltOnArrival
			|| isStandGroundAttack || pendingStandGroundOnArrival
			|| playerAttackObjectTarget.HasValue;
	}

	public bool ContainsPos(int x, int y)
	{
		if (unitType == null) return false;
		int w = (int)unitType.footprint.x;
		int h = (int)unitType.footprint.y;
		return (x >= position.x && x < position.x + w &&
				y >= position.y && y < position.y + h);
	}

	public Vector2Int position;
	public int        currentFloor = 0;        // 현재 유닛의 위치 층 정보
	public Dir        currentDir   = Dir.DOWN;  // 현재 바라보는 방향 (시야 기준)
	public string     spriteVariation = "";     // 스프라이트 배리에이션 (라이브러리 카테고리명)



	// ─── 인지·정보판정·실패처리 시스템 관련 ───
	// 대상별 지속 인지 상태는 트리거 시점에만 갱신되며, personalSpottedEnemies와 달리 UpdateFOV 호출마다 Clear하지 않는다.

	// 수상한 타일 확인 대기 중인 인류가 하나라도 있으면 경계 상태 시 감지 보정과 시야 방향 전환 우선순위의 Alert 사유가 이 값을 참조한다.

	// 정신력 보정(인류 전용, 몬스터는 항상 0) — PerceptionMath.MentalCorrectionForHuman 참고.
	public bool CanPerceive => StatusEffects.State.stunDuration <= 0f;
	public float GetMentalVisibilityCorrection() => (this is Human) ? PerceptionMath.MentalCorrectionForHuman(BaseStat.mental, BaseStat.maxMental) : 0f;

	// 시야 범위 안 + 인지 범위 밖 + 비어있지 않은 타일 목록. 매 UpdateFOV마다 비우고 다시 채우는 임시
	// 스냅샷 — 목표/경로 재설정 문서가 아직 없어 완전히 소비하는 곳은 없다.

	// 공격 시도 중인 유닛은 고정 시간 동안 가시성이 상승한다. 재공격해도 지속시간만 초기화되고 상승치는 누적되지 않는다.
	public bool IsVisibilityBoosted => VisionStat.attackVisibilityBoostTimer > 0f;
	public void TriggerAttackVisibilityBoost() => VisionStat.attackVisibilityBoostTimer = VisionMath.AttackVisibilityBoostDuration;
	// 수상한 타일 추적 중 이동 1회당 누적된 값을 그대로 더한다.
	public float GetFinalVisibility() => VisionMath.FinalVisibility(VisionStat.baseVisibility, VisionStat.stealth, IsVisibilityBoosted,
		VisionStat.suspiciousMoveBoostTimers.Count * ExplorationMath.SuspiciousTargetVisibilityBoostPerMove);

	// ─── 탐색반응·경계·조사·함정대응 시스템 관련 ────────────────────────────
	// 함정 대응/경계는 인류/몬스터 공통이라 base Unit에 둔다. 조사/대기/보호 포메이션은 인류 전용이라 Human 쪽에 둔다.
	public TrapInteractionState currentTrapInteraction; // null이면 함정 대응 중 아님
	public AlertSearchState     currentAlertSearch;      // null이면 경계 중 아님

	// 개인 적용 이동속도(칸/초) — 경계 이동은 75% 감속(4-3장), 피격·비명·사망음 확인 접근은 긴급이라 정상 속도(07문서 16-3장). 행동 주기와 도착시간 추정이 같은 값을 쓴다.
	public float AppliedWalkSpeed
	{
		get
		{
			bool alertSlowdown = currentAlertSearch != null && !currentAlertSearch.IsExemptFromAlertSlowdown && !RetreatSystem.SuppressesAlertSlowdown(this); // 후퇴·도주 이동은 경계로 느려지지 않는다(후퇴도주 5-1장: 추가 경계를 위해 멈추지 않음, 도주는 달리기)
			return MovementBaseSpeed * (alertSlowdown ? ExplorationMath.AlertMoveSpeedRatio : 1f);
		}
	}

	// 경계 감속을 곱하기 전의 이동 기본 속도 — 기본은 개인 능력치, Human은 파티 공동 이동 중 공동 속도(Party.ResolveMoveBaseSpeed).
	protected virtual float MovementBaseSpeed => BaseStat.walkSpeed;

	// 02번 문서(전투 목표와 아군 보호 및 지원) 관련 지속 상태 — 인류/플레이어몬스터/야생 공통이라
	// base Unit에 둔다. 필드 9개를 CombatTargetingState 하나로 묶어(캡슐화) 리셋도 그 안의
	// ResetRetargetTracking/ResetOnCombatExit로 일관되게 처리한다.
	public readonly CombatTargetingState CombatTargeting = new CombatTargetingState();

	// 코어/문 공격 채널링 공용 필드 — 자동(코어 전용, 인류만)/플레이어 명령(코어+문) 양쪽이 인접 도착
	// 시 채우며, 값이 있는 동안 OnUpdate가 매 프레임 깎는다. 직접 대입하지 말고 항상
	// SetAttackObjectTarget/ClearAttackObjectTarget을 거칠 것 — 파괴 VFX 시작/종료가 물려 있다.
	public Vector3Int? currentAttackObjectTarget;

	// 파괴 채널링 VFX 인스턴스 — SetAttackObjectTarget/ClearAttackObjectTarget만 건드린다.
	private GameObject _attackObjectVfxInstance;

	// currentAttackObjectTarget을 설정하는 유일한 진입점 — 채널링 중 매 틱 같은 값이 재대입될 수 있어,
	// 값이 실제로 바뀔 때만 VFX를 새로 시작해 중복 재생을 막는다(looping이라 Clear 호출 시에만 멈춘다).
	public void SetAttackObjectTarget(Vector3Int pos)
	{
		if (currentAttackObjectTarget == pos) return;
		StopAttackObjectVfx();
		currentAttackObjectTarget = pos;
		StartAttackObjectVfxAsync(pos).Forget();
	}

	// VFX 프리팹 로드(Addressables)가 끝나는 사이에 채널링이 끝났거나 대상이 바뀌었으면 만든 인스턴스를 바로
	// 치운다 — 같은 대상으로 다시 시작해 로드가 두 번 겹쳤으면 먼저 붙은 것만 남긴다.
	private async UniTaskVoid StartAttackObjectVfxAsync(Vector3Int pos)
	{
		GameObject instance = await VFXManager.SpawnBlockBreakingVfxAsync(this, pos);
		if (instance == null) return;
		if (this == null || currentAttackObjectTarget != pos || _attackObjectVfxInstance != null)
		{
			VFXManager.StopBlockBreakingVfx(instance);
			return;
		}
		_attackObjectVfxInstance = instance;
	}

	// 코어/문 파괴 채널링 종료 — 파괴 VFX는 즉시 멈추지만 체력 진행 막대는 숨기지 않는다(회복이 실제로 시작되는 순간 처리된다).
	public void ClearAttackObjectTarget()
	{
		StopAttackObjectVfx();
		currentAttackObjectTarget = null;
	}

	private void StopAttackObjectVfx()
	{
		if (_attackObjectVfxInstance == null) return;
		VFXManager.StopBlockBreakingVfx(_attackObjectVfxInstance);
		_attackObjectVfxInstance = null;
	}

	// 유닛이 죽거나 소환 해제될 때 반드시 호출 — 진행 중이던 "월드 오브젝트 쪽" 임시 시각 요소는 유닛이
	// 살아서 매 프레임 OnUpdate를 돌아야만 정리되는 구조라 갑자기 사라지는 경로에서는 명시적으로 정리해야 한다.
	public void ClearTransientWorldVisuals()
	{
		ClearAttackObjectTarget();

		if (this is Human human && human.currentTrapInteraction != null)
		{
			var trap = human.currentTrapInteraction;
			if (trap.Phase == TrapPhase.Disarming)
			{
				if (trap.CachedProgressBar == null)
					trap.CachedProgressBar = Session?.GetObjectVisual(trap.TrapPosition)?.GetComponent<ObjectProgressBarVisual>();
				trap.CachedProgressBar?.SetProgress(0f, false);
			}
		}
	}

	// 조사·함정 해제 중 시야/인지 범위 50% 페널티 — UnitFunction.UpdateFOV가 시야·인지 거리/인지각 계산에 곱한다.
	public bool ExplorationPenaltyActive =>
		(currentTrapInteraction != null && currentTrapInteraction.PenaltyActive) ||
		(this is Human human && human.currentInvestigation != null && human.currentInvestigation.PenaltyActive);

	// "위협 콜라이더를 인지함" 중단 조건 — 텔레그래프(currentThreat)는 경고 목적이라 확률표를 다시
	// 거치지 않고 인지 범위 안의 적이 지금 공격 예고 중인지 raw로 확인한다.
	public bool HasPerceivedThreatCollider()
	{
		float perceptionDistance = VisionMath.AwarenessDistance(spotting);
		foreach (var enemy in personalSpottedEnemies)
		{
			if (enemy == null || enemy.hp <= 0 || enemy.currentThreat == null) continue;
			if (Vector2Int.Distance(position, enemy.position) <= perceptionDistance) return true;
		}
		return false;
	}

	// 긴급 아군 보호 전용 — 이 유닛 자신의 인지와 무관하게 활성 위협(공격 예고 중인 적 히트박스)이 겹치는지 ground truth로 확인한다(HasPerceivedThreatCollider와 의도적 분리: 사각지대·기습도 보호 대상에겐 놓치면 안 된다). GameSession의 위협 반응 판정과 같은 기준이지만 이쪽은 부수효과 없는 조회용이다.
	public bool HasActiveThreatGroundTruth()
	{
		if (Session?.units == null) return false;
		Hitbox myHitbox = GetUnitHitbox(this);
		foreach (var u in Session.units)
		{
			if (u == null || u == this || u.hp <= 0 || u.currentFloor != currentFloor) continue;
			if (!IsEnemy(u) || u.currentThreat == null) continue;
			if (u.currentThreat.hitbox.Overlaps(myHitbox)) return true;
		}
		return false;
	}

	// ─── 정규화 함수 ───
	// 0%~200% 범위로 클램프. 100%가 기준값과 일치하도록
	private float Normalize(float value, float baseValue)
	{
		if (baseValue <= 0f) return 0f;
		return Mathf.Clamp((value / baseValue) * 100f, 0f, 200f);
	}

	public void CalculateDerivedStats()
	{
		// ?뺢퇋??
		float nAtk      = Normalize(CombatStat.physicalAttack,    BASE_PHYSICAL_ATTACK);
		float nMatk     = Normalize(CombatStat.magicalAttack,     BASE_MAGICAL_ATTACK);
		float nHp       = Normalize(Health.maxHp,             BASE_MAX_HP);
		float nMp       = Normalize(Health.maxMp,             BASE_MAX_MP);
		float nPDef     = Normalize(CombatStat.physicalDefense,   BASE_PHYSICAL_DEF);
		float nMDef     = Normalize(CombatStat.magicalDefense,    BASE_MAGICAL_DEF);
		float nRegen    = Normalize(BaseStat.HPRegen,           BASE_HP_REGEN);
		float nStatus   = Normalize(BaseStat.statusResistance,  BASE_STATUS_RES);
		float nAtkSpd   = Normalize(CombatStat.attackspeed,       BASE_ATTACK_SPEED);
		float nReact    = Normalize(BaseStat.reaction,          BASE_REACTION);
		float nMove     = Normalize(BaseStat.walkSpeed,         BASE_WALK_SPEED);
		float nSpot     = Normalize(VisionStat.spotting,          BASE_SPOTTING);
		float nMental   = Normalize(MentalMath.ToRatioPercent(BaseStat.mental), BASE_MENTAL); // 원수치 −100~+100 → 비율(%) — 예전 0~100 저작 스케일과 같은 값
		float nCrit     = Normalize(CombatStat.criticalChance,    BASE_CRIT);
		float nCdr      = Normalize(BaseStat.cooltimeReduction, BASE_CDR);

		// 기본 능력치 계산
		// 근력 = 물리 공격력 정규화
		BaseStat.sterngth = nAtk;

		// 내구 = 체력 45 + 물방 45 + 재생 10
		BaseStat.Durability = nHp * 0.45f + nPDef * 0.45f + nRegen * 0.10f;

		// 민첩 = 공속 35 + 이동 25 + 반응 40
		BaseStat.agility = nAtkSpd * 0.35f + nMove * 0.25f + nReact * 0.40f;

		// 집중 = 치명 60 + 쿨감 40
		concentration = nCrit * 0.60f + nCdr * 0.40f;

		// 마력 = 마공 60 + 마나 40
		MagicPower = nMatk * 0.60f + nMp * 0.40f;

		// 저항(몬스터 예외)
		if (this is Monster)
			resistance = nMDef * 0.5f + nStatus * 0.5f;
		else
			resistance = nMDef * 0.35f + nStatus * 0.35f + nMental * 0.30f;

		// 감각 = 감지
		BaseStat.sense = nSpot;
	}

	// 스탯 적용은 UnitVisualDefinition.ApplyStatsTo(unit)이 SetupStats() 호출 전에 담당한다.
	// 여기서는 그 기본 스탯으로부터 파생 스탯만 계산한다.
	public void SetupStats()
	{
		CalculateDerivedStats();
	}

	// ─── 추상 메서드 ───
	public abstract void TakeDamage(float damage);
	public abstract void TakePhysicalDamage(float rawDamage, Unit attacker);
	public abstract void TakeMagicalDamage(float rawDamage, Unit attacker);
	public abstract void TakeMentalDamage(float rawDamage, Unit attacker);
	public abstract void ApplyStun(float duration);
	public abstract void ApplySlow(float duration);
	public abstract void ApplyPoison(float duration);
	public abstract void ApplyBurn(float duration);
	public abstract Vector2Int GetDirVector(Dir dir);
	public abstract bool CanMove(Vector2Int pos, bool ignoreUnits = false);
	public abstract void Move(Dir dir);

	public bool IsEnemy(Unit other) { return FactionBehavior != null && other.FactionBehavior != null && FactionBehavior.IsEnemy(other.FactionBehavior); }

	public bool IsRecoveringFromAction => Time.time < CombatState.State.actionRecoveryUntil;

	public void ReserveActionRecovery(float seconds)
	{
		if (seconds <= 0f) return;
		CombatState.State.actionRecoveryUntil = Mathf.Max(CombatState.State.actionRecoveryUntil, Time.time + seconds);
	}

	// 비주얼이 없거나 해당 클립을 비운 유닛은 0을 반환한다. 호출부가 최소 모션 시간을 정한다.
	public float GetActionClipLength(AnimSlot slot, string skillName = null, bool execution = false)
	{
		UnitAnimationDriver anim = Generate?.GetAnim(this);
		if (anim == null) return 0f;
		foreach (UnitAnimationDriver.SlotEntry entry in anim.Slots)
		{
			if (entry == null || entry.slot != slot || (slot == AnimSlot.Skill && entry.skillName != skillName)) continue;
			AnimationClip clip = execution ? entry.executionClip : entry.clip;
			return clip != null ? clip.length : 0f;
		}
		return 0f;
	}

	public virtual void ForceMove(Vector2Int targetPos)
	{
		if (_gameSession == null) return;
		if (FloorOneCombat.IsMoveLocked(this)) return; // 1층: 현재 칸에 묶인 유닛은 회피·밀치기로도 벗어나지 않는다

		Vector3Int oldKey = new Vector3Int(position.x, position.y, currentFloor);

		// Dodge/Blink는 A*를 거치지 않고 이 메서드로 직접 위치를 옮겨 RoomConfinedMovement의 방 경계
		// 검사를 우회하므로, 여기서 같은 규칙을 다시 적용한다. 문 타일은 한쪽 방 소속으로 잡혀
		// 경계 검사만으로 안 걸러지므로 IsDoorTile로 추가 차단한다.
		if (MovementAlgorithm is RoomConfinedMovement && !MayLeaveRoomNow
			&& _gameSession.roomGrid.TryGetValue(oldKey, out Room myRoom))
		{
			Vector3Int targetKey = new Vector3Int(targetPos.x, targetPos.y, currentFloor);
			if (!_gameSession.roomGrid.TryGetValue(targetKey, out Room targetRoom) || targetRoom != myRoom)
				return;
			if (_gameSession.IsDoorTile(targetKey))
				return;
		}

		// ForceMove는 A*/CanMove를 거치지 않는 예외 이동(회피/점멸)이라 점유 검사를 RegisterUnitPos에서
		// 다시 거치고, 실패하면 이동을 취소해 원래 자리에 남는다.
		_gameSession.UnregisterUnitPos(this, position);
		Vector2Int oldPos = position;
		position = targetPos;
		if (!_gameSession.RegisterUnitPos(this, targetPos))
		{
			position = oldPos;
			_gameSession.RegisterUnitPos(this, oldPos);
			return;
		}

		// 회피/점멸은 다른 유닛의 턴(위협 반응)에서 일어나 이 유닛의 ProcessUnitAction이 위치 변화를 못 본다(턴 시작 시점 위치와 비교하므로) — 여기서 화면 위치를 직접 맞추지 않으면 스프라이트가 옛 칸에 남아 그 칸에 들어온 상대와 겹쳐 보인다.
		_gameSession.unitGenerate?.SyncVisual(this);
	}

	public abstract void UpdateFOV(List<Unit> allUnits);

	// 시야 방향 전환 우선순위 결정 — 이번 틱 후보들 중 가장 급한 방향으로 currentDir를 갱신한다.
	// ExecuteAction() 이후, UpdateFOV() 이전에 호출해야 이동 갱신값을 기본값으로 쓸 수 있다.
	public abstract void ResolveVisionDirection();

	private UnitFSM _fsm;
	public UnitFSM fsm { get { if (_fsm == null) _fsm = new UnitFSM(); return _fsm; } }
	// FSM을 아직 만들지 않았으면(스폰 직후·세션 없는 테스트) 새로 만들지 않고 null — 이동 모드 판정처럼 상태만 들여다보는 호출용.
	public IFSMState CurrentFsmStateIfCreated => _fsm?.CurrentState;

	public virtual void JudgeState()
	{
		if (StatusEffects.State.stunDuration > 0f) return; // 스턴 중 행동 차단
		fsm.SelectState(this);
	}

	public virtual void ExecuteAction()
	{
		if (StatusEffects.State.stunDuration > 0f) return;
		fsm.RunCurrentState(this);
	}

	public static Hitbox GetUnitHitbox(Unit u)
	{
		return new Hitbox
		{
			center = (Vector2)u.position + new Vector2(u.unitType.footprint.x, u.unitType.footprint.y) * 0.5f,
			size   = new Vector2(u.unitType.footprint.x, u.unitType.footprint.y),
			rotation = 0f
		};
	}

	public abstract void OnUpdate(float deltaTime);
	public abstract void OnReactToThreat(Unit attacker, ThreatTileData threat);
	public abstract void ApplyDirectDamage(Unit attacker, float multiplier = 1f);
	public abstract List<ThreatTileData> DetectThreats();
	public abstract bool RollCritical(bool canCritical);
	public abstract float ApplyCriticalDamage(float rawDamage);

	// 이 타일로 들어가면 "지금 방을 떠나는" 걸음이라 금지인가 — UnitFunction.Move(실제 걸음)·AStarMovement.IsTileWalkable(경로 계획)·DefenseSystem의 회피/점멸 후보가 같은 결론을 내도록 이 한 곳을 부른다. CanMove에는 넣지 않는다(자리 선택이 "그 칸에 설 수 있는가"로 CanMove를 써서, 명령받은 유닛이 다른 방 자리를 못 고르게 된다). 몬스터는 RoomConfinedMovement가 따로 처리해 기본 false, 인류가 재정의한다(RoomConfinementMath).
	public virtual bool IsRoomLeaveBlocked(Vector2Int tile) => false;

	// 걸음이 막힌 칸이 정적 벽·구조물이면 그 칸을 이 유닛의 지형 지식에 벽으로 올린다(접촉 학습) — UnitFunction이 구현한다.
	public virtual void LearnBlockedWall(Vector2Int tile) { }
}

public class Human : UnitFunction
{
    public Human()
    {
        FactionBehavior = new HumanFactionBehavior();
    }

	// 개인 지도(오브젝트/몬스터 목격/방 위험도·흥미도) — "지도는 인류만 갖고 있어야 한다"는 지침에 따라 Human에만 둔다.
	public PersonalMapKnowledge personalMap => Memory.personalMap;
	public List<string> collectedObjects    => Memory.collectedObjects;

	// 도감: 이 대원이 보았거나 들은 사실. 살아서 던전 밖으로 나가야 야전도감에 오른다.
	public readonly HashSet<CodexFact> codexFacts = new HashSet<CodexFact>();

	// 이 유닛에 한정된 파티(있다면) — GameSession.CreateParty()가 채워준다. 파티 없이 스폰된 인류는 null로 남아 파티 관련 산정에서 자연히 제외된다.
	public Party party { get => UnitParty.party; set => UnitParty.party = value; }

	// 파티 공동 이동(방 이동·문 찾기 추종) 중에는 합류한 구성원이 "가장 느린 구성원" 속도를 쓴다 — 자세한 기준은 Party.ResolveMoveBaseSpeed.
	// 개인 도주는 달리기(SprintSpeed 대용 = 걷기 × 배율), 파티 후퇴는 공동 이동 속도(가장 느린 구성원)다 — RetreatSystem.ResolveMoveSpeed가 도주만 올린다.
	protected override float MovementBaseSpeed => RetreatSystem.ResolveMoveSpeed(this, party != null ? party.ResolveMoveBaseSpeed(this) : base.MovementBaseSpeed);

	public override void ResetNonCombatStuckCounters()
	{
		base.ResetNonCombatStuckCounters();
		waitStuckTurns = 0;
	}

	// 이번 시야 패스에서 직접 본 같은 파티 아군 — UpdateFOV가 매 패스 비우고 채우며, 전파 범위와 무관한 직접 확인의 근거다(함정 담당자 도착 등).
	public readonly HashSet<Human> visiblePartyMembers = new HashSet<Human>();

	// 조사/대기/보호 포메이션 — 인류 전용(몬스터는 "컨셉에 따라"만 명시돼 있어 컨셉 시스템이 생기기
	// 전까지는 인류만 구현). null이면 각각 진행 중 아님.
	public InvestigationState currentInvestigation;
	public WaitState          currentWait;
	// 외부 충원병 표식(ReinforcementSystem) — 점령 거점에 편입되기 전까지만 있고, 편입하거나 목적지를 잃으면 비운다.
	public ReinforcementTag   reinforcement;
	// AwaitingPartyAtRallyPoint/ReportingCoreToLeader 분기가 exploreStuckTurns와 같은 패턴으로 공유한다(currentWait의 Reason은 하나뿐).
	public int waitStuckTurns = 0;
	// 이 유닛이 유효하게 아는 리더 위치·집결 위치와 아직 전하지 못한 코어 발견 보고 의무(03번 10장·05번 8장) — 실제 리더 위치를 읽지 않고 보고 이동 목적지를 정하는 근거.
	public readonly KnownLeaderInfo knownLeader = new KnownLeaderInfo();
	public Vector2Int? knownRallyPoint;
	public Vector3Int? pendingCoreReportPos;
	// 파괴한 코어의 잔해를 들고 있는가(코어 점령 v0.2 8장) — 던전 밖으로 나가면 반출 성공(CoreSalvage.OnExported), 죽으면 그 자리에 떨어진다(CoreSystem.OnCarrierDied).
	public bool carriesCoreSalvage;
	// 잔해로 가는 길이 막혀 포기한 뒤 다시 시도하기까지의 시각(Time.time) — 닿지 못하는 잔해를 틱마다 다시 고르지 않게 한다.
	public float salvageIgnoreUntil;
	// 다음 문을 모를 때 공동 탐색 추종(WaitReason.SearchingNextDoor)을 접은 뒤 다시 배정받을 수 있는 시각 — 배정·해제 반복 방지.
	public float nextSearchFollowAllowedTime;
	public FormationState     currentFormation;
	// 전투 진입 시 합류 대기 — null이면 대기 중 아님(즉시 전투).
	public JoinCombatWaitState currentJoinCombatWait;
	// 9-3장: 합류 의사 응답을 못 받고 2초 타임아웃된 적 — 이후로는 같은 적 인스턴스에 한해 합류 대기를
	// 다시 시도하지 않고 곧장 전투로 들어간다(PropagationSystem.ShouldDeferForJoinWait 참고). 이게 없으면
	// 거리·위험도 조건이 그대로인 한 타임아웃 직후 같은 조건으로 StartJoinCombatWait이 재호출돼 2초 대기가
	// 무한 반복된다(적이 실제로 접근하기 전까지 전투가 시작되지 않음).
	public Unit joinWaitGiveUpTarget;

	// 던전 입구 구조 — DungeonEntranceSystem이 0층 숨은 스폰 청크→1x3 입구→계단까지 파티 진형을 직접
	// 제어하는 동안 켜진다. 켜진 동안 NavigationFSMState의 자유탐색이 끼어들지 않는다.
	public bool isInDungeonEntranceSequence = false;

	// 지도 보고(지도 설계명세서 v0.1 5장): 이 대원이 출정한 웨이브 번호(출정 때 MapSortieSystem이 채운다, -1=출정 기록 없음)와, 던전에서 0층으로 돌아왔지만 아직 던전 바깥으로 완전히 퇴장하지 않은 상태.
	// 퇴장 이벤트 번호는 0층 도착마다 올라 같은 퇴장을 재처리해도 보고 접수가 1건이 되게 한다(OutsideExitSystem).
	public int SortieWave = -1;

	// 회수물 소지(회의록 12.02) — 인류 1명의 소지 한도는 일반 회수물 3개분이고, 던전 밖으로 나가면(RetreatExit.Complete) 반출돼 0이 된다.
	public int carriedUnits;
	public bool CanCarryMore(int units) => CarryMath.CanCarry(carriedUnits, units);
	// 들고 있는 실물(임무 결과 명세) — carriedUnits는 이들의 합이다.
	public readonly List<CarriedItem> carriedItems = new List<CarriedItem>();
	// 직접 확인했거나 전달받은 임무 기록 — 던전 밖으로 나가면 보고한다.
	public readonly MissionRecordBook missionRecords = new MissionRecordBook();
	public readonly Dictionary<Human, int> missionRecordSeen = new Dictionary<Human, int>(); // 상대별로 마지막에 받은 기록 판(Revision)
	// 출정 때 받은 탐색 임무 보상(비전투에만 적용)
	public float missionVisionBonus;
	public int missionPropagationBonus;

	// 비전투 시설 공격(회의록 12.02) — 공격 중인 시설과 공격 행동이 마지막으로 돈 시각 + 유예. 교전이 끊었으면 전투 후 경계를 5초로 한다(facilityAttackInterruptedByCombat).
	public BuildingData facilityAttackTarget;
	public float facilityAttackActiveUntil = -1f;
	public float nextFacilityScanTime;
	public bool facilityAttackInterruptedByCombat;
	public bool IsFacilityAttackEngaged => facilityAttackTarget != null && FacilityAttackMath.IsActive(Time.time, facilityAttackActiveUntil);
	public void ClearFacilityAttack() { facilityAttackTarget = null; facilityAttackActiveUntil = -1f; }

	public bool PendingOutsideExit;
	public int OutsideExitSeq;
	public float OutsideExitStartedAt;

	// 보호 포메이션 형성 판정에 쓴다 — 함정 대응이나 조사 중이면(=호위할 만한 상황이면) true.
	// 함정 쪽은 "함정 위치에 실제로 도달했을 때"만 true다 — 이동 중(도착 전)엔 형성되면 안 되기 때문.
	public bool IsInteracting => IsActivelyHandlingTrap() || currentInvestigation != null;

	// 웨이브가 끝나면 유지 중이던 조사·해제 진행도를 제거한다 — 생존자가 다음 웨이브에 재사용되므로 낡은 대응 상태(없는 함정·조사 대상)를 안 들고 넘어가게 하며, 진행 막대 시각 요소를 먼저 정리한다.
	public void ClearInteractionProgress()
	{
		ClearTransientWorldVisuals();
		TrapPartySystem.EndResponse(this, TrapEndReason.WaveEnded); // 조율 기록의 담당 배정도 함께 풀린다(개별 탈출 시 파티가 이어지므로)
		currentInvestigation = null;
		// 웨이브를 넘어 재사용되는 생존자가 지난 파티의 리더·집결 정보나 미전달 보고를 들고 가지 않게 한다.
		pendingCoreReportPos = null;
		knownRallyPoint = null;
		knownLeader.Clear();
	}

	private bool IsActivelyHandlingTrap()
	{
		var trap = currentTrapInteraction;
		if (trap == null) return false;
		// 도달 판정 반경은 TacticalFSMState.MoveToTrap과 정확히 일치해야 한다 — 어긋나면 "이동은
		// 끝났는데 아직 상호작용 중이 아닌" 프레임이 생긴다.
		Vector2Int trapPos = new Vector2Int(trap.TrapPosition.x, trap.TrapPosition.y);
		return Mathf.Max(Mathf.Abs(position.x - trapPos.x), Mathf.Abs(position.y - trapPos.y)) <= 1;
	}

	// 개인 탐색·조사가 머무를 방 — 지금 있는 방(통로·문 위치면 직전 방). 개인이 임의로 다음 방에 들어가지 않는다(04번 10장). UnitFunction.SyncRoomAffiliation이 방이 바뀔 때 갱신한다.
	public Room lastKnownRoom;
	// HumanIdleSystem(할 일 없는 개인의 합류)의 목적지 해석 상태 — currentWait과 분리해 BT 우선순위에 끼어들지 않으며, Step이 3초 넘게 안 불리거나 방이 바뀌면 새로 만든다.
	public WaitState idleWait;
	public float idleLastStepTime;
	public Room idleWaitRoom;

	// 개인 탐색·조사 후보를 가둘 방 범위 — 켜져 있고 방을 알면 그 방의 사각형(true), 아니면 제한 없음(false). 합류할 리더가 없는 인류와 문을 오래 못 찾은 리더는 제한하지 않는다(05번 8장).
	public bool TryGetExplorationBounds(out RectInt bounds)
	{
		bounds = default;
		if (!(AIConfigLoader.Behavior?.roomBoundExplorationEnabled ?? true) || lastKnownRoom == null) return false;
		if (party == null || party.Leader == null || party.Leader.hp <= 0) return false;
		if (party.Leader == this && party.LeaderMayExploreBeyondRoom) return false;
		bounds = lastKnownRoom.Bounds;
		return true;
	}

	// ── 방 이탈 금지(하드, 2026-10-05) ───────────────────────────────────────
	// 인류는 리더 지시 이동·낙오자 합류·계단/입구 외에 지금 방을 떠나지 못한다 — 판정은 RoomConfinementMath, 적용은 UnitFunction.Move와 AStarMovement.IsTileWalkable(둘이 어긋나면 유닛이 얼어붙는다)·DefenseSystem 회피/점멸 후보. 탐색·조사 후보 제한(TryGetExplorationBounds)은 그대로 둔다.
	private int _roomLeaveGrantFrame = -1;
	private int _confinedCacheFrame = -1;
	private bool _confinedCache;
	private Vector2Int _confinedRoomPos = new Vector2Int(int.MinValue, int.MinValue);
	private int _confinedRoomFloor = int.MinValue;
	private int _confinedRoomId = -1;

	// 이 틱에 리더 지시 이동·낙오자 합류·계단 이동 리프가 실제로 이동을 수행한다 — 그 틱의 이동만 방 이탈 금지를 푼다(전투·경계가 우선한 틱엔 대기 사유가 남아 있어도 풀지 않는다).
	public void GrantRoomLeave()
	{
		_roomLeaveGrantFrame = Time.frameCount;
		_confinedCacheFrame = -1;
	}

	// 경로 "조회"(실제 이동이 아님)가 방 이탈 금지에 막혀 다른 방의 거점·출구를 못 닿는 것으로 나오지 않게, 조회 동안만 제한을 푼다(후퇴도주 거점 후보 판정 등). 반드시 try/finally로 짝을 맞출 것 — 이 호출은 그 프레임의 다른 이동 판정에 영향을 주지 않도록 Resume에서 캐시를 다시 무효화한다.
	private int _confinementSuspendDepth;
	public void SuspendRoomConfinement() { _confinementSuspendDepth++; _confinedCacheFrame = -1; }
	public void ResumeRoomConfinement() { if (_confinementSuspendDepth > 0) _confinementSuspendDepth--; _confinedCacheFrame = -1; }

	public bool IsRoomConfinedNow
	{
		get
		{
			int frame = Time.frameCount;
			if (_confinedCacheFrame != frame)
			{
				_confinedCacheFrame = frame;
				_confinedCache = ComputeRoomConfinedNow(frame);
			}
			return _confinedCache;
		}
	}

	private bool ComputeRoomConfinedNow(int frame)
	{
		var leader = party?.Leader;
		var exemptions = new RoomConfinementMath.Exemptions
		{
			Disabled = !(AIConfigLoader.Behavior?.humanRoomConfinementEnabled ?? true),
			NoLeaderToFollow = party == null || leader == null || leader.hp <= 0 || (leader == this && party.LeaderMayExploreBeyondRoom),
			EntranceSequence = isInDungeonEntranceSequence,
			PlayerCommand = isManualMoveCommand,
			GrantedThisTick = _roomLeaveGrantFrame == frame || _confinementSuspendDepth > 0,
		};
		return !RoomConfinementMath.IsExempt(exemptions);
	}

	public override bool IsRoomLeaveBlocked(Vector2Int tile)
	{
		// 보스가 살아 있는 보스방 진입 금지(2026-10-26) — 방 이탈 금지의 예외(리더 지시·계단·입구)와 무관하게 항상 막는다. 플레이어가 직접 내린 이동 명령만 방 이탈 금지와 마찬가지로 예외다(테스트 조작).
		if (!isManualMoveCommand && BossRoomAccess.IsEntryBlocked(this, tile)) return true;

		if (!IsRoomConfinedNow) return false;
		var session = Session;
		if (session?.roomGrid == null) return false;

		// 현재 방은 실제 위치 기준 — 한 위치에서 A*가 수천 번 묻기 때문에 위치·층이 같으면 다시 찾지 않는다.
		if (_confinedRoomPos != position || _confinedRoomFloor != currentFloor)
		{
			session.roomGrid.TryGetValue(new Vector3Int(position.x, position.y, currentFloor), out Room cur);
			_confinedRoomId = cur != null ? cur.RoomId : -1;
			_confinedRoomPos = position;
			_confinedRoomFloor = currentFloor;
		}
		if (_confinedRoomId < 0) return false;

		var key = new Vector3Int(tile.x, tile.y, currentFloor);
		session.roomGrid.TryGetValue(key, out Room next);
		int nextRoomId = next != null ? next.RoomId : -1;
		// 다른 방·방 없음이면 문 여부와 무관하게 막히므로 문 타일 조회(objectGrid)는 같은 방일 때만 한다 — A*가 이웃마다 부르는 핫패스다.
		bool nextIsDoor = nextRoomId == _confinedRoomId && session.IsDoorTile(key);
		return RoomConfinementMath.IsLeaveBlocked(_confinedRoomId, nextRoomId, nextIsDoor);
	}

	// 집결 명령·공동 이동 배정 때 부른다 — 시작 전 대상으로 이동 중인 조사는 접고(대상은 개인 지도에 남음) 이미 시작한 조사는 기존 조건대로 둔다(05번 4장). 접었으면 true.
	public bool ReleaseUnstartedInvestigation()
	{
		var inv = currentInvestigation;
		if (inv == null || PartyFormationMath.IsInvestigationStarted(inv.PenaltyActive, inv.Progress01)) return false;
		currentInvestigation = null;
		investigateStuckTurns = 0;
		return true;
	}

	// 공동 이동에 편입될 때 정리할 개인 상태 — 미착수 조사 접기, 비전투 보호 포메이션 종료(05번 9장), 전파받은 적 위치 접근 경계 접기.
	public void BeginPartyMovement()
	{
		ReleaseUnstartedInvestigation();
		currentFormation = null;
		if (currentAlertSearch != null && currentAlertSearch.IsIndirectEnemyApproach) currentAlertSearch = null;
	}

	// "비목표 상호작용 중 보호 유닛 피격 → 포메이션 해제 후 전투 또는 경계". 같은 파티에서 이 유닛을
	// 호위 중인 멤버 중 이번 턴 피격당한 사람이 있는지 확인 — 호위하는 쪽만 참조를 들고 있어 역방향으로 순회한다.
	public bool AnyEscortHitThisTurn()
	{
		if (party == null) return false;
		foreach (var m in party.Members)
		{
			if (m == null || m == this) continue;
			if (m.currentFormation != null && m.currentFormation.EscortTarget == this && m.isHitThisTurn) return true;
		}
		return false;
	}

	// CanInvestigate/MoveToInvestigateTarget이 공유하는 헬퍼(01번 4~5장) — 알려진 오브젝트와 미확인 타일을 모아 흥미도×가중치÷거리 점수로 최선 후보를 고른다. 호출부마다 훑어 프레임 드랍이 나 프레임 단위로 캐시한다.
	private int _investigateTargetCacheFrame = -1;
	private InvestigationState _investigateTargetCache;

	// 성능 튜닝값(밸런스 아님) — 직선거리 1차 정렬 후 통행 불가가 아닌 후보 이만큼만 실제 경로로 채점하고, 한 번의 선정에서 메모에 안 걸린 실제 탐색은 InvestigateMaxNewEvaluations회로 제한한다.
	private const int InvestigateShortlistSize = 5;
	private const int InvestigateMaxNewEvaluations = 8;
	private readonly RouteContext _routeContext = new RouteContext();
	private readonly List<(InteractableObject obj, Vector3Int tilePos, bool isTile)> _investigateCandidateBuffer = new();

	public InvestigationState FindInvestigateTarget()
	{
		if (_investigateTargetCacheFrame == Time.frameCount) return _investigateTargetCache;
		_investigateTargetCacheFrame = Time.frameCount;
		_investigateTargetCache = ComputeInvestigateTarget();
		return _investigateTargetCache;
	}

	private InvestigationState ComputeInvestigateTarget()
	{
		if (Session == null) return null;

		_investigateCandidateBuffer.Clear();

		// 개인이 임의로 다음 방에 들어가지 않는다 — 조사 후보는 지금 방 안의 오브젝트·타일뿐이고, 다른 방 대상은 리더의 방 이동 결정 뒤 그 방에서 후보가 된다.
		bool roomBound = TryGetExplorationBounds(out RectInt roomBounds);

		foreach (var obj in Session.objectGrid.Values)
		{
			if (obj == null || obj.IsCollected) continue;
			// 조사를 마쳤지만 아직 회수되지 않은 물품(전리품·시체)은 이 인류가 더 들 수 있을 때만 회수 후보다 — 들 수 없어 남겨 둔 물품을 다른 대원이 이어서 회수한다(회의록 12.02).
			if (obj.IsInvestigated && !IsRecoverableLeftover(obj)) continue;
			if (obj.Position.z != currentFloor) continue;
			if (roomBound && !roomBounds.Contains(new Vector2Int(obj.Position.x, obj.Position.y))) continue;
			if (!personalMap.IsObjectKnown(obj.Id)) continue;
			if (obj.Tags.Contains(CoreSalvage.Tag)) continue; // 코어 잔해는 조사 대상이 아니라 코어를 파괴한 인류가 줍는 반출 대상이다(TacticalFSMState의 SalvagePickup)

			bool isTrap = false;
			bool isCorpse = false;
			bool isLoot = false;
			bool isTrace = false;
			bool isCore = false;
			bool isDoor = false;
			foreach (var tag in obj.Tags)
			{
				if (tag.Contains("Trap")) isTrap = true;
				if (tag.Contains("Corpse")) isCorpse = true;
				if (tag.Contains("Loot")) isLoot = true;
				if (tag.Contains("WipeoutTrace")) isTrace = true;
				if (tag == "Object/Passable/Core") isCore = true;
				if (tag.Contains("Door") || tag.Contains("Fence")) isDoor = true;
			}
			// 전멸 흔적은 제외(CastRay가 인지 즉시 확인 완료). 코어는 리더 전용 조사 대상이라 제외, 문·목책은 통행용 배경 오브젝트라 제외.
			// 인류·몬스터 시체는 회수 대상이다 — 이 인류가 시체(몫)나 시체에 남은 물품을 들 수 없으면 후보가 아니다.
			if (isTrap || isTrace || isCore || isDoor) continue;
			if (isCorpse && !CarrySystem.CanTakeSomething(this, obj)) continue;
			if (isLoot && carriedUnits >= CarryMath.CapacityUnits) continue; // 손이 가득 차면 조사·회수하러 가지 않는다(남은 대원이 처리)
			// 다른 파티원이 이미 currentInvestigation으로 잡은 오브젝트는 후보에서 뺀다(재전파 수신자의 중복 조사·해제 방지). 파티 목표 오브젝트(IsPartyGoalObject)는 '합류'를 요구하는 03번 3항 때문에 예외다.
			if (!IsPartyGoalObject(obj) && IsInvestigationClaimedByPartyMember(obj.Id)) continue;
			// 알려진 활성 함정의 인접 1칸 안에 있는 대상은 일반 이동으로 갈 수 없다 — 후보로 잡았다 접근 실패로 포기하기를 반복하지 않는다.
			if (TrapAvoidance.IsInKnownZone(this, new Vector2Int(obj.Position.x, obj.Position.y))) continue;

			_investigateCandidateBuffer.Add((obj, obj.Position, false));
		}

		// 시야로 존재만 확인했고 안전 확인이 안 끝난 타일도 후보다(01번 4장). 그 위치에 이미 오브젝트가 있으면 위 루프가 대표하므로 중복으로 넣지 않는다.
		foreach (var tilePos in personalMap.KnownInterestTiles)
		{
			if (tilePos.z != currentFloor) continue;
			if (roomBound && !roomBounds.Contains(new Vector2Int(tilePos.x, tilePos.y))) continue;
			if (personalMap.GetObjectIdAtTile(tilePos) != null) continue;
			if (IsTileInvestigationClaimedByPartyMember(tilePos)) continue;
			if (TrapAvoidance.IsInKnownZone(this, new Vector2Int(tilePos.x, tilePos.y))) continue; // 위 오브젝트 후보와 같은 이유(03-13)

			_investigateCandidateBuffer.Add((null, tilePos, true));
		}

		if (_investigateCandidateBuffer.Count == 0) return null;

		// 직선거리 정렬(비용 0) 후 앞에서부터 경로를 평가해 통행 불가 대상은 빼고(04번 9장) 다음 후보로 내려가되, 평가 완료 후보가 InvestigateShortlistSize개이거나 실제 탐색이 InvestigateMaxNewEvaluations회에 닿으면 멈춘다. 통행 불가 판정은 아는 정보가 같은 동안 유닛 메모가 기억한다.
		Vector2Int selfPos = position;
		_investigateCandidateBuffer.Sort((a, b) =>
			Vector2Int.Distance(selfPos, new Vector2Int(a.tilePos.x, a.tilePos.y))
				.CompareTo(Vector2Int.Distance(selfPos, new Vector2Int(b.tilePos.x, b.tilePos.y))));

		bool excludeUnreachable = AIConfigLoader.Behavior?.unreachableCandidateExclusionEnabled ?? true;
		_routeContext.Reset();
		InvestigationState best = null;
		float bestScore = 0f;
		int evaluated = 0;
		for (int i = 0; i < _investigateCandidateBuffer.Count
			&& evaluated < InvestigateShortlistSize
			&& _routeContext.NewEvaluations < InvestigateMaxNewEvaluations; i++)
		{
			var candidate = _investigateCandidateBuffer[i];
			RouteEstimate route = RouteAssessment.Assess(this, candidate.tilePos, false, _routeContext);
			if (excludeUnreachable && RouteMath.ShouldExcludeFromCandidates(route.Status)) continue;
			evaluated++;

			string objId = candidate.obj?.Id;
			float interest = personalMap.GetTileInterest(candidate.tilePos, objId);
			int distance = route.Tiles;
			float score = PartyGoalMath.NonCombatGoalScore(interest, PartyGoalMath.UniformPartyTypeWeightPlaceholder, distance);

			if (best == null || score > bestScore)
			{
				bestScore = score;
				best = new InvestigationState
				{
					TargetObjectId = objId,
					TargetPosition = candidate.tilePos,
					IsTileOnly = candidate.isTile,
					IsPartyGoalTarget = IsPartyGoalObject(candidate.obj),
				};
			}
		}

		// ShouldSwitchNonCombatGoal의 '0→양수' 분기를 통과시켜 배선만 해 둔다(1.2배 실시간 재비교는 범위 밖 — 커밋된 목표가 있으면 이 함수는 재호출되지 않는다).
		if (best != null && !PartyGoalMath.ShouldSwitchNonCombatGoal(0f, bestScore)) return null;
		return best;
	}

	// 목표까지 전체 길을 알면 실제 경로 길이, 일부만 알면 '프론티어까지 걸음 수 + 프론티어→목표 최소 칸수'의 최솟값, 통행 불가면 RouteMath.UnreachableDistanceTiles(아주 먼 거리)다(04번 9항).
	// targetIsTrap: 목표가 함정 자체면 그 함정의 회피 구역을 면제하고 함정 타일까지 잰다. 통행 불가는 큰 거리 대신 직선거리로 근사한다 — 도착 예정시간이 대기 기한(BeginWaitingFor)이라 너무 길면 '기한 내 미도착 시 재선정'이 막힌다.
	public int EstimateDistanceTilesTo(Vector3Int targetTile, bool targetIsTrap = false)
	{
		RouteEstimate route = RouteAssessment.Assess(this, targetTile, targetIsTrap);
		if (targetIsTrap && route.Status == RouteStatus.Unreachable)
			return RouteMath.ChebyshevDistance(position, new Vector2Int(targetTile.x, targetTile.y));
		return route.Tiles;
	}

	// 03번 문서 8장: 목표 오브젝트(함정)에 상호작용할 수 있는 인접 1칸까지 남은 예상 이동시간(초) — 위
	// 추정 거리(전체 길을 알면 실제 경로)를 개인 적용 이동속도로 나눈다.
	public float EstimateRemainingSecondsToInteract(Vector3Int targetTile)
		=> ExplorationMath.RemainingTravelSeconds(
			ExplorationMath.StepsToDisarmPosition(EstimateDistanceTilesTo(targetTile, targetIsTrap: true)), AppliedWalkSpeed);

	// 조사를 마쳤지만 아직 회수되지 않은 전리품·시체를 이 인류가 지금 더 들 수 있는가(회의록 12.02 소지 한도).
	private bool IsRecoverableLeftover(InteractableObject obj)
	{
		return CarrySystem.IsLootOrCorpse(obj) && CarrySystem.CanTakeSomething(this, obj);
	}

	// 지금 명확한 '파티종류-오브젝트' 매칭인 회수 파티+Loot 태그만 파티 목표 오브젝트로 판정한다(Party.HasKnownRecoverableInRoom과 같은 기준) — 다른 종류는 01번 3장이 스텁이라 임의 확장하지 않는다.
	private bool IsPartyGoalObject(InteractableObject obj)
		=> party != null && party.Type == PartyType.Recover && obj != null
			&& obj.Tags != null && obj.Tags.Exists(t => t.Contains("Loot"));

	private bool IsInvestigationClaimedByPartyMember(string objectId)
	{
		if (party == null) return false;
		foreach (var m in party.Members)
		{
			if (m == null || m == this || m.hp <= 0) continue;
			if (m.currentInvestigation != null && m.currentInvestigation.TargetObjectId == objectId) return true;
		}
		return false;
	}

	// IsInvestigationClaimedByPartyMember와 대칭 — 파티원이 이미 같은 맨 타일을 목표로 잡고 있으면 제외.
	private bool IsTileInvestigationClaimedByPartyMember(Vector3Int tilePos)
	{
		if (party == null) return false;
		foreach (var m in party.Members)
		{
			if (m == null || m == this || m.hp <= 0) continue;
			if (m.currentInvestigation != null && m.currentInvestigation.IsTileOnly && m.currentInvestigation.TargetPosition == tilePos) return true;
		}
		return false;
	}

	// 조사 개시 조건 중 '비전투/비도주'만 여기서 확인한다 — FindInvestigateTarget이 통행 불가 대상을 이미 뺐으므로 true면 닿을 수 있는(또는 아직 모르는) 후보가 있다는 뜻이다.
	public bool HasReachableInvestigateTarget()
	{
		if (personalSpottedEnemies.Count > 0) return false; // 비전투 — 적이 보이면 조사 시작 안 함(전투 우선)
		return FindInvestigateTarget() != null;
	}

	// 상호작용 유닛을 시야에서 직접 확인한 것만으로는 참여하지 않고, PropagationSystem.
	// NotifyInteractionStarted가 전파한 정보를 실제로 받은 파티원만 후보가 된다.
	public Human FindDirectlyVisibleInteractingAlly()
	{
		if (party == null || Session == null) return null;

		Human best = null;
		float bestDist = float.MaxValue;

		foreach (var m in party.Members)
		{
			if (m == null || m == this || m.hp <= 0 || m.currentFloor != currentFloor) continue;
			if (!m.IsInteracting) continue;
			if (!PropagationSystem.HasReceivedInteractionNotice(this, m)) continue;
			// 이미 다른 유닛을 호위 중이면 그 대상이 아닌 새 상호작용 유닛으로는 갈아타지 않는다("기존 포메이션 유지").
			if (currentFormation != null && currentFormation.EscortTarget != null && currentFormation.EscortTarget != m) continue;

			float d = Vector2Int.Distance(position, m.position);
			if (d < bestDist) { bestDist = d; best = m; }
		}
		return best;
	}

	// 근접·원거리 배치 분기 — Action_EngageEnemy.ExecuteSkillActionBased가 이미 쓰는 "최대 스킬 사거리" 판정을 그대로 재사용한다.
	public bool IsRangedFormationRole()
	{
		var skills = Generate != null ? Generate.GetSkills(unitType.typeName) : null;
		if (skills == null) return false;
		int maxRange = 0;
		foreach (var s in skills)
		{
			if (s != null && s.HitRange > maxRange) maxRange = s.HitRange;
		}
		return maxRange >= ExplorationMath.FormationRangedHitRangeThreshold;
	}

	// "기존 포메이션 유지" + "직접 시야 확인" 트리거 — TacticalFSMState.HasFormationNeed가 이 판정을
	// 그대로 재사용한다.
	public bool HasProtectiveFormationNeed()
	{
		if (currentFormation != null && currentFormation.EscortTarget != null && currentFormation.EscortTarget.IsInteracting) return true;
		return FindDirectlyVisibleInteractingAlly() != null;
	}

	// 보호 포메이션 호위 자리 계산 버퍼 — GetEscortSlotPosition이 매 틱 호출되므로 재사용한다(메인 스레드 전용).
	private static readonly List<(Human unit, bool ranged)> _escortBuffer = new List<(Human unit, bool ranged)>();
	private static readonly List<bool> _escortRangedBuffer = new List<bool>();

	// MoveToEscortSlot과 같은 배치 공식을 공유한다(이동 목표와 어긋나지 않게) — backDistance <= 1이면 근접, 더 크면 원거리. 같은 대상 호위 전원을 근접 먼저·같은 역할은 InstanceID 순으로 차례 배정한다(03번 6-4·6-5장, EscortSlotMath).
	// facing.x/y는 이미 -1/0/1로 정규화돼 그대로 캐스트한다 — Mathf.Sign(0)이 1이라 Sign을 쓰면 수직/수평 정면에서 밀린다.
	public Vector2Int GetEscortSlotPosition(Human escortTarget, float backDistance)
	{
		Vector2 facing = GetDirVector(escortTarget.currentDir);
		if (facing == Vector2.zero) facing = Vector2.down;
		var facingI = new Vector2Int((int)facing.x, (int)facing.y);

		// 상호작용 유닛이 이동 중일 때 근접 호위를 전방에 두면 좁은 통로에서 서로 막는 교착이 생긴다 — 이동 중엔 후방으로 배치하고 도착 후 상호작용이 시작돼야 전방/후방 배치를 적용한다.
		if (!IsEscortTargetActivelyInteracting(escortTarget)) return escortTarget.position - facingI;

		// 같은 대상을 호위하는 유닛 전원(자신 포함) — 근접 먼저, 같은 역할은 고정 번호순. 역할 판정(IsRangedFormationRole)은 스킬 목록을 훑으므로 유닛당 한 번만 한다.
		_escortBuffer.Clear();
		bool selfListed = false;
		if (party != null)
		{
			foreach (var m in party.Members)
			{
				if (m == null || m.hp <= 0 || m == escortTarget || m.currentFormation == null || m.currentFormation.EscortTarget != escortTarget) continue;
				_escortBuffer.Add((m, m.IsRangedFormationRole()));
				if (m == this) selfListed = true;
			}
		}
		if (!selfListed) _escortBuffer.Add((this, IsRangedFormationRole()));
		_escortBuffer.Sort((a, b) => a.ranged != b.ranged ? a.ranged.CompareTo(b.ranged) : a.unit.GetInstanceID().CompareTo(b.unit.GetInstanceID()));
		_escortRangedBuffer.Clear();
		int selfIndex = 0;
		for (int i = 0; i < _escortBuffer.Count; i++)
		{
			_escortRangedBuffer.Add(_escortBuffer[i].ranged);
			if (_escortBuffer[i].unit == this) selfIndex = i;
		}

		// 서 있을 수 있는 타일 — 그 유닛의 점유 크기·벽·문, 상호작용 유닛 자신과 상호작용 오브젝트 타일(함정이면 밟으면 안 된다) 제외, 이 대상의 호위가 아닌 다른 유닛이 서 있는 타일 제외.
		Vector2Int? interactionPos = GetInteractionObjectPosition(escortTarget);
		Vector2Int targetPos = escortTarget.position;
		int floor = currentFloor;
		int minBack = Mathf.Max(2, Mathf.RoundToInt(backDistance));
		var slots = EscortSlotMath.AssignSlots(targetPos, facingI, _escortRangedBuffer, minBack, (index, tile) =>
		{
			if (tile == targetPos || (interactionPos.HasValue && tile == interactionPos.Value)) return false;
			if (!_escortBuffer[index].unit.CanMove(tile, ignoreUnits: true)) return false;
			return !(Session != null && Session.unitGrid.TryGetValue(new Vector3Int(tile.x, tile.y, floor), out Unit u)
				&& u != null && u.hp > 0 && u != escortTarget && !_escortBuffer.Exists(e => e.unit == u));
		});
		return slots[selfIndex] ?? position; // 자리가 전혀 없으면 제자리
	}

	// escortTarget이 실제로 상호작용(조사 진행/함정 해제 진행)을 시작했는지 — 아직 목적지로 "이동
	// 중"인 단계와 구분한다(위 GetEscortSlotPosition 주석 참고).
	private bool IsEscortTargetActivelyInteracting(Human escortTarget)
	{
		if (escortTarget.currentInvestigation != null) return escortTarget.currentInvestigation.PenaltyActive;
		if (escortTarget.currentTrapInteraction != null) return escortTarget.currentTrapInteraction.PenaltyActive;
		return false;
	}

	// 위 GetEscortSlotPosition이 겹침 판정에 쓰는 "이 유닛이 지금 상호작용 중인 오브젝트의 위치".
	private Vector2Int? GetInteractionObjectPosition(Human escortTarget)
	{
		if (escortTarget.currentInvestigation != null)
			return new Vector2Int(escortTarget.currentInvestigation.TargetPosition.x, escortTarget.currentInvestigation.TargetPosition.y);
		if (escortTarget.currentTrapInteraction != null)
			return new Vector2Int(escortTarget.currentTrapInteraction.TrapPosition.x, escortTarget.currentTrapInteraction.TrapPosition.y);
		return null;
	}

	public override void JudgeState()
	{
		base.JudgeState();
		// 인류 상태 판단 로직 추가
	}
}

public class Monster : UnitFunction
{
    public Monster()
    {
        FactionBehavior = new PlayerMonsterBehavior();
    }

	// 몬스터용 개인 지도 — Human.personalMap과 동일한 노출 패턴, 다만 담는 내용은 지형 밝히기 + 함정
	// 위치뿐(가중치 없음). UnitFunction.CastRay가 채운다.
	public MonsterMapKnowledge monsterMap => Memory.monsterMap;

	public override void JudgeState()
	{
		base.JudgeState();
		// 몬스터 상태 판단 로직 추가
	}
}





