using System;
using System.Collections.Generic;

// 연구와 오브젝트 업그레이드 설계명세서 v0.2(2026.12.02) — 연구 항목 데이터 모델. 문서가 연구명·수치·층별 콘텐츠를 후속 기획으로 미뤘으므로 구조만 정의하고 값은 ResearchCatalog의 자리표시자가 채운다.

// 연구 네 분류(명세 §2, §8-표1).
public enum ResearchCategory
{
	Unit,          // 유닛 — 종류별 능력치·체력·스킬·특성
	BuildingTrap,  // 건물·함정 — 개별 강화 해금, 최대 건설 수량 증가
	Operations,    // 운영·경제 — 작업의 속도·산출량·비용
	HumanFaction,  // 인류 진영 — 진영 화면·야전도감·지도·출정 정보·방해
}

// 공통 연구는 어느 층의 연구시설에서도 같은 목록을 쓰고, 문명별 연구는 해당 문명의 층에서만 예약·수행한다(명세 §2-표1).
public enum ResearchScope
{
	Common,
	Civilization,
}

// 연구를 목록에 공개하는 조건(명세 §2-1). 한 연구에 여러 규칙을 두면 하나라도 만족할 때 공개한다.
public enum RevealKind
{
	Always,                 // 항상 공개
	MonsterSpeciesAcquired, // 몬스터 종류를 획득(처치 조건)했을 때 — Key = 종류 타입명
	FacilityKindAcquired,   // 시설 종류를 획득(관련 방 클리어)했을 때 — Key = FacilityKind 이름
	ResearchCompleted,      // 다른 연구를 완료했을 때 — Key = 연구 ID
}

[Serializable]
public sealed class RevealRule
{
	public RevealKind Kind;
	public string Key;

	public static RevealRule Always() => new RevealRule { Kind = RevealKind.Always };
	public static RevealRule Species(string typeName) => new RevealRule { Kind = RevealKind.MonsterSpeciesAcquired, Key = typeName };
	public static RevealRule Facility(FacilityKind kind) => new RevealRule { Kind = RevealKind.FacilityKindAcquired, Key = kind.ToString() };
	public static RevealRule AfterResearch(string researchId) => new RevealRule { Kind = RevealKind.ResearchCompleted, Key = researchId };
}

// 완료 효과의 종류(명세 §8-표1).
public enum ResearchEffectKind
{
	UnitStat,         // 종류별 세부 능력치 가산 — 기존·이후 아군 개체
	UnitMaxHp,        // 종류별 최대 체력 — 완료 순간 살아 있는 대상의 최대·현재 체력을 같은 양만큼 올린다(§8-1)
	BuildLimit,       // 최대 건설 수량 증가(§9-표1) — TargetKey = FacilityKind 이름 또는 BuildLimitGroup 이름
	UpgradeUnlock,    // 시설 종류의 개별 강화 단계 해금(§9-1) — TargetKey = FacilityKind 이름, Value = 해금되는 최대 단계
	EconomyRate,      // 운영·경제 배율(§8-2) — Economy 대상의 속도·산출량 가산 비율
	ResourceDiscount, // 비용 할인(§4-1) — Economy 대상, Resource 자원, Value = 할인율
	HumanFeature,     // 인류 진영 기능(§10) — TargetKey = HumanFeature 이름
	SkillTrait,       // 스킬·특성(§8-표1) — 스킬 보정 API가 없어 자료만 두고 적용하지 않는다(구현현황 ❌)
}

// 운영·경제 연구가 개선하는 작업.
public enum EconomyTarget
{
	LifeEnergyOutput, // 생명 에너지 생산시설 산출량
	RefineryReward,   // 시체 정제 보상(시체가 원래 지급하는 양만 늘어난다, §8-2)
	RefinerySpeed,    // 시체 정제 속도
	ProductionSpeed,  // 유닛 생산 속도
	ProductionCost,   // 유닛 생산 비용(할인)
	ResearchSpeed,    // 연구 속도
	ResearchCost,     // 연구 비용(할인)
}

// 건설 한도를 함께 올리는 시설 묶음(§9-표1). 연구시설은 수량 증가 대상에서 제외한다.
public enum BuildLimitGroup
{
	ProductionOps, // 생명 에너지 생산시설·시체 저장·정제시설·몬스터 생산시설
	Defense,       // 방어 건물과 함정 — 아직 방어 건물 종류가 없어 값만 저장·조회한다
}

// 인류 진영 화면·기능(§10-표1).
public enum HumanFeature
{
	IntelView,    // 인류 진영 화면 해금(기본 접근)
	FieldGuide,   // 기본 야전도감 — 도감 화면은 후속 명세 소관이라 해금 플래그만 둔다
	MapView,      // 인류 지도 열람
	DispatchInfo, // 출정·장비·병종 정보
	Disruption,   // 인류 방해
}

