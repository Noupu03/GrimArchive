using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

public sealed partial class DefensePlacementSystem
{
	const int NearbySearchReachabilityCandidates = 12; // 가까운 순으로 이 수만큼만 실제 경로(A*)를 조회한다

	// 걷기 명령만 접고 이동 기록은 남기는 내부 중단 — Unit.AbortMoveCommand가 부르는 OnMoveAborted가 기록을 지우지 않게 한다.
	bool _foldingCommand;

	// 사망자는 저장·예약을 모두 지운다.
	public void OnUnitDied(Unit unit)
	{
		if (unit == null) return;
		if (_records.Remove(unit)) _plannedDirty = true;
		_moves.Remove(unit);
		_holds.Remove(unit);
		RoomPopulation.Invalidate();
	}

	// 진화 결과 몸체·인구가 저장 위치에 안 맞으면 그 유닛의 저장만 해제한다(실제 소속·위치 불변). 코어 파괴는 일시적이라 지우지 않는다.
	public void OnUnitEvolved(Unit unit)
	{
		_plannedDirty = true;
		RoomPopulation.Invalidate();
		if (unit == null || !_records.TryGetValue(unit, out var record)) return;
		PlacementBlock block = CheckSave(unit, record.Floor, record.Tile);
		if (block == PlacementBlock.None || block == PlacementBlock.CoreDestroyed) return;

		LogHelper.Log(LogHelper.GAME, $"[배치] {unit.unitType?.typeName} 진화 뒤 저장 위치를 쓸 수 없어({block.ToKorean()}) 미배치로 돌립니다.");
		Unplace(unit);
		NoticeCenter.Instance?.PushMomentary($"{unit.unitType?.typeName}: 진화 뒤 몸이 저장 위치에 맞지 않아 방어 위치가 해제되었습니다.", NoticeCenter.WarningColor);
	}

	// 다른 플레이어 명령이 발행한 이동을 교체했다(BuildingManager.NotifyWorkerCommandChanged).
	public void OnPlayerCommandReplaced(Unit unit)
	{
		if (_issuing || unit == null) return;
		_moves.Remove(unit);
		_holds.Remove(unit);
		RoomPopulation.Invalidate();
	}

	// 도착 — 명령에 담긴 방향으로 그 자리에서 대기한다. A에 도착해도 B로 자동 재이동하지 않는다.
	public void OnMoveFinished(Unit unit)
	{
		if (unit == null || !_moves.TryGetValue(unit, out var move)) return;
		_moves.Remove(unit);
		ApplyHold(unit, unit.position, move.Facing);
		RoomPopulation.Invalidate();
	}

	public void OnMoveAborted(Unit unit)
	{
		if (unit == null || _foldingCommand) return;
		_moves.Remove(unit);
		RoomPopulation.Invalidate();
	}

	public void OnWorkTaskEnded(Unit unit)
	{
		if (unit != null) TryAutoReturn(unit);
	}

	// 건설 예약 충돌 점검(0.5초 실시간). 코어 파괴는 이미 승인한 이동을 멈추지 않으므로(1-11) 여기서 다루지 않는다.
	public void Tick(float unscaledDeltaTime)
	{
		if (Time.unscaledTime < _nextValidateTime) return;
		_nextValidateTime = Time.unscaledTime + ValidateIntervalSeconds;

		PruneUnmanageable();
		FlagReassignNeeds();
		ResolveBlockedMoves();
	}

	void PruneUnmanageable()
	{
		List<Unit> gone = null;
		foreach (var u in _records.Keys)
			if (!IsManageable(u)) (gone ??= new List<Unit>()).Add(u);
		foreach (var u in _moves.Keys)
			if (!IsManageable(u) && (gone == null || !gone.Contains(u))) (gone ??= new List<Unit>()).Add(u);
		if (gone != null)
			foreach (var u in gone) OnUnitDied(u);
	}

	// 저장 위치가 건설·재설치와 겹치면 위치·방향은 유지하고 표시만 켠다. 다시 쓸 수 있으면 표시를 끈다.
	void FlagReassignNeeds()
	{
		foreach (var record in _records.Values)
		{
			bool blocked = IsOccupiedByConstruction(record.Floor, record.Tile, record.Unit.FootprintSize);
			if (blocked == record.NeedsReassign) continue;
			record.NeedsReassign = blocked;
			LogHelper.Log(LogHelper.GAME, $"[배치] {record.Unit.unitType?.typeName} 방어 위치({record.Tile.x},{record.Tile.y}) {(blocked ? "가 건설 계획과 겹쳐 재지정이 필요합니다" : "를 다시 쓸 수 있습니다")}");
		}
	}

