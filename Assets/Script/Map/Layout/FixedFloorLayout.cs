using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

// 1층 고정 레이아웃(1층관련12.13 방별설계 상세본) — 기획자 방 배치 편집기의 저장 형식(GrimArchive.RoomLayout v1,
// SharedLayout 감싸개 허용)을 그대로 읽는다. 편집기 좌표는 y가 아래로 늘고, 게임 월드는 y가 위로 는다.
// 편집기에 없는 값은 확장 필드(roomSizes·entrance)로 받고, 없으면 문서 값을 쓴다.
[Serializable] public class LayoutSize { public int w, h; }
[Serializable] public class LayoutItem { public string type; public int x, y, dir; public LayoutSize temp; public string faction; }
[Serializable] public class LayoutPreset { public string id; public string name; public LayoutItem[] items; }
[Serializable] public class LayoutRoom { public int id, cx, cy, ox, oy; public string active; public LayoutPreset[] presets; }
[Serializable] public class LayoutDoor { public int a, b; public string side; public int offset; public int width; }
[Serializable] public class LayoutRoomSize { public int id, w, h; }
// 입구 통과선: room 방의 side 벽에서 실내 시작 칸 기준 offset부터 width칸을 연다(깊이 1).
[Serializable] public class LayoutEntrance { public int room; public string side; public int offset; public int width; }
[Serializable]
public class RoomLayoutProject
{
	public string format;
	public int version;
	public string title;
	public LayoutRoom[] rooms;
	public LayoutDoor[] doors;
	public LayoutRoomSize[] roomSizes;
	public LayoutEntrance entrance;
}
[Serializable] internal class SharedLayoutWrapper { public string format; public RoomLayoutProject project; }

// 레이아웃 배치물 하나(월드 좌표). 종류 문자열은 편집기 type 그대로다(toy_guard, obj_clock, trap_book, mark_core ...).
public sealed class LayoutPlacement
{
	public string Type;
	public int LayoutRoom;
	public int RoomId;
	public RectInt Rect;
	public Dir Facing;
	public bool Wild;
}

public sealed class FixedFloorLayoutPlan
{
	public int FloorIndex;
	public string Title;
	public readonly Dictionary<int, int> RoomIdByLayoutRoom = new Dictionary<int, int>();
	public readonly Dictionary<int, RectInt> InteriorByLayoutRoom = new Dictionary<int, RectInt>();
	public readonly List<LayoutPlacement> Placements = new List<LayoutPlacement>();
	// 청크 수 → 방 정원. 레이아웃 capacity에 값이 있는 것만(없으면 FixedFloorLayout.CapacityFor가 기본값을 쓴다).
	public readonly Dictionary<int, int> CapacityByChunks = new Dictionary<int, int>();
	public readonly List<string> Warnings = new List<string>();

	public int LayoutRoomOf(int roomId)
	{
		foreach (var kv in RoomIdByLayoutRoom) if (kv.Value == roomId) return kv.Key;
		return -1;
	}

	public IEnumerable<LayoutPlacement> OfType(string type)
	{
		foreach (var p in Placements) if (p.Type == type) yield return p;
	}
}

public static class FixedFloorLayout
{
	public const int LayoutFloor = 1;
	public const int ChunkSize = 8;
	public const int ChunksX = 7, ChunksY = 7;
	public const int RoomIdBase = 200; // 편집기 방 번호 n → 게임 roomId 200+n(기존 맵 roomId 0~130과 겹치지 않게)

	// 이번 세션에 적용된 1층 레이아웃(없으면 기존 map.json 1층을 그대로 쓴다). GameSession.Initialize가 매번 다시 채운다.
	public static FixedFloorLayoutPlan Current { get; set; }

	public static bool IsLayoutFloor(int floor) => Current != null && Current.FloorIndex == floor;

	// 방별설계 상세본 1-1-표1 실내 크기(편집기 RULES보다 문서가 우선 — 편집기 예시의 2번 12×6·5번 14×6은 옛 값).
	private static readonly Dictionary<int, Vector2Int> DocRoomSizes = new Dictionary<int, Vector2Int>
	{
		{ 1, new Vector2Int(6, 6) }, { 2, new Vector2Int(6, 6) }, { 3, new Vector2Int(10, 6) },
		{ 4, new Vector2Int(12, 6) }, { 5, new Vector2Int(6, 6) }, { 6, new Vector2Int(14, 14) },
	};
	private static readonly Dictionary<int, string> DocRoomNames = new Dictionary<int, string>
	{
		{ 1, "시작방" }, { 2, "생산방" }, { 3, "시체 정제방" }, { 4, "방어방" }, { 5, "선택 유물방" }, { 6, "보스방" },
	};

