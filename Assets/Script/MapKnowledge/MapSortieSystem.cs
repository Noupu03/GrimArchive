using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

// 출정 지급(지도 설계명세서 v0.1 2-1·5·10·11-1장) — 파티가 0층에서 던전으로 출발하는 시점에 "출정 시점의 공용 지도"를 구성원 개인 지도에 지급한다.
// 순서: 필요 시 정산 마감 → 스냅샷 생성 → 구성원에게 지급 → 출발 확정(MapSettlementSystem.Depart). 같은 시점을 다시 지나도 같은 결과다.
public static class MapSortieSystem
{
	// 지급 범위(내부 판단 — 지도 명세 2-1·10장 "받은 정보의 범위를 지킨다 / 일시적 가중치는 넘기지 않는다"):
	//  - 개인 지도 구조에 반영: 지형·안전 확인(길찾기·경계), 함정·회수물(회피·조사 후보)
	//  - 사실 기록으로만 보관: 코어·몬스터·시설·시체·문·계단·방 소속·거점 (처음 인지 때 발동하는 발견 처리 — 코어 보고·함정 대응 조율 —를 건너뛰지 않게 하고, 위험도·흥미도 수치는 넘기지 않는다)
	public static int GiveSnapshot(Human human, MapFactStore snapshot)
	{
		if (human == null || snapshot == null || snapshot.IsEmpty) return 0;
		PersonalMapKnowledge map = human.personalMap;
		int applied = 0;

		foreach (var kv in snapshot.Tiles)
		{
			TileFactRecord t = kv.Value;
			Vector3Int pos = kv.Key;
			if (t.Terrain != 0)
			{
				bool changed = map.Facts.ApplyTerrain(pos, t.Terrain, t.TerrainAt, InfoType.Indirect);
				if (changed || !map.IsTileRevealed(pos))
				{
					map.LearnTile(pos, t.Terrain == 2, t.HasSafety && t.Safe);
					applied++;
				}
			}
			if (t.HasSafety && map.Facts.ApplySafety(pos, t.Safe, t.SafetyAt, InfoType.Indirect))
			{
				if (t.Safe) map.MarkSafeFromReport(pos); else map.MarkUnsafeFromReport(pos);
				applied++;
			}
		}

		// 부재 확인도 함께 옮겨야 개인 기억의 옛 존재 기록이 되살아나지 않는다 — MergeFrom이 비석을 먼저 처리한다. 대상 사실은 병합으로 한꺼번에 반영한다.
		applied += map.Facts.MergeFrom(StripTiles(snapshot), InfoType.Indirect);

		foreach (var kv in map.Facts.Objects)
		{
			ObjectFactRecord o = kv.Value;
			if (o.Source != InfoType.Indirect || MapFactMath.IsGone(o.State)) continue;
			if (o.Category != MapObjectCategory.Trap && o.Category != MapObjectCategory.Loot) continue;
			if (map.IsObjectKnown(o.Id) || map.IsKnownCollected(o.Id)) continue;
			RegisterReportedObject(human, o);
		}

		// 수거·파괴 확인은 이미 등록된 오브젝트의 상태에도 반영한다.
		foreach (var kv in snapshot.Objects)
		{
			ObjectFactRecord o = kv.Value;
			if (o.State == MapObjectState.Collected && map.IsObjectKnown(o.Id)) map.OnObjectCollected(o.Id, InfoType.Indirect, o.ObservedAt);
			else if (o.State == MapObjectState.Destroyed && map.IsObjectKnown(o.Id)) map.OnObjectDestroyed(o.Id, InfoType.Indirect, o.ObservedAt);
		}
		return applied;
	}

	// 타일은 위에서 이미 개인 지도 구조까지 반영했으므로 대상·문·계단·방 사실만 담은 사본을 만든다(MergeFrom이 타일을 두 번 처리하지 않게).
	private static MapFactStore StripTiles(MapFactStore source)
	{
		var copy = new MapFactStore();
		foreach (var kv in source.Objects) copy.ApplyObject(kv.Value);
		foreach (var kv in source.Doors)
		{
			DoorFactRecord d = kv.Value;
			if (d.Found) copy.ApplyDoor(d.Id, d.Tiles, MapFactStore.DoorFact.Found, d.FoundAt, d.FoundSource);
			if (d.Opened) copy.ApplyDoor(d.Id, d.Tiles, MapFactStore.DoorFact.Opened, d.OpenedAt, d.OpenedSource);
			if (d.Passed) copy.ApplyDoor(d.Id, d.Tiles, MapFactStore.DoorFact.Passed, d.PassedAt, d.PassedSource);
		}
		foreach (var kv in source.Stairs) copy.ApplyStair(kv.Value);
		foreach (var kv in source.Owners) copy.ApplyRoomOwner(kv.Value);
		foreach (var kv in source.Bases) copy.ApplyRoomBase(kv.Value);
		return copy;
	}

	// 보고된 함정·회수물을 개인 지도에 알려진 오브젝트로 등록한다 — 회피(알려진 함정 구역)와 조사 후보에 쓰인다. 기본 위험도·흥미도는 그 오브젝트의 고정 설계값이라 실제 오브젝트가 남아 있으면 그 값을 읽고, 없으면 0이다
	// (보고에는 일시적 수치를 담지 않는다).
	private static void RegisterReportedObject(Human human, ObjectFactRecord o)
	{
		float baseDanger = 0f, baseInterest = 0f;
		List<string> tags = o.Category == MapObjectCategory.Trap ? new List<string> { "Object/Passable/Trap" } : new List<string> { "Object/Passable/Loot" };
		DangerStage stage = DangerStage.Stage0;
		if (human.Session != null && human.Session.objectGrid.TryGetValue(o.Tile, out InteractableObject truth) && truth != null && truth.Id == o.Id && !truth.IsCollected)
		{
			baseDanger = truth.BaseDanger; baseInterest = truth.BaseInterest; tags = truth.Tags; stage = truth.CauserStage;
		}
		human.personalMap.RegisterObject(o.Id, o.Tile, baseDanger, baseInterest, tags, stage);
	}

	// 파티 출정 — 정산 마감과 스냅샷 지급을 한 번에 처리한다. departingWave: 지금 출발하는 웨이브 번호, isOccupyParty: 점령 파티는 마감을 일으키지 않는다.
	public static void DepartParty(MapSettlementSystem settlement, Party party, int departingWave)
	{
		MissionSystem.OnPartyDeparted(party, GameSession.Instance?.Missions); // 임무 수량 고정·탐색 보상 지급도 출정 순간이다
		if (settlement == null || party == null) return;
		bool isOccupy = party.Type == PartyType.Occupy;

		var names = new List<string>();
		foreach (var m in party.Members) if (m != null) names.Add(m.name);
		settlement.RegisterSortie(departingWave, names);

		MapFactStore snapshot = settlement.Depart(departingWave, isOccupy);
		int given = 0;
		foreach (var m in party.Members)
		{
			if (!(m is Human human) || human.hp <= 0f) continue;
			human.SortieWave = departingWave;
			given += GiveSnapshot(human, snapshot);
		}
		LogHelper.Log(LogHelper.GAME, $"[지도] 파티({party.Name}) 출정 — 공용 지도 {snapshot.FactCount}건 지급(반영 {given}건), 보관 보고 {settlement.PendingCount}건");
	}
}
