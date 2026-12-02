using System.Collections.Generic;
using UnityEngine;

// 탐색 상태 — 전투·전술·플레이어 명령 조건이 없을 때 활성화. 항상 Priority > 0 이므로 기본 상태로
// 동작. BT: 계단이동 → 자유탐색. 플레이어 공격/이동 명령은 PlayerCommandFSMState로 분리됐다.
public class NavigationFSMState : IFSMState
{
	private readonly BTNode _bt;

	public NavigationFSMState()
	{
		_bt = new BTSelector(
			// 1. 계단 이동 (원본 StairsFSMState p=140)
			new BTSequence(
				new BTCondition(HasPendingStairs),
				new BTLeaf(MoveToStairs),
				new BTLeaf(CrossStairs)
			),
			// 2. 던전 입구 시퀀스 대기 — DungeonEntranceSystem이 0층 스폰~계단 도달까지 파티 진형을
			// 직접 제어하는 동안 자유탐색이 끼어들지 않게 막는다. pendingStairTargetFloor는 시퀀스가
			// 끝나야 세팅되므로 위 1번 계단 이동 분기와 겹치지 않는다.
			new BTSequence(
				new BTCondition(IsInDungeonEntranceSequence),
				new BTLeaf(HoldPosition)
			),
			// 3. 자유탐색 (원본 ExploreFSMState p=10)
			new BTLeaf(RandomExplore)
		);
	}

	// 항상 활성 — Combat/Tactical/PlayerCommand 조건이 없을 때 실질적인 기본값이 된다.
	public float GetPriority(Unit unit)    => AIConfigLoader.Behavior?.navigationPriority ?? 10f;
	public bool  IsSticky(Unit unit)       => false;
	public bool  ShouldInterrupt(Unit unit)=> true;
	public void  OnEnter(Unit unit)        { }
	public void  OnExit(Unit unit)         { }
	public BTStatus Tick(Unit unit)        => _bt.Tick(unit);
	public string   GetLabel(Unit unit)    => GetSubLabel(unit);

	// ── 조건 ─────────────────────────────────────────────────────

	private static bool HasPendingStairs(Unit unit)
	{
		if (!(unit is Human h)) return false;

		// 기존 조건: 루팅 등으로 인해 이미 계단으로 가야 하는 상태
		if (h.pendingStairTargetFloor.HasValue && h.pendingStairTargetFloor.Value != h.currentFloor)
			return true;

		// 0층(로비)은 웨이브가 시작될 때만 1층으로 넘어가야 한다(HumanWaveManager.StartWave 참고) —
		// 사전 스폰돼 대기 중 배회하던 유닛이 계단을 발견했다고 자동으로 건너가면 안 된다. 아래
		// "계단을 직접 발견하면 즉시 향한다" 자동화는 이미 던전에 진입한 뒤(1층 이상)에만 적용한다.
		if (h.currentFloor == 0) return false;

		// 유저 피드백 반영: 계단을 직접 눈으로 찾았다면(personalMap에 계단 위치가 밝혀졌다면),
		// 맵을 끝까지 밝히겠다고 역주행하지 않고 즉시 계단으로 향하도록 목표 층을 세팅합니다.
		if (h.Session?.cmap != null)
		{
			int nextFloor = h.currentFloor + 1;
			if (h.Session.cmap.TryGetStairPosition(h.currentFloor, nextFloor, out Vector2Int stairPos))
			{
				// 계단 블록(좌상단 좌표)을 한 번이라도 시야로 본 적이 있다면
				if (h.personalMap.IsTileRevealed(new Vector3Int(stairPos.x, stairPos.y, h.currentFloor)))
				{
					h.pendingStairTargetFloor = nextFloor;
					return true;
				}
			}
		}

		return false;
	}

	// ── 계단 ─────────────────────────────────────────────────────

	// GoapWorldState.DistanceToStairBlock 이식 — 2x2 블록 자체까지의 체비쇼프 거리
	internal static int DistanceToStairBlock(Vector2Int pos, Vector2Int stairBlockTopLeft)
	{
		int dx = Mathf.Max(Mathf.Max(stairBlockTopLeft.x - pos.x, 0), pos.x - (stairBlockTopLeft.x + 1));
		int dy = Mathf.Max(Mathf.Max(stairBlockTopLeft.y - pos.y, 0), pos.y - (stairBlockTopLeft.y + 1));
		return Mathf.Max(dx, dy);
	}

