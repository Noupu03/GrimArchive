#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// 1층 고정 레이아웃의 방 안개 범위(실내+벽 한 겹) — 실제 floor1_layout.json의 방 실내 사각형(월드 좌표)을 그대로 쓴다.
public class FogFootprintTests
{
	const int W = 56, H = 56;

	static readonly Dictionary<int, RectInt> Floor1 = new Dictionary<int, RectInt>
	{
		{ 201, new RectInt(9, 10, 6, 6) },   // 시작방
		{ 202, new RectInt(9, 17, 6, 6) },   // 생산방
		{ 203, new RectInt(16, 18, 10, 6) }, // 시체 정제방
		{ 204, new RectInt(19, 25, 12, 6) }, // 방어방
		{ 205, new RectInt(32, 25, 6, 6) },  // 선택 유물방
		{ 206, new RectInt(17, 32, 14, 14) },// 보스방
	};

	[Test]
	public void Footprint_IsInteriorPlusOneWallRing()
	{
		RectInt fp = FogFootprintMath.Footprint(new RectInt(9, 10, 6, 6), W, H);
		Assert.AreEqual(new RectInt(8, 9, 8, 8), fp);
	}

	[Test]
	public void Footprint_IsClippedToTheFloor()
	{
		RectInt fp = FogFootprintMath.Footprint(new RectInt(0, 0, 4, 4), W, H);
		Assert.AreEqual(new RectInt(0, 0, 5, 5), fp);
		fp = FogFootprintMath.Footprint(new RectInt(52, 52, 4, 4), W, H);
		Assert.AreEqual(new RectInt(51, 51, 5, 5), fp);
	}

	[Test]
	public void Cover_InteriorBelongsToExactlyItsOwnRoom()
	{
		var cover = FogFootprintMath.BuildCover(Floor1, W, H);
		foreach (var kv in Floor1)
			for (int x = kv.Value.xMin; x < kv.Value.xMax; x++)
				for (int y = kv.Value.yMin; y < kv.Value.yMax; y++)
					CollectionAssert.AreEqual(new[] { kv.Key }, cover[new Vector2Int(x, y)], $"{kv.Key} 실내 ({x},{y})");
	}

	[Test]
	public void Cover_WallBetweenTwoRoomsIsSharedByBoth()
	{
		var cover = FogFootprintMath.BuildCover(Floor1, W, H);
		CollectionAssert.AreEqual(new[] { 201, 202 }, cover[new Vector2Int(10, 16)], "1↔2 사이 벽");
		CollectionAssert.AreEqual(new[] { 202, 203 }, cover[new Vector2Int(15, 21)], "2↔3 사이 벽(문 아닌 칸)");
		CollectionAssert.AreEqual(new[] { 203, 204 }, cover[new Vector2Int(20, 24)], "3↔4 사이 벽");
		CollectionAssert.AreEqual(new[] { 204, 205 }, cover[new Vector2Int(31, 26)], "4↔5 사이 벽");
		CollectionAssert.AreEqual(new[] { 204, 206 }, cover[new Vector2Int(20, 31)], "4↔6 사이 벽");
	}

	[Test]
	public void Cover_OuterWallBelongsToOnlyItsRoom_AndRockBeyondIsUncovered()
	{
		var cover = FogFootprintMath.BuildCover(Floor1, W, H);
		CollectionAssert.AreEqual(new[] { 203 }, cover[new Vector2Int(26, 20)], "3번 방 오른쪽 바깥벽");
		Assert.IsFalse(cover.ContainsKey(new Vector2Int(27, 20)), "벽 바깥 바위는 어느 방에도 안 든다");
		Assert.IsFalse(cover.ContainsKey(new Vector2Int(17, 27)), "4번 방 왼쪽 바위(청크 안이지만 방이 아님)");
		Assert.IsFalse(cover.ContainsKey(new Vector2Int(10, 8)), "1번 방 아래벽 밑 바위");
		Assert.IsFalse(cover.ContainsKey(new Vector2Int(2, 2)), "빈 청크");
	}

	[Test]
	public void Cover_RoomSizeMatchesFootprint_NotChunks()
	{
		// 안개가 덮는 칸 수가 청크 단위(8의 배수)가 아니라 실내+벽 한 겹이다 — 3번 방은 12×8 = 96칸(청크 방식은 128칸이었다).
		var cover = FogFootprintMath.BuildCover(Floor1, W, H);
		int covering203 = cover.Count(kv => kv.Value.Contains(203));
		Assert.AreEqual(12 * 8, covering203);
		Assert.Less(covering203, 16 * 8);
		int covering206 = cover.Count(kv => kv.Value.Contains(206));
		Assert.AreEqual(16 * 16, covering206, "14×14 보스방은 벽 한 겹까지 16×16");
	}

	[Test]
	public void GroupBySet_SplitsOwnTilesFromSharedWallsAndSkipsDoorTiles()
	{
		var cover = FogFootprintMath.BuildCover(Floor1, W, H);
		var doors = new HashSet<Vector2Int> { new Vector2Int(15, 19), new Vector2Int(15, 20) };
		var groups = FogFootprintMath.GroupBySet(cover, doors);

		Assert.IsTrue(groups.ContainsKey("203"));
		Assert.IsTrue(groups.ContainsKey("202,203"));
		CollectionAssert.DoesNotContain(groups["202,203"], new Vector2Int(15, 19), "문 타일은 게이트 안개가 맡는다");
		CollectionAssert.Contains(groups["202,203"], new Vector2Int(15, 21));
		foreach (var kv in groups)
			CollectionAssert.AreEqual(kv.Value.Distinct().ToList(), kv.Value, "한 칸은 한 묶음에만");
	}

	[Test]
	public void SetKey_RoundTrips()
	{
		var ids = new List<int> { 202, 203 };
		Assert.AreEqual("202,203", FogFootprintMath.SetKey(ids));
		CollectionAssert.AreEqual(ids, FogFootprintMath.ParseSetKey("202,203"));
	}
}
#endif
