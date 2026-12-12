using UnityEngine;

// 소지 한도(임무 결과 명세 6-1) — 인류 1명은 3개분이다. 2×2 이상 건물의 회수물은 2개분, 인류 시체 1구와 손질한 몬스터 시체 1몫은 3개분(손이 꽉 참)이다.
// 들 수 없으면 남겨 두고 위치·상태를 다른 대원에게 전파한다. 순수 계산(부수효과 없음).
public static class CarryMath
{
	public const int CapacityUnits = 3;
	public const int GeneralLootUnits = 1;
	public const int CorpseUnits = 3;
	public const int BigFacilityLootUnits = 2;

	// 몬스터 시체는 생전 점유 타일당 한 몫이다.
	public static int PortionCount(Vector2Int footprint) => Mathf.Max(1, footprint.x * footprint.y);

	// 플레이어 몬스터의 소지 한도(6-1-표1): 1×1·1×2는 3개분, 2×2는 6개분, 3×3은 9개분.
	public static int MonsterCapacityUnits(Vector2Int footprint)
	{
		int tiles = footprint.x * footprint.y;
		return tiles >= 9 ? 9 : tiles >= 4 ? 6 : CapacityUnits;
	}

	// 시설 파괴로 남는 회수물이 차지하는 개분 — 풋프린트가 2×2 이상이면 2개분, 그보다 작으면 1개분이다.
	public static int FacilityLootUnits(Vector2Int footprint)
		=> footprint.x >= 2 && footprint.y >= 2 ? BigFacilityLootUnits : GeneralLootUnits;

	// 지금 carriedUnits를 들고 있을 때 itemUnits만큼을 더 들 수 있는가.
	public static bool CanCarry(int carriedUnits, int itemUnits, int capacity = CapacityUnits)
		=> itemUnits <= 0 || carriedUnits + itemUnits <= capacity;

	public static int RemainingUnits(int carriedUnits, int capacity = CapacityUnits) => Mathf.Max(0, capacity - carriedUnits);
}
