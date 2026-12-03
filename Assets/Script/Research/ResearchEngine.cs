using System;
using System.Collections.Generic;
using UnityEngine;

// 연구 정의·전역 원장·시설 대기열(연구와 오브젝트 업그레이드 설계명세서 v0.2). 예전에 ResearchAndEvolutionEngine.cs에 있던 연구 부분을 옮겨 명세 v0.2 규칙으로 확장했다(개체 진화는 그 파일에 그대로 있다).

[Serializable]
public sealed class ResearchDefinition
{
	public string ResearchId;
	public string DisplayName;
	public string Description;
	public double BaseLifeEnergyCost;
	public double BaseSoulShardCost;
	public double RequiredWorkSeconds = 15.0;
	// 선행 — 여기 적은 연구는 전부 완료해야 한다. 하나 이상 완료 조건은 RequiredAnyGroups로 따로 둔다(명세 §2-1-표1).
	public List<string> PrerequisiteIds = new List<string>();
	public int? RequiredActivatedFloor;

	// 종류별 유닛 업그레이드 효과(자원경제 15-표4, 기존 형태) — ResearchEffect.UnitStat과 같은 의미다.
	public string TargetSpeciesTypeName;
	public List<(DetailStat stat, float flatDelta)> SpeciesFlatStatBonuses = new List<(DetailStat, float)>();

	// 인류 진영 기능 연구 여부(기존 형태) — ResearchEffect.Human과 같은 의미다. 정찰 해석 = 인류 진영 화면, 지도 열람 = 공용 지도(지도 명세 1-1).
	public bool UnlocksHumanIntelView;
	public bool UnlocksHumanMapView;

	// ── 명세 v0.2 확장 ──
	public ResearchScope Scope = ResearchScope.Common;
	public string CivilizationId;           // Scope == Civilization일 때 해당 문명
	public ResearchCategory Category = ResearchCategory.Unit;
	public string SeriesId;                 // 같은 연구의 단계들이 공유하는 식별자
	public int Stage = 1;
	public bool IsFinalStage = true;        // 모든 연구에는 마지막 단계가 있다(§2-1)
	public List<RevealRule> RevealRules = new List<RevealRule>();   // 비어 있으면 항상 공개
	public List<string[]> RequiredAnyGroups = new List<string[]>(); // 그룹마다 하나 이상 완료, 그룹끼리는 모두 만족
	public List<string> ExclusiveWithIds = new List<string>();      // 서로 반대되는 특화(§7)
	public List<int> AllowedFloors = new List<int>();               // 비어 있으면 모든 층의 연구시설에서 예약
	public List<ResearchEffect> Effects = new List<ResearchEffect>();
	public bool IsUndefined;                // 미정 값은 미정으로 유지한다 — 무료·즉시 완료로 해석하지 않는다(§11-1)
	public bool ExplicitlyFree;             // 비용이 0인 것이 의도일 때만 켠다

	public bool IsSpecialization => ExclusiveWithIds != null && ExclusiveWithIds.Count > 0;

	// 비용·작업량이 정해졌는가 — 둘 다 비어 있으면(그리고 무료로 표시하지 않았으면) 미정이다.
	public bool IsDefined
		=> !IsUndefined && RequiredWorkSeconds > 0.0 && (BaseLifeEnergyCost > 0.0 || BaseSoulShardCost > 0.0 || ExplicitlyFree);

	public List<(ResourceType type, double rawCost)> BuildRawCosts(double multiplier = 1.0)
	{
		var list = new List<(ResourceType, double)>(2);
		double m = Math.Max(0.0, multiplier);
		if (BaseLifeEnergyCost > 0.0) list.Add((ResourceType.LifeEnergy, BaseLifeEnergyCost * m));
		if (BaseSoulShardCost > 0.0) list.Add((ResourceType.SoulShard, BaseSoulShardCost * m));
		return list;
	}
}

public enum ResearchEnqueueBlock
{
	None,
	ResearchFacilityLocked,
	FloorCoreNotActivated,
	AlreadyCompleted,
	DuplicateInProgressOrQueued,
	PrerequisiteMissing,
	SoulShardLocked,
	InsufficientResources,
	NotRevealed,
	FloorNotAllowed,
	ExclusiveBlocked,
	Undefined,
}

