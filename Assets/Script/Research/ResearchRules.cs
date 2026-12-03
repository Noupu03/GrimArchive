using System;
using System.Collections.Generic;
using System.Text;

// 연구 규칙의 순수 판정(공개·선행·배타·층·할인·체력) — 명세 §2~§8. 세션 없이 테스트할 수 있게 원장과 정의만 읽는다.
public static class ResearchRules
{
	// ── 공개(§2-1) ──

	// 공개 규칙이 비어 있으면 항상 공개, 있으면 하나라도 만족할 때 공개한다.
	public static bool RevealRulesSatisfied(ResearchDefinition def, IResearchWorld world, GlobalResearchLedger ledger)
	{
		if (def == null) return false;
		if (def.RevealRules == null || def.RevealRules.Count == 0) return true;
		foreach (RevealRule r in def.RevealRules)
		{
			if (r == null) continue;
			switch (r.Kind)
			{
				case RevealKind.Always:
					return true;
				case RevealKind.MonsterSpeciesAcquired:
					if (world != null && world.IsMonsterSpeciesAcquired(r.Key)) return true;
					break;
				case RevealKind.FacilityKindAcquired:
					if (world != null && Enum.TryParse(r.Key, out FacilityKind kind) && world.IsFacilityKindAcquired(kind)) return true;
					break;
				case RevealKind.ResearchCompleted:
					if (ledger != null && ledger.IsCompleted(r.Key)) return true;
					break;
			}
		}
		return false;
	}

	// ── 층·문명(§2-표1) ──

	// 이 층의 연구시설에서 예약·수행할 수 있는가 — 공통 연구는 어느 층에서나(AllowedFloors를 정했으면 그 층만), 문명별 연구는 그 문명의 층에서만.
	public static bool IsAvailableOnFloor(ResearchDefinition def, int facilityFloor, IResearchWorld world)
	{
		if (def == null) return false;
		if (facilityFloor < 0) return true; // 시설 층을 모르면 층 검사를 생략한다
		if (def.AllowedFloors != null && def.AllowedFloors.Count > 0 && !def.AllowedFloors.Contains(facilityFloor)) return false;
		if (def.Scope == ResearchScope.Civilization)
		{
			string civ = world?.CivilizationOfFloor(facilityFloor);
			return !string.IsNullOrEmpty(civ) && civ == def.CivilizationId;
		}
		return true;
	}

	// ── 선행(§2-1-표1) ──

	public static bool ArePrerequisitesMet(ResearchDefinition def, GlobalResearchLedger ledger)
	{
		if (def == null) return true;
		if (def.PrerequisiteIds != null)
		{
			for (int i = 0; i < def.PrerequisiteIds.Count; i++)
			{
				string pre = def.PrerequisiteIds[i];
				if (!string.IsNullOrEmpty(pre) && !ledger.IsCompleted(pre)) return false;
			}
		}
		if (def.RequiredAnyGroups != null)
		{
			foreach (string[] group in def.RequiredAnyGroups)
			{
				if (group == null || group.Length == 0) continue;
				bool any = false;
				foreach (string id in group) if (!string.IsNullOrEmpty(id) && ledger.IsCompleted(id)) { any = true; break; }
				if (!any) return false;
			}
		}
		return true;
	}

	// 남은 선행을 알려 주는 문구 — "체력 1단계 연구를 먼저 완료해야 합니다."(§2-1).
	public static string MissingPrerequisiteMessage(ResearchDefinition def, GlobalResearchLedger ledger)
	{
		var parts = new List<string>();
		if (def.PrerequisiteIds != null)
			foreach (string pre in def.PrerequisiteIds)
				if (!string.IsNullOrEmpty(pre) && !ledger.IsCompleted(pre)) parts.Add($"{ledger.NameOf(pre)} 연구를 먼저 완료해야 합니다.");
		if (def.RequiredAnyGroups != null)
		{
			foreach (string[] group in def.RequiredAnyGroups)
			{
				if (group == null || group.Length == 0) continue;
				bool any = false;
				foreach (string id in group) if (!string.IsNullOrEmpty(id) && ledger.IsCompleted(id)) { any = true; break; }
				if (any) continue;
				var names = new List<string>();
				foreach (string id in group) names.Add(ledger.NameOf(id));
				parts.Add($"{string.Join(" 또는 ", names)} 중 하나를 먼저 완료해야 합니다.");
			}
		}
		return parts.Count == 0 ? "선행 연구가 필요합니다." : string.Join(" ", parts);
	}

