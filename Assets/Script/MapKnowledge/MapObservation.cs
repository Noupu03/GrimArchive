using System.Collections.Generic;
using UnityEngine;

// 인류 대원의 관측을 보고용 사실(PersonalMapKnowledge.Facts)로 남기는 호출부 모음 — 시야 처리(UnitFunction.CastRay)·이동·계단·문 처리가 부른다.
// 길찾기·경계·위험도 같은 기존 판단용 개인 지도는 이 클래스가 건드리지 않는다(지도 설계명세서 v0.1 2·3장).
public static class MapObservation
{
	// 같은 방·같은 대상을 다시 볼 때 사실을 다시 쓰는 최소 간격(초) — 시야 패스마다 갱신하지 않기 위한 스로틀(관측 시각의 정밀도는 이 값만큼 낮아진다, 내부 판단).
	public const float RefreshSeconds = 2f;

	// ─────────────────────────── 분류 ───────────────────────────

	private static bool Has(List<string> tags, string fragment)
	{
		if (tags == null) return false;
		for (int i = 0; i < tags.Count; i++) if (tags[i] != null && tags[i].Contains(fragment)) return true;
		return false;
	}

	// 오브젝트 태그로 지도 분류를 정한다. 인류 측 구조물(목책·방어 시설)은 공용 지도에 그리지 않으므로 HumanSide로 분리한다.
	public static MapObjectCategory CategoryOf(List<string> tags)
	{
		if (tags == null || tags.Count == 0) return MapObjectCategory.Other;
		if (Has(tags, "WipeoutTrace")) return MapObjectCategory.WipeoutTrace;
		if (Has(tags, "Corpse")) return MapObjectCategory.Corpse;
		if (Has(tags, "Trap")) return MapObjectCategory.Trap;
		if (tags.Contains(GameSession.CoreTag)) return MapObjectCategory.Core;
		if (Has(tags, "CoreSalvage") || Has(tags, "Loot")) return MapObjectCategory.Loot;
		if (Has(tags, DoorSystem.FenceTag) || Has(tags, OccupationSystem.DefenseFacilityTag)) return MapObjectCategory.HumanSide;
		return MapObjectCategory.Other;
	}

	public static string FacilityFactId(BuildingData b) => "F" + b.FacilityId;

	// ─────────────────────────── 시야에 든 타일 ───────────────────────────

	// UnitFunction.CastRay의 ProcessTile이 인류 관측자의 모든 가시 타일에서 부른다(핫패스). 방 소속·거점 표본, 시설 목격, 이미 아는 대상의 재확인(있음/비었음)을 처리한다.
	// roomId는 타일이 속한 방 번호, structureHere는 그 타일이 건물·구조물이 차지한 칸인지(시설 조회를 건너뛰기 위함).
	public static void NoteTileSeen(Human h, Vector3Int tile, bool structureHere)
	{
		if (h == null || h.Session == null) return;
		PersonalMapKnowledge map = h.personalMap;
		float now = MapClock.Now;

		if (h.Session.roomGrid.TryGetValue(tile, out Room room) && room != null && map.ShouldSampleRoom(room.Floor, room.RoomId, now))
			SampleRoom(map, room, now);

		if (structureHere) ObserveFacility(h, tile, now);

		IReadOnlyCollection<string> known = map.Facts.TryGetObjectIdsAt(tile);
		if (known != null) VerifyKnownObjects(h, tile, known, now);
	}

	private static void SampleRoom(PersonalMapKnowledge map, Room room, float now)
	{
		map.Facts.ApplyRoomOwner(new RoomOwnerFactRecord { Floor = room.Floor, RoomId = room.RoomId, Owner = room.RoomFaction, ObservedAt = now, Source = InfoType.DirectWitness });
		map.Facts.ApplyRoomBase(new RoomBaseFactRecord { Floor = room.Floor, RoomId = room.RoomId, Stage = room.BaseStage, ObservedAt = now, Source = InfoType.DirectWitness });
	}