	// 오브젝트 데이터테이블 1-1-표1 점유 크기(가로×세로, 방향 0 기준). 여기 없는 종류는 편집기 temp, 그것도 없으면 1×1.
	private static readonly Dictionary<string, Vector2Int> DocItemSizes = new Dictionary<string, Vector2Int>
	{
		{ "obj_clock", new Vector2Int(2, 2) }, { "obj_carousel", new Vector2Int(3, 3) }, { "obj_workshop", new Vector2Int(3, 2) },
		{ "obj_popup", new Vector2Int(2, 2) }, { "obj_tower", new Vector2Int(1, 2) }, { "obj_wall", new Vector2Int(1, 1) },
		{ "trap_book", new Vector2Int(1, 2) }, { "trap_box", new Vector2Int(1, 1) }, { "trap_brick", new Vector2Int(1, 1) },
		{ "mark_relic", new Vector2Int(1, 1) }, { "mark_core", new Vector2Int(2, 2) }, { "mark_stairs", new Vector2Int(3, 3) },
		{ "mark_tyranno", new Vector2Int(3, 3) }, { "mark_build", new Vector2Int(2, 2) },
		{ "toy_guard", new Vector2Int(1, 1) }, { "toy_signal", new Vector2Int(1, 1) }, { "toy_nutcracker", new Vector2Int(1, 1) },
		{ "toy_ballerina", new Vector2Int(1, 1) }, { "toy_matryoshka", new Vector2Int(1, 1) }, { "toy_ambulance", new Vector2Int(1, 2) },
		{ "toy_king", new Vector2Int(1, 1) },
	};

	// 방 정원(방별설계 6-표1): 2청크 7명분은 시험값, 1·4청크는 미정 — 미정은 기존 공식(청크 수 × 4)을 자리표시자로 쓴다.
	public static int CapacityFor(int chunkCount, int fallbackPerChunk)
	{
		if (Current != null && Current.CapacityByChunks.TryGetValue(chunkCount, out int v)) return v;
		if (chunkCount == 2) return 7;
		return chunkCount * fallbackPerChunk;
	}

	public static RoomLayoutProject Parse(string json)
	{
		if (string.IsNullOrEmpty(json)) return null;
		var wrapper = JsonUtility.FromJson<SharedLayoutWrapper>(json);
		if (wrapper?.project?.rooms != null && wrapper.project.rooms.Length > 0) return wrapper.project;
		var direct = JsonUtility.FromJson<RoomLayoutProject>(json);
		return direct?.rooms != null && direct.rooms.Length > 0 ? direct : null;
	}

	// "capacity":{"1":5,"2":7,"4":null} — JsonUtility가 사전을 못 읽어 직접 뽑는다. null(미정)은 건너뛴다.
	public static void ParseCapacity(string json, Dictionary<int, int> into)
	{
		if (string.IsNullOrEmpty(json)) return;
		Match block = Regex.Match(json, "\"capacity\"\\s*:\\s*\\{([^}]*)\\}");
		if (!block.Success) return;
		foreach (Match m in Regex.Matches(block.Groups[1].Value, "\"(\\d+)\"\\s*:\\s*(\\d+)"))
			into[int.Parse(m.Groups[1].Value)] = int.Parse(m.Groups[2].Value);
	}

	public static Vector2Int RoomSize(RoomLayoutProject p, int id)
	{
		if (p.roomSizes != null)
			foreach (var s in p.roomSizes) if (s.id == id && s.w > 0 && s.h > 0) return new Vector2Int(s.w, s.h);
		return DocRoomSizes.TryGetValue(id, out var v) ? v : new Vector2Int(6, 6);
	}

	public static Vector2Int ItemBaseSize(LayoutItem it)
	{
		if (DocItemSizes.TryGetValue(it.type ?? "", out var doc)) return doc;
		if (it.temp != null && it.temp.w > 0 && it.temp.h > 0) return new Vector2Int(it.temp.w, it.temp.h);
		return Vector2Int.one;
	}

	public static bool IsUnitType(string type) => type != null && type.StartsWith("toy_");

	// 편집기 dir(0=북 1=동 2=남 3=서) → 게임 방향(y 위로 증가라 북=UP).
	public static Dir ToDir(int dir) => (dir & 3) switch { 0 => Dir.UP, 1 => Dir.RIGHT, 2 => Dir.DOWN, _ => Dir.LEFT };

