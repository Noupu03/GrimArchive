using System.Collections.Generic;
using UnityEngine;

// 플레이어가 아는 지형(지도 설계명세서 v0.1 9·9-1장) — 방 단위로 "알려짐(한 번 알면 영구)"과 "지금 보임(소유 방 + 아군이 있는 방과 그 인접 방)"을 든다.
// 던전 미니맵이 이 값으로 그리고, 플레이어 소속 몬스터의 길찾기 지형(PlayerKnownTerrainView)도 같은 값을 읽는다. 지도·카메라 조작은 어떤 진영의 탐사 기록도 추가하지 않는다 — 이 클래스는 던전의 실제 상태(소유·아군 위치)만 읽는다.
// 0층은 항상 알려져 있고 항상 보인다(배치할 수 없는 로비 — 9-표1).
public sealed class PlayerKnownTerrain
{
	public static PlayerKnownTerrain Instance { get; private set; }

	// 소유·아군·안개 상태가 크게 바뀌지 않으므로 실시간 이 간격으로만 다시 계산한다(내부 판단).
	public const float RefreshSeconds = 0.5f;

	private readonly Dictionary<int, HashSet<int>> _knownByFloor = new Dictionary<int, HashSet<int>>();
	private readonly Dictionary<int, HashSet<int>> _visibleByFloor = new Dictionary<int, HashSet<int>>();
	private readonly Dictionary<int, Dictionary<int, List<int>>> _adjacencyByFloor = new Dictionary<int, Dictionary<int, List<int>>>();
	private float _nextRefreshAt;
	private bool _adjacencyBuilt;

	// 알려진 방 집합이 늘 때마다 오른다 — 지형 캐시(미니맵 텍스처·몬스터 길찾기 판정 메모)의 서명이다.
	public int KnownRevision { get; private set; }
	// 지금 보이는 방 집합이 바뀔 때마다 오른다 — 미니맵의 밝게/어둡게 표시를 다시 그릴 때 쓴다.
	public int VisibleRevision { get; private set; }

	public PlayerKnownTerrain() { Instance = this; }

	public bool IsRoomKnown(int floor, int roomId)
		=> floor == 0 || (_knownByFloor.TryGetValue(floor, out var set) && set.Contains(roomId));

	public bool IsRoomVisible(int floor, int roomId)
		=> floor == 0 || (_visibleByFloor.TryGetValue(floor, out var set) && set.Contains(roomId));

	// 타일이 알려진 방에 속하는가 — 방이 없는 칸(빈 청크)은 알려지지 않는다.
	public bool IsTileKnown(CreateMap cmap, int floor, Vector2Int tile)
	{
		if (cmap == null) return false;
		int roomId = cmap.GetRoomIdAt(floor, tile);
		return roomId >= 0 && IsRoomKnown(floor, roomId);
	}

	public bool IsTileVisible(CreateMap cmap, int floor, Vector2Int tile)
	{
		if (cmap == null) return false;
		int roomId = cmap.GetRoomIdAt(floor, tile);
		return roomId >= 0 && IsRoomVisible(floor, roomId);
	}

	// GameSession이 매 프레임 부른다(실시간 간격으로 스로틀).
	public void Tick(GameSession session)
	{
		if (session == null || session.cmap?.map.floors == null || session.allRooms == null) return;
		if (Time.unscaledTime < _nextRefreshAt) return;
		_nextRefreshAt = Time.unscaledTime + RefreshSeconds;
		Refresh(session);
	}

