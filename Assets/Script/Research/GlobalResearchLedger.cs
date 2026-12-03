using System;
using System.Collections.Generic;
using UnityEngine;

// 전역 연구 원장(연구와 오브젝트 업그레이드 설계명세서 v0.2) — 진척·지불 보존·완료·공개·특화 차단·최초 예약 순서를 든다. 연구 정의·예약 검사 결과 모델은 ResearchModels.cs, 시설별 대기열은 FacilityResearchQueue.cs에 있다(예전 ResearchEngine.cs를 나눴다).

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