public enum ExclusiveState
{
	None,
	TemporarilyBlocked, // 반대 특화가 착수 후 가동 중
	PermanentlyBlocked, // 반대 특화를 완료해 현재 플레이에서 영구 차단
}

// 세이브 데이터 단위로 전역 공유되는 연구 진척·지불 보존·완료 원장(명세 §6, §11). 프로젝트에 세이브가 없어 상태는 직렬화하기 쉬운 평문 구조로만 둔다.
public sealed class GlobalResearchLedger
{
	private readonly Dictionary<string, ResearchDefinition> _catalog = new Dictionary<string, ResearchDefinition>();
	private readonly HashSet<string> _completedIds = new HashSet<string>();
	private readonly Dictionary<string, double> _progress01ById = new Dictionary<string, double>();
	private readonly Dictionary<string, Dictionary<ResourceType, int>> _preservedPaidById = new Dictionary<string, Dictionary<ResourceType, int>>();
	private readonly Dictionary<string, int> _queuedFacilityById = new Dictionary<string, int>();

	// 최초 예약 순서 — 시설을 옮긴 예약은 유지하고 취소 후 다시 등록하면 새로 부여한다(§5-표1, §7).
	private long _reservationSeqCounter;
	private readonly Dictionary<string, long> _reservationSeqById = new Dictionary<string, long>();
	private readonly Dictionary<int, FacilityResearchQueue> _queues = new Dictionary<int, FacilityResearchQueue>();

	// 가동 판정 — 틱마다 올라가는 카운터로, 게임 전체 일시정지(틱을 올리지 않음)는 중단으로 세지 않는다(§7 중단·재개).
	private long _tick;
	private readonly Dictionary<string, long> _progressedTickById = new Dictionary<string, long>();
	private readonly HashSet<string> _startDeniedThisTick = new HashSet<string>();

	private readonly HashSet<string> _permanentlyBlocked = new HashSet<string>();
	private readonly HashSet<string> _revealedIds = new HashSet<string>();
	private readonly HashSet<string> _seenIds = new HashSet<string>();
	private readonly List<string> _autoCancelNotices = new List<string>();

	private bool _debugIntel;
	private bool _debugMap;

	public GlobalResearchLedger()
	{
		Effects = new ResearchEffectBook(this);
	}

	public IReadOnlyCollection<string> CompletedIds => _completedIds;
	public IReadOnlyDictionary<string, ResearchDefinition> Catalog => _catalog;
	public ResearchEffectBook Effects { get; }

	public bool IsHumanIntelUnlocked => _debugIntel || Effects.Has(HumanFeature.IntelView);
	public bool IsHumanMapViewUnlocked => _debugMap || Effects.Has(HumanFeature.MapView);

	public void RegisterDefinition(ResearchDefinition def)
	{
		if (def == null || string.IsNullOrEmpty(def.ResearchId)) return;
		_catalog[def.ResearchId] = def;
	}

	public ResearchDefinition GetDefinition(string researchId)
		=> !string.IsNullOrEmpty(researchId) && _catalog.TryGetValue(researchId, out var d) ? d : null;

	public string NameOf(string researchId) => GetDefinition(researchId)?.DisplayName ?? researchId;

	public bool IsCompleted(string researchId) => _completedIds.Contains(researchId);

	public bool IsQueuedAnywhere(string researchId) => _queuedFacilityById.ContainsKey(researchId);

	public double GetProgress01(string researchId)
		=> _progress01ById.TryGetValue(researchId, out double p) ? p : 0.0;

	// 착수한(실제 지불이 끝난) 연구인가 — 지불 보존 기록이 곧 착수 상태다.
	public bool HasPreservedPayment(string researchId)
		=> _preservedPaidById.ContainsKey(researchId);

	public bool IsStarted(string researchId) => HasPreservedPayment(researchId) && !IsCompleted(researchId);

	// 선행 판정은 ResearchRules가 정한다(모두 완료 + 하나 이상 완료 조합).
	public bool AreAllPrerequisitesCompleted(ResearchDefinition def) => ResearchRules.ArePrerequisitesMet(def, this);

	public int? QueuedFacilityId(string researchId)
		=> _queuedFacilityById.TryGetValue(researchId, out int f) ? f : (int?)null;

