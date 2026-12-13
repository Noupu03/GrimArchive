using System;
using System.Collections.Generic;
using UnityEngine;

// 1층 시설·생산 규칙(오브젝트 데이터테이블 2장, 유닛 데이터테이블 6장).
// 행진 시계탑은 해금·크기 조건을 충족한 1층 유닛을 작업자 없이 생산한다. 누더기 골렘(궁극기 전용)·구슬 망루(구조물)는 생산 제외.
// 비용·시간은 문서 미정이라 기존 기본 생산비를 배수로 쓴 자리표시자다.
public static class FloorOneBuildings
{
	public const string ClockName = "행진 시계탑", CarouselName = "회전목마", WorkshopName = "서랍식 수선소", PopupName = "팝업 설계실";

	public static FacilityKind? KindOf(string layoutType) => layoutType switch
	{
		"obj_clock" => FacilityKind.UnitProduction,
		"obj_carousel" => FacilityKind.LifeEnergy,
		"obj_workshop" => FacilityKind.CorpseRefinery,
		"obj_popup" => FacilityKind.Research,
		_ => (FacilityKind?)null,
	};

	public static string NameOf(string layoutType) => layoutType switch
	{
		"obj_clock" => ClockName,
		"obj_carousel" => CarouselName,
		"obj_workshop" => WorkshopName,
		"obj_popup" => PopupName,
		_ => layoutType,
	};

	private static readonly (string cls, string name, Vector2Int size, float costMul, float seconds, bool locked)[] ToyRuleTable =
	{
		(nameof(ToyTumblerGuard), FloorOneUnitNames.Tumbler, Vector2Int.one, 1f, 5f, false), // 시작 종 — 해금 불필요
		(nameof(ToyBlockSignaler), FloorOneUnitNames.Signaler, Vector2Int.one, 1f, 5f, true),
		(nameof(ToyNutcracker), FloorOneUnitNames.Nutcracker, Vector2Int.one, 1f, 5f, true),
		(nameof(ToyBallerina), FloorOneUnitNames.Ballerina, Vector2Int.one, 1f, 5f, true),
		(nameof(ToyMatryoshka), FloorOneUnitNames.Matryoshka, Vector2Int.one, 1.2f, 6f, true),
		(nameof(ToyBandageAmbulance), FloorOneUnitNames.Ambulance, new Vector2Int(1, 2), 1.5f, 7f, true),
		(nameof(ToyKing), FloorOneUnitNames.King, Vector2Int.one, 4f, 15f, true), // 보스 처치 뒤 — 일반 유닛보다 많은 자원(자리표시자 4배)
	};

	public static List<ProductionRule> CreateToyRules()
	{
		var list = new List<ProductionRule>();
		foreach (var r in ToyRuleTable)
		{
			// 1×2 유닛 임시 차단 — 생산 목록에서도 뺀다(FloorOneUnitNames.TwoTileUnitSpawnBlocked를 false로 하면 돌아온다).
			if (FloorOneUnitNames.IsSpawnBlocked(CreateUnitType(r.cls))) continue;
			var rule = ScriptableObject.CreateInstance<ProductionRule>();
			rule.ruleId = "f1_" + r.cls;
			rule.displayName = r.name;
			rule.costs.Add(new ResourceCost { resourceType = ResourceType.LifeEnergy, amount = Mathf.RoundToInt(ResourceManager.UnitProductionLifeEnergyCost * r.costMul) });
			rule.productionTime = r.seconds;
			rule.targetUnitTypeName = r.cls;
			rule.populationCost = 1;
			rule.footprint = r.size;
			rule.dedicatedFloor = 1;
			rule.requiresSpeciesUnlock = r.locked;
			list.Add(rule);
		}
		return list;
	}

	// 생산 규칙의 클래스 이름으로 유닛 종류를 만든다(UnitType 하위 클래스만).
	public static UnitType CreateUnitType(string className)
	{
		if (string.IsNullOrEmpty(className)) return null;
		Type t = typeof(UnitType).Assembly.GetType(className);
		if (t == null || !typeof(UnitType).IsAssignableFrom(t) || t.IsAbstract || t.GetConstructor(Type.EmptyTypes) == null) return null;
		return (UnitType)Activator.CreateInstance(t);
	}
}