	// 시설을 시야로 확인하면 직접 목격으로 기록한다 — 인류가 시설을 인지하는 규칙이 아직 없어 별도 인지 판정 없이 "보이면 안다"로 둔 내부 판단이다.
	private static void ObserveFacility(Human h, Vector3Int tile, float now)
	{
		BuildingData b = BuildingManager.Instance != null ? BuildingManager.Instance.GetBuildingAt(tile) : null;
		if (b == null || b.IsDummy || b.IsSiteWork) return; // 문·함정 설치 계획은 시설로 기록하지 않는다
		CodexSystem.OnFacilitySeen(h, b);
		string id = FacilityFactId(b);
		bool knewBefore = h.personalMap.Facts.TryGetObject(id, out ObjectFactRecord rec) && rec.State == MapObjectState.Present;
		if (knewBefore && rec.Tile == b.Position && now - rec.ObservedAt < RefreshSeconds) return;
		h.personalMap.Facts.ApplyObject(new ObjectFactRecord { Id = id, Category = MapObjectCategory.Facility, TypeName = b.DisplayName, Tile = b.Position, State = MapObjectState.Present, ObservedAt = now, Source = InfoType.DirectWitness });
		if (!knewBefore) ShareFacilitySighting(h, b, id, now);
	}

	// 시설을 처음 확인한 대원이 일반 전파 조건을 만족하는 같은 파티 대원에게 알린다(회의록 12.02 — 조사 정보를 확보한 시설을 각 대원이 개별로 판단해 공격한다). 원래 관측 시각을 유지한 간접 정보다.
	private static void ShareFacilitySighting(Human h, BuildingData b, string id, float observedAt)
	{
		if (h.party == null) return;
		foreach (var m in h.party.Members)
		{
			if (m == null || m == h || m.hp <= 0f) continue;
			if (!PropagationSystem.CanPropagate(h, m)) continue;
			if (m.personalMap.Facts.TryGetObject(id, out ObjectFactRecord known) && known.State == MapObjectState.Present) continue;
			m.personalMap.Facts.ApplyObject(new ObjectFactRecord { Id = id, Category = MapObjectCategory.Facility, TypeName = b.DisplayName, Tile = b.Position, State = MapObjectState.Present, ObservedAt = observedAt, Source = InfoType.Indirect });
		}
	}

	private static readonly List<string> _verifyScratch = new List<string>();

	// 이 타일에 "있다"고 아는 대상을 실제로 시야에 든 지금 다시 확인한다. 아직 있으면 관측 시각을 갱신하고(되돌아온 대상 포함), 비었으면 부재를 기록한다 —
	// 이전 위치가 비었음을 확인할 수 있는 가시 타일에서만 판정하므로 숨은 대상이 잠시 안 보인 것만으로 부재를 확정하지 않는다(지도 명세 3장).
	private static void VerifyKnownObjects(Human h, Vector3Int tile, IReadOnlyCollection<string> known, float now)
	{
		_verifyScratch.Clear();
		foreach (string id in known) _verifyScratch.Add(id);
		MapFactStore facts = h.personalMap.Facts;

		foreach (string id in _verifyScratch)
		{
			if (!facts.TryGetObject(id, out ObjectFactRecord rec) || MapFactMath.IsGone(rec.State)) continue;
			bool present = IsStillThere(h.Session, rec, tile);
			if (present)
			{
				if (now - rec.ObservedAt >= RefreshSeconds)
					facts.ApplyObject(new ObjectFactRecord { Id = id, Category = rec.Category, TypeName = rec.TypeName, Tile = tile, State = rec.State, ObservedAt = now, Source = InfoType.DirectWitness });
			}
			else
			{
				facts.ApplyObject(new ObjectFactRecord { Id = id, Category = rec.Category, TypeName = rec.TypeName, Tile = tile, State = MapObjectState.Absent, ObservedAt = now, Source = InfoType.DirectWitness });
			}
		}
	}

	// 기록된 대상이 그 타일에 실제로 있는가(가시 타일에서만 호출). 몬스터는 그 개체가 서 있는지, 시설은 같은 시설이 있는지, 나머지는 같은 오브젝트가 있는지.
	private static bool IsStillThere(GameSession session, ObjectFactRecord rec, Vector3Int tile)
	{
		switch (rec.Category)
		{
			case MapObjectCategory.Monster:
				return session.unitGrid.TryGetValue(tile, out Unit u) && u != null && u.hp > 0f && u.name == rec.Id;
			case MapObjectCategory.Facility:
			{
				BuildingData b = BuildingManager.Instance != null ? BuildingManager.Instance.GetBuildingAt(tile) : null;
				return b != null && FacilityFactId(b) == rec.Id;
			}
			default:
				return session.objectGrid.TryGetValue(tile, out InteractableObject obj) && obj != null && obj.Id == rec.Id && !obj.IsCollected;
		}
	}