	internal void BindFacilityQueue(string researchId, int facilityId) => _queuedFacilityById[researchId] = facilityId;
	internal void UnbindFacilityQueue(string researchId) => _queuedFacilityById.Remove(researchId);

	internal void SetProgress01(string researchId, double progress01)
		=> _progress01ById[researchId] = Math.Clamp(progress01, 0.0, 1.0);

	internal void RecordPaid(string researchId, Dictionary<ResourceType, int> paid)
		=> _preservedPaidById[researchId] = new Dictionary<ResourceType, int>(paid);

	public IReadOnlyDictionary<ResourceType, int> GetPreservedPaid(string researchId)
		=> _preservedPaidById.TryGetValue(researchId, out var paid) ? paid : null;

	internal bool TryConsumePreservedPaymentForRefund(string researchId, out Dictionary<ResourceType, int> paid)
	{
		if (_preservedPaidById.TryGetValue(researchId, out paid))
		{
			_preservedPaidById.Remove(researchId);
			return true;
		}
		paid = null;
		return false;
	}

	// ── 최초 예약 순서 ──

	public long GetReservationSeq(string researchId)
		=> _reservationSeqById.TryGetValue(researchId, out long s) ? s : long.MaxValue;

	internal long AssignReservationSeq(string researchId)
	{
		if (_reservationSeqById.TryGetValue(researchId, out long existing)) return existing;
		long s = ++_reservationSeqCounter;
		_reservationSeqById[researchId] = s;
		return s;
	}

	internal void ClearReservationSeq(string researchId) => _reservationSeqById.Remove(researchId);

	// ── 시설 대기열 등록부 ──

	internal void RegisterQueue(FacilityResearchQueue queue) { if (queue != null) _queues[queue.FacilityId] = queue; }
	internal void UnregisterQueue(int facilityId) => _queues.Remove(facilityId);
	public IEnumerable<FacilityResearchQueue> Queues => _queues.Values;

	public FacilityResearchQueue FindQueueHolding(string researchId)
	{
		if (!_queuedFacilityById.TryGetValue(researchId, out int facilityId)) return null;
		return _queues.TryGetValue(facilityId, out var q) ? q : null;
	}

	// ── 가동 판정 ──

	// 게임이 실제로 흐르는 프레임마다 한 번 부른다 — 일시정지 중엔 부르지 않아 가동 상태가 그대로 유지된다.
	public void BeginTick()
	{
		_tick++;
		_startDeniedThisTick.Clear();
	}

	internal void MarkProgressed(string researchId) => _progressedTickById[researchId] = _tick;

	// 직전 틱 이후로 진척이 오르고 있는가 — 작업자 이탈·코어 정지·수리로 멈췄으면 false다.
	public bool IsRunning(string researchId)
		=> _progressedTickById.TryGetValue(researchId, out long t) && _tick - t <= 1 && !IsCompleted(researchId);

	internal void DenyStartThisTick(string researchId) => _startDeniedThisTick.Add(researchId);
	public bool IsStartDenied(string researchId) => _startDeniedThisTick.Contains(researchId);

	// ── 배타·특화 ──

	public bool IsPermanentlyBlocked(string researchId) => _permanentlyBlocked.Contains(researchId);

	// ── 공개와 새 점(§2-1, §3-1) ──

	public bool IsRevealed(ResearchDefinition def, IResearchWorld world)
	{
		if (def == null) return false;
		if (_revealedIds.Contains(def.ResearchId)) return true;
		if (!ResearchRules.RevealRulesSatisfied(def, world, this)) return false;
		_revealedIds.Add(def.ResearchId);
		return true;
	}

	// 지금 공개 조건을 만족한 연구를 기록한다 — 한번 공개한 연구는 되돌리지 않는다. 새로 공개된 수를 돌려준다.
	public int RefreshReveals(IResearchWorld world)
	{
		int added = 0;
		foreach (var def in _catalog.Values)
		{
			if (_revealedIds.Contains(def.ResearchId)) continue;
			if (ResearchRules.RevealRulesSatisfied(def, world, this)) { _revealedIds.Add(def.ResearchId); added++; }
		}
		return added;
	}

	public bool IsRevealedEver(string researchId) => _revealedIds.Contains(researchId);

