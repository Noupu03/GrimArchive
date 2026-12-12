using System.Collections.Generic;
using UnityEngine;

// 인류의 비전투 시설 공격(회의록 12.02) — 순수 판정은 FacilityAttackMath에 있고 여기는 게임 객체를 읽는 호출부다(TacticalFSMState의 FacilityAttack 분기와 UnitFunction.OnUpdate의 채널링 피해가 부른다).
// 시설은 "조사 정보를 확보한" 것만 공격한다 — 시설을 직접 보았거나 같은 파티원에게 전파받아 개인 지도 사실(MapFactStore, 분류 Facility)로 아는 시설이다(인류에게 시설을 조사하는 별도 행동이 없어 이렇게 해석한 내부 판단).
public static class FacilityAttackSystem
{
	// kill-switch(설정 에셋) — 끄면 인류가 시설을 공격하지 않는다.
	public static bool Enabled => AIConfigLoader.Behavior?.facilityAttackEnabled ?? true;

	// 대상 선택을 다시 하는 최소 간격(초) — 매 판단 틱마다 모든 시설 사실을 훑지 않게 한다(내부 판단).
	private const float RescanSeconds = 0.5f;

	private static readonly List<FacilityAttackMath.Candidate> _candidateScratch = new List<FacilityAttackMath.Candidate>();
	private static readonly Dictionary<string, BuildingData> _byId = new Dictionary<string, BuildingData>();

	public static bool IsEligible(Human h)
		=> Enabled && h != null && h.hp > 0f && h.party != null && FacilityAttackMath.CanPartyTypeAttackFacilities(h.party.Type) && !h.isInDungeonEntranceSequence
			&& h.currentWait == null; // 집결 명령 등 대기가 걸리면 공격은 중단된다(회의록 12.02)

	// 이 틱에 시설 공격을 할 대상이 있는가 — 유지 중인 대상이 유효하면 그대로, 없으면 새로 고른다. 대상이 있으면 h.facilityAttackTarget에 들어 있다.
	public static bool TryResolveTarget(Human h, out BuildingData target)
	{
		target = null;
		if (!IsEligible(h)) { h.ClearFacilityAttack(); return false; }

		// 집결 명령·교전에 밀려 공격 행동이 한동안 안 돌았으면 중단된 것이다 — 대상을 비우고 현재 임무를 다시 판단한다.
		if (h.facilityAttackTarget != null && FacilityAttackMath.IsStale(Time.time, h.facilityAttackActiveUntil)) h.ClearFacilityAttack();

		BuildingManager mgr = BuildingManager.Instance;
		if (mgr == null || mgr.AllBuildings.Count == 0) { h.ClearFacilityAttack(); return false; }

		// 공격 중에는 더 높은 점수의 시설을 발견해도 현재 대상을 유지한다.
		if (h.facilityAttackTarget != null)
		{
			if (IsValidTarget(h, mgr, h.facilityAttackTarget)) { target = h.facilityAttackTarget; return true; }
			h.ClearFacilityAttack();
		}

		if (Time.time < h.nextFacilityScanTime) return false;
		h.nextFacilityScanTime = Time.time + RescanSeconds;

		// 회수 대상을 새로 고를 때는 이미 회수할 수 있는 물품(조사 후보)을 먼저 처리한다 — 시설은 그런 후보가 없을 때의 다음 순서다.
		if (h.HasReachableInvestigateTarget()) return false;

		BuildingData chosen = ChooseNew(h, mgr);
		if (chosen == null) return false;
		h.facilityAttackTarget = chosen;
		h.facilityAttackActiveUntil = Time.time + FacilityAttackMath.ActiveGraceSeconds;
		target = chosen;
		return true;
	}

	private static BuildingData ChooseNew(Human h, BuildingManager mgr)
	{
		_byId.Clear();
		foreach (BuildingData b in mgr.AllBuildings) if (b != null) _byId[MapObservation.FacilityFactId(b)] = b;

		bool roomBound = h.TryGetExplorationBounds(out RectInt bounds); // 개인이 임의로 다음 방에 들어가지 않는다 — 지금 방 안의 시설만
		_candidateScratch.Clear();
		foreach (var kv in h.personalMap.Facts.Objects)
		{
			ObjectFactRecord f = kv.Value;
			if (f.Category != MapObjectCategory.Facility || f.State != MapObjectState.Present || f.Tile.z != h.currentFloor) continue;
			if (!_byId.TryGetValue(f.Id, out BuildingData b) || !IsAttackable(b, h.currentFloor)) continue;
			if (roomBound && !bounds.Contains(new Vector2Int(b.Position.x, b.Position.y))) continue;
			_candidateScratch.Add(new FacilityAttackMath.Candidate { Id = f.Id, Distance = DistanceTo(h.position, b) });
		}

		string chosenId = FacilityAttackMath.ChooseTarget(null, false, _candidateScratch);
		return chosenId != null && _byId.TryGetValue(chosenId, out BuildingData chosen) ? chosen : null;
	}

