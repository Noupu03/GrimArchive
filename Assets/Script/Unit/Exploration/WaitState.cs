using System.Collections.Generic;
using UnityEngine;

// 10장: 대기의 하위 정보. Goal_Wait가 고착 상태를 유지하는 동안 Action_Wait이 이 레코드를 읽고
// 대기 목적이 해결됐는지 확인한다.
public enum WaitReason
{
	// 10장 2번째 상황: 적 위치 접근 전 합류 유닛의 도착을 기다림.
	AwaitingJoinBeforeApproach,
	// 10장 3번째 상황 + 11장(집결): 집결 위치에 먼저 도착해 다른 파티원을 기다림 — Party.RallyPoint 사용.
	AwaitingPartyAtRallyPoint,
	// 05번 문서 1장: 집결 완료 후 진형을 유지해 다음 방(문)으로 이동 — HumanWaveManager.
	// TryFindNextDoorTowardTargetRoom이 목적지를 정한다. "대기"가 아니라 "지정 목적지로 이동"이지만
	// 전투·전술 우선순위에 자연히 밀려야 하므로(00번 4장 순서) WaitState/ExecuteWait 구조를 그대로 쓴다.
	AdvancingToNextRoom,
	// 리더가 전파 범위 밖일 때 코어 발견자가 리더에게 다가가 보고한다(03번 3항) — 집결 명령을 받아도 중단하지 않는다(PartyCoreReportSystem.OnCoreDiscovered가 기존 대기를 덮어써 시작).
	ReportingCoreToLeader,
	// 코어 파괴(웨이브 승리) 후 생존자 전원의 탈출 지점 귀환(05번 10장) — AdvancingToNextRoom처럼 WaitState 기반으로 이동한다. playerMoveTarget+isManualMoveCommand=false 조합은 아무 코드도 소비하지 않는 죽은 경로이니 되돌리지 말 것.
	Retreating,
	// 집결을 마쳤는데 다음 이동 문을 모르면 진형을 유지하며 문을 찾는다(05번 1장) — 리더 외 파티원이 아는 리더 위치 주변을 따라다닌다(PartyDoorSearchSystem.StepFollow). 리더는 대기 없이 자유 탐색이 문을 찾는다.
	SearchingNextDoor,
	// 소탕 파티 리더가 집결 전에 다음 이동 문 앞 자리까지 현재 방 안에서 이동하며 시야로 확인한다(01번 7-1장·04번). 도착하면 집결 판단 자격이 생기며(Party.MarkLeaderReachedNextDoor), 집결 뒤 공동 이동(AdvancingToNextRoom)과 달리 집결 전 단계다.
	ApproachingNextDoor,
	// 집결 뒤 '문 앞 진형 → 문 파괴 → 순차 입장'(PartyAdvanceSystem) — 단계는 Party.AdvancePlan이 정하고 각 유닛은 이 사유로 자기 몫(진형 자리 이동·문 채널링·입장)을 수행한다. 공동 이동이라 Tactical 우선순위·조사 게이트·공동 이동 속도는 AdvancingToNextRoom과 같다.
	FormingUpAtDoor,
	BreachingDoor,
	EnteringNextRoom,
	// 점령 파티가 현재 방에 기초(또는 방어) 시설을 짓는다(코어 점령 v0.2 12장) — WorkRoom의 방 쪽 문 곁 자리로 가서 일하고, 일하는 인원 수만큼 건설이 빨라진다(OccupationSystem.StepConstruct). 전투·경계가 우선한 틱엔 일이 멈추고 진행도는 남는다.
	ConstructingBase,
	// 집결 기한 뒤 마지막 위치를 아는 미집결자를 리더와 집결 지점에 모인 대원이 함께 찾으러 가서 관찰한다(리더 명령 5-2장·파티 구성 8-1장·순서도 P02) — 대원은 SearchFollower=true.
	// WaitPosition = 수색 위치를 볼 수 있는 이 인원의 관찰 칸(SearchTarget이 미집결자의 마지막 확인 위치), AtSlot = 도착, IsParked = 끝내 못 가서 선 자리에서 관찰.
	// 이동 후 관찰·발견 처리·집결지 복귀는 Party.ApplyRallyRules가 단계를 정하고, 이 사유의 유닛 몫은 Party.StepSearchAbsentee(이동·방향 분담)뿐이다.
	SearchingAbsentee,
	// 외부 충원병이 지정된 점령 거점으로 걸어가 도착한 순서대로 점령 파티에 편입된다(파티 구성 v0.9 4-5) — 전투·경계가 우선한 틱엔 멈추고, 이동 목적지는 ReinforcementSystem이 점령 파티의 현재 전방 거점으로 갱신한다.
	JoiningGarrison,
}

