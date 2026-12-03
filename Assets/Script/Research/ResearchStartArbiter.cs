using System;
using System.Collections.Generic;

// 서로 반대되는 특화의 첫 착수 중재(명세 §7 시작·순서도 7). 두 예약이 각각 해당 시설의 맨 앞에서 같은 순간 착수할 수 있으면 최초 예약 순서가 빠른 쪽이 먼저 시작한다.
// 시설을 옮긴 예약은 원래 순서를 유지하고, 취소 후 다시 등록하면 새 순서를 쓴다(원장의 예약 순번이 그 규칙을 이미 지킨다).
public static class ResearchStartArbiter
{
	// 프레임마다 시설 틱 전에 한 번 부른다(원장 BeginTick 뒤). canStartNow = 그 시설이 지금 가동·작업자 조건을 갖춰 착수할 수 있는가.
	// 이긴 쪽은 그대로 두고 진 쪽의 이번 착수를 거부한다 — 진 쪽의 예약은 선점을 유지한 채 대기하다가 이긴 쪽이 시작하면 자동 취소된다.
	public static void Resolve(GlobalResearchLedger ledger, Func<FacilityResearchQueue, bool> canStartNow)
	{
		var candidates = new List<(string id, long seq, ResearchDefinition def)>();
		foreach (FacilityResearchQueue q in ledger.Queues)
		{
			FacilityResearchEntry head = q.Head;
			if (head == null) continue;
			ResearchDefinition def = head.Definition;
			if (!def.IsSpecialization || ledger.HasPreservedPayment(def.ResearchId)) continue; // 이미 착수한 연구는 중재하지 않는다
			if (!ResearchRules.ArePrerequisitesMet(def, ledger)) continue;
			if (ResearchRules.GetExclusiveState(def, ledger) != ExclusiveState.None) continue;
			if (canStartNow != null && !canStartNow(q)) continue;
			candidates.Add((def.ResearchId, head.OrderSeq, def));
		}
		if (candidates.Count < 2) return;

		candidates.Sort((a, b) => a.seq != b.seq ? a.seq.CompareTo(b.seq) : string.CompareOrdinal(a.id, b.id));
		var winners = new List<ResearchDefinition>();
		foreach (var c in candidates)
		{
			bool conflicts = false;
			foreach (ResearchDefinition w in winners)
			{
				if (AreOpposites(c.def, w)) { conflicts = true; break; }
			}
			if (conflicts) ledger.DenyStartThisTick(c.id);
			else winners.Add(c.def);
		}
	}

	private static bool AreOpposites(ResearchDefinition a, ResearchDefinition b)
		=> (a.ExclusiveWithIds != null && a.ExclusiveWithIds.Contains(b.ResearchId))
			|| (b.ExclusiveWithIds != null && b.ExclusiveWithIds.Contains(a.ResearchId));
}
