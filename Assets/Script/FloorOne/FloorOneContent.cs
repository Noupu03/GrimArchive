using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

// 1층 고정 레이아웃 배치물을 실제 게임 개체로 만든다(방별설계 상세본 2~6장, 레이아웃 Data/floor1_layout.json).
// 유닛(toy_*) · 시설(obj_clock/carousel/workshop) · 구슬 망루(구조물 유닛) · 조립 블록 성벽 · 함정 3종 · 유물 · 플레이어 시작 오뚜기.
// 코어(mark_core 2×2)는 GameSession.SpawnBossCores가, 계단(mark_stairs)은 레이아웃 로더가 만든다.
public static class FloorOneContent
{
	public const string WallTag = "Object/BlockWall";
	public const string RelicTag = "Object/Passable/Loot/Relic";
	public const string RelicItemId = "f1_kingdom_relic";
	public const float WildSignalerProductionSeconds = 90f; // 2번 방 시계탑의 야생 신호수 생산 시간(자리표시자)
	private static readonly Color WildSpawnBurstTint = new Color(0.8f, 0.6f, 1f, 1f);

	private static BuildingData _wildClock;
	private static Room _clockRoom;
	private static float _signalerDueAt;
	private static bool _signalerDone;

	public static void BeginSession()
	{
		_wildClock = null;
		_clockRoom = null;
		_signalerDone = false;
		FloorOneCombat.ResetSession();
		FloorOneTraps.Reset();
		FloorOneIllusion.Reset();
		FloorOneWaves.Reset();
	}

	public static void SpawnAll(GameSession s)
	{
		var plan = FixedFloorLayout.Current;
		if (plan == null || s == null) return;
		int f = plan.FloorIndex;
		int units = 0, objects = 0;
		foreach (var p in plan.Placements)
		{
			Room room = RoomAt(s, p.Rect.position, f);
			switch (p.Type)
			{
				case "mark_player":
					if (FloorOneSpawner.Spawn(s, new ToyTumblerGuard(), p.Rect.position, f, new PlayerMonsterBehavior()) != null) units++;
					break;
				case "obj_tower":
					var tower = FloorOneSpawner.Spawn(s, new ToyMarbleTower(), p.Rect.position, f, p.Wild || room == null || room.RoomFaction != FactionType.Player ? new WildMonsterBehavior() : (IFactionBehavior)new PlayerMonsterBehavior());
					if (tower != null) { tower.currentDir = p.Facing; units++; }
					break;
				case "obj_wall":
					SpawnWall(s, new Vector3Int(p.Rect.x, p.Rect.y, f));
					objects++;
					break;
				case "trap_book":
				case "trap_box":
				case "trap_brick":
					FactionType owner = room != null && room.RoomFaction == FactionType.Player ? FactionType.Player : FactionType.Wild;
					if (FloorOneTraps.Create(s, p.Type, p.Rect, f, owner, DirVec(p.Facing)) != null) objects++;
					break;
				case "mark_relic":
					var relic = new InteractableObject("F1Relic_" + p.Rect.x + "_" + p.Rect.y, new Vector3Int(p.Rect.x, p.Rect.y, f), 80f, 0f, new List<string> { RelicTag }) { ItemId = RelicItemId };
					s.SpawnObject(relic, new Color(1f, 0.85f, 0.2f));
					FloorOneArt.TryApply(s.GetObjectVisual(relic.Position), "mark_relic", Vector2Int.one);
					objects++;
					break;
				default:
					FacilityKind? kind = FloorOneBuildings.KindOf(p.Type);
					if (kind.HasValue && BuildingManager.Instance != null)
					{
						FactionType fo = room != null && room.RoomFaction == FactionType.Player ? FactionType.Player : FactionType.Wild;
						Sprite art = FloorOneArt.Get(FloorOneArt.KeyFor(p.Type)); // 전용 그림이 없으면 자리표시자
						var b = BuildingManager.Instance.InstallLayoutFacility(kind.Value, new Vector3Int(p.Rect.x, p.Rect.y, f), p.Rect.size, RotationOf(p.Facing),
							FloorOneBuildings.NameOf(p.Type), fo, art != null ? art : BuildingManager.Instance.PlaceholderSpriteFor(kind.Value), realArt: art != null);
						if (b != null)
						{
							objects++;
							if (p.Type == "obj_clock" && fo == FactionType.Wild && _wildClock == null)
							{
								_wildClock = b;
								_clockRoom = room;
								_signalerDueAt = Time.time + WildSignalerProductionSeconds;
							}
						}
						break;
					}
					UnitType t = FloorOneUnitNames.FromLayoutType(p.Type);
					if (t != null)
					{
						var m = FloorOneSpawner.Spawn(s, t, p.Rect.position, f, p.Wild ? new WildMonsterBehavior() : (IFactionBehavior)new PlayerMonsterBehavior());
						if (m != null)
						{
							m.currentDir = p.Facing;
							if (t is ToyKing) { m.isImmobile = false; m.hasOmnidirectionalVision = true; }
							units++;
						}
					}
					break;
			}
		}
		LogHelper.Log(LogHelper.GAME, $"[1층] 고정 배치 완료: 유닛 {units}기, 오브젝트·시설 {objects}개");
	}

