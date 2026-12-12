// 인류가 들고 있는 실물 하나 — 바닥·대원·파티를 거쳐도 Id가 유지되고, 던전 밖으로는 한 번만 나간다(임무 결과 명세 7장).
public enum CarriedKind { Loot, FacilityLoot, HumanCorpse, MonsterCorpse }

public sealed class CarriedItem
{
	public string Id;
	public CarriedKind Kind;
	public int Units;               // 차지하는 소지 한도
	public string SourceKey;        // 몬스터 종 또는 시설 종류
	public string CorpseId;         // 시체·몫이 나온 원래 시체
	public int PortionCount = 1;    // 그 시체의 전체 몫 수
	public bool FromDefenseFacility;
	public InteractableObject Object; // 바닥에서 집은 원본 — 내려놓을 때 되돌린다

	public static CarriedItem From(InteractableObject obj)
	{
		var item = new CarriedItem { Id = obj.ItemId ?? obj.Id, Units = CarrySystem.UnitsOf(obj), Object = obj, Kind = CarriedKind.Loot };
		if (CarrySystem.IsCorpse(obj))
		{
			bool monster = obj.Tags.Contains("Monster");
			var record = obj.CorpseEconomyData;
			item.Kind = monster ? CarriedKind.MonsterCorpse : CarriedKind.HumanCorpse;
			item.CorpseId = record?.OriginId ?? item.Id;
			item.PortionCount = monster && CarrySystem.Enabled && record != null ? record.TotalPortions : 1;
			item.SourceKey = monster ? record?.SpeciesKey ?? obj.MonsterSpeciesKey : null;
		}
		else if (!string.IsNullOrEmpty(obj.FacilityLootKey))
		{
			item.Kind = CarriedKind.FacilityLoot;
			item.SourceKey = obj.FacilityLootKey;
			item.FromDefenseFacility = obj.FacilityLootFromDefense;
		}
		return item;
	}
}
