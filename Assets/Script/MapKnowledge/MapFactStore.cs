using System.Collections.Generic;
using UnityEngine;

// 항목별 사실 저장소 — 개인 지도의 관측 기록(PersonalMapKnowledge.Facts), 접수된 보고, 인류 공용 지도, 출정 스냅샷이 모두 이 클래스를 쓴다(지도 설계명세서 v0.1 11장).
// 항목마다 따로 갱신한다: 문을 나중에 봤다고 같은 방의 함정이나 거점 상태가 최신이 되지 않는다. 판정은 MapFactMath(관측 시각 → 출처 순).
// Revision은 "보이는 내용이 바뀐" 때만 오른다(시각만 갱신되는 재관측은 올리지 않는다) — 화면 캐시가 이 값으로 다시 그릴지 정한다.
public sealed class MapFactStore
{
	public int Revision { get; private set; }

	private readonly Dictionary<Vector3Int, TileFactRecord> _tiles = new Dictionary<Vector3Int, TileFactRecord>();
	private readonly Dictionary<string, ObjectFactRecord> _objects = new Dictionary<string, ObjectFactRecord>();
	private readonly Dictionary<string, DoorFactRecord> _doors = new Dictionary<string, DoorFactRecord>();
	private readonly Dictionary<(int floor, int target), StairFactRecord> _stairs = new Dictionary<(int, int), StairFactRecord>();
	private readonly Dictionary<(int floor, int roomId), RoomOwnerFactRecord> _owners = new Dictionary<(int, int), RoomOwnerFactRecord>();
	private readonly Dictionary<(int floor, int roomId), RoomBaseFactRecord> _bases = new Dictionary<(int, int), RoomBaseFactRecord>();

	// 부재를 확인한 (대상, 위치)의 기록 — 이 위치에 대한 더 오래된 존재 보고가 뒤늦게 와도 아이콘을 되살리지 않는다(3-1장·11장 "부재를 확인한 위치도 오래된 보고를 판별할 수 있게 남긴다").
	private readonly Dictionary<(string id, Vector3Int tile), (float at, InfoType source)> _absences = new Dictionary<(string, Vector3Int), (float, InfoType)>();
	// 타일 → 그 타일에 "있다"고 아는 대상 Id(Present/Disarmed만). 시야에 든 타일을 재확인할 때 O(1)로 조회한다.
	private readonly Dictionary<Vector3Int, HashSet<string>> _objectsByTile = new Dictionary<Vector3Int, HashSet<string>>();

	public IReadOnlyDictionary<Vector3Int, TileFactRecord> Tiles => _tiles;
	public IReadOnlyDictionary<string, ObjectFactRecord> Objects => _objects;
	public IReadOnlyDictionary<string, DoorFactRecord> Doors => _doors;
	public IReadOnlyDictionary<(int floor, int target), StairFactRecord> Stairs => _stairs;
	public IReadOnlyDictionary<(int floor, int roomId), RoomOwnerFactRecord> Owners => _owners;
	public IReadOnlyDictionary<(int floor, int roomId), RoomBaseFactRecord> Bases => _bases;

	public bool IsEmpty => _tiles.Count == 0 && _objects.Count == 0 && _doors.Count == 0 && _stairs.Count == 0 && _owners.Count == 0 && _bases.Count == 0;
	public int FactCount => _tiles.Count + _objects.Count + _doors.Count + _stairs.Count + _owners.Count + _bases.Count;

	// ─────────────────────────── 타일: 지형 · 안전 확인 ───────────────────────────

	// terrain: 1=바닥, 2=벽. 지형만 갱신한다 — 안전 확인은 건드리지 않는다("지형을 다시 보는 것만으로 안전 기록을 초기화하지 않는다", 2장).
	public bool ApplyTerrain(Vector3Int pos, byte terrain, float at, InfoType source)
	{
		if (terrain == 0) return false;
		_tiles.TryGetValue(pos, out TileFactRecord rec);
		if (rec.Terrain == 0)
		{
			rec.Pos = pos; rec.Terrain = terrain; rec.TerrainAt = at; rec.TerrainSource = source;
			_tiles[pos] = rec;
			Revision++;
			return true;
		}
		if (!MapFactMath.IsPreferred(rec.TerrainAt, rec.TerrainSource, at, source)) return false;
		bool changed = rec.Terrain != terrain;
		rec.Terrain = terrain; rec.TerrainAt = at; rec.TerrainSource = source;
		_tiles[pos] = rec;
		if (changed) Revision++;
		return changed;
	}

