using System.Collections.Generic;
using UnityEngine;
using GrimArchive.Wave;
using Haare.Util.Logger;

// 파티 — 인류 유닛들이 함께 웨이브(던전)에 입장하는 단위. 생존자 전역 반영/파티 전멸/정보 오차
// 공유 등 "파티"를 전제로 하는 가중치 로직의 실체. GameSession.CreateParty()로 생성·등록된다.
public partial class Party
{
	public string Id;
	public string Name;
	// 파티 종류별 방 활동 종료·집결 기준에 쓰인다(01번 7-1장). GameSession.CreateParty가 4종 중 무작위 배정한다(편성·가중치는 스텁).
	public PartyType Type;
	public readonly List<Human> Members = new List<Human>();

	// 리더·명령 체계 문서가 아직 없어 임시로 추가한 최소 리더 개념 — "전투 종료 후 경계 10초 → 리더가
	// 집결 명령 생성 → 파티원이 집결"이 요구하는 최소 기능만 채운다. 생존 파티원 중 leadership 최댓값을
	// 리더로 삼고, 리더가 죽으면 GameSession이 재선정한다.
	public Human Leader;

	// 소탕 파티는 다음 이동 문까지 이동하며 확인한 범위에 적이 없을 때 집결을 판단한다(01번 7-1장) — 리더가 그 문 앞 접근을 마친 방. IsRoomActivityComplete MopUp 분기가 요구하며, 집결 시작·리더가 방을 떠날 때 지운다.
	public Room DoorApproachRoom { get; private set; }

	public void MarkLeaderReachedNextDoor()
	{
		if (Leader != null) DoorApproachRoom = Leader.currentRoom;
	}

	// 리더가 아는 미처리(적대적) 코어 위치(03번 3항) — 있으면 집결·다음 방 이동보다 코어 처리가 우선한다. PartyCoreReportSystem.OnCoreDiscovered가 채우고 TryStartRally가 IsRoomCoreStillHostile로 재확인해 처리 완료를 감지·해제한다.
	public Vector3Int? LeaderKnownCorePosition;

	// 임무 수량 — 편성 계획이 정한다. 계획 없이 만든 파티는 Legacy(방 탐색 또는 처치 중 하나).
	public PartyMissionQuota Quota { get; private set; } = PartyMissionQuota.Legacy();
	public void SetQuota(PartyMissionQuota quota) => Quota = quota ?? PartyMissionQuota.Legacy();

	// 특정 몬스터 소탕이면 그 종류만 센다(파티 구성 v0.9 3-3) — 비어 있으면 일정 수량 소탕처럼 웨이브 공통 집계를 쓴다.
	public string TargetSpecies;

	// 임무표가 있으면 이 파티가 마지막 타격을 가한 수량. 없으면 웨이브 공통 집계(또는 목표 종류의 집계) — 웨이브 매니저가 없으면 0.
	public float MissionKillCount => Quota.Ticket != null ? Quota.KillTotal
		: HumanWaveManager.Instance == null ? 0f
		: string.IsNullOrEmpty(TargetSpecies) ? HumanWaveManager.Instance.CommonMonsterKillCount : HumanWaveManager.Instance.SpeciesKillCount(TargetSpecies);

	// 리더 없는 초기 독립 유닛 집단 — 웨이브 추적용 묶음일 뿐 집결·공동 이동·코어 공동 처리·명령을 만들지 않는다.
	public bool IsIndependentGroup;

	// 방 탐색 수량 — 개인의 RoomExploreState가 Complete가 될 때(PersonalMapKnowledge) 불리며 같은 방은 한 번만 센다.
	public int CompletedRoomExploreCount => Quota.RoomsCompleted;
	private readonly HashSet<int> _countedRoomIds = new HashSet<int>();

	public void OnRoomExploreCompleted(int roomId)
	{
		if (_countedRoomIds.Add(roomId)) Quota.OnRoomCompleted();
	}

	// 파티원 전체가 나눠 본 시야를 합쳐 방 지형 확인 완료를 판단하는 집계(01번 7-2장) — 방별로 새로 밝힌 바닥 타일을 모아 전체 바닥 타일 수에 닿으면 '파티 기준 완료'다. 개인별 RevealedFloorTiles와 별개 집계다.
	private readonly Dictionary<int, HashSet<Vector2Int>> _partyRevealedTilesByRoom = new();
	private readonly HashSet<int> _partyCompletedRoomIds = new();

	public bool IsRoomFullyRevealedByParty(int roomId) => _partyCompletedRoomIds.Contains(roomId);

