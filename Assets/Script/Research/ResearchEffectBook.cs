using System;
using System.Collections.Generic;

// 완료한 연구의 효과를 모아 둔 장부(명세 §8) — 완료한 연구는 연구시설을 잃어도 현재 플레이에 남는다. 원장이 완료 처리할 때마다 다시 만든다.
public sealed class ResearchEffectBook
{
	private readonly GlobalResearchLedger _ledger;

	private readonly Dictionary<string, List<(string researchId, List<(DetailStat stat, float delta)> stats)>> _statSources = new Dictionary<string, List<(string, List<(DetailStat, float)>)>>();
	private readonly Dictionary<string, List<(string researchId, double delta)>> _maxHpSources = new Dictionary<string, List<(string, double)>>();
	private readonly Dictionary<string, double> _buildLimitByKey = new Dictionary<string, double>();
	private readonly Dictionary<FacilityKind, int> _upgradeTier = new Dictionary<FacilityKind, int>();
	private readonly Dictionary<EconomyTarget, double> _rate = new Dictionary<EconomyTarget, double>();
	private readonly Dictionary<(EconomyTarget, ResourceType), double> _discount = new Dictionary<(EconomyTarget, ResourceType), double>();
	private readonly HashSet<HumanFeature> _features = new HashSet<HumanFeature>();

	public int Revision { get; private set; }

	public ResearchEffectBook(GlobalResearchLedger ledger) { _ledger = ledger; }

	// 정의의 효과 목록 — 기존 형태의 필드(종류별 능력치·인류 기능 불리언)도 같은 효과로 환산해 한 곳에서 읽는다.
	public static IEnumerable<ResearchEffect> EffectsOf(ResearchDefinition def)
	{
		if (def == null) yield break;
		if (!string.IsNullOrEmpty(def.TargetSpeciesTypeName) && def.SpeciesFlatStatBonuses != null)
			foreach (var (stat, delta) in def.SpeciesFlatStatBonuses)
				yield return ResearchEffect.UnitStat(def.TargetSpeciesTypeName, stat, delta);
		if (def.UnlocksHumanIntelView) yield return ResearchEffect.Human(HumanFeature.IntelView, "인류 진영 화면 해금");
		if (def.UnlocksHumanMapView) yield return ResearchEffect.Human(HumanFeature.MapView, "인류 지도 열람 해금");
		if (def.Effects != null)
			foreach (var e in def.Effects) if (e != null) yield return e;
	}

	internal void Rebuild()
	{
		_statSources.Clear(); _maxHpSources.Clear(); _buildLimitByKey.Clear(); _upgradeTier.Clear();
		_rate.Clear(); _discount.Clear(); _features.Clear();

		var ids = new List<string>(_ledger.CompletedIds);
		ids.Sort(StringComparer.Ordinal); // 적용 순서를 항상 같게

		foreach (string id in ids)
		{
			ResearchDefinition def = _ledger.GetDefinition(id);
			if (def == null) continue;

			var statsBySpecies = new Dictionary<string, List<(DetailStat, float)>>();
			foreach (ResearchEffect e in EffectsOf(def))
			{
				switch (e.Kind)
				{
					case ResearchEffectKind.UnitStat:
						if (string.IsNullOrEmpty(e.TargetKey)) break;
						if (!statsBySpecies.TryGetValue(e.TargetKey, out var list)) statsBySpecies[e.TargetKey] = list = new List<(DetailStat, float)>();
						list.Add((e.Stat, (float)e.Value));
						break;
					case ResearchEffectKind.UnitMaxHp:
						if (string.IsNullOrEmpty(e.TargetKey)) break;
						if (!_maxHpSources.TryGetValue(e.TargetKey, out var hpList)) _maxHpSources[e.TargetKey] = hpList = new List<(string, double)>();
						hpList.Add((id, e.Value));
						break;
					case ResearchEffectKind.BuildLimit:
						if (string.IsNullOrEmpty(e.TargetKey)) break;
						_buildLimitByKey[e.TargetKey] = (_buildLimitByKey.TryGetValue(e.TargetKey, out double cur) ? cur : 0.0) + e.Value;
						break;
					case ResearchEffectKind.UpgradeUnlock:
						if (Enum.TryParse(e.TargetKey, out FacilityKind kind))
							_upgradeTier[kind] = Math.Max(_upgradeTier.TryGetValue(kind, out int t) ? t : 0, (int)e.Value);
						break;
					case ResearchEffectKind.EconomyRate:
						_rate[e.Economy] = (_rate.TryGetValue(e.Economy, out double r) ? r : 0.0) + e.Value;
						break;
					case ResearchEffectKind.ResourceDiscount:
						var key = (e.Economy, e.Resource);
						_discount[key] = (_discount.TryGetValue(key, out double d) ? d : 0.0) + e.Value;
						break;
					case ResearchEffectKind.HumanFeature:
						if (Enum.TryParse(e.TargetKey, out HumanFeature f)) _features.Add(f);
						break;
				}
			}
			foreach (var kv in statsBySpecies)
			{
				if (!_statSources.TryGetValue(kv.Key, out var srcList)) _statSources[kv.Key] = srcList = new List<(string, List<(DetailStat, float)>)>();
				srcList.Add((id, kv.Value));
			}
		}
		Revision++;
	}

