using System;
using System.Collections.Generic;
using UnityEngine;

// 세션 상태(유닛·방)를 읽어 방 인원수를 모은다. 승인한 이동 = 플레이어 이동 명령(isManualMoveCommand + playerMoveTarget) — 이동 적용·일반 우클릭 이동·작업 이동·자동 복귀가 모두 같은 필드를 쓴다.
public static class RoomPopulation
{
	static readonly Dictionary<Room, RoomPopulationBreakdown> _cache = new Dictionary<Room, RoomPopulationBreakdown>();
	static readonly Dictionary<Room, int> _totals = new Dictionary<Room, int>();
	static int _builtFrame = -1;
	static int _version;
	static int _builtVersion = -1;

	// 이동 명령을 새로 발행·취소한 직후 같은 프레임의 조회가 낡은 값을 보지 않게 한다.
	public static void Invalidate() => _version++;

	// 이 유닛이 승인받은 이동의 목적 방 — 이동 명령이 없거나 목적지가 방 밖이면 null.
	public static Room ApprovedDestination(GameSession session, Unit unit)
	{
		if (session == null || unit == null) return null;
		// 건설에 막혀 자리를 기다리는 방어 이동은 명령이 접혀 있어도 목적 방의 '이동 중'에 계속 포함한다(배치모드 1-4 표2).
		if (DefensePlacementSystem.Instance != null && DefensePlacementSystem.Instance.TryGetWaitingRoom(unit, out Room waiting)) return waiting;
		if (!unit.isManualMoveCommand || !unit.playerMoveTarget.HasValue) return null;
		Vector2Int t = unit.playerMoveTarget.Value;
		if (!session.roomGrid.TryGetValue(new Vector3Int(t.x, t.y, unit.currentFloor), out Room dest) || dest == null) return null;
		return dest.Floor == unit.currentFloor ? dest : null;
	}

	// 지금 이 유닛의 인구가 집계되는 방 — 타 방 이동을 승인했으면 목적 방, 아니면 현재 방.
	public static Room CountedRoom(GameSession session, Unit unit)
	{
		Room dest = ApprovedDestination(session, unit);
		return dest != null && dest != unit.currentRoom ? dest : unit.currentRoom;
	}

	public static bool IsCountedElsewhere(GameSession session, Unit unit)
	{
		Room counted = CountedRoom(session, unit);
		return counted != null && counted != unit.currentRoom;
	}

	public static RoomPopulationBreakdown Get(Room room)
	{
		if (room == null) return default;
		EnsureBuilt();
		return _cache.TryGetValue(room, out var b) ? b : default;
	}

	public static int Total(Room room) => Get(room).Total;

	// 이번 명령으로 유닛마다 집계되는 방이 바뀐다고 보고 정원을 검사한다. dest가 null이면 이동 없이 현재 방에 머무는 명령(작업·진화·이동 취소)이다.
	// 정원이 모자라면 false와 함께 넘치는 방을 돌려준다 — 호출부가 새 명령 전체를 거절한다.
	public static bool CanAdmit(GameSession session, IReadOnlyList<(Unit unit, Room dest)> moves, out Room overflowRoom)
	{
		overflowRoom = null;
		if (session == null || moves == null || moves.Count == 0) return true;

		EnsureBuilt();
		var shifts = new List<RoomPopulationMath.Shift<Room>>(moves.Count);
		var seen = new HashSet<Unit>();
		foreach (var (unit, dest) in moves)
		{
			if (unit == null || !unit.IsPlayerMonsterFaction || unit.hp <= 0f || !seen.Add(unit)) continue;
			Room from = CountedRoom(session, unit);
			Room to = dest != null && dest != unit.currentRoom ? dest : unit.currentRoom;
			shifts.Add(new RoomPopulationMath.Shift<Room>(unit.populationCost, from, to));
		}
		return !RoomPopulationMath.TryFindOverflow(_totals, shifts, r => r.MaxPopulation, out overflowRoom);
	}

	public static bool CanAdmit(GameSession session, Unit unit, Room dest, out Room overflowRoom)
		=> CanAdmit(session, new[] { (unit, dest) }, out overflowRoom);

	static void EnsureBuilt()
	{
		if (_builtFrame == Time.frameCount && _builtVersion == _version) return;
		_builtFrame = Time.frameCount;
		_builtVersion = _version;
		_cache.Clear();
		_totals.Clear();

		GameSession session = GameSession.Instance;
		if (session?.allRooms == null) return;

		var inside = new Dictionary<Room, int>();
		var incoming = new Dictionary<Room, int>();
		var evolution = new Dictionary<Room, int>();

		foreach (Room room in session.allRooms)
		{
			if (room == null) continue;
			foreach (Unit u in room.ContainedUnits)
			{
				if (u == null || u.hp <= 0f || !u.IsPlayerMonsterFaction) continue;
				if (IsCountedElsewhere(session, u)) continue; // 타 방 이동을 승인한 유닛은 출발 방에서 즉시 뺀다
				int pop = Math.Max(0, u.populationCost);
				inside[room] = (inside.TryGetValue(room, out int n) ? n : 0) + pop;
				if (u.IsInEvolutionPresentation)
				{
					int extra = DefensePlacementMath.EvolutionExtraPopulation(u.activeEvolutionSession.Definition.PostEvolutionPopulationCost, pop);
					if (extra > 0) evolution[room] = (evolution.TryGetValue(room, out int e) ? e : 0) + extra;
				}
			}
		}

		if (session.units != null)
		{
			foreach (Unit u in session.units)
			{
				if (u == null || u.hp <= 0f || !u.IsPlayerMonsterFaction) continue;
				if (!IsCountedElsewhere(session, u)) continue;
				Room dest = ApprovedDestination(session, u);
				incoming[dest] = (incoming.TryGetValue(dest, out int n) ? n : 0) + Math.Max(0, u.populationCost);
			}
		}

		foreach (Room room in session.allRooms)
		{
			if (room == null) continue;
			inside.TryGetValue(room, out int i);
			incoming.TryGetValue(room, out int m);
			evolution.TryGetValue(room, out int e);
			var b = new RoomPopulationBreakdown(i, m, e);
			_cache[room] = b;
			_totals[room] = b.Total;
		}
	}
}
