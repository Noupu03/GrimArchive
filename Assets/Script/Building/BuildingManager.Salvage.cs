using System.Collections.Generic;
using UnityEngine;

// 플레이어 몬스터의 시설 회수물 되찾기(우클릭)와 시체 부수기(정보창 버튼) — 파티 임무 달성 결과 명세 6장.
public partial class BuildingManager
{
	// ── 명령 ──

	// 회수물을 주워 시체 보관·정제 시설까지 옮기면 원래 시설 비용의 20%를 돌려받는다(지급 시점은 사용자 확정).
	// 이미 회수물을 나르는 중이면 내려놓지 않고 소지 한도 안에서 하나 더 든다.
	public bool TryCommandSalvageRetrieve(Unit carrier, InteractableObject salvage)
	{
		if (!CarrySystem.Enabled || !CarrySystem.IsSalvage(salvage) || carrier == null || carrier.hp <= 0f || !carrier.IsPlayerMonsterFaction || carrier.IsInEvolutionPresentation)
			return false;
		if (carrier.currentFloor != salvage.Position.z)
		{
			NoticeCenter.Instance?.PushMomentary("같은 층에 있는 아군 몬스터에게만 회수를 명령할 수 있습니다.", NoticeCenter.WarningColor);
			return false;
		}
		if (carrier.salvagePickupQueue.Contains(salvage)) return true;

		int held = 0;
		foreach (var s in carrier.carriedSalvage) held += Mathf.Max(1, s.CarryUnits);
		foreach (var s in carrier.salvagePickupQueue) held += Mathf.Max(1, s.CarryUnits);
		int capacity = CarryMath.MonsterCapacityUnits(carrier.FootprintSize);
		if (!CarryMath.CanCarry(held, Mathf.Max(1, salvage.CarryUnits), capacity))
		{
			NoticeCenter.Instance?.PushMomentary($"소지 한도가 부족합니다. ({held}/{capacity}개분)", NoticeCenter.WarningColor);
			return false;
		}

		BuildingData depot = FindNearestSalvageDepot(carrier.currentFloor, carrier.position);
		if (depot == null)
		{
			NoticeCenter.Instance?.PushMomentary("회수물을 옮길 시체 보관·정제 시설이 없습니다.", NoticeCenter.WarningColor);
			return false;
		}

		Vector2Int target = new Vector2Int(salvage.Position.x, salvage.Position.y);
		if (!RoomAllowsWorkCommand(carrier, target)) return false;
		if (held == 0) NotifyWorkerCommandChanged(carrier);
		carrier.salvagePickupQueue.Add(salvage);
		carrier.targetRefineryForCarry = depot;
		MoveBeside(carrier, target, Vector2Int.one);
		return true;
	}

	// 시체 정보창의 [부수기] — 같은 층에서 가장 가까운 한가한 내 몬스터가 가서 없앤다(사용자 확정).
	public bool TryCommandCorpseBreak(InteractableObject corpse)
	{
		GameSession session = GameSession.Instance;
		if (!CarrySystem.Enabled || session == null || corpse?.CorpseEconomyData == null || corpse.IsCollected) return false;

		Vector2Int target = new Vector2Int(corpse.Position.x, corpse.Position.y);
		Unit best = null;
		float bestDist = float.MaxValue;
		foreach (var u in session.units)
		{
			if (u == null || u.hp <= 0f || !u.IsPlayerMonsterFaction || u.currentFloor != corpse.Position.z) continue;
			if (u.IsStunnedOrEvolving || u.IsInCombatOrAlertState || u.IsOnWorkDuty || u.HasForcedPlayerMove || u.IsInsideFacility) continue;
			float d = Vector2Int.Distance(u.position, target);
			if (d < bestDist) { bestDist = d; best = u; }
		}
		if (best == null)
		{
			NoticeCenter.Instance?.PushMomentary("같은 층에 지금 보낼 수 있는 몬스터가 없습니다.", NoticeCenter.WarningColor);
			return false;
		}
		if (!RoomAllowsWorkCommand(best, target)) return false;
		NotifyWorkerCommandChanged(best);
		best.corpseBreakTarget = corpse;
		MoveBeside(best, target, Vector2Int.one);
		return true;
	}

	// ── 진행 ──

	private void TickSalvageAndCorpseBreak(GameSession session, float dt)
	{
		for (int i = 0; i < session.units.Count; i++)
		{
			Unit u = session.units[i];
			if (u == null || u.hp <= 0f || !u.IsPlayerMonsterFaction) continue;
			if (u.corpseBreakTarget != null) TickCorpseBreak(session, u, dt);
			else if (u.salvagePickupQueue.Count > 0) TickSalvagePickup(session, u);
			else if (u.carriedSalvage.Count > 0) TickSalvageDelivery(u);
		}
	}