	// UnitFunction.UpdateFOV가 개인 시야로 새 바닥 타일을 밝힐 때마다(ObserveRoomTileRevealed와
	// 같은 시점) 호출한다.
	public void OnTileRevealedInRoom(int roomId, Vector2Int tilePos, int totalFloorTilesInRoom)
	{
		if (_partyCompletedRoomIds.Contains(roomId)) return; // 이미 완료 — 더 쌓을 필요 없음

		if (!_partyRevealedTilesByRoom.TryGetValue(roomId, out var tiles))
		{
			tiles = new HashSet<Vector2Int>();
			_partyRevealedTilesByRoom[roomId] = tiles;
		}
		tiles.Add(tilePos);

		if (totalFloorTilesInRoom > 0 && tiles.Count >= totalFloorTilesInRoom)
			_partyCompletedRoomIds.Add(roomId);
	}

	// 파티 종류별 현재 방 활동 종료 기준(01번 7-1장). Explore는 파티 시야 합산(IsRoomFullyRevealedByParty)을 우선 보고 안 되면 리더 개인 지도 근사로 보조한다(하나만 참이어도 완료). 점령 파티는 방 점령 완료 기준이고 보스공략은 범위 밖이다.
	public bool IsRoomActivityComplete()
	{
		if (Leader == null || Leader.hp <= 0 || Leader.currentRoom == null) return false;
		Room room = Leader.currentRoom;
		switch (Type)
		{
			case PartyType.Explore:
				// 리더가 닿지 못해 막힘 기록한 프론티어는 방 탐색을 붙들지 않는다 — 지도를 위조하지 않고 닿을 수 없는 프론티어가 탐색 완료를 영구히 막는 것을 피하는 근사다.
				return IsRoomFullyRevealedByParty(room.RoomId) ||
					!Leader.personalMap.HasFrontierTileInBounds(Leader.currentFloor, room.Bounds, RouteAssessment.CreateExploreBlockFilter(Leader));
			case PartyType.Recover:
				return !HasKnownRecoverableInRoom(room);
			case PartyType.Occupy:
				// 점령 파티는 현재 방에 기초 시설을 완공해 기초 거점이 되면 방 활동이 끝난다(코어 점령 v0.2 12장 — OccupationSystem이 짓는다). 방어 시설은 방어 거점으로 정한 방에서 후퇴·휴식 뒤에 짓는 것이라 전진을 막지 않는다.
				return OccupationMath.IsRoomActivityComplete(room.BaseStage);
			case PartyType.CoreDestroy:
				// 이 방에 공격할 수 있는 코어가 남지 않으면 끝난다.
				return !(room.CoreObjectId != null && TacticalFSMState.IsRoomCoreStillHostile(Leader, room.CorePosition));
			case PartyType.Boss:
				// 보스 절차는 후속 콘텐츠 — 완료 표시만 연결해 둔다.
				return Quota.BossDone && Leader.personalSpottedEnemies.Count == 0;
			case PartyType.MopUp:
				// 문까지 이동하며 확인한 뒤 현재 방에 대응할 적·교전 정보가 남지 않아야 한다(01번 7-1장) — 이동 없이 '적을 모름'만으론 부족하다(스폰 직후부터 참이라 도착 즉시 집결하던 문제). 방 전체 탐색·전멸 확인은 요구하지 않는다.
				return Leader.personalSpottedEnemies.Count == 0 && DoorApproachRoom != null && DoorApproachRoom == room;
			default:
				return Leader.personalSpottedEnemies.Count == 0;
		}
	}

	private bool HasKnownRecoverableInRoom(Room room)
	{
		if (Leader?.Session == null) return false;
		foreach (var obj in Leader.Session.objectGrid.Values)
		{
			if (obj == null || obj.IsCollected || obj.Position.z != Leader.currentFloor) continue;
			if (!room.Bounds.Contains(new Vector2Int(obj.Position.x, obj.Position.y))) continue;
			if (!Leader.personalMap.IsObjectKnown(obj.Id)) continue;
			foreach (var tag in obj.Tags)
			{
				if (tag.Contains("Loot")) return true;
			}
		}
		return false;
	}