	// ─────────────────────────── 문 · 계단 ───────────────────────────

	// 문을 시야로 확인했다(발견) — 처음 볼 때만 기록한다(시야 패스마다 부른다). 문만 보고 건너편을 채우지 않는다(지도 명세 2장).
	public static void OnDoorSeen(Human h, InteractableObject door)
	{
		if (h == null || door == null) return;
		MapFactStore facts = h.personalMap.Facts;
		if (facts.TryGetDoor(door.Id, out DoorFactRecord known) && known.Found) return;
		facts.ApplyDoor(door.Id, door.OccupiedTiles ?? new List<Vector3Int> { door.Position }, MapFactStore.DoorFact.Found, MapClock.Now, InfoType.DirectWitness);
	}

	// 문을 실제로 열었다(접근으로 열렸거나 이미 열려 있는 문을 확인) — 발견도 함께 기록한다.
	public static void OnDoorOpened(Human h, InteractableObject door)
	{
		if (h == null || door == null || door.Tags == null || !door.Tags.Contains(DoorSystem.DoorTag)) return;
		float now = MapClock.Now;
		var tiles = door.OccupiedTiles ?? new List<Vector3Int> { door.Position };
		h.personalMap.Facts.ApplyDoor(door.Id, tiles, MapFactStore.DoorFact.Found, now, InfoType.DirectWitness);
		h.personalMap.Facts.ApplyDoor(door.Id, tiles, MapFactStore.DoorFact.Opened, now, InfoType.DirectExperience);
	}

	// 문 타일을 지나갔다 — 개방·발견도 함께 확정된다. 문 너머 연결은 통과 사실로 확인된다(공용 지도에서 물음표가 사라진다).
	public static void OnDoorPassed(Human h, InteractableObject door)
	{
		if (h == null || door == null || door.Tags == null || !door.Tags.Contains(DoorSystem.DoorTag)) return;
		OnDoorOpened(h, door);
		var tiles = door.OccupiedTiles ?? new List<Vector3Int> { door.Position };
		h.personalMap.Facts.ApplyDoor(door.Id, tiles, MapFactStore.DoorFact.Passed, MapClock.Now, InfoType.DirectExperience);
	}

	// 계단을 건너 층 연결을 직접 확인했다. 계단 위치를 아는 것만으로는 연결이 생기지 않는다(2장). 양쪽 층 모두에 기록한다.
	public static void OnStairsCrossed(Human h, int fromFloor, Vector2Int fromStairPos, int toFloor, Vector2Int toStairPos)
	{
		if (h == null) return;
		float now = MapClock.Now;
		h.personalMap.Facts.ApplyStair(new StairFactRecord { Floor = fromFloor, TargetFloor = toFloor, Tile = new Vector3Int(fromStairPos.x, fromStairPos.y, fromFloor), ConnectionConfirmed = true, ObservedAt = now, Source = InfoType.DirectExperience });
		h.personalMap.Facts.ApplyStair(new StairFactRecord { Floor = toFloor, TargetFloor = fromFloor, Tile = new Vector3Int(toStairPos.x, toStairPos.y, toFloor), ConnectionConfirmed = true, ObservedAt = now, Source = InfoType.DirectExperience });
	}

	// 전달받은 사실의 원래 관측 시각 — 보내는 쪽이 그 대상을 관측한 시각이다(재전파 시 수신 시각으로 덮어쓰지 않는다, 지도 명세 2-1·4장). 기록이 없으면 지금.
	public static float OriginalTimeOf(Human source, string objectId)
	{
		if (source != null)
		{
			MapFactStore facts = source.personalMap.Facts;
			if (facts.TryGetObject(objectId, out ObjectFactRecord o)) return o.ObservedAt;
			if (facts.TryGetDoor(objectId, out DoorFactRecord d) && d.Found) return d.FoundAt;
		}
		return MapClock.Now;
	}

	// ─────────────────────────── 보고 ───────────────────────────

	// 대원이 퇴장하는 순간 보유한 사실의 사본을 보고로 만든다 — 본인이 보았거나 실제로 전달받은 범위뿐이다.
	public static MapReport BuildReport(Human h, int sortieWave, string exitEventId)
		=> new MapReport { Reporter = h.name, ExitEventId = exitEventId, SortieWave = sortieWave, ExitedAt = MapClock.Now, Facts = h.personalMap.Facts.Clone() };
}