	// 카드에 표시할 선행 목록 — (이름, 충족 여부).
	public static List<(string text, bool met)> DescribePrerequisites(ResearchDefinition def, GlobalResearchLedger ledger)
	{
		var list = new List<(string, bool)>();
		if (def.PrerequisiteIds != null)
			foreach (string pre in def.PrerequisiteIds)
				if (!string.IsNullOrEmpty(pre)) list.Add((ledger.NameOf(pre), ledger.IsCompleted(pre)));
		if (def.RequiredAnyGroups != null)
		{
			foreach (string[] group in def.RequiredAnyGroups)
			{
				if (group == null || group.Length == 0) continue;
				var names = new List<string>();
				bool any = false;
				foreach (string id in group) { names.Add(ledger.NameOf(id)); if (ledger.IsCompleted(id)) any = true; }
				list.Add(($"{string.Join(" 또는 ", names)} 중 하나", any));
			}
		}
		return list;
	}

	// ── 배타·특화(§7) ──

	public static ExclusiveState GetExclusiveState(ResearchDefinition def, GlobalResearchLedger ledger)
	{
		if (def == null) return ExclusiveState.None;
		if (ledger.IsPermanentlyBlocked(def.ResearchId)) return ExclusiveState.PermanentlyBlocked;
		if (def.ExclusiveWithIds == null) return ExclusiveState.None;

		ExclusiveState state = ExclusiveState.None;
		foreach (string opposite in def.ExclusiveWithIds)
		{
			if (string.IsNullOrEmpty(opposite)) continue;
			if (ledger.IsCompleted(opposite)) return ExclusiveState.PermanentlyBlocked;
			if (ledger.IsStarted(opposite) && ledger.IsRunning(opposite)) state = ExclusiveState.TemporarilyBlocked; // 반대가 착수 후 가동 중일 때만 임시 차단 — 중단하면 풀린다
		}
		return state;
	}

	// ── 비용(§4-1) ──

	// 자원별로 합산한 할인율을 적용한다 — 최종 금액의 올림은 ResourceTransaction.CommitAll이 자원마다 한 번만 한다.
	public static List<(ResourceType type, double rawCost)> ApplyDiscounts(
		IReadOnlyList<(ResourceType type, double rawCost)> raw,
		ResearchEffectBook book,
		EconomyTarget target)
	{
		var result = new List<(ResourceType, double)>(raw?.Count ?? 0);
		if (raw == null) return result;
		for (int i = 0; i < raw.Count; i++)
		{
			double rate = book != null ? book.DiscountRate(target, raw[i].type) : 0.0;
			result.Add((raw[i].type, raw[i].rawCost * (1.0 - rate)));
		}
		return result;
	}
}

// 최대 체력 연구와 피해가 같은 순간 발생할 때의 처리 순서(§8-1): 연구 효과 → 최종 피해 차감 → 사망 판정.
public static class ResearchEffectMath
{
	public readonly struct HpResult
	{
		public readonly float Hp;
		public readonly float MaxHp;
		public readonly bool Dead;
		public HpResult(float hp, float maxHp, bool dead) { Hp = hp; MaxHp = maxHp; Dead = dead; }
	}

	// 이미 사망한 개체(hp ≤ 0이고 같은 순간 피해가 아닌 경우)는 호출하지 않는다 — 사망한 개체는 제외한다.
	public static HpResult ApplyMaxHpBonusThenDamage(float hp, float maxHp, float bonus, float damage)
	{
		float newMax = maxHp + bonus;
		float newHp = hp + bonus - damage;
		if (newHp <= 0f) return new HpResult(0f, newMax, true);
		return new HpResult(Math.Min(newHp, newMax), newMax, false);
	}
}