	// 안전(true)/새 위험 확인(false). 안전 기록은 지형과 별개 항목이라 지형이 없는 타일에도 단독으로 들어올 수 있다.
	public bool ApplySafety(Vector3Int pos, bool safe, float at, InfoType source)
	{
		_tiles.TryGetValue(pos, out TileFactRecord rec);
		rec.Pos = pos;
		if (rec.HasSafety && !MapFactMath.IsPreferred(rec.SafetyAt, rec.SafetySource, at, source)) return false;
		bool changed = !rec.HasSafety || rec.Safe != safe;
		rec.HasSafety = true; rec.Safe = safe; rec.SafetyAt = at; rec.SafetySource = source;
		_tiles[pos] = rec;
		if (changed) Revision++;
		return changed;
	}

	public bool TryGetTile(Vector3Int pos, out TileFactRecord rec) => _tiles.TryGetValue(pos, out rec);

	// ─────────────────────────── 대상: 위치 · 상태 ───────────────────────────

	// 존재·이동·파괴·해제·회수·부재 확인을 한 곳에서 처리한다. 같은 대상(Id)은 마지막으로 유효하게 확인한 한 건만 남는다.
	public bool ApplyObject(ObjectFactRecord incoming)
	{
		if (incoming == null || string.IsNullOrEmpty(incoming.Id)) return false;
		bool incomingPresent = !MapFactMath.IsGone(incoming.State);

		// 부재 확인은 위치별 기록(비석)으로 남긴다 — 대상이 그 사이 다른 곳에서 새로 확인됐더라도 이 위치의 옛 보고를 막아야 한다.
		if (incoming.State == MapObjectState.Absent)
		{
			var key = (incoming.Id, incoming.Tile);
			if (!_absences.TryGetValue(key, out var old) || MapFactMath.IsPreferred(old.at, old.source, incoming.ObservedAt, incoming.Source))
				_absences[key] = (incoming.ObservedAt, incoming.Source);
		}
		else if (incomingPresent && _absences.TryGetValue((incoming.Id, incoming.Tile), out var tomb)
			&& !MapFactMath.IsPreferred(tomb.at, tomb.source, incoming.ObservedAt, incoming.Source))
		{
			return false; // 그 자리가 비었다는 더 늦은(또는 같은 시각의 더 우선하는) 확인이 있다 — 옛 존재 보고로 되살리지 않는다
		}

		if (!_objects.TryGetValue(incoming.Id, out ObjectFactRecord existing))
		{
			var added = incoming.Clone();
			_objects[incoming.Id] = added;
			IndexObject(added);
			Revision++;
			return true;
		}

		if (!MapFactMath.IsPreferred(existing.ObservedAt, existing.Source, incoming.ObservedAt, incoming.Source))
		{
			// 같은 자리의 같은 대상에 종류가 새로 식별됐다면 종류만 채운다(식별 보강 — 위치·상태 판정과 별개다).
			if (incomingPresent && existing.Tile == incoming.Tile && !MapFactMath.IsGone(existing.State)
				&& string.IsNullOrEmpty(existing.TypeName) && !string.IsNullOrEmpty(incoming.TypeName))
			{
				existing.TypeName = incoming.TypeName;
				Revision++;
				return true;
			}
			return false;
		}

		// 다른 위치에서 확인한 부재는 지금 알려진 위치의 사실을 지우지 않는다(3-1장 "서쪽 빈자리만 확인했다면 동쪽에는 아무것도 그리지 않는다" — 동쪽에서 본 기록이 있으면 그대로).
		if (incoming.State == MapObjectState.Absent && existing.Tile != incoming.Tile) return false;

		bool visibleChange = existing.State != incoming.State || existing.Tile != incoming.Tile || existing.TypeName != incoming.TypeName || existing.Category != incoming.Category;
		UnindexObject(existing);
		existing.Category = incoming.Category;
		if (!string.IsNullOrEmpty(incoming.TypeName) || incoming.State == MapObjectState.Present) existing.TypeName = incoming.TypeName ?? existing.TypeName;
		existing.Tile = incoming.Tile;
		existing.State = incoming.State;
		existing.ObservedAt = incoming.ObservedAt;
		existing.Source = incoming.Source;
		IndexObject(existing);
		if (visibleChange) Revision++;
		return visibleChange;
	}