[Serializable]
public sealed class ResearchEffect
{
	public ResearchEffectKind Kind;
	public string TargetKey;
	public DetailStat Stat;
	public double Value;
	public EconomyTarget Economy;
	public ResourceType Resource;
	public string Description; // 완료한 카드에 표시하는 '바뀐 점'
	public string UsedAt;      // 실제 이용 위치

	public static ResearchEffect UnitStat(string speciesTypeName, DetailStat stat, double delta, string description = null)
		=> new ResearchEffect { Kind = ResearchEffectKind.UnitStat, TargetKey = speciesTypeName, Stat = stat, Value = delta, Description = description, UsedAt = "해당 종류의 아군 개체" };

	public static ResearchEffect MaxHp(string speciesTypeName, double delta, string description = null)
		=> new ResearchEffect { Kind = ResearchEffectKind.UnitMaxHp, TargetKey = speciesTypeName, Value = delta, Description = description ?? $"최대 체력 +{delta:0}", UsedAt = "해당 종류의 아군 개체" };

	public static ResearchEffect BuildLimit(string facilityKindOrGroup, int plus, string description = null)
		=> new ResearchEffect { Kind = ResearchEffectKind.BuildLimit, TargetKey = facilityKindOrGroup, Value = plus, Description = description ?? $"층별 최대 건설 수량 +{plus}", UsedAt = "건설 화면의 현재/최대 수량" };

	public static ResearchEffect UpgradeUnlock(FacilityKind kind, int maxTier, string description = null)
		=> new ResearchEffect { Kind = ResearchEffectKind.UpgradeUnlock, TargetKey = kind.ToString(), Value = maxTier, Description = description ?? "개별 시설 강화 명령 해금", UsedAt = "시설 정보 창의 강화 명령" };

	public static ResearchEffect EconomyRate(EconomyTarget target, double rate, string description = null)
		=> new ResearchEffect { Kind = ResearchEffectKind.EconomyRate, Economy = target, Value = rate, Description = description ?? $"{target} +{rate * 100.0:0.#}%", UsedAt = "모든 층의 해당 작업" };

	public static ResearchEffect Discount(EconomyTarget target, ResourceType resource, double rate, string description = null)
		=> new ResearchEffect { Kind = ResearchEffectKind.ResourceDiscount, Economy = target, Resource = resource, Value = rate, Description = description ?? $"비용 {rate * 100.0:0.#}% 할인", UsedAt = "실제 지불 시점" };

	public static ResearchEffect Human(HumanFeature feature, string description = null, string usedAt = "인류 진영 화면")
		=> new ResearchEffect { Kind = ResearchEffectKind.HumanFeature, TargetKey = feature.ToString(), Description = description ?? $"{feature} 해금", UsedAt = usedAt };
}

// 연구 등록·예약 검사가 읽는 세계 상태(코어 활성화·종류 획득·층별 문명). 테스트에서는 가짜로, 게임에서는 ResourceManager 어댑터로 주입한다.
public interface IResearchWorld
{
	bool IsAnyCoreEverActivated { get; }
	bool IsFloorCoreEverActivated(int floor);
	bool IsMonsterSpeciesAcquired(string speciesTypeName);
	bool IsFacilityKindAcquired(FacilityKind kind);
	// 층의 문명 ID — 문명이 없는 층(0층 등)은 null.
	string CivilizationOfFloor(int floor);
}

// 연구를 예약하는 시설의 맥락.
public sealed class ResearchEnqueueContext
{
	public IResearchWorld World;
	public int FacilityFloor = -1; // -1 = 알 수 없음(층 검사 생략)
}

// 층별 문명(명세 §2 — "현재 층의 문명별 연구"). 층↔문명 정보가 데이터에 없어 자리표시자 표를 둔다 — 실제 문명은 후속 기획이 정한다.
public static class FloorCivilizationTable
{
	public const string Floor1 = "civ_floor1";
	public const string Floor2 = "civ_floor2";
	public const string Floor3 = "civ_floor3";

	public static string CivilizationOfFloor(int floor)
	{
		switch (floor)
		{
			case 1: return Floor1;
			case 2: return Floor2;
			case 3: return Floor3;
			default: return null;
		}
	}

	// 연구 창에 표시할 문명 이름(자리표시자).
	public static string DisplayName(string civilizationId)
	{
		switch (civilizationId)
		{
			case Floor1: return "1층 문명(임시)";
			case Floor2: return "2층 문명(임시)";
			case Floor3: return "3층 문명(임시)";
			default: return civilizationId ?? "공통";
		}
	}
}

// ── 연구 정의·예약 검사 결과(예전에 ResearchEngine.cs에 있던 모델) ──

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
