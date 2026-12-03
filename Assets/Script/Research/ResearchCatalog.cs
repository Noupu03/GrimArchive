using System;
using System.Collections.Generic;

// 연구 카탈로그 — 문서가 연구명·단계 수·비용·작업량·효과 수치를 후속 기획과 밸런싱으로 미뤘으므로(명세 §11-1 주석 22) 규칙을 검증할 자리표시자 샘플만 둔다.
// 값은 전부 임시이고 연구_구현현황 문서의 자리표시자 표에 남긴다. 실제 콘텐츠가 오면 이 파일만 교체하면 된다.
public static class ResearchCatalog
{
	public static List<ResearchDefinition> CreateDefault()
	{
		const string Tank = "MeleeTank";
		return new List<ResearchDefinition>
		{
			// ── 유닛(공통) — 기존 4종 ID 유지 ──
			new ResearchDefinition
			{
				ResearchId = "res_melee_tank_tier1",
				DisplayName = "근접 몬스터 외피 강화 I",
				Description = "몬스터(근접)의 물리 공격력 +4, 물리 방어력 +4",
				Category = ResearchCategory.Unit, SeriesId = "melee_tank_body", Stage = 1, IsFinalStage = false,
				BaseLifeEnergyCost = 150, BaseSoulShardCost = 20, RequiredWorkSeconds = 12.0,
				RevealRules = { RevealRule.Species(Tank) },
				TargetSpeciesTypeName = Tank,
				SpeciesFlatStatBonuses = new List<(DetailStat, float)> { (DetailStat.PhysicalAttack, 4f), (DetailStat.PhysicalDefense, 4f) },
			},
			new ResearchDefinition
			{
				ResearchId = "res_melee_tank_tier2",
				DisplayName = "근접 몬스터 외피 강화 II",
				Description = "몬스터(근접)의 물리 공격력 +6, 물리 방어력 +6 (선행: I단계)",
				Category = ResearchCategory.Unit, SeriesId = "melee_tank_body", Stage = 2, IsFinalStage = true,
				BaseLifeEnergyCost = 250, BaseSoulShardCost = 40, RequiredWorkSeconds = 18.0,
				PrerequisiteIds = { "res_melee_tank_tier1" },
				RevealRules = { RevealRule.Species(Tank) },
				TargetSpeciesTypeName = Tank,
				SpeciesFlatStatBonuses = new List<(DetailStat, float)> { (DetailStat.PhysicalAttack, 6f), (DetailStat.PhysicalDefense, 6f) },
			},
			new ResearchDefinition
			{
				ResearchId = "res_melee_tank_hp1",
				DisplayName = "근접 몬스터 체력 1단계",
				Description = "몬스터(근접)의 최대 체력 +20 — 살아 있는 개체는 현재 체력도 같은 양만큼 오른다",
				Category = ResearchCategory.Unit, SeriesId = "melee_tank_hp", Stage = 1, IsFinalStage = false,
				BaseLifeEnergyCost = 120, BaseSoulShardCost = 10, RequiredWorkSeconds = 10.0,
				RevealRules = { RevealRule.Species(Tank) },
				Effects = { ResearchEffect.MaxHp(Tank, 20) },
			},
			new ResearchDefinition
			{
				ResearchId = "res_melee_tank_hp2",
				DisplayName = "근접 몬스터 체력 2단계",
				Description = "몬스터(근접)의 최대 체력 +30 (선행: 체력 1단계)",
				Category = ResearchCategory.Unit, SeriesId = "melee_tank_hp", Stage = 2, IsFinalStage = true,
				BaseLifeEnergyCost = 200, BaseSoulShardCost = 25, RequiredWorkSeconds = 14.0,
				PrerequisiteIds = { "res_melee_tank_hp1" },
				RevealRules = { RevealRule.Species(Tank) },
				Effects = { ResearchEffect.MaxHp(Tank, 30) },
			},

			// ── 유닛(문명별 — 1층 문명) 서로 반대되는 특화 한 쌍 ──
			new ResearchDefinition
			{
				ResearchId = "res_f1_tank_spec_guard",
				DisplayName = "수호 특화",
				Description = "몬스터(근접)의 물리 방어력 +8, 최대 체력 +20 — 반대 특화: 맹공 특화",
				Category = ResearchCategory.Unit, Scope = ResearchScope.Civilization, CivilizationId = FloorCivilizationTable.Floor1,
				SeriesId = "f1_tank_spec_guard", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 220, BaseSoulShardCost = 30, RequiredWorkSeconds = 16.0,
				PrerequisiteIds = { "res_melee_tank_tier1" },
				RevealRules = { RevealRule.AfterResearch("res_melee_tank_tier1") },
				ExclusiveWithIds = { "res_f1_tank_spec_fury" },
				Effects = { ResearchEffect.UnitStat(Tank, DetailStat.PhysicalDefense, 8), ResearchEffect.MaxHp(Tank, 20) },
			},
			new ResearchDefinition
			{
				ResearchId = "res_f1_tank_spec_fury",
				DisplayName = "맹공 특화",
				Description = "몬스터(근접)의 물리 공격력 +8, 공격 속도 +1 — 반대 특화: 수호 특화",
				Category = ResearchCategory.Unit, Scope = ResearchScope.Civilization, CivilizationId = FloorCivilizationTable.Floor1,
				SeriesId = "f1_tank_spec_fury", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 220, BaseSoulShardCost = 30, RequiredWorkSeconds = 16.0,
				PrerequisiteIds = { "res_melee_tank_tier1" },
				RevealRules = { RevealRule.AfterResearch("res_melee_tank_tier1") },
				ExclusiveWithIds = { "res_f1_tank_spec_guard" },
				Effects = { ResearchEffect.UnitStat(Tank, DetailStat.PhysicalAttack, 8), ResearchEffect.UnitStat(Tank, DetailStat.AttackSpeed, 1) },
			},

			// ── 건물·함정(공통) ──
			new ResearchDefinition
			{
				ResearchId = "res_limit_prodops_1",
				DisplayName = "생산·운영시설 확장 I",
				Description = "생산·운영시설(생명 에너지·정제·몬스터 생산)의 층별 최대 건설 수량 +2 (연구시설 제외)",
				Category = ResearchCategory.BuildingTrap, SeriesId = "limit_prodops", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 180, BaseSoulShardCost = 20, RequiredWorkSeconds = 12.0,
				RevealRules = { RevealRule.Facility(FacilityKind.UnitProduction), RevealRule.Facility(FacilityKind.LifeEnergy), RevealRule.Facility(FacilityKind.CorpseRefinery) },
				Effects = { ResearchEffect.BuildLimit(BuildLimitGroup.ProductionOps.ToString(), 2) },
			},
			UpgradeResearch("res_upgrade_lifeenergy", "생명 에너지 시설 개별 강화", FacilityKind.LifeEnergy),
			UpgradeResearch("res_upgrade_refinery", "정제시설 개별 강화", FacilityKind.CorpseRefinery),
			UpgradeResearch("res_upgrade_production", "몬스터 생산시설 개별 강화", FacilityKind.UnitProduction),

			// ── 운영·경제(공통) ──
			new ResearchDefinition
			{
				ResearchId = "res_ops_life_output_1",
				DisplayName = "생명 에너지 산출 개선 I",
				Description = "생명 에너지 생산시설의 산출량 +20% (연구 완료 후 진행한 작업부터)",
				Category = ResearchCategory.Operations, SeriesId = "ops_life_output", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 160, BaseSoulShardCost = 15, RequiredWorkSeconds = 10.0,
				RevealRules = { RevealRule.Facility(FacilityKind.LifeEnergy) },
				Effects = { ResearchEffect.EconomyRate(EconomyTarget.LifeEnergyOutput, 0.2, "생명 에너지 산출량 +20%") },
			},
			new ResearchDefinition
			{
				ResearchId = "res_ops_refine_reward_1",
				DisplayName = "정제 보상 개선 I",
				Description = "시체가 원래 지급하는 생명 에너지·영혼 파편의 양 +20%",
				Category = ResearchCategory.Operations, SeriesId = "ops_refine_reward", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 160, BaseSoulShardCost = 15, RequiredWorkSeconds = 10.0,
				RevealRules = { RevealRule.Facility(FacilityKind.CorpseRefinery) },
				Effects = { ResearchEffect.EconomyRate(EconomyTarget.RefineryReward, 0.2, "정제 보상 +20%") },
			},
			new ResearchDefinition
			{
				ResearchId = "res_ops_prod_discount_1",
				DisplayName = "생산 비용 절감 I",
				Description = "몬스터 생산 비용(생명 에너지) 10% 할인 — 실제 지불 시점에 적용",
				Category = ResearchCategory.Operations, SeriesId = "ops_prod_discount", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 140, BaseSoulShardCost = 10, RequiredWorkSeconds = 10.0,
				RevealRules = { RevealRule.Facility(FacilityKind.UnitProduction) },
				Effects = { ResearchEffect.Discount(EconomyTarget.ProductionCost, ResourceType.LifeEnergy, 0.1, "몬스터 생산 비용 10% 할인") },
			},
			new ResearchDefinition
			{
				ResearchId = "res_ops_research_speed_1",
				DisplayName = "연구 속도 개선 I",
				Description = "연구 진행 속도 +25% (연구 완료 후 진행한 작업부터)",
				Category = ResearchCategory.Operations, SeriesId = "ops_research_speed", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 200, BaseSoulShardCost = 30, RequiredWorkSeconds = 14.0,
				Effects = { ResearchEffect.EconomyRate(EconomyTarget.ResearchSpeed, 0.25, "연구 속도 +25%") },
			},

			// ── 인류 진영(공통) ──
			new ResearchDefinition
			{
				ResearchId = "res_human_intel_basic",
				DisplayName = "침공군 정찰 해석",
				Description = "인류 진영 화면을 열고 기본 야전도감·출정 대원의 외형·인원을 확인한다",
				Category = ResearchCategory.HumanFaction, SeriesId = "human_intel", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 120, BaseSoulShardCost = 15, RequiredWorkSeconds = 10.0,
				UnlocksHumanIntelView = true,
				Effects = { ResearchEffect.Human(HumanFeature.FieldGuide, "기본 야전도감 해금(화면은 도감 명세 소관)") },
			},
			new ResearchDefinition
			{
				// 지도 설계명세서 v0.1 1-1장 — 인류 화면에서 공용 지도를 여는 별도 연구.
				ResearchId = "res_human_map_view",
				DisplayName = "인류 지도 열람",
				Description = "인류 진영 화면에서 인류가 보고한 공용 지도를 열람한다(선행: 침공군 정찰 해석)",
				Category = ResearchCategory.HumanFaction, SeriesId = "human_map", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 100, BaseSoulShardCost = 10, RequiredWorkSeconds = 10.0,
				PrerequisiteIds = { "res_human_intel_basic" },
				UnlocksHumanMapView = true,
			},
			new ResearchDefinition
			{
				ResearchId = "res_human_dispatch_info",
				DisplayName = "출정·장비·병종 정보",
				Description = "이번 출정 파티의 임무 종류와, 성문 앞 대원을 눌러 병종·장비 등 열린 항목을 확인한다(선행: 침공군 정찰 해석, 지도 연구와 선택 순서는 자유)",
				Category = ResearchCategory.HumanFaction, SeriesId = "human_dispatch", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 130, BaseSoulShardCost = 15, RequiredWorkSeconds = 10.0,
				PrerequisiteIds = { "res_human_intel_basic" },
				Effects = { ResearchEffect.Human(HumanFeature.DispatchInfo, "출정 정보 열람 해금") },
			},
			new ResearchDefinition
			{
				ResearchId = "res_human_disruption",
				DisplayName = "인류 방해",
				Description = "다음 웨이브 출정 전에 한 종류를 골라 사용한다 — 도착 지연·체력 약화·정신력 교란(웨이브당 한 번)",
				Category = ResearchCategory.HumanFaction, SeriesId = "human_disruption", Stage = 1, IsFinalStage = true,
				BaseLifeEnergyCost = 180, BaseSoulShardCost = 25, RequiredWorkSeconds = 14.0,
				PrerequisiteIds = { "res_human_intel_basic" },
				Effects = { ResearchEffect.Human(HumanFeature.Disruption, "인류 방해 해금") },
			},
		};
	}