	// toFloor로 가는 계단 블록 바로 옆에서 비어 있는 가장 가까운 접근 타일 — 계단 블록 바로 옆 반경 1칸이 건물 등으로 막혀 있을 수 있어 반경을 넓혀 걸을 수 있는 타일이 있는 첫 반경을 쓴다(TryResolveUnoccupiedStairArrival과 같은 방식). 접근 타일 후보가 없으면 false. MoveToStairs와 후퇴 출구 이동(RetreatExit)이 공유한다.
	internal static bool TryResolveStairApproach(Human human, int toFloor, out Vector2Int best)
	{
		best = default;
		if (human.Session?.cmap == null) return false;

		List<Vector2Int> candidates = null;
		for (int radius = 1; radius <= AIMovementHelper.MaxStairSearchRadius; radius++)
		{
			if (human.Session.cmap.TryGetStairApproachCandidatesAtRadius(human.currentFloor, toFloor, radius, out var ring))
			{
				candidates = ring;
				break;
			}
		}
		if (candidates == null) return false;

		// 원본과 동일: 매 틱 비어있는 가장 가까운 후보 타일로 이동
		best = candidates[0];
		int bestScore = int.MaxValue;
		foreach (var c in candidates)
		{
			bool occupied = human.Session.unitGrid.TryGetValue(new Vector3Int(c.x, c.y, human.currentFloor), out Unit u)
				&& u != null && u != human && u.hp > 0;
			Vector2Int d = c - human.position;
			int score = (occupied ? 1000 : 0) + Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
			if (score < bestScore) { bestScore = score; best = c; }
		}
		return true;
	}

	private static BTStatus MoveToStairs(Unit unit)
	{
		if (!(unit is Human human) || !human.pendingStairTargetFloor.HasValue) return BTStatus.Failure;
		if (human.Session?.cmap == null) return BTStatus.Failure;
		human.GrantRoomLeave(); // 계단 이동은 방 이탈 금지의 예외(사용자 확정 2026-10-05)
		int toFloor = human.pendingStairTargetFloor.Value;

		if (!TryResolveStairApproach(human, toFloor, out Vector2Int best))
		{
			return RandomExplore(human);
		}

		if (human.position == best) return BTStatus.Success;
		AIMovementHelper.MoveTowardsPos(human, best);
		return BTStatus.Running;
	}

	// 계단 블록 곁에 도착한 유닛이 pendingStairTargetFloor로 실제로 층을 건넌다(후퇴 출구 이동도 이 리프를 그대로 쓴다). 건넜으면 Success, 아직이면 Running.
	internal static BTStatus CrossStairs(Unit unit)
	{
		if (!(unit is Human human) || !human.pendingStairTargetFloor.HasValue) return BTStatus.Failure;
		if (human.Session?.cmap == null) return BTStatus.Failure;
		int fromFloor = human.currentFloor;
		int toFloor   = human.pendingStairTargetFloor.Value;

		if (!human.Session.cmap.TryGetStairPosition(fromFloor, toFloor, out Vector2Int stairPos))
			return BTStatus.Running;
		if (DistanceToStairBlock(human.position, stairPos) > (AIConfigLoader.Behavior?.stairArrivalRadius ?? 1))
			return BTStatus.Running;

		// 유닛끼리 겹치는 걸 막기 위해 MoveToStairs(접근 측)와 동일하게 여러 후보 중 점유 안 된 칸을
		// 고른다. 후보가 전부 점유돼 있으면 실패로 보고 다음 틱에 재시도한다.
		if (!AIMovementHelper.TryResolveUnoccupiedStairArrival(human.Session, toFloor, fromFloor, out Vector2Int arrivePos))
			return BTStatus.Running;

		Vector2Int oldPos = human.position;
		int oldFloor = human.currentFloor;
		human.Session.UnregisterUnitPos(human, oldPos);
		human.currentFloor = toFloor;
		human.position     = arrivePos;
		// TryResolveUnoccupiedStairArrival이 확인한 시점과 이 등록 시점 사이에 다른 경로가 같은 칸을
		// 먼저 차지했을 수 있는 최종 안전망 — 유닛끼리는 어떤 상황에서도 겹치면 안 된다.
		if (!human.Session.RegisterUnitPos(human, human.position))
		{
			human.currentFloor = oldFloor;
			human.position = oldPos;
			human.Session.RegisterUnitPos(human, oldPos);
			return BTStatus.Running;
		}
		human.pendingStairTargetFloor  = null;
		human.currentExplorationTarget = null; // 층 이동 후 이전 층 BFS 타깃을 초기화 — 새 층에서 처음부터 탐색
		// 던전 입구 시퀀스 중이었다면 실제로 층을 건너는 이 순간 개인별로 해제한다 — 파티 전체가 건널 때까지 기다리지 않는다(DungeonEntranceSystem.Finish() 참고). 평소 계단 이동엔 항상 false였던 값이라 무해한 재대입이다.
		human.isInDungeonEntranceSequence = false;
		human.Generate?.TriggerAnim(human, AnimSlot.UseStairs);
		MapObservation.OnStairsCrossed(human, fromFloor, stairPos, toFloor, arrivePos); // 지도 보고: 층 연결을 직접 건너서 확인했다
		return BTStatus.Success;
	}



