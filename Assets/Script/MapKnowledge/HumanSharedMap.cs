using System;
using System.Collections.Generic;
using UnityEngine;

// 인류 공용 지도(지도 설계명세서 v0.1 1·5·8장) — 인류가 밖으로 전달받아 종합한 탐사 기록이다. 던전의 실제 상태가 아니라 마지막 보고를 담는다.
// 이 클래스의 읽기 API가 8장 표기 규칙을 강제한다: 플레이어 화면은 여기서 나온 것만 그린다(실제 던전 상태를 직접 읽지 않는다).
//  - 지형은 보고된 타일만, 문 너머는 확인된 만큼만(사례 09)
//  - 몬스터·함정·시설·회수물·코어는 분류 아이콘, 시체·전멸 흔적·인류 측 구조물은 생략(사례 10)
//  - 시체는 화면에는 그리지 않지만 인류의 회수 판단 입력으로 따로 노출한다(HasRecoverableCorpse)
public sealed class HumanSharedMap
{
	public MapFactStore Facts { get; } = new MapFactStore();
	public int Revision => Facts.Revision;

	// 마감된 보고를 사실별 관측 시각 규칙으로 병합한다. 반환: 보이는 내용이 바뀐 항목 수.
	public int ApplyReport(MapReport report) => report == null ? 0 : Facts.MergeFrom(report.Facts);

	// 출정 시점의 공용 지도 — 이후 갱신이 이미 출발한 파티에 소급되지 않도록 불변 사본을 준다(5·11-1장).
	public MapFactStore CreateSnapshot() => Facts.Clone();

	// ─────────────────────────── 8장 표기 ───────────────────────────

	public struct MapIcon
	{
		public string Id;
		public MapObjectCategory Category;
		public string TypeName;   // 식별된 종류(null이면 공통 분류 아이콘만)
		public Vector3Int Tile;
		public MapObjectState State;
	}

	// 화면에 올릴 던전 측 대상(몬스터·함정·시설·회수물·코어). 사라졌거나 파괴·회수된 것은 거둔다(8-1장). 해제된 함정은 남기고 상태만 읽는다.
	public List<MapIcon> GetIcons(int floor)
	{
		var icons = new List<MapIcon>();
		foreach (var kv in Facts.Objects)
		{
			ObjectFactRecord o = kv.Value;
			if (o.Tile.z != floor || MapFactMath.IsGone(o.State) || !IsDrawnCategory(o.Category)) continue;
			icons.Add(new MapIcon { Id = o.Id, Category = o.Category, TypeName = o.TypeName, Tile = o.Tile, State = o.State });
		}
		return icons;
	}

	public static bool IsDrawnCategory(MapObjectCategory c)
		=> c == MapObjectCategory.Monster || c == MapObjectCategory.Trap || c == MapObjectCategory.Facility
		|| c == MapObjectCategory.Loot || c == MapObjectCategory.Core;

	// 인류가 회수 판단에 쓸 수 있는 시체 보고(화면 표기와 무관) — 지도 아이콘이나 방 정보창에 우회로 나타나지 않는다.
	public bool HasRecoverableCorpse(out int count)
	{
		count = 0;
		foreach (var kv in Facts.Objects)
			if (kv.Value.Category == MapObjectCategory.Corpse && !MapFactMath.IsGone(kv.Value.State)) count++;
		return count > 0;
	}

	public struct DoorView
	{
		public string Id;
		public List<Vector3Int> Tiles;
		public bool ConnectionKnown;       // false면 문 앞에서 짧은 선 + 물음표로 끝낸다
		public Vector2Int UnknownDirection; // 연결이 미확인일 때 선이 뻗을 방향(알 수 없으면 zero)
	}

	// 문의 확인된 연결: 통과한 적이 있거나 문 너머 타일이 보고됐으면 연결이 확인된 것이다("문만 보고 건너편을 채우지 않는다", 2장).
	// roomIdAt은 타일이 속한 방 번호(없으면 -1) — 문 줄이 속한 방과 다른 쪽 이웃 타일을 "문 너머"로 본다. 개폐 상태·행동 이력은 지도 기호로 나누지 않는다(8장).
	public List<DoorView> GetDoors(int floor, Func<Vector3Int, int> roomIdAt)
	{
		var doors = new List<DoorView>();
		foreach (var kv in Facts.Doors)
		{
			DoorFactRecord d = kv.Value;
			if (d.Tiles.Count == 0 || d.Tiles[0].z != floor || !(d.Found || d.Opened || d.Passed)) continue;
			doors.Add(BuildDoorView(d, roomIdAt));
		}
		return doors;
	}

	private DoorView BuildDoorView(DoorFactRecord d, Func<Vector3Int, int> roomIdAt)
	{
		var view = new DoorView { Id = d.Id, Tiles = d.Tiles, ConnectionKnown = d.Passed, UnknownDirection = Vector2Int.zero };
		if (d.Passed || roomIdAt == null) { view.ConnectionKnown = true; return view; }

		int ownRoom = roomIdAt(d.Tiles[0]);
		var set = new HashSet<Vector3Int>(d.Tiles);
		Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
		bool anyFarSide = false, anyKnown = false;
		Vector2Int unknownDir = Vector2Int.zero;
		foreach (Vector3Int t in d.Tiles)
		{
			foreach (Vector2Int dir in dirs)
			{
				var n = new Vector3Int(t.x + dir.x, t.y + dir.y, t.z);
				if (set.Contains(n) || roomIdAt(n) == ownRoom) continue;
				anyFarSide = true;
				if (Facts.TryGetTile(n, out TileFactRecord rec) && rec.Terrain != 0) anyKnown = true;
				else unknownDir = dir;
			}
		}
		view.ConnectionKnown = !anyFarSide || anyKnown;
		if (!view.ConnectionKnown) view.UnknownDirection = unknownDir;
		return view;
	}

	public bool TryGetRoomOwner(int floor, int roomId, out FactionType owner)
	{
		if (Facts.Owners.TryGetValue((floor, roomId), out RoomOwnerFactRecord r)) { owner = r.Owner; return true; }
		owner = FactionType.Wild;
		return false; // 소속 미상 — 화면은 중립으로 처리한다
	}

	// 후퇴·휴식 가능한 인류 거점으로 마지막 보고된 방(기초/방어). 앞방·뒷방이 모두 거점으로 보고됐으면 둘 다 들어 있다(사례 10).
	public List<int> GetBaseRooms(int floor)
	{
		var rooms = new List<int>();
		foreach (var kv in Facts.Bases)
			if (kv.Key.floor == floor && kv.Value.Stage != BaseStage.None) rooms.Add(kv.Key.roomId);
		return rooms;
	}

	public bool TryGetBaseStage(int floor, int roomId, out BaseStage stage)
	{
		if (Facts.Bases.TryGetValue((floor, roomId), out RoomBaseFactRecord r)) { stage = r.Stage; return true; }
		stage = BaseStage.None;
		return false;
	}

	public List<StairFactRecord> GetStairs(int floor)
	{
		var list = new List<StairFactRecord>();
		foreach (var kv in Facts.Stairs) if (kv.Key.floor == floor) list.Add(kv.Value);
		return list;
	}

	public List<int> GetReportedFloors() => Facts.GetFloorsWithTiles();
}