	// 비전투 시설 — 전투 건물이 아직 없어 더미를 뺀 모든 플레이어 시설이다. 파괴돼 목록에서 빠졌거나 체력이 없으면 대상이 아니다.
	private static bool IsAttackable(BuildingData b, int floor)
		=> b != null && b.Position.z == floor && !b.IsDummy && b.IsFormallyInstalled && b.CurrentHp > 0f;

	private static bool IsValidTarget(Human h, BuildingManager mgr, BuildingData b)
	{
		if (!IsAttackable(b, h.currentFloor)) return false;
		for (int i = 0; i < mgr.AllBuildings.Count; i++) if (ReferenceEquals(mgr.AllBuildings[i], b)) return true; // 파괴돼 제거된 시설은 목록에 없다
		return false;
	}

	// 시설 풋프린트 중 from에서 가장 가까운 칸까지의 체비셰프 거리.
	public static int DistanceTo(Vector2Int from, BuildingData b)
	{
		Vector2Int nearest = NearestTile(from, b);
		return Mathf.Max(Mathf.Abs(from.x - nearest.x), Mathf.Abs(from.y - nearest.y));
	}

	public static Vector2Int NearestTile(Vector2Int from, BuildingData b)
	{
		int x = Mathf.Clamp(from.x, b.Position.x, b.Position.x + b.Footprint.x - 1);
		int y = Mathf.Clamp(from.y, b.Position.y, b.Position.y + b.Footprint.y - 1);
		return new Vector2Int(x, y);
	}

	// 풋프린트 어느 칸에든 인접(체비셰프 1)하면 공격할 수 있다 — 문·코어 채널링과 같은 인접 1칸 규칙.
	public static bool IsAdjacent(Vector2Int pos, int floor, BuildingData b)
		=> b != null && b.Position.z == floor && DistanceTo(pos, b) <= 1;

	// 채널링 피해를 줄 수 있는 상태인가 — 대상이 유효하고, 공격 행동이 최근에 돌았으며, 인접해 있다(매 프레임 재확인해 밀려난 뒤의 원거리 피해를 막는다).
	public static bool CanDamage(Human h)
		=> h.facilityAttackTarget != null && h.facilityAttackTarget.CurrentHp > 0f
			&& FacilityAttackMath.IsActive(Time.time, h.facilityAttackActiveUntil) && IsAdjacent(h.position, h.currentFloor, h.facilityAttackTarget);

	// 원래 시설 비용 — 실제로 낸 값이 없으면(시작 배치 등) 그 종류의 건설비. 회수물을 되찾을 때 20%의 기준이다.
	static Dictionary<ResourceType, int> OriginalCostOf(BuildingData b)
		=> b.PaidBuildCosts != null && b.PaidBuildCosts.Count > 0
			? new Dictionary<ResourceType, int>(b.PaidBuildCosts)
			: new Dictionary<ResourceType, int> { { ResourceType.LifeEnergy, BuildingManager.GetBuildLifeEnergyCostForKind(b.Kind) } };

	// 고정 초당 피해를 준다. 이번 피해로 시설이 부서지면 그 자리에 회수물이 남는다 — 2×2 이상이면 2개분, 아니면 1개분(CarryMath, 사용자 확정 2026-12-03).
	public static void ApplyChannelDamage(Human h, float deltaTime)
	{
		BuildingData b = h.facilityAttackTarget;
		BuildingManager mgr = BuildingManager.Instance;
		if (b == null || mgr == null || h.Session == null) return;

		Vector3Int origin = b.Position;
		Vector2Int footprint = b.Footprint;
		mgr.ApplyDamageToBuilding(b, FacilityAttackMath.DamagePerSecond * deltaTime);
		if (b.CurrentHp > 0f) return;

		CodexSystem.OnFacilityDestroyed(h, b);
		h.Session.SpawnFacilityLoot(origin, footprint, b.Kind.ToString(), OriginalCostOf(b), CarrySystem.IsDefenseFacility(b.Kind));
		h.ClearFacilityAttack();
	}
}