	private void TickSalvagePickup(GameSession session, Unit u)
	{
		InteractableObject target = u.salvagePickupQueue[0];
		if (!CarrySystem.IsSalvage(target)) // 다른 대상이 먼저 가져갔다
		{
			u.salvagePickupQueue.RemoveAt(0);
			if (u.salvagePickupQueue.Count == 0 && u.carriedSalvage.Count == 0) u.targetRefineryForCarry = null;
			else HeadToNextSalvageStop(u);
			return;
		}
		Vector2Int pos = new Vector2Int(target.Position.x, target.Position.y);
		if (!IsBeside(u, target)) { ResumeCarryMove(u, pos, Vector2Int.one); return; }
		if (!CanRegrab(u)) return;

		CarrySystem.Remove(session, target);
		u.salvagePickupQueue.RemoveAt(0);
		u.carriedSalvage.Add(target);
		HeadToNextSalvageStop(u);
	}

	private void HeadToNextSalvageStop(Unit u)
	{
		if (u.salvagePickupQueue.Count > 0)
		{
			InteractableObject next = u.salvagePickupQueue[0];
			MoveBeside(u, new Vector2Int(next.Position.x, next.Position.y), Vector2Int.one);
		}
		else if (u.targetRefineryForCarry != null)
			MoveBeside(u, u.targetRefineryForCarry.Origin2D, u.targetRefineryForCarry.Footprint);
	}

	private void TickSalvageDelivery(Unit u)
	{
		BuildingData depot = u.targetRefineryForCarry;
		if (depot == null || !_allBuildings.Contains(depot) || IsRefineryBeingDismantled(depot))
		{
			depot = FindNearestSalvageDepot(u.currentFloor, u.position);
			if (depot == null)
			{
				DropSalvage(u);
				u.targetRefineryForCarry = null;
				return;
			}
			u.targetRefineryForCarry = depot;
			MoveBeside(u, depot.Origin2D, depot.Footprint);
		}
		if (!WorkSpeedMath.IsOrthogonallyAdjacent(depot.Origin2D, depot.Footprint, u.position, u.FootprintSize))
		{
			ResumeCarryMove(u, depot.Origin2D, depot.Footprint);
			return;
		}

		foreach (var salvage in u.carriedSalvage) RefundSalvage(salvage);
		u.carriedSalvage.Clear();
		EndCarryTask(u);
	}

	private void RefundSalvage(InteractableObject salvage)
	{
		if (resourceManager == null || salvage.FacilityLootCost == null) return;
		var text = new List<string>();
		foreach (var kv in salvage.FacilityLootCost)
		{
			double amount = kv.Value * CarrySystem.SalvageRefundRate;
			if (amount <= 0.0) continue;
			ResourceAccount account = kv.Key == ResourceType.LifeEnergy ? resourceManager.LifeEnergyAccount : resourceManager.SoulShardAccount;
			account.Credit(amount, ResourceCreditSource.SelfFacilityDemolishRecovery);
			text.Add($"{EconomyMath.GetDisplayName(kv.Key)} +{amount:0.#}");
		}
		if (text.Count > 0) NoticeCenter.Instance?.PushMomentary($"시설 회수물 회수: {string.Join(", ", text)}", NoticeCenter.QuestCompleteColor);
	}

	private void TickCorpseBreak(GameSession session, Unit u, float dt)
	{
		InteractableObject corpse = u.corpseBreakTarget;
		CorpseRecord record = corpse.CorpseEconomyData;
		if (corpse.IsCollected || record == null) // 누가 가져갔거나 이미 없어졌다
		{
			u.corpseBreakTarget = null;
			EndCarryTask(u);
			return;
		}
		Vector2Int pos = new Vector2Int(corpse.Position.x, corpse.Position.y);
		if (!IsBeside(u, corpse)) { ResumeCarryMove(u, pos, Vector2Int.one); return; }
		if (u.IsFighting || u.IsStunnedOrEvolving) return;

		record.Hp = CarrySystem.CorpseHp(record) - CarrySystem.CorpseBreakDamagePerSecond * dt;
		if (record.Hp > 0f) return;
		record.Hp = 0f;
		CarrySystem.Remove(session, corpse);
		corpse.IsCollected = true;
		CarrySystem.Spill(session, corpse);
		u.corpseBreakTarget = null;
		EndCarryTask(u);
	}

	// ── 내려놓기 ──

	private void DropSalvage(Unit u)
	{
		GameSession session = GameSession.Instance;
		if (u.carriedSalvage.Count == 0 || session == null) return;
		CarrySystem.TryFindDropTile(session, u.position, u.FootprintSize, u.currentFloor, out Vector3Int tile);
		foreach (var s in u.carriedSalvage) CarrySystem.Place(session, s.CloneForDrop(CarrySystem.NextDropId(s), tile));
		u.carriedSalvage.Clear();
	}