	// 조립 블록 성벽 1×1 — 통행을 막는 내부 벽(건설·파괴 규칙은 미구현, 구현현황 문서 참고).
	public static void SpawnWall(GameSession s, Vector3Int pos)
	{
		var wall = new InteractableObject($"F1Wall_{pos.x}_{pos.y}", pos, 0f, 0f, new List<string> { WallTag });
		s.SpawnObject(wall, new Color(0.85f, 0.45f, 0.35f));
		if (s.objectGrid.TryGetValue(pos, out var placed) && placed == wall)
		{
			s.MarkTileObstacle(pos, true);
			FloorOneArt.TryApply(s.GetObjectVisual(pos), "obj_wall", Vector2Int.one);
		}
	}

	public static bool IsWall(InteractableObject o) => o?.Tags != null && o.Tags.Contains(WallTag);

	// 2번 방 첫 진입: 시계탑이 생산 중이던 첫 블록 신호수가 즉시 완성돼 정면에 나온다(이미 나와 있으면 그 1기와 맞닥뜨린다).
	public static void OnUnitEnteredRoom(GameSession s, Room room, Unit u)
	{
		if (_signalerDone || _wildClock == null || room == null || room != _clockRoom || u == null || !u.IsPlayerMonsterFaction) return;
		ReleaseSignaler(s);
	}

	public static void Tick(GameSession s)
	{
		if (_signalerDone || _wildClock == null) return;
		if (!_wildClock.IsPlayerOwned && Time.time >= _signalerDueAt) ReleaseSignaler(s);
	}

	private static void ReleaseSignaler(GameSession s)
	{
		_signalerDone = true;
		if (_wildClock == null || _wildClock.IsPlayerOwned) return; // 확보 뒤에는 야생 생산이 끝난다
		Vector2Int front = FrontTileOf(_wildClock);
		int f = _wildClock.Position.z;
		Vector2Int? spot = FloorOneSpawner.IsFreeArea(s, front, Vector2Int.one, f, _clockRoom) ? front : FloorOneSpawner.FindFreeNear(s, front, Vector2Int.one, f, _clockRoom, 3);
		if (!spot.HasValue) { LogHelper.Warning(LogHelper.GAME, "[1층] 시계탑 정면에 신호수가 나올 자리가 없습니다."); return; }
		var m = FloorOneSpawner.Spawn(s, new ToyBlockSignaler(), spot.Value, f, new WildMonsterBehavior());
		if (m != null)
		{
			s.unitGenerate?.PlaySpawnBurst(m, WildSpawnBurstTint); // 야생 시설에서 나오는 것도 같은 연출(보라빛)
			LogHelper.Log(LogHelper.GAME, $"[1층] 행진 시계탑에서 블록 신호수가 나왔다 {spot.Value}");
		}
	}

	// 방 확보: 남은 던전 함정·망루의 통제권이 플레이어에게 넘어온다(방별설계 1-2-표1, 3-표1). 시설은 BuildingManager가 넘긴다.
	public static void OnRoomSecured(GameSession s, Room room)
	{
		if (FixedFloorLayout.Current == null || room == null || room.Floor != FixedFloorLayout.Current.FloorIndex) return;
		FloorOneTraps.TransferRoom(s, room);
		foreach (var u in s.units)
			if (FloorOneCombat.Alive(u) && u.IsStructureUnit() && u.FactionBehavior is WildMonsterBehavior && FloorOneSpawner.RoomOf(s, u) == room)
				u.FactionBehavior = new PlayerMonsterBehavior();
		if (room == _clockRoom) _signalerDone = true;
	}

	private static Vector2Int FrontTileOf(BuildingData b)
	{
		Vector2Int d = ConstructionRules.FrontDirection(b.Rotation);
		Vector2Int center = b.Origin2D + new Vector2Int((b.Footprint.x - 1) / 2, (b.Footprint.y - 1) / 2);
		if (d.y < 0) return new Vector2Int(center.x, b.Position.y - 1);
		if (d.y > 0) return new Vector2Int(center.x, b.Position.y + b.Footprint.y);
		if (d.x < 0) return new Vector2Int(b.Position.x - 1, center.y);
		return new Vector2Int(b.Position.x + b.Footprint.x, center.y);
	}

	public static Vector2Int DirVec(Dir d) => d switch
	{
		Dir.UP => Vector2Int.up,
		Dir.RIGHT => Vector2Int.right,
		Dir.DOWN => Vector2Int.down,
		Dir.LEFT => Vector2Int.left,
		Dir.UP_RIGHT => new Vector2Int(1, 1),
		Dir.DOWN_RIGHT => new Vector2Int(1, -1),
		Dir.DOWN_LEFT => new Vector2Int(-1, -1),
		_ => new Vector2Int(-1, 1),
	};

	// 레이아웃 정면 방향 → 시설 회전(ConstructionRules.FrontDirection: 0=아래, 1=왼쪽, 2=위, 3=오른쪽)
	private static int RotationOf(Dir d) => d == Dir.LEFT ? 1 : d == Dir.UP ? 2 : d == Dir.RIGHT ? 3 : 0;

	private static Room RoomAt(GameSession s, Vector2Int p, int f) => s.roomGrid.TryGetValue(new Vector3Int(p.x, p.y, f), out Room r) ? r : null;
}
