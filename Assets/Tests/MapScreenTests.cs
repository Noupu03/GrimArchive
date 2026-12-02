#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 지도 설계명세서 v0.1(2026.12.02) 9·9-1장 + 사례 11(미니맵과 안개) — 플레이어가 아는 방(소유·아군·인접)과 미니맵 좌표 환산, 유닛 점 표시 판정. 순수 계산만 쓰므로 세션 없이 돈다.
// ========================================================================

public class MapScreenTests
{
	static Dictionary<int, List<int>> Chain() // 방 1 - 2 - 3, 방 4는 따로 떨어져 있다(문·통로로 연결 안 됨)
		=> PlayerKnownMath.BuildAdjacency(new[] { (1, 2), (2, 3) });

	[Test]
	public void Adjacency_IsSymmetric_AndIgnoresSelfAndInvalidLinks()
	{
		var adj = PlayerKnownMath.BuildAdjacency(new[] { (1, 2), (2, 2), (-1, 3), (1, 2) });
		CollectionAssert.AreEquivalent(new[] { 2 }, adj[1]);
		CollectionAssert.AreEquivalent(new[] { 1 }, adj[2]);
		Assert.IsFalse(adj.ContainsKey(3));
	}

	[Test]
	public void VisibleRooms_AreOwnedPlusAllyRoomsPlusTheirNeighbors()
	{
		var visible = PlayerKnownMath.VisibleRooms(new[] { 4 }, new[] { 2 }, Chain());
		CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, visible, "소유 방 전체와 아군이 있는 방 + 직접 연결된 인접 방");
	}

	[Test]
	public void VisibleRooms_AllyAtTheEnd_DoesNotRevealTwoHopsAway()
	{
		var visible = PlayerKnownMath.VisibleRooms(new int[0], new[] { 1 }, Chain());
		CollectionAssert.AreEquivalent(new[] { 1, 2 }, visible, "인접은 직접 연결된 방까지만 — 비인접 방은 원격으로 알지 못한다");
	}

	[Test]
	public void KnownRooms_StayKnownAfterNoLongerVisible_NeverSeenRoomsStayFogged()
	{
		var known = new HashSet<int>();
		Assert.IsTrue(PlayerKnownMath.AddKnown(known, PlayerKnownMath.VisibleRooms(new int[0], new[] { 2 }, Chain()), null));
		var later = PlayerKnownMath.VisibleRooms(new int[0], new int[0], Chain()); // 아군이 떠났다 — 지금 보이는 방 없음
		Assert.AreEqual(0, later.Count);
		Assert.IsFalse(PlayerKnownMath.AddKnown(known, later, null), "새로 아는 방이 없다");
		CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, known, "기존에 알았으나 현재 보이지 않는 곳은 어둡게 남는다");
		Assert.IsFalse(known.Contains(4), "한 번도 알지 못한 방은 안개로 남는다");
	}

	[Test]
	public void KnownRooms_IncludeFogRevealedRooms()
	{
		var known = new HashSet<int>();
		PlayerKnownMath.AddKnown(known, new int[0], new[] { 7 });
		Assert.IsTrue(known.Contains(7), "시작방·점령·진입으로 이미 안개가 걷힌 방은 알려진 방이다");
	}

	[Test]
	public void FloorZero_IsAlwaysKnownAndVisible()
	{
		var terrain = new PlayerKnownTerrain();
		Assert.IsTrue(terrain.IsRoomKnown(0, 99));
		Assert.IsTrue(terrain.IsRoomVisible(0, 99));
		Assert.IsFalse(terrain.IsRoomKnown(1, 99));
	}

	// ── 사례 11: 숨은 적은 인접 방 지형은 알아도 점이 생기지 않는다 ──
	[TestCase(false, true, 60f, false, false)]  // 은신 60, 아군 미인지 → 안 보임
	[TestCase(false, true, 60f, true, true)]    // 은신 60이어도 아군이 직접 인지하면 보임
	[TestCase(false, true, 49f, false, true)]   // 은신 49는 제외 기준 미달 → 보임
	[TestCase(false, true, 50f, false, false)]  // 은신 50은 제외(코어 점령 v0.2 5장 초기 검증값)
	[TestCase(false, false, 0f, true, false)]   // 지금 보이지 않는 방의 유닛은 점이 없다
	[TestCase(true, false, 80f, false, true)]   // 플레이어 소속 유닛은 항상
	public void UnitDot_Rules(bool isPlayerUnit, bool roomVisible, float stealth, bool spotted, bool expected)
		=> Assert.AreEqual(expected, MinimapMath.IsUnitShown(isPlayerUnit, roomVisible, stealth, spotted));

	[Test]
	public void FitSize_KeepsAspect_AndPointTileRoundTrip()
	{
		Vector2 size = MinimapMath.FitSize(100, 50, 200f);
		Assert.AreEqual(200f, size.x, 0.001f);
		Assert.AreEqual(100f, size.y, 0.001f);

		// 왼쪽 위(0,0)가 맵의 (0, 마지막 줄), 오른쪽 아래가 (마지막 칸, 0)
		Assert.AreEqual(new Vector2Int(0, 49), MinimapMath.PointToTile(new Vector2(0f, 0f), size, 100, 50));
		Assert.AreEqual(new Vector2Int(99, 0), MinimapMath.PointToTile(new Vector2(200f, 100f), size, 100, 50));
		Assert.AreEqual(new Vector2Int(50, 25), MinimapMath.PointToTile(new Vector2(100f, 50f), size, 100, 50));

		Vector2 p = MinimapMath.TileToPoint(new Vector2(50.5f, 25.5f), size, 100, 50);
		Assert.AreEqual(new Vector2Int(50, 25), MinimapMath.PointToTile(p, size, 100, 50), "타일 → 점 → 타일 왕복");
	}

	[Test]
	public void PointToTile_ClampsOutsideTheRect()
	{
		Vector2 size = new Vector2(100f, 100f);
		Assert.AreEqual(new Vector2Int(0, 9), MinimapMath.PointToTile(new Vector2(-20f, -5f), size, 10, 10), "사각형 밖으로 끌어도 범위 안의 타일");
		Assert.AreEqual(new Vector2Int(9, 0), MinimapMath.PointToTile(new Vector2(999f, 999f), size, 10, 10));
	}

	// ── 8장 공용 지도 표기: 보고된 타일만, 방 소속 윤곽, 탐사 상태 보기 ──
	static HumanSharedMap SharedWithRoom()
	{
		var shared = new HumanSharedMap();
		// 방 7: (2,2)~(4,4) 바닥 3×3이 보고됐고, 방 8의 타일(5,3)도 한 칸 보고됐다. 다른 층 타일은 그리지 않는다.
		for (int x = 2; x <= 4; x++)
			for (int y = 2; y <= 4; y++)
				shared.Facts.ApplyTerrain(new Vector3Int(x, y, 1), 1, 10f, InfoType.DirectWitness);
		shared.Facts.ApplySafety(new Vector3Int(3, 3, 1), true, 10f, InfoType.DirectWitness);
		shared.Facts.ApplyTerrain(new Vector3Int(1, 3, 1), 2, 10f, InfoType.DirectWitness);   // 벽
		shared.Facts.ApplyTerrain(new Vector3Int(3, 3, 2), 1, 10f, InfoType.DirectWitness);   // 다른 층
		return shared;
	}

	static int RoomAt(Vector3Int t) => t.x <= 4 ? 7 : 8;

	[Test]
	public void Render_OnlyReportedTilesArePainted_OtherFloorsAndUnreportedStayTransparent()
	{
		var shared = SharedWithRoom();
		var px = new Color32[10 * 10];
		HumanMapRender.BuildFloorPixels(shared, 1, 10, 10, RoomAt, false, px);

		Assert.AreEqual(HumanMapRender.Unreported, px[8 * 10 + 8], "보고되지 않은 칸은 투명(안개)");
		Assert.AreEqual(HumanMapRender.WallColor, px[3 * 10 + 1], "보고된 벽");
		Assert.AreEqual(HumanMapRender.FloorColor, px[3 * 10 + 3], "방 한가운데 바닥은 윤곽이 아니라 지형 색");
		Assert.AreEqual(HumanMapRender.Unreported, px[5 * 10 + 3], "보고된 범위 밖(방 안쪽이라도 보고가 없으면)은 칠하지 않는다 — 건너편·주변 길을 새로 그리지 않는다");
	}

	[Test]
	public void Render_RoomEdgeUsesLastReportedOwnerColor_UnknownOwnerIsNeutral()
	{
		var shared = SharedWithRoom();
		var px = new Color32[10 * 10];
		HumanMapRender.BuildFloorPixels(shared, 1, 10, 10, RoomAt, false, px);
		Assert.AreEqual(HumanMapRender.OwnerUnknown, px[2 * 10 + 2], "소속 미상은 중립으로 처리한다");

		shared.Facts.ApplyRoomOwner(new RoomOwnerFactRecord { Floor = 1, RoomId = 7, Owner = FactionType.Human, ObservedAt = 20f, Source = InfoType.DirectWitness });
		HumanMapRender.BuildFloorPixels(shared, 1, 10, 10, RoomAt, false, px);
		Assert.AreEqual(HumanMapRender.OwnerHuman, px[2 * 10 + 2], "마지막 보고의 방 소속을 윤곽으로");
		Assert.AreEqual(HumanMapRender.FloorColor, px[3 * 10 + 3], "안쪽 칸은 그대로");
	}

	[Test]
	public void Render_ExplorationStatus_SeparatesTerrainOnlyFromSafetyConfirmed_OffByDefault()
	{
		var shared = SharedWithRoom();
		var px = new Color32[10 * 10];
		HumanMapRender.BuildFloorPixels(shared, 1, 10, 10, null, true, px);
		Assert.AreEqual(HumanMapRender.SafeColor, px[3 * 10 + 3], "안전까지 확인한 타일");
		Assert.AreEqual(HumanMapRender.TerrainOnlyColor, px[2 * 10 + 3], "지형만 본 타일");

		HumanMapRender.BuildFloorPixels(shared, 1, 10, 10, null, false, px);
		Assert.AreEqual(HumanMapRender.FloorColor, px[3 * 10 + 3], "기본(꺼짐)에서는 구분하지 않는다");
	}

	[Test]
	public void Render_UnconfirmedTrapAndSuspicionNeverAppear()
	{
		var shared = SharedWithRoom();
		// 개인 의심·확인하지 않은 함정은 사실로 올라오지 않으므로 공용 지도에는 아이콘도 위험 표시도 없다.
		Assert.AreEqual(0, shared.GetIcons(1).Count);
		var px = new Color32[10 * 10];
		HumanMapRender.BuildFloorPixels(shared, 1, 10, 10, null, true, px);
		foreach (var c in px) Assert.AreNotEqual(new Color32(255, 70, 70, 255), c);
	}

	// ── 7-표1 휠 확대·축소: 작은 배율은 공통 분류, 확대하면 종류까지. 묶음의 수는 기록 건수 ──
	[Test]
	public void Zoom_SmallScaleUsesCommonCategories_ZoomedInShowsSpecificKinds()
	{
		Assert.IsFalse(HumanMapRender.ShowsSpecificKinds(4f));
		Assert.IsTrue(HumanMapRender.ShowsSpecificKinds(HumanMapRender.DetailZoomPixelsPerTile));
	}

	[Test]
	public void Cluster_CountIsTheNumberOfRecords_AndZoomedInShowsEachOne()
	{
		var icons = new List<HumanSharedMap.MapIcon>
		{
			new HumanSharedMap.MapIcon { Id = "a", Category = MapObjectCategory.Monster, Tile = new Vector3Int(10, 10, 1), TypeName = "고블린" },
			new HumanSharedMap.MapIcon { Id = "b", Category = MapObjectCategory.Monster, Tile = new Vector3Int(11, 10, 1) },
			new HumanSharedMap.MapIcon { Id = "c", Category = MapObjectCategory.Monster, Tile = new Vector3Int(11, 11, 1) },
			new HumanSharedMap.MapIcon { Id = "d", Category = MapObjectCategory.Trap, Tile = new Vector3Int(10, 11, 1) },
		};
		var clusters = HumanMapRender.Cluster(icons, 8f);
		Assert.AreEqual(2, clusters.Count, "같은 분류끼리만 묶는다");
		var monsters = clusters.Find(c => c.Category == MapObjectCategory.Monster);
		Assert.AreEqual(3, monsters.Count, "여러 기록을 묶어 표시하는 수는 기록 건수");
		Assert.IsNull(monsters.SingleId);
		Assert.AreEqual(1, clusters.Find(c => c.Category == MapObjectCategory.Trap).Count);

		Assert.AreEqual(4, HumanMapRender.Cluster(icons, 0f).Count, "확대하면 묶지 않고 기록마다 보여 준다");
	}

	[Test]
	public void InfoLabels_NeverMentionReportersWeightsOrTimes()
	{
		Assert.AreEqual("소속 미상", HumanMapRender.OwnerLabel(false, FactionType.Player));
		Assert.AreEqual("플레이어", HumanMapRender.OwnerLabel(true, FactionType.Player));
		Assert.AreEqual("확인된 인류 거점 없음", HumanMapRender.BaseLabel(false, BaseStage.Defense));
		Assert.AreEqual("기초 거점", HumanMapRender.BaseLabel(true, BaseStage.Basic));
		Assert.AreEqual("방어 거점", HumanMapRender.BaseLabel(true, BaseStage.Defense));
	}

	// ── 사례 13: 연구와 보고 0건 — 인류 화면과 지도 열람은 별개 연구이고 지도 열람은 인류 화면 연구를 선행으로 한다 ──
	[Test]
	public void Case13_MapViewIsASeparateResearchAfterTheHumanIntelResearch()
	{
		var ledger = new GlobalResearchLedger();
		foreach (var def in GlobalResearchLedger.CreateDefaultPrototypeCatalog()) ledger.RegisterDefinition(def);
		var intel = ledger.GetDefinition("res_human_intel_basic");
		var map = ledger.GetDefinition("res_human_map_view");
		Assert.IsNotNull(map, "인류 지도 열람 연구가 카탈로그에 있다");
		CollectionAssert.Contains(map.PrerequisiteIds, "res_human_intel_basic");

		Assert.IsFalse(ledger.IsHumanIntelUnlocked);
		Assert.IsFalse(ledger.IsHumanMapViewUnlocked);
		ledger.MarkCompleted(intel);
		Assert.IsTrue(ledger.IsHumanIntelUnlocked, "인류 화면 해금");
		Assert.IsFalse(ledger.IsHumanMapViewUnlocked, "공용 지도는 별도 연구를 마쳐야 연다");
		ledger.MarkCompleted(map);
		Assert.IsTrue(ledger.IsHumanMapViewUnlocked);
	}
}
#endif