	// 교전에 들어간 운반 몬스터가 시체·회수물을 내려놓고, 전투 뒤 다시 줍도록 목표로 남긴다. 놓을 빈 칸이 없으면 false(든 채 싸운다).
	public bool TryDropLoadForCombat(Unit u)
	{
		GameSession session = GameSession.Instance;
		if (u == null || session == null || (u.carriedCorpse == null && u.carriedSalvage.Count == 0)) return true;
		Vector3Int tile = new Vector3Int(u.position.x, u.position.y, u.currentFloor);
		bool hasSpace = CarrySystem.TryFindDropTile(session, u.position, u.FootprintSize, u.currentFloor, out Vector3Int free);
		if (CarrySystem.Enabled && !hasSpace) return false;
		if (CarrySystem.Enabled) u.combatDroppedAt = session.ElapsedGameSeconds;

		if (u.carriedCorpse != null)
		{
			InteractableObject dropped = DropCorpseToField(u.carriedCorpse, tile, livingCarrier: u, carrierCorpseOnSameTile: null,
				exactTile: CarrySystem.Enabled ? free : (Vector3Int?)null);
			u.carriedCorpse = null;
			if (dropped != null && u.targetRefineryForCarry != null)
			{
				u.pendingCorpsePickupTarget = dropped;
				IssueInternalEconomyMove(u, new Vector2Int(dropped.Position.x, dropped.Position.y));
			}
			else u.targetRefineryForCarry = null;
		}

		if (u.carriedSalvage.Count > 0)
		{
			var dropped = new List<InteractableObject>(u.carriedSalvage.Count);
			CarrySystem.TryFindDropTile(session, u.position, u.FootprintSize, u.currentFloor, out Vector3Int at);
			foreach (var s in u.carriedSalvage)
			{
				InteractableObject copy = s.CloneForDrop(CarrySystem.NextDropId(s), at);
				CarrySystem.Place(session, copy);
				dropped.Add(copy);
			}
			u.carriedSalvage.Clear();
			u.salvagePickupQueue.InsertRange(0, dropped);
			MoveBeside(u, new Vector2Int(at.x, at.y), Vector2Int.one);
		}
		return true;
	}

	// ── 보조 ──

	// 교전 때문에 내려놓은 짐은 전투·경계가 끝난 뒤에 다시 줍는다 — 바로 곁에 놓았으므로 이 확인이 없으면 같은 순간에 다시 집는다.
	private static bool CanRegrab(Unit u)
	{
		if (!u.combatDroppedAt.HasValue) return true;
		double now = GameSession.Instance != null ? GameSession.Instance.ElapsedGameSeconds : 0.0;
		if (u.IsInCombatOrAlertState || now - u.combatDroppedAt.Value < RegrabDelaySeconds) return false;
		u.combatDroppedAt = null;
		return true;
	}

	private const double RegrabDelaySeconds = 1.0; // 피격이 전투 상태로 이어지기까지의 틈

	private BuildingData FindNearestSalvageDepot(int floor, Vector2Int from)
	{
		BuildingData best = null;
		float bestDist = float.MaxValue;
		foreach (var b in _allBuildings)
		{
			if (b == null || b.Kind != FacilityKind.CorpseRefinery || b.Position.z != floor || !b.IsFormallyInstalled || IsRefineryBeingDismantled(b)) continue;
			float d = Vector2Int.Distance(from, b.Origin2D);
			if (d < bestDist) { bestDist = d; best = b; }
		}
		return best;
	}

	private static bool IsBeside(Unit u, InteractableObject obj)
		=> obj.IsAdjacentTo(u.position, 1) || WorkSpeedMath.IsOrthogonallyAdjacent(new Vector2Int(obj.Position.x, obj.Position.y), Vector2Int.one, u.position, u.FootprintSize);

	// 대상 곁의 빈 칸으로 보낸다(회수물이 놓인 칸 자체는 지나갈 수 없다).
	private void MoveBeside(Unit u, Vector2Int origin, Vector2Int footprint)
		=> IssueInternalEconomyMove(u, TryPickNearestAdjacentWorkTile(origin, footprint, u, out Vector2Int slot) ? slot : origin);

	// 전투·경계에 밀렸던 운반 이동을 다시 건다.
	private void ResumeCarryMove(Unit u, Vector2Int origin, Vector2Int footprint)
	{
		if (u.playerMoveTarget.HasValue || u.isHalted || u.IsInCombatOrAlertState || u.IsStunnedOrEvolving) return;
		MoveBeside(u, origin, footprint);
	}

	private static void EndCarryTask(Unit u)
	{
		u.targetRefineryForCarry = null;
		u.suppressEconomyCommandHook = true;
		u.ClearPlayerCommand();
		u.suppressEconomyCommandHook = false;
		DefensePlacementSystem.Instance?.OnWorkTaskEnded(u);
	}
}
