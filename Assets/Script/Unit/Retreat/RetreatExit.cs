using UnityEngine;
using Haare.Util.Logger;

// 던전 밖으로 나가는 단계(후퇴도주 문서 5-1·10장). 출구 = 현재 층에서 0층(던전 밖)으로 가는 계단이며, 계단 접근·통과는 NavigationFSMState의 계단 이동 로직을 그대로 쓴다. 귀환은 던전 밖으로 돌아가는 것이고 거점 도착은 귀환에 포함하지 않는다.
public static class RetreatExit
{
	// 현재 층의 출구 접근 타일(비어 있는 가장 가까운 후보). 이 층에 출구 계단이 없으면 false.
	public static bool TryResolveExitTile(Human h, out Vector2Int tile)
		=> NavigationFSMState.TryResolveStairApproach(h, 0, out tile);

	// 계단 블록 곁(stairArrivalRadius 이내)에 있는가.
	public static bool IsAtStairs(Human h)
	{
		if (h.Session?.cmap == null || !h.Session.cmap.TryGetStairPosition(h.currentFloor, 0, out Vector2Int stairPos)) return false;
		return NavigationFSMState.DistanceToStairBlock(h.position, stairPos) <= (AIConfigLoader.Behavior?.stairArrivalRadius ?? 1);
	}

	// 계단을 건너 던전 밖으로 나간다. 건넜으면 Success(이탈 마무리까지 끝냄), 점유 등으로 아직이면 Running.
	public static BTStatus StepCross(Human h)
	{
		h.pendingStairTargetFloor = 0;
		BTStatus status = NavigationFSMState.CrossStairs(h);
		if (status == BTStatus.Success)
		{
			Complete(h);
			return BTStatus.Success;
		}
		h.pendingStairTargetFloor = null; // 못 건넌 채 남기면 이 유닛이 Navigation 상태로 돌아갔을 때 계단 이동으로 오해된다
		return BTStatus.Running;
	}

	// 0층 도착(귀환)의 공통 마무리 — 후퇴 출구 이동과 웨이브 승리 퇴각(HumanWaveManager.RetreatMemberToFloor0)이 같이 쓴다. 파티에서 제외, 침공 단위 상태 초기화, 잔해 반출.
	// 기록 전달(명세서 10장)과 지도 보고 접수는 여기서 하지 않는다 — 0층에서 던전 바깥으로 완전히 퇴장할 때(OutsideExitSystem.CompleteOutside, 지도 설계명세서 v0.1 5장) 접수한다.
	public static void Complete(Human member)
	{
		if (member == null) return;
		member.ClearInteractionProgress(); // v0.6 9-9장: 웨이브를 떠나는 시점에 조사·해제 진행도 제거(생존자는 재사용된다)
		// 들고 있는 실물은 여기서 비우지 않는다 — 던전 바깥으로 완전히 퇴장할 때 반출 처리한다(MissionSystem.OnOutside).
		member.ClearFacilityAttack();
		OutsideExitSystem.OnArrivedFloor0(member); // 퇴장 전 상태로 만든다(걷기 끄면 즉시 퇴장 = 예전 동작)
		member.Session?.Core?.Salvage.OnExported(member); // 코어 잔해를 들고 나갔다면 반출 성공(코어 점령 v0.2 7·8장) — 후퇴·도주로 나간 경우도 같다
		member.party?.OnMemberExited(member);
		FleeSystem.ResetForNewInvasion(member);
		LogHelper.Log(LogHelper.GAME, $"[후퇴] {member.name}이(가) 0층으로 돌아왔습니다(던전 바깥 퇴장 전 — 기록은 퇴장 때 전달)");
		GrimArchive.Wave.HumanWaveManager.Instance?.OnMemberLeftDungeon(member);
	}
}