	// 새로 공개됐지만 화면에서 아직 확인하지 않은 항목 — 공통은 전 층, 문명별은 해당 문명 시설 사이에서 공유된다(전역 원장이라 자연히 공유).
	public bool IsNew(string researchId) => _revealedIds.Contains(researchId) && !_seenIds.Contains(researchId);

	public void MarkSeen(IEnumerable<string> researchIds)
	{
		if (researchIds == null) return;
		foreach (string id in researchIds) if (!string.IsNullOrEmpty(id)) _seenIds.Add(id);
	}

	// ── 반대 특화 자동 취소 알림(플레이어가 다시 등록해야 한다) ──

	internal void AddAutoCancelNotice(string researchId) => _autoCancelNotices.Add(researchId);

	public List<string> DrainAutoCancelNotices()
	{
		var copy = new List<string>(_autoCancelNotices);
		_autoCancelNotices.Clear();
		return copy;
	}

	// debug 메뉴용 — 연구 없이 인류 화면과 지도 열람을 연다(지도 확인용).
	public void DebugUnlockHumanMapView()
	{
		_debugIntel = true;
		_debugMap = true;
	}

	// 완료 처리 — 효과를 열고, 특화면 반대편을 현재 플레이에서 영구 차단하며 반대의 미환급 실제 지불액을 한 번 돌려준다(§7 완료).
	// accounts가 null이면 환급은 건너뛴다(테스트·진척만 확인하는 호출).
	internal void MarkCompleted(ResearchDefinition def, IReadOnlyDictionary<ResourceType, ResourceAccount> accounts = null)
	{
		if (def == null) return;
		_completedIds.Add(def.ResearchId);
		_progress01ById[def.ResearchId] = 1.0;
		_preservedPaidById.Remove(def.ResearchId);
		_queuedFacilityById.Remove(def.ResearchId);
		_reservationSeqById.Remove(def.ResearchId);
		_revealedIds.Add(def.ResearchId);
		Effects.Rebuild();

		if (def.ExclusiveWithIds == null) return;
		foreach (string opposite in def.ExclusiveWithIds)
		{
			if (string.IsNullOrEmpty(opposite)) continue;
			_permanentlyBlocked.Add(opposite);
			if (accounts == null) continue;

			FacilityResearchQueue holder = FindQueueHolding(opposite);
			if (holder != null)
			{
				holder.CancelManually(opposite, accounts); // 미시작 선점 해제 또는 착수 후 실제 지불액 환급(한 번)
			}
			else if (TryConsumePreservedPaymentForRefund(opposite, out var paid))
			{
				ResourceTransaction.RefundAll(accounts, paid);
			}
		}
	}

	// 완료된 종류별 업그레이드를 해당 유닛에 일괄 반영한다(능력치·최대 체력) — 같은 출처를 거듭 불러도 중첩되지 않는다.
	public void ApplyCompletedSpeciesUpgradesToUnit(Unit unit)
	{
		if (unit == null || unit.unitType == null) return;
		string typeName = unit.unitType.GetType().Name;
		foreach (var (researchId, stats) in Effects.UnitStatSources(typeName))
			unit.StatLedger.SetFlat($"Research:{researchId}", stats);
		foreach (var (researchId, delta) in Effects.MaxHpSources(typeName))
			unit.ApplyResearchMaxHp($"Research:{researchId}", (float)delta);
	}

	public static List<ResearchDefinition> CreateDefaultPrototypeCatalog() => ResearchCatalog.CreateDefault();
}

public sealed class FacilityResearchEntry
{
	public ResearchDefinition Definition;
	public Dictionary<ResourceType, int> ReservedUnstartedCosts = new Dictionary<ResourceType, int>();
	public bool UsedPreservedPayment;
	public long OrderSeq; // 최초 예약 순서(시설을 옮겨도 유지)
}

// 개별 연구시설의 대기열 — 전역 원장(GlobalResearchLedger)과 연동된다(명세 §4~§7).
public sealed class FacilityResearchQueue
{
	private const double Epsilon = 1e-9;

	private readonly int _facilityId;
	private readonly GlobalResearchLedger _ledger;
	private readonly List<FacilityResearchEntry> _entries = new List<FacilityResearchEntry>();

