// ============================================================================
// CreateMap.RuntimeAPI.cs — 게임 플레이 중 맵 상태를 변경·조회하는 공개 메서드 모음(점령/후퇴/전초기지,
// 계단, 통행 판정, 층간 경로 탐색, 직렬화).
// ============================================================================
using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

public partial class CreateMap
{
    // ── 편의 접근: 현재 보고 있는 Floor 반환 ──
    public Floor GetCurrentFloor()
    {
        if (map.floors == null || currentFloorIndex < 0 || currentFloorIndex >= map.floors.Length)
            return default;
        return map.floors[currentFloorIndex];
    }

    // ── 맵 직렬화 (저장/로드) ──

    public string SerializeMap()
    {
        return MapSerializer.ToJson(map, true);
    }

    // MapSaveModel(DataManager.GetModel<T>() 경유)처럼 이미 변환된 Map을 JSON 왕복 없이 바로 적용할 때 사용.
    public void ApplyMap(Map newMap)
    {
        map = newMap;
        if (map.floors != null && map.floors.Length > 0)
        {
            floorConfigs = new FloorConfig[map.floors.Length];
            for (int f = 0; f < map.floors.Length; f++)
                floorConfigs[f] = map.floors[f].config;
        }
        roomFloorTileCountCache.Clear();
    }

    // 층 하나를 통째로 바꾼 뒤(FixedFloorLayoutLoader) 층 설정 사본과 방 캐시를 다시 맞춘다.
    public void ClearRoomCaches()
    {
        if (map.floors != null && floorConfigs != null && floorConfigs.Length == map.floors.Length)
            for (int f = 0; f < map.floors.Length; f++) floorConfigs[f] = map.floors[f].config;
        roomFloorTileCountCache.Clear();
    }

    // 방 하나의 전체 바닥 타일 수(벽 제외) — PersonalMapKnowledge의 탐사완료 판정용 ground-truth.
    // 청크 안에도 벽 타일이 섞여 청크 개수만으론 부정확해 타일 단위로 센다.
    public int GetRoomFloorTileCount(int floorIndex, int roomId)
    {
        var key = (floorIndex, roomId);
        if (roomFloorTileCountCache.TryGetValue(key, out int cached)) return cached;
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length || roomId < 0) return 0;

        Floor floor = map.floors[floorIndex];
        if (floor.chunks == null) return 0;

        int count = 0;
        int w = floor.config.width, h = floor.config.height, cs = floor.config.chunkSize;
        for (int cx = 0; cx < w; cx++)
        {
            for (int cy = 0; cy < h; cy++)
            {
                Chunks c = floor.chunks[cx, cy];
                if (c.roomId != roomId || c.chunk == null) continue;

                for (int tx = 0; tx < cs; tx++)
                    for (int ty = 0; ty < cs; ty++)
                        if (c.chunk[tx, ty].name != "Wall") count++;
            }
        }

