using UnityEngine;

// 인류의 회수물 소지(회의록 12.02, 행동경로 01·05 변경 요약) — 인류 1명의 소지 한도는 일반 회수물 3개분이다. 2×2 이상 건물의 회수물은 2개분을 차지하고,
// 시체 1구는 일반 회수물 1개분이다(사용자 확정 2026-12-03). 들 수 없으면 남겨 두고 위치·상태를 다른 대원에게 전파한다. 순수 계산(부수효과 없음).
public static class CarryMath
{
	public const int CapacityUnits = 3;
	public const int GeneralLootUnits = 1;
	public const int CorpseUnits = 1;
	public const int BigFacilityLootUnits = 2;

	// 시설 파괴로 남는 회수물이 차지하는 개분 — 풋프린트가 2×2 이상이면 2개분, 그보다 작으면 1개분이다.
	public static int FacilityLootUnits(Vector2Int footprint)
		=> footprint.x >= 2 && footprint.y >= 2 ? BigFacilityLootUnits : GeneralLootUnits;

	// 지금 carriedUnits를 들고 있을 때 itemUnits만큼을 더 들 수 있는가.
	public static bool CanCarry(int carriedUnits, int itemUnits, int capacity = CapacityUnits)
		=> itemUnits <= 0 || carriedUnits + itemUnits <= capacity;

	public static int RemainingUnits(int carriedUnits, int capacity = CapacityUnits) => Mathf.Max(0, capacity - carriedUnits);
}