	public IReadOnlyList<FacilityResearchEntry> Entries => _entries;
	public int FacilityId => _facilityId;
	public int FacilityFloor = -1; // 시설이 있는 층 — 문명별 연구의 이동 범위 검사에 쓴다(BuildingManager가 채운다)
	public FacilityResearchEntry Head => _entries.Count > 0 ? _entries[0] : null;

	public FacilityResearchQueue(int facilityId, GlobalResearchLedger ledger)
	{
		_facilityId = facilityId;
		_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
		_ledger.RegisterQueue(this);
	}

	// 구 시그니처 — 세계 상태 없이 코어 활성화 두 값만 받는다(공개·층 검사는 생략). 기존 호출부·테스트 호환용 래퍼다.
	public ResearchEnqueueBlock TryEnqueue(
		ResearchDefinition def,
		IReadOnlyDictionary<ResourceType, ResourceAccount> accounts,
		bool isAnyCoreEverActivated,
		bool isRequiredFloorCoreEverActivated,
		double reserveCostMultiplier,
		out string failureMessage)
	{
		var ctx = new ResearchEnqueueContext { World = new LegacyResearchWorld(isAnyCoreEverActivated, isRequiredFloorCoreEverActivated), FacilityFloor = -1 };
		return TryEnqueue(def, ctx, accounts, reserveCostMultiplier, out failureMessage);
	}

	// 연구 예약(§4) — 공개 → 층 → 선행 완료 → 배타 → 중복 → 사용 가능 자원 순으로 검사하고 모두 통과하면 대기열에 넣어 비용을 선점한다.
	public ResearchEnqueueBlock TryEnqueue(
		ResearchDefinition def,
		ResearchEnqueueContext ctx,
		IReadOnlyDictionary<ResourceType, ResourceAccount> accounts,
		double reserveCostMultiplier,
		out string failureMessage)
	{
		failureMessage = string.Empty;
		IResearchWorld world = ctx?.World;
		if (def == null)
		{
			failureMessage = "유효하지 않은 연구 항목입니다.";
			return ResearchEnqueueBlock.ResearchFacilityLocked;
		}
		if (world == null || !world.IsAnyCoreEverActivated)
		{
			failureMessage = "최초 코어 완전 활성화 이후에 연구를 진행할 수 있습니다.";
			return ResearchEnqueueBlock.ResearchFacilityLocked;
		}
		if (!def.IsDefined)
		{
			failureMessage = "비용·작업량이 아직 정해지지 않은 연구입니다.";
			return ResearchEnqueueBlock.Undefined;
		}

		// 1. 공개
		if (!_ledger.IsRevealed(def, world))
		{
			failureMessage = "아직 공개되지 않은 연구입니다.";
			return ResearchEnqueueBlock.NotRevealed;
		}

		// 2. 층
		if (def.RequiredActivatedFloor.HasValue && !world.IsFloorCoreEverActivated(def.RequiredActivatedFloor.Value))
		{
			failureMessage = $"{def.RequiredActivatedFloor.Value}층 코어 완전 활성화가 필요합니다.";
			return ResearchEnqueueBlock.FloorCoreNotActivated;
		}
		if (!ResearchRules.IsAvailableOnFloor(def, ctx.FacilityFloor, world))
		{
			failureMessage = def.Scope == ResearchScope.Civilization
				? "이 문명의 층에 있는 연구시설에서만 예약할 수 있습니다."
				: "이 층의 연구시설에서는 예약할 수 없는 연구입니다.";
			return ResearchEnqueueBlock.FloorNotAllowed;
		}

		// 3. 선행 완료 — 1단계가 예약·진행 중이어도 완료 전에는 2단계를 예약할 수 없다(§2-1). 선점도 발생하지 않는다.
		if (_ledger.IsCompleted(def.ResearchId))
		{
			failureMessage = "이미 완료된 연구입니다.";
			return ResearchEnqueueBlock.AlreadyCompleted;
		}
		if (!ResearchRules.ArePrerequisitesMet(def, _ledger))
		{
			failureMessage = ResearchRules.MissingPrerequisiteMessage(def, _ledger);
			return ResearchEnqueueBlock.PrerequisiteMissing;
		}

		// 4. 배타
		ExclusiveState exclusive = ResearchRules.GetExclusiveState(def, _ledger);
		if (exclusive != ExclusiveState.None)
		{
			failureMessage = exclusive == ExclusiveState.PermanentlyBlocked
				? "반대 특화를 이미 완료해 선택할 수 없습니다."
				: "반대 특화를 연구 중이라 지금은 예약할 수 없습니다.";
			return ResearchEnqueueBlock.ExclusiveBlocked;
		}

		// 5. 중복
		if (_ledger.IsQueuedAnywhere(def.ResearchId))
		{
			failureMessage = "이미 진행 또는 예약 중인 연구입니다.";
			return ResearchEnqueueBlock.DuplicateInProgressOrQueued;
		}

		_ledger.RegisterDefinition(def);

		// 이전 시설 파괴·철거로 지불 상태가 보존된 연구는 추가 선점·차감 없이 등록한다(§6-표1).
		if (_ledger.HasPreservedPayment(def.ResearchId))
		{
			_entries.Add(new FacilityResearchEntry
			{
				Definition = def,
				UsedPreservedPayment = true,
				OrderSeq = _ledger.AssignReservationSeq(def.ResearchId),
			});
			_ledger.BindFacilityQueue(def.ResearchId, _facilityId);
			return ResearchEnqueueBlock.None;
		}

		// 6. 사용 가능 자원 — 현재 보유량 − 미시작 예약에 묶인 합계(§4-1).
		var rawCosts = def.BuildRawCosts(reserveCostMultiplier);
		if (!ResourceTransaction.TryReserveAll(
			accounts,
			rawCosts,
			true,
			out var reserved,
			out ResourceType failedType,
			out int req,
			out int avail,
			out bool soulLocked))
		{
			failureMessage = soulLocked
				? "최초 코어 완전 활성화 전에는 영혼 파편을 소비할 수 없습니다."
				: EconomyMath.FormatInsufficientNotice(failedType, req, avail);
			return soulLocked ? ResearchEnqueueBlock.SoulShardLocked : ResearchEnqueueBlock.InsufficientResources;
		}

		_entries.Add(new FacilityResearchEntry
		{
			Definition = def,
			ReservedUnstartedCosts = reserved,
			UsedPreservedPayment = false,
			OrderSeq = _ledger.AssignReservationSeq(def.ResearchId),
		});
		_ledger.BindFacilityQueue(def.ResearchId, _facilityId);
		return ResearchEnqueueBlock.None;
	}

