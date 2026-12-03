using System;
using System.Collections.Generic;

// 연구 창이 그리는 카드의 상태와 트리 배치(명세 §3-1-표1) — IMGUI와 분리한 순수 계산이라 테스트로 고정한다.

public enum ResearchCardKind
{
	Available,          // 공개·예약 가능 — 누르면 현재 선택한 시설의 대기열에 등록
	PrerequisiteLocked, // 공개됐지만 선행이 남음
	ExclusiveLocked,    // 반대 특화 때문에 예약할 수 없음
	FloorLocked,        // 이 층의 연구시설에서는 예약할 수 없음(문명별 연구)
	Undefined,          // 비용·작업량 미정
	Reserved,           // 어느 시설에 예약됨("연구시설 2 · 대기 2")
	InProgress,         // 연구 진행중(실제 완료 작업량에 비례한 게이지)
	Waiting,            // 가동 대기·중단(작업자 부재·코어 정지·수리 등 이유 표시)
	Completed,
}

public sealed class ResearchCardInfo
{
	public ResearchDefinition Def;
	public ResearchCardKind Kind;
	public bool IsNew;
	public int FacilityNumber;   // 예약·진행 중인 시설 번호(1부터), 없으면 0
	public int QueueOrder;       // 그 시설 대기열의 순서(1부터)
	public double Progress01;
	public string WaitReason = string.Empty;
	public string Message = string.Empty; // 예약할 수 없는 이유·보존 상태 등
	public bool HasPreservedPayment;      // 시설 손실 등으로 지불·진척이 보존돼 추가 지불 없이 재개할 수 있다
}

public static class ResearchViewModel
{
	// 카드 상태 한 건 계산. facilityNumberOf = 시설 ID → 표시 번호, waitReasonOf = 그 시설 대기열이 지금 진행하지 못하는 이유(없으면 빈 문자열).
	public static ResearchCardInfo Describe(
		ResearchDefinition def,
		GlobalResearchLedger ledger,
		IResearchWorld world,
		int selectedFacilityFloor,
		Func<int, int> facilityNumberOf,
		Func<FacilityResearchQueue, string> waitReasonOf)
	{
		var info = new ResearchCardInfo
		{
			Def = def,
			IsNew = ledger.IsNew(def.ResearchId),
			Progress01 = ledger.GetProgress01(def.ResearchId),
			HasPreservedPayment = ledger.HasPreservedPayment(def.ResearchId) && !ledger.IsCompleted(def.ResearchId),
		};

		if (ledger.IsCompleted(def.ResearchId)) { info.Kind = ResearchCardKind.Completed; info.Progress01 = 1.0; return info; }

		FacilityResearchQueue holder = ledger.FindQueueHolding(def.ResearchId);
		if (holder != null)
		{
			info.FacilityNumber = facilityNumberOf != null ? facilityNumberOf(holder.FacilityId) : holder.FacilityId;
			info.QueueOrder = holder.FindIndex(def.ResearchId) + 1;
			bool isHead = info.QueueOrder == 1;
			string reason = isHead ? ResolveWaitReason(def, ledger, holder, waitReasonOf) : string.Empty;
			info.WaitReason = reason;
			bool started = ledger.IsStarted(def.ResearchId);
			if (!string.IsNullOrEmpty(reason)) info.Kind = ResearchCardKind.Waiting;
			else if (isHead && started) info.Kind = ResearchCardKind.InProgress;
			else info.Kind = ResearchCardKind.Reserved;
			return info;
		}

		if (!def.IsDefined) { info.Kind = ResearchCardKind.Undefined; info.Message = "비용·작업량이 아직 정해지지 않았습니다."; return info; }
		if (!ResearchRules.IsAvailableOnFloor(def, selectedFacilityFloor, world))
		{
			info.Kind = ResearchCardKind.FloorLocked;
			info.Message = def.Scope == ResearchScope.Civilization ? "해당 문명의 층에 있는 연구시설에서만 예약할 수 있습니다." : "이 층의 연구시설에서는 예약할 수 없습니다.";
			return info;
		}
		if (!ResearchRules.ArePrerequisitesMet(def, ledger))
		{
			info.Kind = ResearchCardKind.PrerequisiteLocked;
			info.Message = ResearchRules.MissingPrerequisiteMessage(def, ledger);
			return info;
		}
		ExclusiveState exclusive = ResearchRules.GetExclusiveState(def, ledger);
		if (exclusive != ExclusiveState.None)
		{
			info.Kind = ResearchCardKind.ExclusiveLocked;
			info.Message = exclusive == ExclusiveState.PermanentlyBlocked ? "반대 특화를 완료해 선택할 수 없습니다." : "반대 특화를 연구 중입니다.";
			return info;
		}
		info.Kind = ResearchCardKind.Available;
		if (info.HasPreservedPayment) info.Message = "지불·진척이 보존돼 있어 추가 지불 없이 이어서 진행합니다.";
		return info;
	}