	private static RoomRole RoleOf(int id) => id switch
	{
		1 => RoomRole.StartRoom,
		5 => RoomRole.SubPurposeRoom,
		6 => RoomRole.BossRoom,
		_ => RoomRole.NormalRoom,
	};

	// 편집기 y(아래로 증가) → 월드 y. 사각형은 (편집기 위쪽 행, 높이)를 받아 월드 좌하단을 돌려준다.
	private const int WorldH = ChunksY * ChunkSize;
	private static int FlipY(int yDown) => WorldH - 1 - yDown;
	private static RectInt FlipRect(int x, int yDownTop, int w, int h) => new RectInt(x, WorldH - (yDownTop + h), w, h);

	private struct EditorRect { public int x, y, w, h; }
	private static EditorRect Envelope(LayoutRoom r, Vector2Int size)
		=> new EditorRect { x = r.cx * ChunkSize, y = r.cy * ChunkSize, w = Mathf.CeilToInt(size.x / (float)ChunkSize) * ChunkSize, h = Mathf.CeilToInt(size.y / (float)ChunkSize) * ChunkSize };
	private static EditorRect Inside(LayoutRoom r, Vector2Int size)
	{
		var e = Envelope(r, size);
		return new EditorRect { x = e.x + r.ox, y = e.y + r.oy, w = size.x, h = size.y };
	}

	// 고정 레이아웃으로 층 하나를 새로 짓는다. template은 덮어쓸 기존 층(설정·계단 개방 플래그를 이어받는다).
	public static Floor Build(RoomLayoutProject p, int floorIndex, Floor template, FixedFloorLayoutPlan plan)
	{
		FloorConfig cfg = template.config;
		cfg.chunkSize = ChunkSize;
		cfg.width = ChunksX;
		cfg.height = ChunksY;
		cfg.totalRoomCount = p.rooms.Length;

		var floor = new Floor
		{
			config = cfg,
			chunks = new Chunks[ChunksX, ChunksY],
			gates = new List<Gate>(),
			stairBlocks = new List<StairBlock>(),
		};
		for (int x = 0; x < ChunksX; x++)
			for (int y = 0; y < ChunksY; y++)
			{
				var c = new Chunks
				{
					chunk = new Tile[ChunkSize, ChunkSize],
					roomId = -1, roomName = string.Empty, roomRole = RoomRole.None, floorId = floorIndex,
					occupationState = OccupationState.Neutral, stairTargetFloor = -1, allowMaxFootprint = 1,
				};
				for (int tx = 0; tx < ChunkSize; tx++)
					for (int ty = 0; ty < ChunkSize; ty++) c.chunk[tx, ty] = TileFactory.Wall();
				floor.chunks[x, y] = c;
			}

		// 기존 1층의 0층 계단 개방·인류 전용 플래그를 이어받는다(입구는 처음부터 열려 있다).
		bool entranceOpen = true, entranceHumanOnly = false;
		if (template.chunks != null)
			foreach (var c in template.chunks)
				if (c.stairTargetFloor == 0) { entranceOpen = c.stairIsOpen; entranceHumanOnly = c.stairHumanOnly; }

		var roomsById = new Dictionary<int, LayoutRoom>();
		foreach (var r in p.rooms)
		{
			if (r == null) continue;
			roomsById[r.id] = r;
			Vector2Int size = RoomSize(p, r.id);
			var env = Envelope(r, size);
			int roomId = RoomIdBase + r.id;
			plan.RoomIdByLayoutRoom[r.id] = roomId;
			string name = DocRoomNames.TryGetValue(r.id, out var n) ? n : $"{r.id}번 방";

			for (int ex = env.x; ex < env.x + env.w; ex += ChunkSize)
				for (int ey = env.y; ey < env.y + env.h; ey += ChunkSize)
				{
					int cx = ex / ChunkSize, cy = FlipY(ey) / ChunkSize;
					if (cx < 0 || cx >= ChunksX || cy < 0 || cy >= ChunksY) { plan.Warnings.Add($"{r.id}번 방 청크가 층 밖입니다."); continue; }
					Chunks c = floor.chunks[cx, cy];
					if (c.roomId >= 0) plan.Warnings.Add($"{r.id}번 방 청크({cx},{cy})가 {c.roomId - RoomIdBase}번 방과 겹칩니다.");
					c.roomId = roomId;
					c.roomName = name;
					c.roomRole = RoleOf(r.id);
					c.occupationState = r.id == 1 ? OccupationState.PlayerControlled : OccupationState.Neutral;
					c.allowMaxFootprint = 3;
					floor.chunks[cx, cy] = c;
				}

			var ins = Inside(r, size);
			RectInt world = FlipRect(ins.x, ins.y, ins.w, ins.h);
			plan.InteriorByLayoutRoom[r.id] = world;
			for (int x = world.xMin; x < world.xMax; x++)
				for (int y = world.yMin; y < world.yMax; y++)
				{
					Tile t = TileFactory.Floor();
					if (r.id == 1) t.understand = 100; // 시작방은 처음부터 아는 방(기존 map.json 1층 시작방과 같음)
					SetTile(ref floor, x, y, t);
				}
		}

		if (p.doors != null)
			foreach (var d in p.doors)
				if (d != null && roomsById.TryGetValue(d.a, out var ra) && roomsById.TryGetValue(d.b, out var rb))
					AddDoor(p, ref floor, ra, rb, d, plan);

		AddEntrance(p, ref floor, roomsById, entranceOpen, entranceHumanOnly, plan);

		foreach (var r in p.rooms)
		{
			if (r == null) continue;
			LayoutPreset preset = ActivePreset(r);
			if (preset?.items == null) continue;
			var ins = Inside(r, RoomSize(p, r.id));
			foreach (var it in preset.items)
			{
				if (it == null || string.IsNullOrEmpty(it.type)) continue;
				Vector2Int baseSize = ItemBaseSize(it);
				bool rotate = !IsUnitType(it.type) && (it.dir & 1) == 1; // 유닛 몸체는 회전하지 않는다(구급차 1×2 고정)
				int w = rotate ? baseSize.y : baseSize.x, h = rotate ? baseSize.x : baseSize.y;
				int ix = Mathf.Clamp(it.x, 0, Mathf.Max(0, ins.w - w)), iy = Mathf.Clamp(it.y, 0, Mathf.Max(0, ins.h - h));
				if (ix != it.x || iy != it.y) plan.Warnings.Add($"{r.id}번 방 {it.type}({it.x},{it.y})이 실내를 벗어나 안쪽으로 당겼습니다.");
				var placement = new LayoutPlacement
				{
					Type = it.type,
					LayoutRoom = r.id,
					RoomId = RoomIdBase + r.id,
					Rect = FlipRect(ins.x + ix, ins.y + iy, w, h),
					Facing = ToDir(it.dir),
					Wild = IsUnitType(it.type) && it.faction != "player",
				};
				plan.Placements.Add(placement);
				if (it.type == "mark_stairs") AddDownStairs(ref floor, placement, plan);
			}
		}
		return floor;
	}