	// 이미 발행한 이동의 최종 몸체가 건설 예약과 겹치면 취소하지 않고(1-4 표2) 같은 목적 방에서 원래 목표와 가까우며 몸 전체가 들어가고 갈 수 있는 빈 위치로 바꾼다.
	// 그런 위치가 없으면 걷기만 접고 기다리되 목적 방의 '이동 중' 인원에는 계속 포함한다(자리가 나면 이어 간다). 중간 경로만 겹치는 경우는 최종 위치 충돌이 아니다.
	// 저장 위치·방향은 건드리지 않는다 — 저장 위치가 같이 겹치면 FlagReassignNeeds가 '재지정 필요'를 표시한다.
	void ResolveBlockedMoves()
	{
		List<IssuedMove> pending = null;
		foreach (var move in _moves.Values)
		{
			bool blocked = IsOccupiedByConstruction(move.Floor, move.Tile, move.Unit.FootprintSize);
			if (blocked || move.WaitingForSpace) (pending ??= new List<IssuedMove>()).Add(move);
		}
		if (pending == null) return;

		foreach (var move in pending)
		{
			Unit unit = move.Unit;
			if (!IsManageable(unit) || !_moves.TryGetValue(unit, out var current) || current != move) continue;

			bool originalFree = !IsOccupiedByConstruction(move.Floor, move.Tile, unit.FootprintSize);
			if (originalFree && !move.WaitingForSpace) continue;

			Vector2Int target = move.Tile;
			bool found = originalFree || TryFindNearbyBody(unit, move, out target);
			if (!found)
			{
				if (!move.WaitingForSpace) FoldIntoWaiting(move);
				continue;
			}

			LogHelper.Log(LogHelper.GAME, $"[배치] {unit.unitType?.typeName}의 이동 목적지({move.Tile.x},{move.Tile.y})가 건설 계획에 막혀 {(originalFree ? "다시 쓸 수 있어 이동을 이어 갑니다" : $"가까운 빈 위치({target.x},{target.y})로 바꿉니다")}");
			ReissueMove(move, target);
		}
	}

	// 걷기 명령만 접는다 — 이동 기록(WaitingForSpace)이 목적 방 '이동 중' 몫을 유지한다.
	void FoldIntoWaiting(IssuedMove move)
	{
		move.WaitingForSpace = true;
		Unit unit = move.Unit;
		_foldingCommand = true;
		try { if (unit.playerMoveTarget.HasValue && unit.isManualMoveCommand) unit.AbortMoveCommand(); }
		finally { _foldingCommand = false; }
		RoomPopulation.Invalidate();
		LogHelper.Log(LogHelper.GAME, $"[배치] {unit.unitType?.typeName}: 같은 방에 대신 설 빈 위치가 없어 제자리에서 기다립니다(목적 방 '이동 중' 인원은 유지)");
	}

	void ReissueMove(IssuedMove move, Vector2Int tile)
	{
		Unit unit = move.Unit;
		_issuing = true;
		try
		{
			unit.playerInteractTarget = null;
			unit.SetMoveCommand(tile, false, false);
			unit.isDefenseAutoReturn = move.Source == DefenseMoveSource.AutoReturn && (AIConfigLoader.Behavior?.defenseReturnYieldsToCombatEnabled ?? true);
		}
		finally { _issuing = false; }

		move.Tile = tile;
		move.WaitingForSpace = false;
		RoomPopulation.Invalidate();
	}

	// 같은 목적 방 안에서 원래 목표에 가까운 순으로, 몸 전체가 들어가고(건설·시설·문 아님) 다른 유닛의 방어 위치·이동 목적지와 겹치지 않으며 실제로 갈 수 있는 위치를 고른다.
	bool TryFindNearbyBody(Unit unit, IssuedMove move, out Vector2Int found)
	{
		found = default;
		if (!TryGetRoom(move.Floor, move.Tile, out Room room)) return false;

		Vector2Int footprint = unit.FootprintSize;
		var candidates = new List<(Vector2Int tile, float distance)>();
		RectInt bounds = room.Bounds;
		for (int x = bounds.xMin; x < bounds.xMax; x++)
			for (int y = bounds.yMin; y < bounds.yMax; y++)
			{
				var tile = new Vector2Int(x, y);
				if (tile == move.Tile) continue;
				if (CheckBody(move.Floor, tile, footprint, out Room bodyRoom) != PlacementBlock.None || bodyRoom != room) continue;
				if (OverlapsOtherCommitments(unit, move.Floor, tile, footprint)) continue;
				candidates.Add((tile, Vector2.Distance(tile, move.Tile)));
			}
		if (candidates.Count == 0) return false;

		candidates.Sort((a, b) => a.distance.CompareTo(b.distance));
		int tested = 0;
		foreach (var (tile, _) in candidates)
		{
			if (CanReach(unit, tile)) { found = tile; return true; }
			if (++tested >= NearbySearchReachabilityCandidates) break;
		}
		return false;
	}

	bool OverlapsOtherCommitments(Unit unit, int floor, Vector2Int tile, Vector2Int footprint)
	{
		foreach (var other in _records.Values)
		{
			if (other.Unit == unit || other.Floor != floor || !IsManageable(other.Unit)) continue;
			if (DefensePlacementMath.BodiesOverlap(tile, footprint, other.Tile, other.Unit.FootprintSize)) return true;
		}
		foreach (var other in _moves.Values)
		{
			if (other.Unit == unit || other.Floor != floor || !IsManageable(other.Unit)) continue;
			if (DefensePlacementMath.BodiesOverlap(tile, footprint, other.Tile, other.Unit.FootprintSize)) return true;
		}
		return false;
	}

	static bool CanReach(Unit unit, Vector2Int tile)
	{
		if (unit.position == tile) return true;
		return !(unit.MovementAlgorithm is AStarMovement astar) || astar.TryGetPathLength(unit, tile, out _, out _);
	}

	bool IsOccupiedByConstruction(int floor, Vector2Int tile, Vector2Int footprint)
	{
		PlacementBlock body = CheckBody(floor, tile, footprint, out _);
		return body == PlacementBlock.Facility || body == PlacementBlock.DoorOrStair || body == PlacementBlock.FrontZone;
	}
}