	// 이 종류에 적용되는 능력치 효과 — 연구별 출처로 묶어 StatModifierLedger.SetFlat에 그대로 넘길 수 있다.
	public IEnumerable<(string researchId, List<(DetailStat stat, float delta)> stats)> UnitStatSources(string speciesTypeName)
	{
		if (!string.IsNullOrEmpty(speciesTypeName) && _statSources.TryGetValue(speciesTypeName, out var list))
			foreach (var s in list) yield return s;
	}

	public IEnumerable<(string researchId, double delta)> MaxHpSources(string speciesTypeName)
	{
		if (!string.IsNullOrEmpty(speciesTypeName) && _maxHpSources.TryGetValue(speciesTypeName, out var list))
			foreach (var s in list) yield return s;
	}

	public double MaxHpBonusFor(string speciesTypeName)
	{
		double sum = 0.0;
		foreach (var (_, delta) in MaxHpSources(speciesTypeName)) sum += delta;
		return sum;
	}

	// 이 시설 종류의 층별 최대 건설 수량 증가분 — 연구시설은 증가 대상에서 제외한다(§9-표1).
	public int BuildLimitBonus(FacilityKind kind)
	{
		if (kind == FacilityKind.Research || kind == FacilityKind.Dummy) return 0;
		double sum = 0.0;
		if (_buildLimitByKey.TryGetValue(kind.ToString(), out double byKind)) sum += byKind;
		if (BuildLimitTable.GroupOf(kind) is BuildLimitGroup group && _buildLimitByKey.TryGetValue(group.ToString(), out double byGroup)) sum += byGroup;
		return (int)Math.Round(sum);
	}

	public int GroupBonus(BuildLimitGroup group)
		=> _buildLimitByKey.TryGetValue(group.ToString(), out double v) ? (int)Math.Round(v) : 0;

	// 개별 강화를 해금한 최대 단계(0 = 해금 없음).
	public int UnlockedUpgradeTier(FacilityKind kind) => _upgradeTier.TryGetValue(kind, out int t) ? t : 0;
	public bool IsUpgradeUnlocked(FacilityKind kind, int targetTier) => UnlockedUpgradeTier(kind) >= targetTier;

	public double Rate(EconomyTarget target) => _rate.TryGetValue(target, out double r) ? r : 0.0;

	// 자원별로 합산한 할인율(0~1).
	public double DiscountRate(EconomyTarget target, ResourceType resource)
		=> _discount.TryGetValue((target, resource), out double d) ? Math.Max(0.0, Math.Min(1.0, d)) : 0.0;

	public bool Has(HumanFeature feature) => _features.Contains(feature);
}

// 시설 종류별 층당 건설 한도(명세 §1-표1, §9-표1) — 건설 명세 §2-1-1이 코드에 없어 종류×층 한도를 새로 둔다. 연구시설 2는 현재 검토값이고 나머지는 현재 플레이를 막지 않도록 넉넉한 자리표시자다.
public static class BuildLimitTable
{
	public const int ResearchFacilityPerFloor = 2;
	public const int LifeEnergyPerFloor = 8;
	public const int CorpseRefineryPerFloor = 4;
	public const int UnitProductionPerFloor = 6;

	public static BuildLimitGroup? GroupOf(FacilityKind kind)
	{
		switch (kind)
		{
			case FacilityKind.LifeEnergy:
			case FacilityKind.CorpseRefinery:
			case FacilityKind.UnitProduction:
				return BuildLimitGroup.ProductionOps;
			default:
				return null;
		}
	}

	public static int BaseLimit(FacilityKind kind)
	{
		switch (kind)
		{
			case FacilityKind.Research: return ResearchFacilityPerFloor;
			case FacilityKind.LifeEnergy: return LifeEnergyPerFloor;
			case FacilityKind.CorpseRefinery: return CorpseRefineryPerFloor;
			case FacilityKind.UnitProduction: return UnitProductionPerFloor;
			default: return int.MaxValue; // 더미 등은 한도 없음
		}
	}

	public static int MaxFor(FacilityKind kind, ResearchEffectBook book)
	{
		int baseLimit = BaseLimit(kind);
		if (baseLimit == int.MaxValue) return baseLimit;
		return baseLimit + (book != null ? book.BuildLimitBonus(kind) : 0);
	}

	public static bool CanBuildMore(int currentCount, int maxCount) => currentCount < maxCount;
}
