using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

// 던전 바깥 퇴장(지도 설계명세서 v0.1 5장, 후퇴도주 10장) — 1층에서 0층 입구로 돌아온 동안은 "귀환 중"이고, 0층에서 던전 바깥으로 완전히 퇴장할 때 보유한 기록(지도 사실 + 수치 가중치 사건)을 접수한다.
// 이 프로토타입에서 "던전 바깥"은 0층 최좌측 숨은 대기 청크다(카메라 밖, 인류 파티가 스폰·대기하는 공간 — HumanWaveManager.DungeonEntranceHiddenChunkSize). 0층에 도착한 대원은 이 공간으로 걸어 들어가면 퇴장한 것이다.
// 도착 단계의 나머지(파티 제외·침공 초기화·잔해 반출)는 RetreatExit.Complete가 0층 도착 때 그대로 처리하고, 접수만 여기서 한다.
public static class OutsideExitSystem
{
	// 퇴장 전(0층에 도착했으나 아직 바깥으로 나가지 않은) 대원 이름 — 웨이브 종료(HumanKnowledgeBase.OnWaveEnd)가 이들의 대기 사건을 지우지 않도록 알려 준다.
	private static readonly HashSet<string> _pending = new HashSet<string>();

	public static bool IsExitPending(string unitName) => unitName != null && _pending.Contains(unitName);
	public static int PendingCount => _pending.Count;
	// 세션(씬)을 새로 시작할 때 — 이전 세션의 대원 이름이 남아 새 대원의 대기 사건을 붙잡지 않게 한다.
	public static void Reset() => _pending.Clear();
	public static void ResetForTests() => Reset();

	// kill-switch(설정 에셋) — 끄면 0층 도착 즉시 퇴장으로 보는 예전 동작이다(내부 판단).
	public static bool WalkEnabled => AIConfigLoader.Behavior?.outsideExitWalkEnabled ?? true;
	// 길이 막혀 대기 공간까지 못 걸어도 이 시간(초)이 지나면 퇴장으로 처리한다 — 교착 방지(자리표시자).
	public const float WalkTimeLimitSeconds = 60f;

	// ─────────────────────────── 0층 도착 → 퇴장 대기 ───────────────────────────

	// RetreatExit.Complete가 0층 도착 때 부른다. 퇴장 이벤트 번호를 올려 같은 퇴장의 재처리가 보고 접수 1건이 되게 한다.
	public static void OnArrivedFloor0(Human h)
	{
		if (h == null) return;
		h.OutsideExitSeq++;
		h.PendingOutsideExit = true;
		h.OutsideExitStartedAt = Time.time;
		_pending.Add(h.name);
		if (!WalkEnabled) CompleteOutside(h);
	}

	// UnitFSM.SelectState가 부른다 — 0층에 돌아온 퇴장 대기 인류는 전투·전술을 건너뛰고 대기 공간으로 걷는다(0층엔 적이 없다).
	public static bool WantsExitWalk(Unit unit)
		=> unit is Human h && h.PendingOutsideExit && h.hp > 0f && h.currentFloor == 0 && !h.isInDungeonEntranceSequence;

	// 대기 공간(숨은 청크) 안인가 — x 좌표만 본다(숨은 청크는 0층 맨 왼쪽 x 0~11).
	public static bool IsInsideWaitSpace(Vector2Int pos)
		=> pos.x < GrimArchive.Wave.HumanWaveManager.OutsideWaitChunkSize;

	public static BTStatus Step(Human h)
	{
		if (!h.PendingOutsideExit) return BTStatus.Success;
		h.GrantRoomLeave(); // 0층에서 대기 공간으로 가는 이동은 방 이탈 금지의 예외다(리더 지시 이동과 같은 취급)

		if (IsInsideWaitSpace(h.position) || Time.time - h.OutsideExitStartedAt >= WalkTimeLimitSeconds)
		{
			CompleteOutside(h);
			return BTStatus.Success;
		}

		var manager = GrimArchive.Wave.HumanWaveManager.Instance;
		if (manager == null || !manager.TryGetOutsideWaitTile(out Vector2Int dest))
		{
			CompleteOutside(h); // 대기 공간 위치를 모르면(0층 계단을 못 찾는 비정상 맵) 도착 즉시 퇴장으로 본다
			return BTStatus.Success;
		}
		AIMovementHelper.MoveTowardsPos(h, dest);
		return BTStatus.Running;
	}

	// ─────────────────────────── 퇴장 접수 ───────────────────────────

	// 0층 바깥 퇴장 — 수치 가중치 사건을 전역에 반영하고(HumanKnowledgeBase.DeliverRecords), 보유한 지도 사실을 보고로 접수한다. 같은 퇴장을 몇 번 처리해도 접수는 1회다(사례 02).
	public static void CompleteOutside(Human h)
	{
		if (h == null || !h.PendingOutsideExit) return;
		h.PendingOutsideExit = false;
		_pending.Remove(h.name);

		h.Knowledge?.DeliverRecords(h);
		MissionSystem.OnOutside(h); // 임무 보고·실물 반출
		CodexSystem.OnReport(h); // 도감: 위에서 반영한 이해도로 글 공개를 판정한다

		MapSettlementSystem settlement = h.Session?.MapSettlement;
		if (settlement != null)
		{
			string eventId = h.name + "#" + h.OutsideExitSeq;
			bool accepted = settlement.Accept(MapObservation.BuildReport(h, h.SortieWave, eventId));
			settlement.MarkResolved(h.SortieWave, h.name);
			LogHelper.Log(LogHelper.GAME, $"[지도] {h.name} 던전 바깥 퇴장 — 지도 보고 {(accepted ? "접수" : "중복(무시)")}(웨이브 {h.SortieWave}, 보관 {settlement.PendingCount}건)");
		}
		else
		{
			LogHelper.Log(LogHelper.GAME, $"[지도] {h.name} 던전 바깥 퇴장 — 지도 정산 시스템이 없어 보고를 접수하지 않았습니다.");
		}
	}

	// 사망 — 퇴장 전에 죽으면 보유한 기록은 전달되지 않는다(사망자의 미전달 정보는 어디에도 복사하지 않는다, 지도 명세 11장). 정산에는 "결과 결정"으로 알린다.
	public static void OnMemberDied(Human h)
	{
		if (h == null) return;
		_pending.Remove(h.name);
		h.PendingOutsideExit = false;
		h.Session?.MapSettlement?.MarkResolved(h.SortieWave, h.name);
	}
}