	// 같은 시설 내 순서 변경: 선행 연구가 후속 연구 뒤로 가는 순서는 금지하며, 진행 중 연구를 옮겨도 진척·지불 상태를 보존한다(§6-표1).
	public bool TryMoveEntry(string researchId, int targetIndex, out string failureMessage)
	{
		failureMessage = string.Empty;
		int oldIdx = FindIndex(researchId);
		if (oldIdx < 0 || _entries.Count <= 1) return false;
		targetIndex = Math.Clamp(targetIndex, 0, _entries.Count - 1);
		if (oldIdx == targetIndex) return false;

		var simulated = new List<FacilityResearchEntry>(_entries);
		FacilityResearchEntry moving = simulated[oldIdx];
		simulated.RemoveAt(oldIdx);
		simulated.Insert(targetIndex, moving);

		for (int i = 0; i < simulated.Count; i++)
		{
			var laterDef = simulated[i].Definition;
			if (laterDef.PrerequisiteIds == null) continue;
			for (int j = i + 1; j < simulated.Count; j++)
			{
				if (laterDef.PrerequisiteIds.Contains(simulated[j].Definition.ResearchId))
				{
					failureMessage = "선행 연구를 후속 연구 뒤로 옮길 수 없습니다.";
					return false;
				}
			}
		}

		_entries.Clear();
		_entries.AddRange(simulated);
		return true;
	}