	// 즉시 다시 계산(테스트·진입 시 한 번).
	public void Refresh(GameSession session)
	{
		if (session == null || session.cmap?.map.floors == null || session.allRooms == null) return;
		if (!_adjacencyBuilt) BuildAdjacency(session.cmap);

		var ownedByFloor = new Dictionary<int, List<int>>();
		var allyByFloor = new Dictionary<int, List<int>>();
		var fogByFloor = new Dictionary<int, List<int>>();
		foreach (Room room in session.allRooms)
		{
			if (room == null || room.Floor < 0 || room.RoomId < 0) continue;
			if (room.RoomFaction == FactionType.Player) Add(ownedByFloor, room.Floor, room.RoomId);
			if (room.FogRevealed) Add(fogByFloor, room.Floor, room.RoomId);
			if (HasLivingAlly(room)) Add(allyByFloor, room.Floor, room.RoomId);
		}

		for (int floor = 0; floor < session.cmap.map.floors.Length; floor++)
		{
			_adjacencyByFloor.TryGetValue(floor, out var adjacency);
			ownedByFloor.TryGetValue(floor, out var owned);
			allyByFloor.TryGetValue(floor, out var allies);
			fogByFloor.TryGetValue(floor, out var fog);

			HashSet<int> visible = PlayerKnownMath.VisibleRooms(owned, allies, adjacency);
			if (!_visibleByFloor.TryGetValue(floor, out var oldVisible) || !oldVisible.SetEquals(visible))
			{
				_visibleByFloor[floor] = visible;
				VisibleRevision++;
			}
			if (!_knownByFloor.TryGetValue(floor, out var known)) _knownByFloor[floor] = known = new HashSet<int>();
			if (PlayerKnownMath.AddKnown(known, visible, fog)) KnownRevision++;
		}
	}

	private static void Add(Dictionary<int, List<int>> map, int floor, int roomId)
	{
		if (!map.TryGetValue(floor, out var list)) map[floor] = list = new List<int>();
		list.Add(roomId);
	}

	// 살아 있는 플레이어 몬스터가 있는 방 — Room.ContainedUnits는 방에 소속된 모든 유닛이다.
	private static bool HasLivingAlly(Room room)
	{
		var units = room.ContainedUnits;
		for (int i = 0; i < units.Count; i++)
		{
			Unit u = units[i];
			if (u != null && u.hp > 0f && u.IsPlayerMonsterFaction) return true;
		}
		return false;
	}

	private void BuildAdjacency(CreateMap cmap)
	{
		_adjacencyByFloor.Clear();
		for (int f = 0; f < cmap.map.floors.Length; f++)
		{
			var gates = cmap.map.floors[f].gates;
			var pairs = new List<(int, int)>();
			if (gates != null) foreach (Gate g in gates) pairs.Add((g.roomA, g.roomB));
			_adjacencyByFloor[f] = PlayerKnownMath.BuildAdjacency(pairs);
		}
		_adjacencyBuilt = true;
	}

	// 같은 층에서 방 roomId에 문·통로로 직접 연결된 방들(닫힌 문 포함).
	public IReadOnlyList<int> GetNeighbors(int floor, int roomId)
		=> _adjacencyByFloor.TryGetValue(floor, out var adj) && adj.TryGetValue(roomId, out var list) ? list : (IReadOnlyList<int>)System.Array.Empty<int>();
}

// 플레이어 소속 몬스터가 길찾기에 쓰는 "플레이어가 아는 지형"(지도 설계명세서 v0.1 9-1장) — 알려진 방의 실제 벽/바닥을 돌려주고 모르는 방은 미확인(0)이다.
// 신규 생산·배치된 몬스터도 같은 값을 읽는다(개인 탐사 이력을 다시 쌓지 않는다). 야생은 이 지형을 받지 않는다. TerrainRevision은 알려진 방이 늘 때만 오른다.
public sealed class PlayerKnownTerrainView : IKnownTerrain
{
	private readonly PlayerKnownTerrain _known;
	private readonly CreateMap _cmap;

	public PlayerKnownTerrainView(PlayerKnownTerrain known, CreateMap cmap) { _known = known; _cmap = cmap; }

	public int TerrainRevision => _known.KnownRevision;

	public int GetTileTerrain(Vector3Int pos)
	{
		var xy = new Vector2Int(pos.x, pos.y);
		if (!_known.IsTileKnown(_cmap, pos.z, xy)) return 0;
		return _cmap.IsStaticTileWalkable(pos.z, xy) ? 1 : 2;
	}
}