	public bool TryGetObject(string id, out ObjectFactRecord rec) => _objects.TryGetValue(id, out rec);

	// 이 타일에 "있다"고 아는 대상 Id(없으면 null) — 읽기 전용으로만 순회할 것.
	public IReadOnlyCollection<string> TryGetObjectIdsAt(Vector3Int tile)
		=> _objectsByTile.TryGetValue(tile, out var ids) && ids.Count > 0 ? ids : null;

	private void IndexObject(ObjectFactRecord rec)
	{
		if (MapFactMath.IsGone(rec.State)) return;
		if (!_objectsByTile.TryGetValue(rec.Tile, out var set)) _objectsByTile[rec.Tile] = set = new HashSet<string>();
		set.Add(rec.Id);
	}

	private void UnindexObject(ObjectFactRecord rec)
	{
		if (_objectsByTile.TryGetValue(rec.Tile, out var set)) { set.Remove(rec.Id); if (set.Count == 0) _objectsByTile.Remove(rec.Tile); }
	}

	// ─────────────────────────── 문 · 계단 ───────────────────────────

	public enum DoorFact { Found, Opened, Passed }

	// tiles: 문 오브젝트가 차지한 모든 타일(null이면 이미 알려진 값 유지). 세 항목(발견·개방·통과)은 서로 독립이다.
	public bool ApplyDoor(string id, IReadOnlyList<Vector3Int> tiles, DoorFact fact, float at, InfoType source)
	{
		if (string.IsNullOrEmpty(id)) return false;
		bool created = false;
		if (!_doors.TryGetValue(id, out DoorFactRecord door))
		{
			door = new DoorFactRecord { Id = id };
			_doors[id] = door;
			created = true;
		}
		if (tiles != null && tiles.Count > 0 && door.Tiles.Count == 0) door.Tiles.AddRange(tiles);

		bool changed = created;
		switch (fact)
		{
			case DoorFact.Found:
				if (!door.Found || MapFactMath.IsPreferred(door.FoundAt, door.FoundSource, at, source)) { changed |= !door.Found; door.FoundAt = at; door.FoundSource = source; }
				break;
			case DoorFact.Opened:
				if (!door.Opened || MapFactMath.IsPreferred(door.OpenedAt, door.OpenedSource, at, source)) { changed |= !door.Opened; door.OpenedAt = at; door.OpenedSource = source; }
				break;
			case DoorFact.Passed:
				if (!door.Passed || MapFactMath.IsPreferred(door.PassedAt, door.PassedSource, at, source)) { changed |= !door.Passed; door.PassedAt = at; door.PassedSource = source; }
				break;
		}
		if (changed) Revision++;
		return changed;
	}

	public bool TryGetDoor(string id, out DoorFactRecord rec) => _doors.TryGetValue(id, out rec);

	// 계단: 한 번 건너서 확인한 층 연결은 취소되지 않는다. 위치는 더 늦은 관측을 따른다.
	public bool ApplyStair(StairFactRecord incoming)
	{
		var key = (incoming.Floor, incoming.TargetFloor);
		if (!_stairs.TryGetValue(key, out StairFactRecord existing))
		{
			_stairs[key] = incoming;
			Revision++;
			return true;
		}
		bool newlyConfirmed = incoming.ConnectionConfirmed && !existing.ConnectionConfirmed;
		bool moved = MapFactMath.IsPreferred(existing.ObservedAt, existing.Source, incoming.ObservedAt, incoming.Source);
		if (!newlyConfirmed && !moved) return false;

		bool visibleChange = newlyConfirmed || existing.Tile != incoming.Tile;
		if (moved) { existing.Tile = incoming.Tile; existing.ObservedAt = incoming.ObservedAt; existing.Source = incoming.Source; }
		existing.ConnectionConfirmed |= incoming.ConnectionConfirmed;
		_stairs[key] = existing;
		if (visibleChange) Revision++;
		return visibleChange;
	}

	// ─────────────────────────── 방 소속 · 거점 ───────────────────────────

	public bool ApplyRoomOwner(RoomOwnerFactRecord incoming)
	{
		var key = (incoming.Floor, incoming.RoomId);
		if (_owners.TryGetValue(key, out RoomOwnerFactRecord existing))
		{
			if (!MapFactMath.IsPreferred(existing.ObservedAt, existing.Source, incoming.ObservedAt, incoming.Source)) return false;
			bool changed = existing.Owner != incoming.Owner;
			_owners[key] = incoming;
			if (changed) Revision++;
			return changed;
		}
		_owners[key] = incoming;
		Revision++;
		return true;
	}