	private static LayoutPreset ActivePreset(LayoutRoom r)
	{
		if (r.presets == null || r.presets.Length == 0) return null;
		foreach (var ps in r.presets) if (ps != null && ps.id == r.active) return ps;
		return r.presets[0];
	}

	private static void AddDoor(RoomLayoutProject p, ref Floor floor, LayoutRoom ra, LayoutRoom rb, LayoutDoor d, FixedFloorLayoutPlan plan)
	{
		var a = Inside(ra, RoomSize(p, ra.id));
		var b = Inside(rb, RoomSize(p, rb.id));
		var ea = Envelope(ra, RoomSize(p, ra.id));
		string side = (d.side ?? "N").ToUpperInvariant();
		bool northSouth = side == "N" || side == "S";
		int e1, e2;
		switch (side)
		{
			case "N": e1 = b.y + b.h; e2 = a.y; break;
			case "S": e1 = a.y + a.h; e2 = b.y; break;
			case "E": e1 = a.x + a.w; e2 = b.x; break;
			default: e1 = b.x + b.w; e2 = a.x; break;
		}
		if (e2 - e1 != 1) plan.Warnings.Add($"{ra.id}↔{rb.id}번 문: 두 실내 사이가 {e2 - e1}칸입니다(1칸이어야 함).");
		int width = Mathf.Max(1, d.width);
		int start = (northSouth ? ea.x : ea.y) + d.offset;

		// 문 줄은 b 쪽 첫 벽 칸(e1)이다. 실내 간격이 1칸보다 넓으면 나머지 칸은 바닥으로만 뚫는다.
		for (int n = e1; n < Mathf.Max(e1 + 1, e2); n++)
			for (int i = 0; i < width; i++)
			{
				int ex = northSouth ? start + i : n, eyDown = northSouth ? n : start + i;
				SetTile(ref floor, ex, FlipY(eyDown), TileFactory.Floor());
			}

		var gate = new Gate { roomA = RoomIdBase + ra.id, roomB = RoomIdBase + rb.id, width = width, fixedTiles = true };
		if (northSouth)
		{
			gate.isHorizontal = false; // 위아래로 맞닿음 — 문 칸은 x로 늘어선다
			gate.doorX = start;
			gate.doorY = FlipY(e1);
		}
		else
		{
			gate.isHorizontal = true;  // 좌우로 맞닿음 — 문 칸은 y로 늘어선다
			gate.doorX = e1;
			gate.doorY = FlipY(start + width - 1);
		}
		Vector2Int aSide = ChunkOf(northSouth ? new Vector2Int(start, FlipY(side == "N" ? a.y : a.y + a.h - 1)) : new Vector2Int(side == "E" ? a.x + a.w - 1 : a.x, FlipY(start)));
		Vector2Int bSide = ChunkOf(northSouth ? new Vector2Int(start, FlipY(side == "N" ? b.y + b.h - 1 : b.y)) : new Vector2Int(side == "E" ? b.x : b.x + b.w - 1, FlipY(start)));
		gate.chunkAX = aSide.x; gate.chunkAY = aSide.y;
		gate.chunkBX = bSide.x; gate.chunkBY = bSide.y;
		floor.gates.Add(gate);
	}

