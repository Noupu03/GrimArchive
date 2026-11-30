using System.Collections.Generic;
using UnityEngine;
using GrimArchive.Wave;
using Haare.Util.Logger;

// 외부 충원병 한 명의 합류 상태 — 편입하기 전까지만 붙어 있다.
public sealed class ReinforcementTag
{
	public int Floor;
	public int RoomId;
	public int Population;
	public string ClassName;
	public int StuckTurns;
}

// 점령 거점의 외부 충원 — 정규 침공 파티가 충원병을 함께 데려오고(파티 구성 v0.9 4-2·4-4), 충원병은 원정 진형에 묶이지 않고 점령 병력의 현재 전방 거점으로 걸어가 도착한 순서대로 편입한다(4-5).
// 도착 예정 인구는 거점 부족분 계산에 한 번만 들어가고(IncomingPopulation), 점령 병력이 사라지면 합류 목적지를 잃은 충원병은 개인 행동으로 돌아간다.
public static class ReinforcementSystem
{
	const int StuckTurnLimit = 40; // 한 걸음도 못 다가간 틱 수 — 넘으면 합류를 포기한다(막힌 문·길 없음)

	static readonly List<Human> _enRoute = new List<Human>();

	public static int EnRouteCount => _enRoute.Count;

	// 이미 이 점령 병력으로 배정돼 이동 중인 충원 인구 — 외부 충원 부족분에서 같은 자리를 다시 보내지 않게 뺀다.
	public static int IncomingPopulation()
	{
		Prune();
		int n = 0;
		foreach (var h in _enRoute) if (h.reinforcement != null) n += h.reinforcement.Population;
		return n;
	}

	// 침공 파티가 출발할 때 함께 온 충원병을 던전 입구(목표 층 계단 도착 지점)에 세우고 합류 목적지로 보낸다. 반환값은 실제로 세운 인원.
	public static int Dispatch(GameSession session, WaveSpawner spawner, IReadOnlyList<ReinforcementPlan> plans, int floor)
	{
		if (session == null || spawner == null || plans == null) return 0;
		int count = 0;
		foreach (var plan in plans)
		{
			if (string.IsNullOrEmpty(plan.UnitType)) continue;
			if (!AIMovementHelper.TryResolveUnoccupiedStairArrival(session, floor, 0, out Vector2Int pos)) continue;
			Human human = spawner.InstantiatePreSpawnHumanAt(plan.UnitType, pos, floor);
			if (human == null) continue;

			human.reinforcement = new ReinforcementTag { Floor = plan.GarrisonFloor, RoomId = plan.GarrisonRoomId, Population = Mathf.Max(1, plan.Population), ClassName = plan.ClassName };
			human.currentWait = new WaitState { Reason = WaitReason.JoiningGarrison };
			_enRoute.Add(human);
			count++;
		}
		if (count > 0) LogHelper.Log(LogHelper.GAME, $"[충원] 외부 충원병 {count}명이 합류 목적지로 출발했습니다(도착 예정 인구 {IncomingPopulation()})");
		return count;
	}

	// TacticalFSMState.ExecuteWait가 JoiningGarrison 대기마다 부른다. Success = 대기 종료(편입 또는 포기), Running = 계속 이동.
	public static BTStatus Step(Human unit)
	{
		OccupationSystem occupation = unit.Session?.Occupation;
		ReinforcementTag tag = unit.reinforcement;
		if (tag == null || occupation == null) { Release(unit, "합류 표식 없음"); return BTStatus.Success; }

		// 합류 목적지는 시스템이 점령 병력의 현재 전방 거점으로 갱신한다 — 직접 만나거나 귀환 파티의 보고를 받을 필요가 없다(코어 점령 14-2장).
		if (!occupation.TryGetReinforcementDestination(out Room room, out Vector2Int pos))
		{
			Release(unit, "점령 병력이 사라져 합류 목적지를 잃음");
			return BTStatus.Success;
		}
		tag.Floor = room.Floor;
		tag.RoomId = room.RoomId;

		if (unit.currentFloor == room.Floor && occupation.IsGarrisonNearby(unit, room) && occupation.EnrollReinforcement(unit))
		{
			Forget(unit);
			unit.reinforcement = null;
			unit.currentWait = null;
			return BTStatus.Success;
		}

		if (unit.currentFloor == room.Floor)
		{
			int before = AIMovementHelper.ChebyshevDistance(unit.position, pos);
			AIMovementHelper.MoveTowardsPos(unit, pos);
			if (AIMovementHelper.ChebyshevDistance(unit.position, pos) < before) tag.StuckTurns = 0;
			else if (++tag.StuckTurns >= StuckTurnLimit) { Release(unit, "길이 막혀 합류하지 못함"); return BTStatus.Success; }
		}
		return BTStatus.Running;
	}

	// 합류를 포기한 충원병은 일반 인류처럼 개인 행동으로 돌아간다(편입하지 않는다).
	public static void Release(Human unit, string reason)
	{
		if (unit == null) return;
		LogHelper.Log(LogHelper.GAME, $"[충원] {unit.unitType?.typeName} 합류 중단 — {reason}");
		Forget(unit);
		unit.reinforcement = null;
		if (unit.currentWait != null && unit.currentWait.Reason == WaitReason.JoiningGarrison) unit.currentWait = null;
	}

	public static void Forget(Human unit) => _enRoute.Remove(unit);

	static void Prune() => _enRoute.RemoveAll(h => h == null || h.hp <= 0f || h.reinforcement == null);

	public static void ResetForTests() => _enRoute.Clear();
}