	// 리더가 없을 때 선정한다(리더 명령 2-1장) — 파티 생성 시의 초기 선정, 리더가 던전 밖으로 정상 이탈한 뒤의 재선정, 집결·이동 판단 시의 안전망이다.
	// 사망·개인 도주로 지휘를 잃었으면 후임은 즉시 고르지 않는다 — 파티 공통 10초 뒤 LeaderSuccessionSystem이 고르며, 그 전에는 리더 없이 개인 행동을 한다(17항).
	public void AssignLeaderIfNeeded()
	{
		if (IsIndependentGroup) { Leader = null; return; } // 독립 유닛은 리더를 두지 않는다
		if (Leader != null && Leader.hp > 0 && !(Leader.Retreat != null && Leader.Retreat.IsFleeing)) return; // 유효한 리더 유지(충원자의 높은 통솔력만으로 교체하지 않는다)
		if (Leader != null) // 사망·도주 확정이 다른 경로로 들어온 경우의 안전망 — 지휘 상실 처리로 넘긴다
		{
			LeaderSuccessionSystem.OnLeaderLost(this, Leader, Leader.hp <= 0 ? LeaderLossReason.Death : LeaderLossReason.Flee);
			if (LeaderCommandSettings.Enabled) return;
		}
		if (LeaderCommandSettings.Enabled && Command.SuccessionPending) return;
		Leader = LeaderSuccessionSystem.PickBest(this);
	}

	// 이번 웨이브에 이 파티와 함께 소환된 몬스터 목록 — 전부 죽으면 "웨이브 클리어"로 보고 생존자
	// 전역 반영(HumanKnowledgeBase.OnWaveEnd)을 트리거한다. 여러 Party가 같은 리스트 참조를 공유하는
	// 설계라 통짜 재대입은 스폰 시점 한 곳에서만 허용한다.
	public List<Monster> WaveMonsters { get; private set; } = new List<Monster>();
	public void SetWaveMonsters(List<Monster> monsters) => WaveMonsters = monsters;

	// 이 파티의 이번 웨이브가 이미 종료 처리(전멸/클리어)됐는지 — 유닛 사망마다 재확인하므로 중복 트리거를 막아야 한다.
	public bool WaveEnded;

	// 파티원 사망 발견: 시체 오브젝트 Id → 그 사망 사건의 진행 상태. PartyDeathSystem이 읽고 쓴다.
	// WaveSpawner가 웨이브마다 새 Party를 만들므로 별도 정리 없이 웨이브 경계에서 자연히 초기화된다.
	public readonly Dictionary<string, PartyDeathRecord> DeathRecords = new Dictionary<string, PartyDeathRecord>();

	// 함정 오브젝트 Id → 그 함정의 발견자/선정 해제 유닛 조율 상태. TrapPartySystem이 읽고 쓴다.
	public readonly Dictionary<string, TrapPartyCoordination> TrapCoordinations = new Dictionary<string, TrapPartyCoordination>();

	// 웨이브 진입 전(파티 생성 시점) 파티 내 함정 해제 성공률이 가장 높은 것으로 확인된 유닛 — 직접 발견하면 2초 응답 대기 없이 담당이 된다(03번 8장·v0.6 9-3). 동률이면 전원 포함하며 GameSession.CreateParty가 채운다.
	public readonly HashSet<string> EntryBestDisarmerNames = new HashSet<string>();

	// 조사·회수 발견 정보의 지속 재전파(01번 9장) — DeathRecords/TrapCoordinations와 같은 '파티 단위 추적, 매 틱 재확인' 패턴(PropagationSystem.TickOngoingObjectPropagation이 소비). 조사 완료는 위치까지, 회수 완료는 사실만 필요해 따로 추적한다.
	public readonly Dictionary<string, Vector3Int> KnownInvestigatedObjects = new Dictionary<string, Vector3Int>();
	public readonly HashSet<string> KnownCollectedObjectIds = new HashSet<string>();

	// 발견한 문은 개인 지도 기록이자 전달 가능한 정보다(05번 7장) — 이 파티원 중 누군가 시야로 확인한 문 Id → 대표 위치. 같은 지속 재전파 패턴이 아직 모르는 파티원에게 전파 조건이 성립할 때 전달하며, 파괴된 문은 순회 중 정리된다.
	public readonly Dictionary<string, Vector3Int> KnownDoorObjects = new Dictionary<string, Vector3Int>();

	// 리더가 방 경로를 정할 때 이미 지나온 방을 피하도록 구성원이 들어가 본 방(층, 방 Id) — UnitFunction.SyncRoomAffiliation이 방이 바뀔 때 채운다(04번 1장).
	private readonly HashSet<(int floor, int roomId)> _visitedRooms = new HashSet<(int floor, int roomId)>();
	public void OnMemberEnteredRoom(int floor, int roomId) => _visitedRooms.Add((floor, roomId));
	public bool HasVisitedRoom(int floor, int roomId) => _visitedRooms.Contains((floor, roomId));