	public bool ApplyRoomBase(RoomBaseFactRecord incoming)
	{
		var key = (incoming.Floor, incoming.RoomId);
		if (_bases.TryGetValue(key, out RoomBaseFactRecord existing))
		{
			if (!MapFactMath.IsPreferred(existing.ObservedAt, existing.Source, incoming.ObservedAt, incoming.Source)) return false;
			bool changed = existing.Stage != incoming.Stage;
			_bases[key] = incoming;
			if (changed) Revision++;
			return changed;
		}
		_bases[key] = incoming;
		Revision++;
		return true;
	}

	// ─────────────────────────── 병합 · 복제 ───────────────────────────

	// other의 사실을 항목별로 이 저장소에 병합한다(보고 접수·출정 지급·거점 안 전달 공용). 반환: 보이는 내용이 바뀐 항목 수.
	// asSource가 null이 아니면 모든 사실의 출처를 그 값으로 낮춘다(전달받은 사실은 원래 관측 시각을 유지한 채 간접 정보 — 4장).
	public int MergeFrom(MapFactStore other, InfoType? asSource = null)
	{
		if (other == null || ReferenceEquals(other, this)) return 0;
		int changed = 0;

		foreach (var kv in other._tiles)
		{
			TileFactRecord t = kv.Value;
			if (t.Terrain != 0 && ApplyTerrain(kv.Key, t.Terrain, t.TerrainAt, asSource ?? t.TerrainSource)) changed++;
			if (t.HasSafety && ApplySafety(kv.Key, t.Safe, t.SafetyAt, asSource ?? t.SafetySource)) changed++;
		}

		// 부재 기록(비석)을 먼저 옮겨야 같은 보고 안의 옛 존재 기록이 되살아나지 않는다.
		foreach (var kv in other._absences)
			if (!_absences.TryGetValue(kv.Key, out var old) || MapFactMath.IsPreferred(old.at, old.source, kv.Value.at, asSource ?? kv.Value.source))
				_absences[kv.Key] = (kv.Value.at, asSource ?? kv.Value.source);

		foreach (var kv in other._objects)
		{
			ObjectFactRecord o = kv.Value.Clone();
			if (asSource.HasValue) o.Source = asSource.Value;
			if (ApplyObject(o)) changed++;
		}

		foreach (var kv in other._doors)
		{
			DoorFactRecord d = kv.Value;
			if (d.Found && ApplyDoor(d.Id, d.Tiles, DoorFact.Found, d.FoundAt, asSource ?? d.FoundSource)) changed++;
			if (d.Opened && ApplyDoor(d.Id, d.Tiles, DoorFact.Opened, d.OpenedAt, asSource ?? d.OpenedSource)) changed++;
			if (d.Passed && ApplyDoor(d.Id, d.Tiles, DoorFact.Passed, d.PassedAt, asSource ?? d.PassedSource)) changed++;
		}

		foreach (var kv in other._stairs)
		{
			StairFactRecord s = kv.Value;
			if (asSource.HasValue) s.Source = asSource.Value;
			if (ApplyStair(s)) changed++;
		}
		foreach (var kv in other._owners)
		{
			RoomOwnerFactRecord r = kv.Value;
			if (asSource.HasValue) r.Source = asSource.Value;
			if (ApplyRoomOwner(r)) changed++;
		}
		foreach (var kv in other._bases)
		{
			RoomBaseFactRecord r = kv.Value;
			if (asSource.HasValue) r.Source = asSource.Value;
			if (ApplyRoomBase(r)) changed++;
		}
		return changed;
	}

	public MapFactStore Clone()
	{
		var copy = new MapFactStore();
		copy.MergeFrom(this);
		copy.Revision = Revision;
		return copy;
	}

	// 층별로 보고된 지형이 있는 층 번호(오름차순) — 인류 화면이 "보고로 알려진 층"만 보여 줄 때 쓴다.
	public List<int> GetFloorsWithTiles()
	{
		var floors = new SortedSet<int>();
		foreach (var kv in _tiles) if (kv.Value.Terrain != 0) floors.Add(kv.Key.z);
		return new List<int>(floors);
	}
}