	private static ResearchDefinition UpgradeResearch(string id, string name, FacilityKind kind)
		=> new ResearchDefinition
		{
			ResearchId = id,
			DisplayName = name,
			Description = $"{name} 명령을 연다 — 시설을 선택해 비용과 현장 작업을 들여 강화한다",
			Category = ResearchCategory.BuildingTrap, SeriesId = id, Stage = 1, IsFinalStage = true,
			BaseLifeEnergyCost = 150, BaseSoulShardCost = 15, RequiredWorkSeconds = 10.0,
			RevealRules = { RevealRule.Facility(kind) },
			Effects = { ResearchEffect.UpgradeUnlock(kind, 1) },
		};
}

// 콘텐츠 입력 검증(명세 §2-1 끝, §11-1) — 순환 선행·도달할 수 없는 조건·최종 단계 누락을 입력 때 찾는다.
public static class ResearchCatalogValidator
{
	public static List<string> Validate(IReadOnlyCollection<ResearchDefinition> defs)
	{
		var problems = new List<string>();
		var byId = new Dictionary<string, ResearchDefinition>();
		foreach (var d in defs)
		{
			if (string.IsNullOrEmpty(d.ResearchId)) { problems.Add("연구 ID가 비어 있습니다."); continue; }
			if (byId.ContainsKey(d.ResearchId)) problems.Add($"{d.ResearchId}: ID가 중복됩니다.");
			byId[d.ResearchId] = d;
		}

		foreach (var d in byId.Values)
		{
			foreach (string pre in AllPrerequisiteIds(d))
				if (!byId.ContainsKey(pre)) problems.Add($"{d.ResearchId}: 선행 {pre}이(가) 카탈로그에 없습니다.");
			foreach (string opp in d.ExclusiveWithIds)
			{
				if (!byId.TryGetValue(opp, out var o)) { problems.Add($"{d.ResearchId}: 반대 특화 {opp}이(가) 카탈로그에 없습니다."); continue; }
				if (!o.ExclusiveWithIds.Contains(d.ResearchId)) problems.Add($"{d.ResearchId}: 반대 특화 {opp}이(가) 이 연구를 반대로 지정하지 않았습니다.");
			}
			if (d.Scope == ResearchScope.Civilization && string.IsNullOrEmpty(d.CivilizationId)) problems.Add($"{d.ResearchId}: 문명별 연구에 문명 ID가 없습니다.");
			if (d.Category == ResearchCategory.Unit)
			{
				foreach (var e in d.Effects)
				{
					bool researchImprove = (e.Kind == ResearchEffectKind.EconomyRate && (e.Economy == EconomyTarget.ResearchSpeed || e.Economy == EconomyTarget.ResearchCost))
						|| (e.Kind == ResearchEffectKind.ResourceDiscount && e.Economy == EconomyTarget.ResearchCost);
					if (researchImprove) problems.Add($"{d.ResearchId}: 연구 속도·비용 개선은 유닛 작업 특화에 둘 수 없습니다.");
				}
			}
		}

		// 순환 선행
		var state = new Dictionary<string, int>(); // 1 = 방문 중, 2 = 끝
		foreach (var id in byId.Keys) DetectCycle(id, byId, state, problems);

		// 도달할 수 없는 조건 — 필수 선행 안에 서로 반대인 특화가 함께 들어 있거나 자기 반대를 선행으로 요구
		foreach (var d in byId.Values)
		{
			var required = new HashSet<string>();
			CollectRequired(d, byId, required, new HashSet<string>());
			foreach (string a in required)
			{
				if (!byId.TryGetValue(a, out var ad)) continue;
				if (d.ExclusiveWithIds.Contains(a)) problems.Add($"{d.ResearchId}: 반대 특화 {a}을(를) 선행으로 요구해 도달할 수 없습니다.");
				foreach (string b in ad.ExclusiveWithIds)
					if (required.Contains(b)) problems.Add($"{d.ResearchId}: 서로 반대인 {a}와 {b}를 모두 요구해 도달할 수 없습니다.");
			}
		}

		// 최종 단계 — 모든 연구에는 마지막 단계가 있다.
		var seriesMax = new Dictionary<string, int>();
		foreach (var d in byId.Values)
		{
			string key = string.IsNullOrEmpty(d.SeriesId) ? d.ResearchId : d.SeriesId;
			if (!seriesMax.TryGetValue(key, out int m) || d.Stage > m) seriesMax[key] = d.Stage;
		}
		foreach (var d in byId.Values)
		{
			string key = string.IsNullOrEmpty(d.SeriesId) ? d.ResearchId : d.SeriesId;
			if (d.Stage == seriesMax[key] && !d.IsFinalStage) problems.Add($"{d.ResearchId}: 마지막 단계인데 최종 단계로 표시되지 않았습니다.");
			if (d.Stage < seriesMax[key] && d.IsFinalStage) problems.Add($"{d.ResearchId}: 뒤에 단계가 더 있는데 최종 단계로 표시됐습니다.");
		}
		return problems;
	}

