using System.Collections.Generic;
using UnityEngine;
using GrimArchive.Wave;
using Haare.Util.Logger;

// 점령 병력의 충원 연결(파티 구성 v0.9 4장) — 편성이 부족분을 계산하고, 외부 충원병이 도착한 순서대로 점령 파티에 편입한다.
// 점령 병력은 지금 한 집단(전방 거점 하나에 주둔 정원 = 처음 출격 인원 자리표시자)으로만 움직이므로, 전방 거점 하나가 충원을 받고 후방 파티 전출은 후방 파티가 따로 생기는 모델(코어 점령 14-4)이 없어 계산(ReinforcementMath)까지만 있다.
public partial class OccupationSystem
{
	// 같은 컨셉의 첫 주둔 거점 건설 시작이 정규 침공 몇 번째였는지 — 외부 충원 주기(2회마다)의 시작점이다.
	public int FirstConstructionInvasion { get; private set; } = -1;
	public bool HasOccupationParty => _parties.Count > 0;

	private void NoteConstructionStarted()
	{
		if (FirstConstructionInvasion >= 0) return;
		FirstConstructionInvasion = HumanWaveManager.Instance != null ? HumanWaveManager.Instance.RegularInvasionCount : 0;
		LogHelper.Log(LogHelper.GAME, $"[점령] 첫 주둔 거점 건설 시작 — 외부 충원 주기의 시작(정규 침공 {FirstConstructionInvasion}회 출발 뒤)");
	}

	// 새 점령 파티가 갈 수 있는 신규 목적지 수 = 주둔 거점 상한 − 이미 있는 거점·점령 파티(14-3장 거점 수 계산 근사).
	public int NewOccupationSlots(int maxBases) => Mathf.Max(0, maxBases - Mathf.Max(_bases.Count, _parties.Count));

	private Party PrimaryParty
	{
		get
		{
			foreach (var p in _parties) if (p != null) return p;
			return null;
		}
	}

	// 충원 계산에 쓰는 거점 상태를 컨텍스트에 채운다 — 정원 − 소속 생존 인구 − 이미 배정돼 이동 중인 인구가 부족분이다(시체 제외, 복귀 예정 외출자는 소속 생존 병력에 포함).
	public void CollectGarrisons(PlannerContext ctx)
	{
		ctx.FrontGarrisons.Clear();
		ctx.RearGarrisons.Clear();
		Party party = PrimaryParty;
		Room front = _frontBase;
		if (party == null || front == null) return;

		int capacity = PartyCompositionTable.Garrison.CapacityPerBase > 0 ? PartyCompositionTable.Garrison.CapacityPerBase : _groupCapacity;
		var slot = new GarrisonSlot { Id = 0, IsFront = true, Capacity = capacity };
		var classes = PartyCompositionTable.Classes;
		foreach (var p in _parties)
		{
			if (p == null) continue;
			foreach (var m in p.Members)
			{
				if (m == null || m.hp <= 0f || m.currentFloor < 1) continue;
				string typeName = m.unitType != null ? m.unitType.typeName : string.Empty;
				slot.Belonging += Mathf.Max(1, PartyPlanner.PopulationOf(typeName));
				string cls = ClassOf(classes, typeName);
				if (cls != null) slot.HaveByClass[cls] = slot.Have(cls) + 1;
			}
		}
		slot.AssignedIncoming = ReinforcementSystem.IncomingPopulation();
		foreach (var kv in _classTarget) slot.TargetByClass[kv.Key] = kv.Value;
		if (slot.TargetByClass.Count == 0) foreach (var kv in slot.HaveByClass) slot.TargetByClass[kv.Key] = kv.Value; // 처음 출격 구성이 컨셉별 목표 개체 수(자리표시자)다

		ctx.GarrisonConcept = party.Concept;
		ctx.GarrisonRooms[slot.Id] = (front.Floor, front.RoomId);
		ctx.FrontGarrisons.Add(slot);
	}

	// 처음 출격 구성의 클래스별 개체 수 — 컨셉별 목표 개체 수의 자리표시자(점령 파티 입양 때 한 번 기록).
	private readonly Dictionary<string, int> _classTarget = new Dictionary<string, int>();

	private void RecordClassTarget(Party party)
	{
		if (_classTarget.Count > 0) return;
		var classes = PartyCompositionTable.Classes;
		foreach (var m in party.Members)
		{
			if (m == null || m.unitType == null) continue;
			string cls = ClassOf(classes, m.unitType.typeName);
			if (cls != null) _classTarget[cls] = (_classTarget.TryGetValue(cls, out int n) ? n : 0) + 1;
		}
	}

	private static string ClassOf(IReadOnlyDictionary<string, ClassDef> classes, string unitType)
	{
		if (string.IsNullOrEmpty(unitType)) return null;
		foreach (var kv in classes)
			foreach (var u in kv.Value.Units)
				if (u.UnitType == unitType) return kv.Key;
		return null;
	}

	// 충원병의 합류 목적지 — 점령 병력의 현재 전방 거점이다. 전방이 전진하거나 후퇴하면 시스템이 목적지를 갱신하고(14-2장) 직접 만나거나 보고를 받을 필요가 없다. 없으면(점령 병력이 사라짐) false.
	public bool TryGetReinforcementDestination(out Room room, out Vector2Int pos)
	{
		room = _frontBase;
		pos = default;
		if (PrimaryParty == null) return false;
		if (room == null)
		{
			Human leader = PrimaryParty.Leader;
			room = leader != null && leader.hp > 0f ? leader.currentRoom : null;
		}
		if (room == null) return false;
		pos = Vector2Int.RoundToInt(room.Bounds.center);
		return true;
	}

	// 점령 병력이 이 방에 있거나 곁(3칸)에 있는가 — 충원병이 도착했다고 보는 기준.
	public bool IsGarrisonNearby(Human unit, Room room)
	{
		if (unit.currentRoom == room && room != null) return true;
		foreach (var p in _parties)
		{
			if (p == null) continue;
			foreach (var m in p.Members)
				if (m != null && m.hp > 0f && m.currentFloor == unit.currentFloor && AIMovementHelper.ChebyshevDistance(m.position, unit.position) <= 3) return true;
		}
		return false;
	}

	// 지정된 목적지에 실제 도착한 충원병을 점령 파티에 편입한다(4-5장) — 전투 중에도 가능하고, 다른 거점을 지나가거나 도주·외부 철수 중인 통과는 편입이 아니다(호출부가 도착으로만 부른다).
	// 리더는 기존 리더를 유지한다(같은 리더 유지 시 명령·쿨타임 유지) — 리더 재선정은 Party.AssignLeaderIfNeeded의 기존 규칙만 쓴다.
	public bool EnrollReinforcement(Human unit)
	{
		Party party = PrimaryParty;
		if (party == null || unit == null || unit.hp <= 0f || RetreatSystem.IsBoundToRetreat(unit)) return false;
		if (!party.Members.Contains(unit)) party.Members.Add(unit);
		unit.party = party;
		party.AssignLeaderIfNeeded();
		LogHelper.Log(LogHelper.GAME, $"{PartyDiagnostics.TagOf(party)} [충원] {unit.unitType?.typeName}가 거점에 도착해 점령 파티에 편입됐습니다(현재 {party.Members.Count}명)");
		return true;
	}
}