	// 정상 귀환(행동경로 01번 8장·05번 10장) — 리더가 "다음으로 진행할 일반 방이 없고 알려진 보스방만 남았다"고 판단해 실제 달성한 수량으로 던전을 나서는 중이다. 한 번 시작하면 취소하지 않고, 집결을 새로 만들지 않으며, 현재 방에 기록해 둔 일반 비전투 대상을 다시 수행하러 가지 않는다. 이동은 HumanWaveManager가 퇴각과 같은 대기(WaitReason.Retreating)로 내리고, 전투에는 평소 우선순위가 적용된다(전투 → 10초 경계 → 귀환 재개). 후퇴·도주는 각자의 목적을 유지한다.
	public bool NormalReturning { get; private set; }
	public float NormalReturnStartedAt { get; private set; }

	public void BeginNormalReturn(float now)
	{
		if (NormalReturning) return;
		NormalReturning = true;
		NormalReturnStartedAt = now;
		AbortActivitiesForRetreat(); // 진행 중이던 집결·방 이동 계획 해제 — 구성원 개인의 대기는 호출부가 접는다
	}

	// 리더가 방 안에서 다음 이동 문을 오래 못 찾았다 — 개인 탐색의 방 제한을 리더에 한해 풀어 방 밖까지 탐색하게 하는 안전 해치(영구 정지 방지). HumanWaveManager가 켜고 끈다.
	public bool LeaderMayExploreBeyondRoom;

	// 파티 목표 상호작용이 시작되는 순간(완료 아님)의 합류 정보 — KnownInvestigatedObjects와 같은 지속 재전파 패턴이지만 소비 방식이 다르다. 등록만 하면 자유로운 파티원은 FindInvestigateTarget이 합류 이동을 시작하고, 전투·도주·다른 상호작용·집결 중인 파티원은 CanInvestigate 게이트에 막혀 현재 행동을 유지한다(03번 3항).
	public readonly Dictionary<string, Vector3Int> PartyGoalJoinTargets = new Dictionary<string, Vector3Int>();

	// 코어 조사(코어 점령 v0.2 10-1장): 이 파티가 조사를 마친 코어 Id — 조사 완료와 파괴 완료는 따로 기록하며(여기엔 조사만), 한 번 끝낸 조사는 코어가 파괴·수복돼도 반복하지 않는다. 조사가 끝나야 공격 가능한 파티원 전원이 코어를 공격한다.
	public readonly HashSet<string> InvestigatedCoreIds = new HashSet<string>();
	// 리더가 코어 방에 없어 파티원이 조사를 기다리기 시작한 시각(코어 Id별) — 리더가 오래 안 오면 이 방의 첫 파티원이 조사를 대신 맡는다.
	public readonly Dictionary<string, float> CoreInvestigationWaitSince = new Dictionary<string, float>();

	public Party(string id, string name)
	{
		Id = id;
		Name = name;
	}

	// 13-1장: 파티 전체가 사망하면 파티 전멸. 던전 밖으로 살아서 나간 파티원이 한 명이라도 있으면(ExitedCount) 남은 인원이 전부 죽어도 전멸이 아니다(후퇴도주 문서 10장).
	public bool IsWiped
	{
		get
		{
			if (Members.Count == 0 || ExitedCount > 0) return false;
			foreach (var m in Members)
				if (m != null && m.Health.hp > 0) return false;
			return true;
		}
	}

	// 6장: 이 파티와 함께 들어온 몬스터가 전부 죽으면 웨이브 클리어로 본다.
	public bool IsWaveCleared
	{
		get
		{
			if (WaveMonsters.Count == 0) return false;
			foreach (var m in WaveMonsters)
				if (m != null && m.Health.hp > 0) return false;
			return true;
		}
	}

	// 던전 안에 남아 있는 생존 파티원(웨이브 종료 때 OnWaveEnd에 넘긴다). 던전 밖으로 나간 인원은 이탈 시점에 기록을 전달하고 Members에서 빠진다(후퇴도주 문서 10장, HumanWaveManager.OnMemberExitedDungeon).
	public List<Unit> GetSurvivors()
	{
		var survivors = new List<Unit>();
		foreach (var m in Members)
			if (m != null && m.Health.hp > 0) survivors.Add(m);
		return survivors;
	}

	private string LogTag => PartyDiagnostics.TagOf(this);