	// 플레이어 직접 취소: 진척은 보존하고 실제 지불액(또는 미시작 선점액)을 환급·해제한다(§6-표1).
	// 완료와 같은 판정 시점에 취소된 경우에는 완료 효과를 적용하고 환급하지 않는다.
	public bool CancelManually(
		string researchId,
		IReadOnlyDictionary<ResourceType, ResourceAccount> accounts,
		bool completedOnSameTick = false,
		Action<ResearchDefinition> onCompletedIfSameTick = null)
	{
		int idx = FindIndex(researchId);
		if (idx < 0) return false;

		FacilityResearchEntry entry = _entries[idx];
		if (completedOnSameTick)
		{
			_entries.RemoveAt(idx);
			_ledger.MarkCompleted(entry.Definition, accounts);
			onCompletedIfSameTick?.Invoke(entry.Definition);
			return true;
		}

		if (entry.ReservedUnstartedCosts != null && entry.ReservedUnstartedCosts.Count > 0)
		{
			ResourceTransaction.ReleaseAll(accounts, entry.ReservedUnstartedCosts);
			entry.ReservedUnstartedCosts.Clear();
		}

		if (_ledger.TryConsumePreservedPaymentForRefund(researchId, out var paid))
			ResourceTransaction.RefundAll(accounts, paid);

		_ledger.UnbindFacilityQueue(researchId);
		_ledger.ClearReservationSeq(researchId); // 취소한 뒤 다시 등록하면 새 예약 순서다(§5-표1)
		_entries.RemoveAt(idx);
		return true;
	}

	// 시설 간 예약 이동용 — 미시작 예약을 선점·순서를 그대로 둔 채 이 대기열에서 떼어 낸다.
	internal FacilityResearchEntry DetachEntry(string researchId)
	{
		int idx = FindIndex(researchId);
		if (idx < 0) return null;
		FacilityResearchEntry entry = _entries[idx];
		_entries.RemoveAt(idx);
		return entry;
	}

	// 시설 간 예약 이동용 — 대기열 맨 뒤에 한 번만 추가한다.
	internal void AttachEntry(FacilityResearchEntry entry)
	{
		if (entry == null || FindIndex(entry.Definition.ResearchId) >= 0) return;
		_entries.Add(entry);
		_ledger.BindFacilityQueue(entry.Definition.ResearchId, _facilityId);
	}

	// 작업자 기반 연구 진행 — 시설 파괴가 같은 판정 시점에 발생했으면 피해·파괴 우선으로 완료를 적용하지 않고 진척·지불을 보존한다.
	public bool TickResearch(
		double deltaSeconds,
		IReadOnlyList<float> activeWorkerSpeeds,
		bool isFacilityOperational,
		double facilityResearchSpeedMultiplier,
		double startCostMultiplier,
		IReadOnlyDictionary<ResourceType, ResourceAccount> accounts,
		bool facilityDestroyedOnSameTick = false,
		Action<ResearchDefinition> onCompleted = null)
	{
		if (facilityDestroyedOnSameTick)
		{
			OnFacilityLost(accounts);
			return false;
		}

		if (!isFacilityOperational || _entries.Count == 0)
			return false;

		float coopSpeed = WorkSpeedMath.CalculateTotalWorkSpeed(activeWorkerSpeeds);
		if (coopSpeed <= 0f)
			return false;

		FacilityResearchEntry head = _entries[0];
		ResearchDefinition def = head.Definition;

		// 반대 특화가 완료돼 영구 차단된 연구는 대기열에서 치운다(완료 시점에 이미 정리하지만 안전망).
		if (_ledger.IsPermanentlyBlocked(def.ResearchId))
		{
			CancelManually(def.ResearchId, accounts);
			return false;
		}

		// 앞 연구의 선행 조건이 아직 미완료면 뒤 연구가 추월하지 않고 대기한다(§4-2).
		if (!ResearchRules.ArePrerequisitesMet(def, _ledger))
			return false;

		// 반대 특화가 가동 중이면 대기한다 — 특화를 중단하거나 취소하면 임시 차단이 풀리고 재개 때 다시 검사한다(§7).
		if (ResearchRules.GetExclusiveState(def, _ledger) != ExclusiveState.None)
			return false;

		// 아직 지불되지 않은 연구면 실제 첫 시작 시점에 1회 차감하고 지불 보존 원장에 기록한다(§4-1).
		if (!_ledger.HasPreservedPayment(def.ResearchId))
		{
			if (_ledger.IsStartDenied(def.ResearchId)) return false; // 같은 순간 반대 특화에게 진 쪽은 이번에 시작하지 못한다(§7 시작)
			var actualCosts = ResearchRules.ApplyDiscounts(def.BuildRawCosts(startCostMultiplier), _ledger.Effects, EconomyTarget.ResearchCost);
			if (!ResourceTransaction.CommitAll(accounts, head.ReservedUnstartedCosts, actualCosts, out var paid))
				return false;
			head.ReservedUnstartedCosts.Clear();
			head.UsedPreservedPayment = true;
			_ledger.RecordPaid(def.ResearchId, paid);
		}

		// 특화가 실제로 시작(재개 포함)되면 반대 특화의 미시작 예약을 자동 취소하고 선점을 푼다 — 플레이어가 다시 등록해야 한다(§7 반대 예약).
		if (def.IsSpecialization) CancelUnstartedOpposites(def, accounts);

		if (deltaSeconds <= 0.0 || facilityResearchSpeedMultiplier <= 0.0)
			return false;

		double duration = Math.Max(0.001, def.RequiredWorkSeconds);
		double prevProgress = _ledger.GetProgress01(def.ResearchId);
		double nextProgress = prevProgress + (deltaSeconds * coopSpeed * facilityResearchSpeedMultiplier) / duration;
		_ledger.MarkProgressed(def.ResearchId);

		if (nextProgress + Epsilon >= 1.0)
		{
			_entries.RemoveAt(0);
			_ledger.MarkCompleted(def, accounts);
			onCompleted?.Invoke(def);
			return true;
		}

		_ledger.SetProgress01(def.ResearchId, nextProgress);
		return false;
	}