        roomFloorTileCountCache[key] = count;
        return count;
    }

    public void DeserializeMap(string json)
    {
        ApplyMap(MapSerializer.FromJson(json));
        LogHelper.Log(LogHelper.GAME, $"CreateMap: 맵 역직렬화 완료. Floors: {(map.floors != null ? map.floors.Length : 0)}");
    }

    public void SaveMapToFile(string filePath)
    {
        string json = SerializeMap();
        System.IO.File.WriteAllText(filePath, json, System.Text.Encoding.UTF8);
        LogHelper.Log(LogHelper.GAME, $"CreateMap: 맵 저장 완료 → {filePath} ({json.Length} bytes)");
    }

    public void LoadMapFromFile(string filePath)
    {
        if (!System.IO.File.Exists(filePath))
        {
            LogHelper.Error(LogHelper.GAME, $"CreateMap: 파일을 찾을 수 없습니다 — {filePath}");
            return;
        }

        string json = System.IO.File.ReadAllText(filePath, System.Text.Encoding.UTF8);
        DeserializeMap(json);
        LogHelper.Log(LogHelper.GAME, $"CreateMap: 맵 로드 완료 ← {filePath}");
    }

    // ── 런타임: 점령/후퇴 API ──

    public void ConquerRoom(int floorIndex, int roomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return;
        ref Floor floor = ref map.floors[floorIndex];

        SetChunksOccupation(ref floor, roomId, OccupationState.PlayerControlled);

        LogHelper.Log(LogHelper.GAME, $"CreateMap: F{floorIndex} roomId={roomId} 점령 완료.");
    }

    public void RetreatFromRoom(int floorIndex, int roomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return;
        ref Floor floor = ref map.floors[floorIndex];

        int w = floor.config.width;
        int h = floor.config.height;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (floor.chunks[x, y].roomId == roomId && floor.chunks[x, y].roomRole == RoomRole.StartRoom)
                {
                    LogHelper.Warning(LogHelper.GAME, $"CreateMap: F{floorIndex} roomId={roomId} — 시작방은 후퇴할 수 없습니다.");
                    return;
                }

        bool isControlled = false;
        for (int x = 0; x < w && !isControlled; x++)
            for (int y = 0; y < h && !isControlled; y++)
                if (floor.chunks[x, y].roomId == roomId &&
                    (floor.chunks[x, y].occupationState == OccupationState.PlayerControlled ||
                     floor.chunks[x, y].occupationState == OccupationState.Outpost))
                    isControlled = true;

        if (!isControlled)
        {
            LogHelper.Warning(LogHelper.GAME, $"CreateMap: F{floorIndex} roomId={roomId} — 점령/전초기지 상태가 아니므로 후퇴할 수 없습니다.");
            return;
        }

        SetChunksOccupation(ref floor, roomId, OccupationState.Neutral);

        LogHelper.Log(LogHelper.GAME, $"CreateMap: F{floorIndex} roomId={roomId} 후퇴 완료.");
    }

    void SetChunksOccupation(ref Floor floor, int roomId, OccupationState state)
    {
        int w = floor.config.width;
        int h = floor.config.height;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (floor.chunks[x, y].roomId == roomId)
                {
                    Chunks c = floor.chunks[x, y];
                    c.occupationState = state;

                    if (state == OccupationState.PlayerControlled && c.chunk != null)
                    {
                        int cs = c.chunk.GetLength(0);
                        for (int tx = 0; tx < cs; tx++)
                            for (int ty = 0; ty < cs; ty++)
                            {
                                Tile t = c.chunk[tx, ty];
                                t.understand = 100;
                                c.chunk[tx, ty] = t;
                            }
                    }

                    floor.chunks[x, y] = c;
                }
    }

    // OffenseProcessor가 Room.RoomFaction만 바꾸면 Chunks.occupationState는 갱신되지 않으므로, 점령 전환마다 이 메서드도 같이 호출해야 한다.
    public void SetRoomOccupationState(int floorIndex, int roomId, OccupationState state)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return;
        if (roomId < 0) return;
        ref Floor floor = ref map.floors[floorIndex];
        SetChunksOccupation(ref floor, roomId, state);
    }

    // 전초기지는 인류가 명시적으로 점령방을 거점화한 상태 (자동 확산 아님)
    public void BuildOutpost(int floorIndex, int roomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return;
        ref Floor floor = ref map.floors[floorIndex];

        int w = floor.config.width;
        int h = floor.config.height;

        // 해당 방이 PlayerControlled 상태인지 확인
        bool isControlled = false;
        for (int x = 0; x < w && !isControlled; x++)
            for (int y = 0; y < h && !isControlled; y++)
                if (floor.chunks[x, y].roomId == roomId && floor.chunks[x, y].occupationState == OccupationState.PlayerControlled)
                    isControlled = true;

        if (!isControlled)
        {
            LogHelper.Warning(LogHelper.GAME, $"CreateMap: F{floorIndex} roomId={roomId} — PlayerControlled 상태가 아니므로 전초기지를 건설할 수 없습니다.");
            return;
        }

        SetChunksOccupation(ref floor, roomId, OccupationState.Outpost);
        LogHelper.Log(LogHelper.GAME, $"CreateMap: F{floorIndex} roomId={roomId} 전초기지 건설 완료.");
    }

    public void DemolishOutpost(int floorIndex, int roomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return;
        ref Floor floor = ref map.floors[floorIndex];

        int w = floor.config.width;
        int h = floor.config.height;

        bool isOutpost = false;
        for (int x = 0; x < w && !isOutpost; x++)
            for (int y = 0; y < h && !isOutpost; y++)
                if (floor.chunks[x, y].roomId == roomId && floor.chunks[x, y].occupationState == OccupationState.Outpost)
                    isOutpost = true;

        if (!isOutpost) return;

        SetChunksOccupation(ref floor, roomId, OccupationState.PlayerControlled);
        LogHelper.Log(LogHelper.GAME, $"CreateMap: F{floorIndex} roomId={roomId} 전초기지 해제 → PlayerControlled.");
    }

    // 닫혀 있던 계단을 열었으면 true — 그런 계단이 없거나 이미 열려 있으면 false(로그도 남기지 않는다).
    public bool OpenStair(int floorIndex, int targetFloor)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;
        ref Floor floor = ref map.floors[floorIndex];
        int w = floor.config.width;
        int h = floor.config.height;
        bool changed = false;

        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (floor.chunks[x, y].stairTargetFloor == targetFloor)
                {
                    Chunks c = floor.chunks[x, y];
                    if (!c.stairIsOpen) changed = true;
                    c.stairIsOpen = true;
                    floor.chunks[x, y] = c;
                }

        if (changed) LogHelper.Log(LogHelper.GAME, $"CreateMap: F{floorIndex} → F{targetFloor} 계단 개방.");
        return changed;
    }

    // floorIndex 층에서 targetFloor로 연결되는 계단 타일의 대표 좌표를 찾는다(HumanWaveManager의 계단
    // 이동 연출용). PlaceStairTiles가 청크 내부 2x2 블록에 계단을 찍으므로 청크 좌상단+3 오프셋을 쓴다.
    public bool TryGetStairPosition(int floorIndex, int targetFloor, out Vector2Int pos)
    {
        bool ok = TryGetStairBlock(floorIndex, targetFloor, out RectInt block);
        pos = ok ? block.position : Vector2Int.zero;
        return ok;
    }

    // 계단 블록 전체(좌하단·크기). 고정 레이아웃 층(Floor.stairBlocks)은 거기 적힌 대로, 나머지는 PlaceStairTiles와 같은 청크 중앙 2×2.
    public bool TryGetStairBlock(int floorIndex, int targetFloor, out RectInt block)
    {
        block = default;
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;

        Floor floor = map.floors[floorIndex];
        if (floor.stairBlocks != null && floor.stairBlocks.Count > 0)
        {
            foreach (var s in floor.stairBlocks)
                if (s.targetFloor == targetFloor) { block = s.Rect; return true; }
            return false;
        }
        if (floor.chunks == null) return false;

        int w = floor.config.width;
        int h = floor.config.height;
        int cs = floor.config.chunkSize;
        int stairLo = cs / 2 - 1; // PlaceStairTiles(CreateMap.Stairs.cs)와 동일한 2x2 블록 좌상단 오프셋.

        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (floor.chunks[x, y].stairTargetFloor == targetFloor)
                {
                    block = new RectInt(x * cs + stairLo, y * cs + stairLo, 2, 2);
                    return true;
                }

        return false;
    }

    // 계단 블록까지의 체비쇼프 거리(블록 안이면 0) — 도착 판정(stairArrivalRadius)이 쓴다.
    public static int DistanceToBlock(Vector2Int pos, RectInt block)
    {
        int dx = Mathf.Max(Mathf.Max(block.xMin - pos.x, 0), pos.x - (block.xMax - 1));
        int dy = Mathf.Max(Mathf.Max(block.yMin - pos.y, 0), pos.y - (block.yMax - 1));
        return Mathf.Max(dx, dy);
    }

    public bool TryGetStairDistance(int floorIndex, int targetFloor, Vector2Int pos, out int distance)
    {
        distance = int.MaxValue;
        if (!TryGetStairBlock(floorIndex, targetFloor, out RectInt block)) return false;
        distance = DistanceToBlock(pos, block);
        return true;
    }

    // 계단 2x2 블록은 CanMove가 막아 설 수 없어 목적지로 잡으면 이동이 무한 실패할 수 있다 — A*의 실제
    // 목적지는 계단 블록 옆 GoapWorldState.StairArrivalRadius(반경 1) 안 타일로 잡아 "도착" 판정과 일치시킨다.
    public bool TryGetStairApproachPosition(int floorIndex, int targetFloor, out Vector2Int pos) =>
        TryGetStairApproachPosition(floorIndex, targetFloor, null, out pos);

    // fromHint를 주면 계단 블록을 둘러싼 칸 중 가장 가까운 칸을 고른다 — 없으면 항상 같은 첫 칸이라 여러 유닛이 몰려 병목이 생긴다.
    public bool TryGetStairApproachPosition(int floorIndex, int targetFloor, Vector2Int? fromHint, out Vector2Int pos)
    {
        pos = Vector2Int.zero;
        if (!TryGetStairBlock(floorIndex, targetFloor, out RectInt block)) return false;
        Vector2Int stairPos = block.position;

        Vector2Int? best = null;
        int bestDist = int.MaxValue;

        // 반경 1만 훑는다 — GoapWorldState.StairArrivalRadius와 같은 값이어야 "도착 = atStairs"가 항상 성립한다.
        for (int dx = -1; dx <= block.width; dx++)
        {
            for (int dy = -1; dy <= block.height; dy++)
            {
                if (dx >= 0 && dx < block.width && dy >= 0 && dy < block.height) continue; // 블록 내부(실제 계단 타일)는 제외

                Vector2Int cand = new Vector2Int(stairPos.x + dx, stairPos.y + dy);
                if (!IsStaticTileWalkable(floorIndex, cand)) continue;

                if (!fromHint.HasValue)
                {
                    pos = cand;
                    return true;
                }

                Vector2Int diff = cand - fromHint.Value;
                int dist = Mathf.Abs(diff.x) + Mathf.Abs(diff.y);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = cand;
                }
            }
        }

        if (best.HasValue)
        {
            pos = best.Value;
            return true;
        }

        pos = stairPos; // 못 찾으면 블록 좌표라도 반환 — 호출부가 방어적으로 처리
        return false;
    }

    // 계단(2x2 블록) 바깥쪽 정확히 radius칸째 테두리 한 겹만 반환한다(정적으로 밟을 수 있는 타일만) — 호출부가 radius=1부터 늘려가며 가장 가까운 반경에서 후보를 찾으면 멈추는 패턴에 쓴다(건물이 계단 옆을 막아도 착지·접근 지점이 항상 존재하게). radius=1은 TryGetStairApproachCandidates와 동일하다.
    public bool TryGetStairApproachCandidatesAtRadius(int floorIndex, int targetFloor, int radius, out List<Vector2Int> candidates)
    {
        candidates = new List<Vector2Int>();
        if (!TryGetStairBlock(floorIndex, targetFloor, out RectInt block)) return false;
        Vector2Int stairPos = block.position;

        int min = -radius, maxX = block.width - 1 + radius, maxY = block.height - 1 + radius;
        for (int dx = min; dx <= maxX; dx++)
        {
            for (int dy = min; dy <= maxY; dy++)
            {
                bool isBlockInterior = dx >= 0 && dx < block.width && dy >= 0 && dy < block.height; // 실제 계단 타일
                bool isOutermostRing = dx == min || dx == maxX || dy == min || dy == maxY;
                if (isBlockInterior || !isOutermostRing) continue; // 내부이거나, 이미 이전 반경에서 확인한 안쪽

                Vector2Int cand = new Vector2Int(stairPos.x + dx, stairPos.y + dy);
                if (IsStaticTileWalkable(floorIndex, cand)) candidates.Add(cand);
            }
        }

        return candidates.Count > 0;
    }

    // 계단 블록을 둘러싼 반경 1칸 중 정적으로 밟을 수 있는 타일을 전부 반환한다 — 실제 점유는 모르므로 호출부(MoveToStairs 등)가 매 틱 골라 쓰고, 반경 1이 부족하면 TryGetStairApproachCandidatesAtRadius로 넓힌다.
    public bool TryGetStairApproachCandidates(int floorIndex, int targetFloor, out List<Vector2Int> candidates)
        => TryGetStairApproachCandidatesAtRadius(floorIndex, targetFloor, 1, out candidates);

    // 안개와 무관하게 실제 지형만으로 통행 가능 여부를 판정하는 정적 버전 — 특정 유닛에 묶이지 않아 GameSession.FindNearbyFreeObjectTile도 재사용한다.
    public bool IsStaticTileWalkable(int floorIndex, Vector2Int p)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;
        if (p.x < 0 || p.y < 0) return false;

        Floor floor = map.floors[floorIndex];
        if (floor.chunks == null) return false;

        int cs = floor.config.chunkSize;
        int cx = p.x / cs, tx = p.x % cs;
        int cy = p.y / cs, ty = p.y % cs;
        if (cx >= floor.config.width || cy >= floor.config.height) return false;

        Chunks c = floor.chunks[cx, cy];
        if (c.roomId == -1 || c.chunk == null) return false;

        Tile tile = c.chunk[tx, ty];
        return tile.name != "Wall" && !tile.isStructureExist;
    }

    // ── Footprint 기반 통행 판정 API ──

    public bool CanEntityPassGate(int footprintSize, Gate gate)
    {
        return footprintSize <= gate.width;
    }

    public bool CanEntityEnterRoom(int footprintSize, int floorIndex, int roomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;
        Floor floor = map.floors[floorIndex];
        if (floor.gates == null || floor.gates.Count == 0) return false;

        foreach (Gate g in floor.gates)
        {
            if ((g.roomA == roomId || g.roomB == roomId) && footprintSize <= g.width)
                return true;
        }

        return false;
    }

    public static bool IsValidFootprint(int value)
    {
        return value >= 1 && value <= 5;
    }

    public int FindRetreatTarget(int floorIndex, int currentRoomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return -1;

        // 현재 층에서 가장 가까운 점령 거점(PlayerControlled 또는 Outpost) 탐색
        int sameFloorTarget = FindRetreatTargetInFloor(floorIndex, currentRoomId);
        if (sameFloorTarget >= 0) return sameFloorTarget;

        // 점령 거점이 없으면 시작방을 중간 목표로 반환(시작방 → 계단 → 0층 경로의 첫 단계)
        Floor floor = map.floors[floorIndex];
        int w = floor.config.width;
        int h = floor.config.height;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (floor.chunks[x, y].roomRole == RoomRole.StartRoom && floor.chunks[x, y].roomId >= 0)
                    return floor.chunks[x, y].roomId;

        return -1;
    }

    int FindRetreatTargetInFloor(int floorIndex, int currentRoomId)
    {
        Floor floor = map.floors[floorIndex];
        if (floor.gates == null || floor.gates.Count == 0) return -1;

        var adj = new Dictionary<int, HashSet<int>>();
        foreach (Gate g in floor.gates)
        {
            if (!adj.ContainsKey(g.roomA)) adj[g.roomA] = new HashSet<int>();
            if (!adj.ContainsKey(g.roomB)) adj[g.roomB] = new HashSet<int>();
            adj[g.roomA].Add(g.roomB);
            adj[g.roomB].Add(g.roomA);
        }

        int w = floor.config.width;
        int h = floor.config.height;
        var roomOcc = new Dictionary<int, OccupationState>();
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                int id = floor.chunks[x, y].roomId;
                if (id >= 0 && !roomOcc.ContainsKey(id))
                    roomOcc[id] = floor.chunks[x, y].occupationState;
            }

        var visited = new HashSet<int>();
        var queue = new Queue<int>();
        queue.Enqueue(currentRoomId);
        visited.Add(currentRoomId);

        while (queue.Count > 0)
        {
            int room = queue.Dequeue();

            if (room != currentRoomId)
            {
                // 점령 거점: PlayerControlled 또는 Outpost
                if (roomOcc.ContainsKey(room) &&
                    (roomOcc[room] == OccupationState.PlayerControlled || roomOcc[room] == OccupationState.Outpost))
                    return room;
            }

            if (!adj.ContainsKey(room)) continue;
            foreach (int neighbor in adj[room])
            {
                if (!visited.Contains(neighbor))
                {
                    visited.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }

        return -1;
    }

    public bool CanCommandEnemyRoom(int floorIndex, int playerRoomId, int targetRoomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;
        Floor floor = map.floors[floorIndex];
        if (floor.gates == null || floor.gates.Count == 0) return false;

        int w = floor.config.width;
        int h = floor.config.height;
        bool isPlayerControlled = false;
        for (int x = 0; x < w && !isPlayerControlled; x++)
            for (int y = 0; y < h && !isPlayerControlled; y++)
                if (floor.chunks[x, y].roomId == playerRoomId && floor.chunks[x, y].occupationState == OccupationState.PlayerControlled)
                    isPlayerControlled = true;

        if (!isPlayerControlled) return false;

        foreach (Gate g in floor.gates)
        {
            if ((g.roomA == playerRoomId && g.roomB == targetRoomId) ||
                (g.roomB == playerRoomId && g.roomA == targetRoomId))
                return true;
        }

        return false;
    }

    // 이동 명령을 낼 좌표가 어느 방(roomId)에 속하는지 조회 — IsStaticTileWalkable과 동일한 타일→청크 변환 재사용.
    public int GetRoomIdAt(int floorIndex, Vector2Int tilePos)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return -1;
        if (tilePos.x < 0 || tilePos.y < 0) return -1;

        Floor floor = map.floors[floorIndex];
        if (floor.chunks == null) return -1;

        int cs = floor.config.chunkSize;
        int cx = tilePos.x / cs, cy = tilePos.y / cs;
        if (cx >= floor.config.width || cy >= floor.config.height) return -1;

        return floor.chunks[cx, cy].roomId;
    }

    // 방 하나는 항상 단일 점령상태를 가지므로(방 전체에 같은 값을 씀) 첫 매치만 반환해도 충분하다.
    public OccupationState GetRoomOccupationState(int floorIndex, int roomId)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return OccupationState.Neutral;
        Floor floor = map.floors[floorIndex];
        if (floor.chunks == null) return OccupationState.Neutral;

        int w = floor.config.width;
        int h = floor.config.height;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (floor.chunks[x, y].roomId == roomId)
                    return floor.chunks[x, y].occupationState;

        return OccupationState.Neutral;
    }

    // 플레이어는 자신 소유의 방에만 몬스터를 스폰할 수 있다 — 이동 명령과 달리 인접 방은 허용 안 함.
    public bool IsPositionPlayerOwned(int floorIndex, Vector2Int tilePos)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;
        if (tilePos.x < 0 || tilePos.y < 0) return false;

        Floor floor = map.floors[floorIndex];
        if (floor.chunks == null) return false;

        int cs = floor.config.chunkSize;
        int cx = tilePos.x / cs, cy = tilePos.y / cs;
        if (cx >= floor.config.width || cy >= floor.config.height) return false;

        return floor.chunks[cx, cy].occupationState == OccupationState.PlayerControlled;
    }

    public bool IsFloorOccupied(int floorIndex)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;
        Floor floor = map.floors[floorIndex];
        int w = floor.config.width;
        int h = floor.config.height;

        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                Chunks c = floor.chunks[x, y];
                if (c.roomRole == RoomRole.BossRoom && c.occupationState == OccupationState.PlayerControlled)
                    return true;
            }

        return false;
    }

    // FindPathAcrossFloors에 위임 — 층 수가 작아 경로 리스트 할당 비용은 무시할 만하다.
    public bool CanReachFloor(int fromFloor, int toFloor, bool monsterCanUse = true)
        => FindPathAcrossFloors(fromFloor, toFloor, monsterCanUse).Count > 0;

    public bool CanReenterFloor(int floorIndex)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return false;
        if (floorIndex == 0) return true;

        Floor floor = map.floors[floorIndex];
        int w = floor.config.width;
        int h = floor.config.height;

        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                Chunks c = floor.chunks[x, y];
                if (c.roomRole == RoomRole.StartRoom && c.occupationState == OccupationState.PlayerControlled)
                    return true;
            }

        return false;
    }

    public int RecalculateGateWidth(int floorIndex, int roomA, int roomB, int actualMaxFootprint)
    {
        if (map.floors == null || floorIndex < 0 || floorIndex >= map.floors.Length) return -1;
        ref Floor floor = ref map.floors[floorIndex];
        if (floor.gates == null || floor.gates.Count == 0) return -1;

        int newWidth = Mathf.Clamp(actualMaxFootprint, 2, 6);

        for (int i = 0; i < floor.gates.Count; i++)
        {
            Gate g = floor.gates[i];
            if ((g.roomA == roomA && g.roomB == roomB) ||
                (g.roomB == roomA && g.roomA == roomB))
            {
                if (g.fixedTiles) return g.width; // 고정 레이아웃 문은 문 확장(건설)으로만 넓힌다
                if (newWidth > g.width)
                {
                    ClosePassage(ref floor, g);

                    int actualWidth;
                    if (g.isHorizontal)
                    {
                        int leftX = Mathf.Min(g.chunkAX, g.chunkBX);
                        int leftY = g.chunkAY;
                        actualWidth = OpenHorizontalPassage(ref floor, leftX, leftY, newWidth);
                    }
                    else
                    {
                        int bottomX = g.chunkAX;
                        int bottomY = Mathf.Min(g.chunkAY, g.chunkBY);
                        actualWidth = OpenVerticalPassage(ref floor, bottomX, bottomY, newWidth);
                    }

                    g.width = actualWidth;
                    floor.gates[i] = g;

                    LogHelper.Log(LogHelper.GAME, $"CreateMap: F{floorIndex} Gate(room{roomA}↔room{roomB}) 폭 재계산: {actualWidth}");
                    return actualWidth;
                }

                return g.width;
            }
        }

        return -1;
    }

    public List<int> FindPathAcrossFloors(int fromFloor, int toFloor, bool monsterCanUse = true)
    {
        if (map.floors == null) return new List<int>();
        if (fromFloor < 0 || fromFloor >= map.floors.Length) return new List<int>();
        if (toFloor < 0 || toFloor >= map.floors.Length) return new List<int>();
        if (fromFloor == toFloor) return new List<int> { fromFloor };

        var visited = new HashSet<int>();
        var parent = new Dictionary<int, int>();
        var queue = new Queue<int>();
        queue.Enqueue(fromFloor);
        visited.Add(fromFloor);
        parent[fromFloor] = -1;

        while (queue.Count > 0)
        {
            int currentFloor = queue.Dequeue();
            if (currentFloor == toFloor)
            {
                var path = new List<int>();
                int cur = toFloor;
                while (cur >= 0)
                {
                    path.Add(cur);
                    cur = parent[cur];
                }
                path.Reverse();
                return path;
            }

            Floor floor = map.floors[currentFloor];
            int w = floor.config.width;
            int h = floor.config.height;

            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Chunks c = floor.chunks[x, y];
                    if (c.stairTargetFloor >= 0 && c.stairIsOpen)
                    {
                        if (!monsterCanUse && c.stairHumanOnly) continue;

                        int target = c.stairTargetFloor;
                        if (target >= 0 && target < map.floors.Length && !visited.Contains(target))
                        {
                            visited.Add(target);
                            parent[target] = currentFloor;
                            queue.Enqueue(target);
                        }
                    }
                }
            }
        }

        return new List<int>();
    }
}