	// 몬스터 소집 배치(MusterFSMState)는 R키 배치모드 전체와 함께 폐기됐다 — HoldPosition은 아래
	// 던전 입구 시퀀스 대기 분기만 남아서 계속 재사용한다.
	private static BTStatus HoldPosition(Unit unit) => BTStatus.Running;

	// ── 던전 입구 시퀀스 대기 ──────────────────────────────────────

	private static bool IsInDungeonEntranceSequence(Unit unit) => unit is Human h && h.isInDungeonEntranceSequence;

	// ── 자유탐색 ─────────────────────────────────────────────────

	private static BTStatus RandomExplore(Unit unit)
	{
		FactionData data = unit is Human ? Unit.humanFactionData : Unit.monsterFactionData;
		int fi = unit.currentFloor;
		if (data.discoveredMap == null || fi >= data.discoveredMap.Length || data.discoveredMap[fi] == null)
		{
			MoveRandomlyValid(unit);
			return BTStatus.Running;
		}

		int mapW = data.discoveredMap[fi].GetLength(0);
		int mapH = data.discoveredMap[fi].GetLength(1);

		// --- BFS 캐싱 로직 ---
		Human h = unit as Human;
		bool needsNewTarget = true;
		if (unit.currentExplorationTarget.HasValue)
		{
			Vector2Int cTarget = unit.currentExplorationTarget.Value;
			int targetTerrain = h != null ? h.personalMap.GetTileTerrain(new Vector3Int(cTarget.x, cTarget.y, fi)) : data.discoveredMap[fi][cTarget.x, cTarget.y];
			// 방 범위가 걸린 인류는 이전 방에서 잡아 둔 타겟을 새 방에 들어온 뒤에도 쫓지 않는다 — 방 밖 타겟이면 다시 고른다.
			bool outsideRoom = h != null && h.TryGetExplorationBounds(out RectInt boundCheck) && !boundCheck.Contains(cTarget);
			if (targetTerrain == 0 && !outsideRoom) // 아직 미탐색 상태라면 기존 타겟 유지
			{
				needsNewTarget = false;
			}
		}

		Vector2Int? target = unit.currentExplorationTarget;
		if (needsNewTarget)
		{
			target = FindNearestUnexploredTarget(unit, data, fi, mapW, mapH);
			unit.currentExplorationTarget = target;
			// G: BFS(최대 3만 노드)와 A*(최대 5만 회)를 같은 틱에 돌리면 스파이크가 발생한다.
			// 타깃을 찾았으면 이번 틱은 BFS로 끝내고, A*는 다음 틱에 처리한다.
			if (target.HasValue) return BTStatus.Running;
		}
		// ---------------------

		if (target.HasValue)
		{
			if (unit.MovementAlgorithm != null && unit.MovementAlgorithm.TryGetNextStep(unit, target.Value, out Dir nextDir))
			{
				Vector2Int nextPos = unit.position + unit.GetDirVector(nextDir);
				if (!unit.CanMove(nextPos, ignoreUnits: true))
				{
					// 물리적인 벽인데 시야가 놓쳤다면, 뇌(discoveredMap)와 개인 지도에 벽(2)으로 강제 각인!
					if (nextPos.x >= 0 && nextPos.x < mapW && nextPos.y >= 0 && nextPos.y < mapH)
					{
						data.discoveredMap[fi][nextPos.x, nextPos.y] = 2;
						if (h != null) h.personalMap.RevealTile(new Vector3Int(nextPos.x, nextPos.y, fi), true);
					}
					unit.currentExplorationTarget = null; // 타겟 초기화
					unit.exploreStuckTurns = 0;
				}
				else
				{
					Vector2Int oldPos = unit.position;
					unit.Move(nextDir);

					if (unit.position == oldPos)
					{
						MoveRandomlyValid(unit);
					}

					// 다음 걸음이 벽이 아니라 아군에게 막혔는데 A* 스텝·랜덤 대체가 모두 실패해도 target을 놓지 않으면 좁은 통로 코너에서 서로를 영구히 막는다 — 몇 틱 연속 제자리면 포기하고 다른 목표로 넘어간다(CoreAttack/Investigate와 같은 stuck 패턴).
					if (unit.position == oldPos)
					{
						unit.exploreStuckTurns++;
						int limit = AIConfigLoader.Behavior?.exploreStuckTurnLimit ?? 4;
						if (unit.exploreStuckTurns >= limit)
						{
							unit.exploreStuckTurns = 0;
							unit.currentExplorationTarget = null;
							unit.currentAlertSearch = new AlertSearchState();
						}
					}
					else
					{
						unit.exploreStuckTurns = 0;
					}
				}
			}
			else
			{
				// A* 탐색 실패 — 닿을 수 없는 미탐색 목표(적 소유 닫힌 문·점유·함정 구역·가려진 코너 등)다. 지형을 벽으로 위조하지 않고 '막힘 기록'만 남겨 아는 정보가 바뀔 때까지 다시 고르지 않는다(04번 9장). 끄면 예전처럼 그 타일을 벽으로 기록한다.
				if (AIConfigLoader.Behavior?.exploreBlockedRecordEnabled ?? true)
				{
					RouteAssessment.MarkExploreBlocked(unit, target.Value);
				}
				else
				{
					data.discoveredMap[fi][target.Value.x, target.Value.y] = 2;
					if (h != null) h.personalMap.RevealTile(new Vector3Int(target.Value.x, target.Value.y, fi), true);
				}
				
				unit.currentExplorationTarget = null; // 영원히 A* 5만번 도는 것을 방지
				unit.exploreStuckTurns = 0;
				MoveRandomlyValid(unit);
			}
		}
		else
		{
			unit.exploreStuckTurns = 0;
			// 방 안에 확인할 곳이 더 없는 인류는 무작위로 배회하지 않고 진형 자리에 합류한다(05번 8장, HumanIdleSystem).
			if (h != null && h.TryGetExplorationBounds(out _)) return HumanIdleSystem.Step(h);
			MoveRandomlyValid(unit);
		}
		return BTStatus.Running;
	}