	// 방 활동이 아직 안 끝난 사유 — IsRoomActivityComplete가 false일 때만 부른다.
	private string DescribeRoomActivityIncomplete()
	{
		Room room = Leader.currentRoom;
		if (room == null) return $"방 활동 미종료 — 리더 {Leader.name}이(가) 어느 방에도 속하지 않음(통로·문 위치 등)";

		string head = $"방 활동 미종료({Type.ToKorean()}) — 방 {room.RoomId}";
		switch (Type)
		{
			case PartyType.Explore:
			{
				int revealed = _partyRevealedTilesByRoom.TryGetValue(room.RoomId, out var tiles) ? tiles.Count : 0;
				int total = Leader.Session?.cmap != null ? Leader.Session.cmap.GetRoomFloorTileCount(Leader.currentFloor, room.RoomId) : -1;
				int frontier = Leader.personalMap.CountFrontierTilesInBounds(Leader.currentFloor, room.Bounds, out Vector2Int sample, RouteAssessment.CreateExploreBlockFilter(Leader));
				return $"{head}: 파티 시야 합산 {revealed}/{(total >= 0 ? total.ToString() : "?")}칸으로 미완이고, 리더 개인 지도에 방 안 프론티어 {frontier}개가 남음" + (frontier > 0 ? $"(예: {sample})" : "");
			}
			case PartyType.Recover:
				return $"{head}: 리더가 아는 회수물이 방 안에 남음";
			case PartyType.Occupy:
				return $"{head}: 기초 시설 미완공(거점 단계 {room.BaseStage}, 방 소유 {room.RoomFaction})";
			case PartyType.CoreDestroy:
				return $"{head}: 이 방의 코어가 아직 공격 가능 상태로 남음(조사 완료 {InvestigatedCoreIds.Contains(room.CoreObjectId ?? string.Empty)})";
			case PartyType.Boss:
				return $"{head}: 보스 임무 {(Quota.BossDone ? "완료, 남은 교전 " + Leader.personalSpottedEnemies.Count + "명" : "미완료")}";
			case PartyType.MopUp:
				return $"{head}: 리더가 인지한 적 {Leader.personalSpottedEnemies.Count}명, 다음 문 앞 접근 {(DoorApproachRoom != null && DoorApproachRoom == room ? "완료" : "미완료")}";
			default:
				return $"{head}: 리더가 인지한 적 {Leader.personalSpottedEnemies.Count}명";
		}
	}

	// 이 구성원의 이동 기본 속도(경계 감속 전, Human.MovementBaseSpeed가 호출). 공동 이동 중이고 리더 합류 반경(doorSearchFollowRadius, 3칸) 안이면 같은 층 살아 있는 이동 가능 구성원 중 가장 느린 능력치(상호작용으로 멈춘 구성원 포함)를, 아니면 자기 능력치를 쓴다 — 뒤처진 구성원은 합류하면 공동 속도로 바뀐다. 이동 불가·사망·다른 층 구성원은 뺀다. 진형 문서가 생기면 '합류'를 실제 진형 자리 도착으로 바꿀 자리다.
	public float ResolveMoveBaseSpeed(Human member)
	{
		float individual = member.BaseStat.walkSpeed;
		var wait = member.currentWait;
		bool inCoMovement = (wait != null && (wait.Reason == WaitReason.AdvancingToNextRoom || wait.Reason == WaitReason.SearchingNextDoor
			|| wait.Reason == WaitReason.FormingUpAtDoor || wait.Reason == WaitReason.EnteringNextRoom))
			|| RetreatSystem.IsPartyRetreatMover(member); // 파티 후퇴도 걷기·진형 유지 — 가장 느린 구성원 속도에 맞춘다(명세서 5-1장)
		if (!inCoMovement) return individual; // 개인 탐색·보고·전투 등은 개인 속도 — 구성원 순회 없이 바로 반환

		bool hasLeader = Leader != null && Leader.hp > 0 && Leader.currentFloor == member.currentFloor;
		int distanceToLeader = hasLeader ? AIMovementHelper.ChebyshevDistance(member.position, Leader.position) : 0;
		bool joined = PartyReportMath.IsJoinedToLeader(hasLeader, distanceToLeader, AIConfigLoader.Behavior?.doorSearchFollowRadius ?? 3);
		if (!joined) return individual;

		float slowest = individual;
		foreach (var m in Members)
		{
			if (m == null || m.hp <= 0 || m.currentFloor != member.currentFloor || m.isImmobile) continue;
			float speed = m.BaseStat.walkSpeed;
			if (speed <= 0f) continue; // 이동 능력이 없는 구성원은 공동 속도를 0으로 끌어내리지 않는다
			if (speed < slowest) slowest = speed;
		}
		return PartyReportMath.ResolveMoveBaseSpeed(true, true, individual, slowest);
	}
}
