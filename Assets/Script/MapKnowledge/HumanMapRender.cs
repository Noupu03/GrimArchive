using System;
using System.Collections.Generic;
using UnityEngine;

// 인류 공용 지도 창의 순수 그리기 계산(지도 설계명세서 v0.1 7·8장). 화면은 HumanSharedMap에서 나온 사실만 쓴다 — 실제 던전 상태는 방 소속 번호 같은 "정적 구조"를 묻는 roomIdAt 하나로만 읽는다.
public static class HumanMapRender
{
	// ── 색 ──
	public static readonly Color32 Unreported = new Color32(0, 0, 0, 0);   // 보고되지 않은 칸은 투명 — 창 배경(안개)이 비친다
	public static readonly Color32 FloorColor = new Color32(176, 176, 186, 255);
	public static readonly Color32 WallColor = new Color32(58, 58, 72, 255);
	public static readonly Color32 SafeColor = new Color32(150, 214, 156, 255);       // 탐사 상태 보기: 안전까지 확인한 타일
	public static readonly Color32 TerrainOnlyColor = new Color32(138, 140, 196, 255); // 탐사 상태 보기: 지형만 본 타일

	public static readonly Color32 OwnerPlayer = new Color32(255, 70, 70, 255);   // 방 소속 윤곽 — 코어·점령 v0.2의 방 윤곽 팔레트와 같다(플레이어 빨강·인류 파랑·야생 검정에 가까운 어두운 회색)
	public static readonly Color32 OwnerHuman = new Color32(64, 140, 255, 255);
	public static readonly Color32 OwnerWild = new Color32(24, 24, 30, 255);
	public static readonly Color32 OwnerUnknown = new Color32(128, 128, 136, 255); // 소속 미상은 중립

	public static Color32 OwnerOutlineColor(bool known, FactionType owner)
	{
		if (!known) return OwnerUnknown;
		switch (owner)
		{
			case FactionType.Player: return OwnerPlayer;
			case FactionType.Human: return OwnerHuman;
			default: return OwnerWild;
		}
	}

	// 보고된 타일(지형 사실)이 있는 칸만 칠한다. 방의 가장자리 칸은 마지막 보고된 방 소속 색으로 윤곽을 두른다(소속 미상은 중립).
	// exploration: 탐사 상태 보기 — 지형만 본 타일과 안전까지 확인한 타일을 구분한다. 개인의 의심이나 확인하지 않은 함정은 표시하지 않는다(사실로 올라오지 않는다).
	// roomIdAt: 타일이 속한 방 번호(없으면 -1). pixels는 (floorW × floorH) 배열이고 인덱스는 y * floorW + x다.
	public static void BuildFloorPixels(HumanSharedMap shared, int floor, int floorW, int floorH, Func<Vector3Int, int> roomIdAt, bool exploration, Color32[] pixels)
	{
		if (pixels == null || pixels.Length < floorW * floorH) throw new ArgumentException("pixels");
		for (int i = 0; i < floorW * floorH; i++) pixels[i] = Unreported;

		MapFactStore facts = shared.Facts;
		foreach (var kv in facts.Tiles)
		{
			TileFactRecord t = kv.Value;
			Vector3Int p = kv.Key;
			if (t.Terrain == 0 || p.z != floor || p.x < 0 || p.y < 0 || p.x >= floorW || p.y >= floorH) continue;

			Color32 c;
			if (t.Terrain == 2) c = WallColor;
			else if (!exploration) c = FloorColor;
			else c = t.HasSafety && t.Safe ? SafeColor : TerrainOnlyColor;
			pixels[p.y * floorW + p.x] = c;
		}

		if (roomIdAt == null) return;
		foreach (var kv in facts.Tiles)
		{
			TileFactRecord t = kv.Value;
			Vector3Int p = kv.Key;
			if (t.Terrain != 1 || p.z != floor || p.x < 0 || p.y < 0 || p.x >= floorW || p.y >= floorH) continue;
			int room = roomIdAt(p);
			if (room < 0 || !IsRoomEdge(facts, p, room, roomIdAt)) continue;

			bool known = shared.TryGetRoomOwner(floor, room, out FactionType owner);
			pixels[p.y * floorW + p.x] = OwnerOutlineColor(known, owner);
		}
	}