	// 반대 특화 중 아직 착수하지 않은 예약을 취소해 선점을 푼다.
	private void CancelUnstartedOpposites(ResearchDefinition def, IReadOnlyDictionary<ResourceType, ResourceAccount> accounts)
	{
		foreach (string opposite in def.ExclusiveWithIds)
		{
			if (string.IsNullOrEmpty(opposite) || _ledger.HasPreservedPayment(opposite)) continue;
			FacilityResearchQueue holder = _ledger.FindQueueHolding(opposite);
			if (holder == null) continue;
			if (holder.CancelManually(opposite, accounts)) _ledger.AddAutoCancelNotice(opposite);
		}
	}

	// 시설 파괴 또는 철거: 미시작 예약은 선점 해제하고, 이미 시작해 지불된 연구는 진척과 지불 상태를 모두 보존한다(§6-표1).
	public void OnFacilityLost(IReadOnlyDictionary<ResourceType, ResourceAccount> accounts)
	{
		for (int i = 0; i < _entries.Count; i++)
		{
			FacilityResearchEntry entry = _entries[i];
			if (entry.ReservedUnstartedCosts != null && entry.ReservedUnstartedCosts.Count > 0)
			{
				ResourceTransaction.ReleaseAll(accounts, entry.ReservedUnstartedCosts);
				entry.ReservedUnstartedCosts.Clear();
			}
			_ledger.UnbindFacilityQueue(entry.Definition.ResearchId);
			if (!_ledger.HasPreservedPayment(entry.Definition.ResearchId))
				_ledger.ClearReservationSeq(entry.Definition.ResearchId);
		}
		_entries.Clear();
		_ledger.UnregisterQueue(_facilityId);
	}

	public int FindIndex(string researchId)
	{
		for (int i = 0; i < _entries.Count; i++)
			if (_entries[i].Definition.ResearchId == researchId) return i;
		return -1;
	}
}

// 세계 상태를 모르는 호출(구 시그니처·단순 테스트)용 — 종류 획득·문명은 모두 허용으로 본다.
internal sealed class LegacyResearchWorld : IResearchWorld
{
	private readonly bool _anyCore;
	private readonly bool _floorCore;

	public LegacyResearchWorld(bool anyCoreEverActivated, bool requiredFloorCoreEverActivated)
	{
		_anyCore = anyCoreEverActivated;
		_floorCore = requiredFloorCoreEverActivated;
	}

	public bool IsAnyCoreEverActivated => _anyCore;
	public bool IsFloorCoreEverActivated(int floor) => _floorCore;
	public bool IsMonsterSpeciesAcquired(string speciesTypeName) => true;
	public bool IsFacilityKindAcquired(FacilityKind kind) => true;
	public string CivilizationOfFloor(int floor) => FloorCivilizationTable.CivilizationOfFloor(floor);
}