	// 시설 대기열 맨 앞 연구가 지금 진행하지 못하는 이유 — 선행·반대 특화는 연구 쪽 사유, 작업자·코어·수리는 시설 쪽 사유다.
	static string ResolveWaitReason(ResearchDefinition def, GlobalResearchLedger ledger, FacilityResearchQueue queue, Func<FacilityResearchQueue, string> waitReasonOf)
	{
		if (!ResearchRules.ArePrerequisitesMet(def, ledger)) return "선행 연구 대기";
		if (ResearchRules.GetExclusiveState(def, ledger) != ExclusiveState.None) return "반대 특화 진행 중";
		if (ledger.IsStartDenied(def.ResearchId)) return "반대 특화와 같은 순간 착수 중재";
		return waitReasonOf != null ? (waitReasonOf(queue) ?? string.Empty) : string.Empty;
	}
}

// 연구 트리 배치 — 선행 관계의 깊이가 열, 같은 열 안의 순서가 행이다(가로 트리, 명세 §3-1).
// 공개된(그릴) 연구만 입력으로 받는다 — 숨은 연구는 열 계산에도 쓰지 않아 미발견 연구의 구조가 먼저 드러나지 않는다.
public static class ResearchTreeLayout
{
	public static Dictionary<string, (int col, int row)> Compute(IReadOnlyList<ResearchDefinition> visible)
	{
		var byId = new Dictionary<string, ResearchDefinition>();
		foreach (var d in visible) byId[d.ResearchId] = d;

		var colCache = new Dictionary<string, int>();
		int ColOf(string id, HashSet<string> stack)
		{
			if (colCache.TryGetValue(id, out int c)) return c;
			if (!stack.Add(id)) return 0; // 순환은 검증기가 잡는다 — 여기선 멈춘다
			int col = 0;
			ResearchDefinition d = byId[id];
			foreach (string pre in VisiblePrerequisites(d, byId)) col = Math.Max(col, ColOf(pre, stack) + 1);
			stack.Remove(id);
			colCache[id] = col;
			return col;
		}

		var columns = new SortedDictionary<int, List<ResearchDefinition>>();
		foreach (var d in visible)
		{
			int col = ColOf(d.ResearchId, new HashSet<string>());
			if (!columns.TryGetValue(col, out var list)) columns[col] = list = new List<ResearchDefinition>();
			list.Add(d);
		}

		var rowOf = new Dictionary<string, int>();
		var result = new Dictionary<string, (int, int)>();
		foreach (var kv in columns)
		{
			// 선행의 평균 행이 같은 노드끼리 가깝게 놓아 선이 덜 꼬이게 한다. 같은 값이면 연구 묶음·단계·ID 순.
			kv.Value.Sort((a, b) =>
			{
				double ra = AverageRow(a, byId, rowOf), rb = AverageRow(b, byId, rowOf);
				if (Math.Abs(ra - rb) > 1e-9) return ra.CompareTo(rb);
				int s = string.CompareOrdinal(a.SeriesId ?? a.ResearchId, b.SeriesId ?? b.ResearchId);
				if (s != 0) return s;
				if (a.Stage != b.Stage) return a.Stage.CompareTo(b.Stage);
				return string.CompareOrdinal(a.ResearchId, b.ResearchId);
			});
			for (int row = 0; row < kv.Value.Count; row++)
			{
				rowOf[kv.Value[row].ResearchId] = row;
				result[kv.Value[row].ResearchId] = (kv.Key, row);
			}
		}
		return result;
	}

	// 같은 화면에 그려지는(공개된) 선행만 — 모두 선행과 하나 이상 그룹을 합쳐서 본다.
	public static IEnumerable<string> VisiblePrerequisites(ResearchDefinition d, IDictionary<string, ResearchDefinition> visibleById)
	{
		var seen = new HashSet<string>();
		foreach (string p in d.PrerequisiteIds) if (!string.IsNullOrEmpty(p) && visibleById.ContainsKey(p) && seen.Add(p)) yield return p;
		foreach (string[] g in d.RequiredAnyGroups)
			if (g != null) foreach (string p in g) if (!string.IsNullOrEmpty(p) && visibleById.ContainsKey(p) && seen.Add(p)) yield return p;
	}

	static double AverageRow(ResearchDefinition d, IDictionary<string, ResearchDefinition> byId, Dictionary<string, int> rowOf)
	{
		double sum = 0.0; int n = 0;
		foreach (string p in VisiblePrerequisites(d, byId)) if (rowOf.TryGetValue(p, out int r)) { sum += r; n++; }
		return n == 0 ? double.MaxValue / 4 : sum / n;
	}
}