	// 같은 방의 바닥으로 보고된 이웃이 하나라도 모자라면(방 끝·보고된 범위의 끝) 가장자리 칸이다.
	private static bool IsRoomEdge(MapFactStore facts, Vector3Int p, int room, Func<Vector3Int, int> roomIdAt)
	{
		Vector3Int[] ns = { new Vector3Int(p.x + 1, p.y, p.z), new Vector3Int(p.x - 1, p.y, p.z), new Vector3Int(p.x, p.y + 1, p.z), new Vector3Int(p.x, p.y - 1, p.z) };
		foreach (Vector3Int n in ns)
		{
			if (!facts.TryGetTile(n, out TileFactRecord rec) || rec.Terrain == 0) return true;
			if (roomIdAt(n) != room) return true;
		}
		return false;
	}

	// ── 확대 단계와 묶음(7-표1 휠 확대·축소) ──

	public const float DetailZoomPixelsPerTile = 7f;

	// 작은 배율에서는 공통 분류 아이콘만, 확대하면 보고로 식별된 종류까지 구분한다.
	public static bool ShowsSpecificKinds(float pixelsPerTile) => pixelsPerTile >= DetailZoomPixelsPerTile;

	public struct IconCluster
	{
		public MapObjectCategory Category;
		public Vector2 Center;   // 묶음에 든 아이콘 타일 좌표 평균
		public int Count;        // 기록 건수 — 겹친 아이콘이나 유닛 수가 아니라 보고된 기록 건수다
		public string SingleId;  // 하나뿐일 때 그 기록의 Id(클릭 선택용), 여럿이면 null
		public string TypeName;  // 하나뿐이고 식별됐을 때의 종류
	}

	// 가까운 같은 분류 아이콘을 한 묶음으로 센다. cellTiles <= 0이면 묶지 않는다(확대했을 때).
	public static List<IconCluster> Cluster(IReadOnlyList<HumanSharedMap.MapIcon> icons, float cellTiles)
	{
		var result = new List<IconCluster>();
		if (cellTiles <= 0f)
		{
			foreach (var i in icons)
				result.Add(new IconCluster { Category = i.Category, Center = new Vector2(i.Tile.x + 0.5f, i.Tile.y + 0.5f), Count = 1, SingleId = i.Id, TypeName = i.TypeName });
			return result;
		}

		var cells = new Dictionary<(MapObjectCategory, int, int), List<HumanSharedMap.MapIcon>>();
		foreach (var i in icons)
		{
			var key = (i.Category, Mathf.FloorToInt(i.Tile.x / cellTiles), Mathf.FloorToInt(i.Tile.y / cellTiles));
			if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<HumanSharedMap.MapIcon>();
			list.Add(i);
		}
		foreach (var kv in cells)
		{
			float sx = 0f, sy = 0f;
			foreach (var i in kv.Value) { sx += i.Tile.x + 0.5f; sy += i.Tile.y + 0.5f; }
			int n = kv.Value.Count;
			result.Add(new IconCluster
			{
				Category = kv.Key.Item1,
				Center = new Vector2(sx / n, sy / n),
				Count = n,
				SingleId = n == 1 ? kv.Value[0].Id : null,
				TypeName = n == 1 ? kv.Value[0].TypeName : null,
			});
		}
		return result;
	}

	// 분류 이름(정보창·범례용).
	public static string CategoryLabel(MapObjectCategory c)
	{
		switch (c)
		{
			case MapObjectCategory.Monster: return "몬스터";
			case MapObjectCategory.Trap: return "함정";
			case MapObjectCategory.Facility: return "시설";
			case MapObjectCategory.Loot: return "회수물";
			case MapObjectCategory.Core: return "코어";
			default: return "대상";
		}
	}

	public static string OwnerLabel(bool known, FactionType owner)
	{
		if (!known) return "소속 미상";
		switch (owner)
		{
			case FactionType.Player: return "플레이어";
			case FactionType.Human: return "인류";
			default: return "야생";
		}
	}

	public static string BaseLabel(bool known, BaseStage stage)
	{
		if (!known || stage == BaseStage.None) return "확인된 인류 거점 없음";
		return stage == BaseStage.Defense ? "방어 거점" : "기초 거점";
	}
}