public class WaitState
{
	public WaitReason Reason;
	public Vector2Int? WaitPosition;
	// AdvancingToNextRoom 전용 — 이동 목표인 문 타일(WaitPosition은 그 문 주변의 이 유닛 대기 자리). 자리가 막히면 같은 문의 다른 자리를 다시 고르는 데 쓴다.
	public Vector2Int? DoorPosition;
	// AdvancingToNextRoom 전용 — 길이 막히기 시작한 시각(음수 = 막히지 않음). 오래 막힌 채면 안전장치로 명령을 푼다.
	public float BlockedSince = -1f;
	// 집결·진형·돌파 이동(SlotSeek.Step)이 마지막으로 돈 시각 — 간격이 크게 벌어지면(교전·경계·함정 대응으로 대기 로직이 안 돈 시간) 막힘 시계를 다시 시작한다.
	public float LastStepTime = -1f;
	// AwaitingPartyAtRallyPoint 전용 — WaitPosition이 속한 층(Vector2Int라 층 정보가 없다). 유닛이 다른 층에 있으면 그 좌표로 걷지 않고 대기를 접는다.
	public int WaitFloor = -1;
	// ReportingCoreToLeader 전용 — 보고 대상 코어 위치(WaitPosition은 '리더 위치'를 매 틱 다시 읽어야 해 스냅샷하지 않는다, TacticalFSMState.ExecuteWait 참고).
	public Vector3Int? CorePosition;

	// ReportingCoreToLeader 전용 — 03-15 보고 이동의 진행 상태(PartyCoreReportSystem.StepReportMovement가 관리).
	public ReportDestinationKind ReportKind;
	public Vector2Int ReportTarget;
	// 갈 곳이 없거나 문 주변 대기 위치에 도착해 제자리에서 기다리는 중 — 집결 완료 판정을 붙잡지 않는다(Party.CheckRallyComplete).
	public bool IsParked;
	// 목적지(리더 마지막 위치/집결지)에 도착해 부재 확인 3초 대기를 시작한 시각. 음수면 대기 중 아님.
	public float AbsenceStartTime = -1f;
	public float NextDoorScanTime;
	// 접근이 막혀 잠시 제외한 목적지 종류(ReportDestinationKind 값으로 색인) — 이 시각이 지나면 다시 후보가 된다.
	public readonly float[] ReportBlockedUntil = new float[PartyReportMath.KindCount];

	// SearchingNextDoor 전용 — 아는 리더 위치가 없어진 시각(음수 = 리더 위치를 알고 있음). 일정 시간 넘게 모르면 추종을 접는다.
	public float FollowLeaderLostSince = -1f;

	// 집결 자리/진형 자리/입장 자리 전용 — 지금 자기 자리(WaitPosition) 근처에 있는지. 매 틱 위치로 다시 계산한다(전투로 밀려났으면 false로 돌아간다).
	public bool AtSlot;
	// FormingUpAtDoor/BreachingDoor/EnteringNextRoom 전용 — 진형 랭크(0 근접, 1 리더, 2 원거리).
	public int Rank;
	// EnteringNextRoom 전용 — 리더가 이 랭크의 출발을 허가했는가(앞 랭크가 문을 지난 뒤).
	public bool Released;
	// 막혀서 자리를 바꾼 로그를 막힘 하나당 한 번만 남기기 위한 표식.
	public bool BlockedLogged;
	// SearchingAbsentee 전용 — 수색 위치(미집결자의 마지막 확인 위치)와 이 인원의 관찰 방향 번호(0 전방·1 우·2 후방·3 좌, RallyGroupSearchMath)·리더가 아니라 따라나선 대원인지.
	public Vector2Int? SearchTarget;
	public int SearchFacingIndex;
	public bool SearchFollower;
	// ConstructingBase 전용 — 짓는 방과 방어 시설 공사인지(false면 기초 시설).
	public Room WorkRoom;
	public bool WorkIsDefense;
	// ConstructingBase 전용 — 문·목책 곁에 서는 근접 일꾼이 맡은 게이트(RoomGate.Anchor). null이면 건설물 둘레에 서는 일꾼이다. 게이트별 인원 균형을 맞추는 데 쓴다.
	public Vector3Int? WorkGateAnchor;

	// 집결/진형/입장 자리 전용 — 이미 가 보려다 막혀 포기한 자리. 재선택이 같은 자리 사이를 오가지 않게 하는 기억이며, 단계가 바뀌면 비운다.
	public HashSet<Vector2Int> RejectedSlots;
}