	private static void AddEntrance(RoomLayoutProject p, ref Floor floor, Dictionary<int, LayoutRoom> rooms, bool open, bool humanOnly, FixedFloorLayoutPlan plan)
	{
		LayoutEntrance e = p.entrance;
		if (e == null || e.width <= 0)
			e = new LayoutEntrance { room = 1, side = "W", offset = 0, width = 5 }; // 오브젝트 데이터테이블 1-1: 1번 방 왼쪽 벽 다섯 칸
		if (!rooms.TryGetValue(e.room, out var r)) { plan.Warnings.Add($"입구 방 {e.room}번이 없습니다."); return; }
		var ins = Inside(r, RoomSize(p, r.id));
		string side = (e.side ?? "W").ToUpperInvariant();
		bool northSouth = side == "N" || side == "S";
		int len = northSouth ? ins.w : ins.h;
		int width = Mathf.Clamp(e.width, 1, len);
		int off = Mathf.Clamp(e.offset, 0, len - width);
		int wallLine = side switch { "N" => ins.y - 1, "S" => ins.y + ins.h, "E" => ins.x + ins.w, _ => ins.x - 1 };

		RectInt block = northSouth
			? FlipRect(ins.x + off, wallLine, width, 1)
			: FlipRect(wallLine, ins.y + off, 1, width);
		for (int x = block.xMin; x < block.xMax; x++)
			for (int y = block.yMin; y < block.yMax; y++) SetTile(ref floor, x, y, TileFactory.Stair());
		floor.stairBlocks.Add(new StairBlock { targetFloor = 0, x = block.x, y = block.y, w = block.width, h = block.height });
		MarkStairChunk(ref floor, block.position, 0, open, humanOnly);
	}

	private static void AddDownStairs(ref Floor floor, LayoutPlacement s, FixedFloorLayoutPlan plan)
	{
		int target = plan.FloorIndex + 1;
		for (int x = s.Rect.xMin; x < s.Rect.xMax; x++)
			for (int y = s.Rect.yMin; y < s.Rect.yMax; y++) SetTile(ref floor, x, y, TileFactory.Stair());
		floor.stairBlocks.Add(new StairBlock { targetFloor = target, x = s.Rect.x, y = s.Rect.y, w = s.Rect.width, h = s.Rect.height });
		MarkStairChunk(ref floor, s.Rect.position, target, open: false, humanOnly: false); // 코어 완전 활성화 뒤 열린다
	}

	private static void MarkStairChunk(ref Floor floor, Vector2Int tile, int target, bool open, bool humanOnly)
	{
		Vector2Int c = ChunkOf(tile);
		if (c.x < 0 || c.x >= ChunksX || c.y < 0 || c.y >= ChunksY) return;
		Chunks ch = floor.chunks[c.x, c.y];
		ch.stairTargetFloor = target;
		ch.stairIsOpen = open;
		ch.stairHumanOnly = humanOnly;
		floor.chunks[c.x, c.y] = ch;
	}

	private static Vector2Int ChunkOf(Vector2Int tile) => new Vector2Int(Mathf.FloorToInt(tile.x / (float)ChunkSize), Mathf.FloorToInt(tile.y / (float)ChunkSize));

	private static void SetTile(ref Floor floor, int x, int y, Tile t)
	{
		if (x < 0 || y < 0) return;
		int cx = x / ChunkSize, cy = y / ChunkSize;
		if (cx >= ChunksX || cy >= ChunksY) return;
		floor.chunks[cx, cy].chunk[x - cx * ChunkSize, y - cy * ChunkSize] = t;
	}
}