	private static IEnumerable<string> AllPrerequisiteIds(ResearchDefinition d)
	{
		foreach (string p in d.PrerequisiteIds) if (!string.IsNullOrEmpty(p)) yield return p;
		foreach (string[] g in d.RequiredAnyGroups) if (g != null) foreach (string p in g) if (!string.IsNullOrEmpty(p)) yield return p;
	}

	private static void DetectCycle(string id, Dictionary<string, ResearchDefinition> byId, Dictionary<string, int> state, List<string> problems)
	{
		if (state.TryGetValue(id, out int s)) { if (s == 1) problems.Add($"{id}: 선행 관계가 순환합니다."); return; }
		state[id] = 1;
		if (byId.TryGetValue(id, out var d))
			foreach (string pre in AllPrerequisiteIds(d)) DetectCycle(pre, byId, state, problems);
		state[id] = 2;
	}

	// 반드시 완료해야 하는 연구들(모두 선행 + 한 가지뿐인 하나 이상 그룹)을 재귀로 모은다.
	private static void CollectRequired(ResearchDefinition d, Dictionary<string, ResearchDefinition> byId, HashSet<string> into, HashSet<string> visiting)
	{
		if (!visiting.Add(d.ResearchId)) return;
		var direct = new List<string>(d.PrerequisiteIds);
		foreach (string[] g in d.RequiredAnyGroups) if (g != null && g.Length == 1) direct.Add(g[0]);
		foreach (string p in direct)
		{
			if (string.IsNullOrEmpty(p)) continue;
			into.Add(p);
			if (byId.TryGetValue(p, out var pd)) CollectRequired(pd, byId, into, visiting);
		}
		visiting.Remove(d.ResearchId);
	}
}