	// 1칸 인접 이동에 A*(TryGetNextStep)를 쓰면 _cacheTarget을 인접 좌표로 덮어써 다음 틱 탐색 A*가 캐시 미스를 낸다 — CanMove로 직접 검사해 우회한다(방 제한/코너 커팅 검사는 AIMovementHelper.TryMoveRandomlyWithinRadius, IdleFSMState와 공유). 방 범위가 걸린 인류는 폴백 배회도 방 안(문 타일 제외)에 묶는다.
	private static void MoveRandomlyValid(Unit unit)
		=> AIMovementHelper.TryMoveRandomlyWithinRadius(unit, forceRoomConfine: unit is Human h && h.TryGetExplorationBounds(out _));

	private static Vector2Int? FindNearestUnexploredTarget(Unit unit, FactionData data, int fi, int mapW, int mapH)
	{
		// 인류(방 제한 없이 던전 전체를 탐사)는 personalMap이 RevealTile마다 유지하는 프론티어 집합에서 바로 최근접 후보를 찾는다 — BFS로 매번 전체를 훑으면 탐사가 진행될수록 비용이 늘기 때문이다. 방 제한 유닛(몬스터)은 범위가 좁아 BFS를 둔다. 막힘 기록된 미탐색 타일은 다시 고르지 않으며 기록이 없으면 null이다.
		var blocked = RouteAssessment.CreateExploreBlockFilter(unit);
		if (unit is Human explorer)
		{
			// 개인이 임의로 다음 방에 들어가지 않는다(04번 10장·05번 1장) — 프론티어도 지금 방 안에서만 고르며, 없으면 null(할 일 없는 개인의 합류).
			if (explorer.TryGetExplorationBounds(out RectInt roomBounds))
				return explorer.personalMap.TryGetNearestFrontierTileInBounds(fi, unit.position, roomBounds, out Vector2Int inRoomTarget, blocked) ? inRoomTarget : (Vector2Int?)null;
			return explorer.personalMap.TryGetNearestFrontierTile(fi, unit.position, out Vector2Int frontierTarget, blocked)
				? frontierTarget
				: (Vector2Int?)null;
		}

		if (data.bfsVisitedGrid == null || data.bfsVisitedGrid.GetLength(0) < mapW || data.bfsVisitedGrid.GetLength(1) < mapH)
		{
			data.bfsVisitedGrid = new int[mapW + 20, mapH + 20];
		}

		data.bfsVisitToken++;
		if (data.bfsVisitToken == 0) data.bfsVisitToken = 1;

		// 방 제한 유닛은 자기 방 안에서만 탐색한다 — 방 밖 타일을 BFS 목표로 잡으면 A* 실패 →
		// MoveRandomlyValid 반복 호출 사이클이 발생한다.
		bool roomConfined = AIMovementHelper.IsRoomConfined(unit);
		Room myRoom = null;
		if (roomConfined && unit.Session?.roomGrid != null)
			unit.Session.roomGrid.TryGetValue(new Vector3Int(unit.position.x, unit.position.y, fi), out myRoom);

		var q = data.bfsQueue;
		q.Clear();
		q.Enqueue(unit.position);
		data.bfsVisitedGrid[unit.position.x, unit.position.y] = data.bfsVisitToken;

		int maxSearchNodes = 30000; // 맵 횡단을 위해 탐색 범위를 크게 확장
		int iter = 0;

		Human h = unit as Human;

		while (q.Count > 0 && iter < maxSearchNodes)
		{
			iter++;
			Vector2Int cur = q.Dequeue();

			// FactionData(공유 지도)가 아닌 각 유닛의 개인 지도를 기준으로 안 가본 곳을 판별합니다.
			// 공유 지도를 쓰면 남이 밝힌 곳을 자기도 가본 줄 알고 구석에서 영원히 방황하게 됩니다.
			int currentTerrain = h != null ? h.personalMap.GetTileTerrain(new Vector3Int(cur.x, cur.y, fi)) : data.discoveredMap[fi][cur.x, cur.y];
			if (currentTerrain == 0)
			{
				if (blocked != null && blocked(cur)) continue; // 막힘 기록된 미탐색 타일은 목표로 삼지 않고 그 너머로 확장하지도 않는다
				return cur; // 어둠(미탐색) 발견 시 최종 목적지(Target) 좌표 반환
			}

			for (int i = 0; i < 8; i++)
			{
				Dir d = (Dir)i;
				Vector2Int next = cur + unit.GetDirVector(d);

				if (next.x < 0 || next.x >= mapW || next.y < 0 || next.y >= mapH) continue;
				if (data.bfsVisitedGrid[next.x, next.y] == data.bfsVisitToken) continue;

				// 방 제한 유닛: 방 밖 타일은 BFS에서 완전히 제외한다.
				if (roomConfined && myRoom != null && unit.Session?.roomGrid != null)
				{
					if (!unit.Session.roomGrid.TryGetValue(new Vector3Int(next.x, next.y, fi), out Room nextRoom) || nextRoom != myRoom)
					{
						data.bfsVisitedGrid[next.x, next.y] = data.bfsVisitToken; // 재방문 방지
						continue;
					}
				}

				int nextTerrain = h != null ? h.personalMap.GetTileTerrain(new Vector3Int(next.x, next.y, fi)) : data.discoveredMap[fi][next.x, next.y];
				if (nextTerrain == 2) continue; // 벽 패스

				data.bfsVisitedGrid[next.x, next.y] = data.bfsVisitToken;
				q.Enqueue(next);
			}
		}

		return null;
	}

	// ── 라벨 ──────────────────────────────────────────────────────

	private static string GetSubLabel(Unit unit)
	{
		if (HasPendingStairs(unit)) return "탐색(계단)";
		return "탐색(탐험)";
	}
}
