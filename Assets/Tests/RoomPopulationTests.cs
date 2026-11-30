#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;

// ========================================================================
// 배치모드 설계명세서 v0.2(2026.11.19 개정) 1-5·부록 A 2-1·부록 B 사례 3·15·20 — 방 인원수(방 내부 + 이동 중 + 진화로 늘어날 인원)와 이동 명령 묶음의 정원 검사. 순수 계산(RoomPopulationMath)만 쓰므로 세션 없이 돈다.
// ========================================================================

public class RoomPopulationTests
{
	[TestCase(1, 2, true)]
	[TestCase(2, 2, false)]  // 같은 방 안 재배치·저장만 한 유닛은 이동 중이 아니다
	[TestCase(-1, 3, true)]  // 방 밖(통로)에서 들어오는 유닛은 이동 중
	[TestCase(1, -1, false)]
	public void IsIncoming_OnlyWhenDestinationRoomDiffers(int currentRoom, int destRoom, bool expected)
		=> Assert.AreEqual(expected, RoomPopulationMath.IsIncoming(currentRoom, destRoom));

	[Test]
	public void CountedRoom_ApprovedMoveToAnotherRoomLeavesTheDepartureRoomImmediately()
	{
		Assert.AreEqual(7, RoomPopulationMath.CountedRoomId(currentRoomId: 3, approvedDestRoomId: 7), "타 방 이동 승인 — 아직 출발 방 안에 있어도 목적 방 몫이다");
		Assert.AreEqual(3, RoomPopulationMath.CountedRoomId(3, 3), "같은 방 안 이동은 방 내부");
		Assert.AreEqual(3, RoomPopulationMath.CountedRoomId(3, -1), "이동 명령이 없으면 현재 방");
	}

	[Test]
	public void Breakdown_TotalIsInsidePlusIncomingPlusEvolution()
		=> Assert.AreEqual(4, new RoomPopulationBreakdown(inside: 1, incoming: 2, evolutionExtra: 1).Total, "부록 A 2-1: 내부 1 + 이동 중 2 + 진화 1 = 방 정원 (4/5)");

	static bool TryOverflow(Dictionary<string, int> totals, Dictionary<string, int> max, out string room, params RoomPopulationMath.Shift<string>[] shifts)
		=> RoomPopulationMath.TryFindOverflow(totals, shifts, r => max[r], out room);

	static RoomPopulationMath.Shift<string> Move(int pop, string from, string to) => new RoomPopulationMath.Shift<string>(pop, from, to);

	// 사례 3: 잔여 정원 1에 인구수 1인 두 유닛을 한 번에 적용 — 둘 다 새 이동을 받지 않는다(일부만 고르지 않는다).
	[Test]
	public void Case3_TwoCandidatesForOneRemainingSlot_OverflowsSoTheWholeCommandIsRejected()
	{
		var totals = new Dictionary<string, int> { ["A"] = 3, ["B"] = 4 };
		var max = new Dictionary<string, int> { ["A"] = 5, ["B"] = 5 };
		Assert.IsTrue(TryOverflow(totals, max, out string room, Move(1, "A", "B"), Move(1, "A", "B")));
		Assert.AreEqual("B", room);
		Assert.IsFalse(TryOverflow(totals, max, out _, Move(1, "A", "B")), "후보가 하나면 남은 정원 1에 들어간다");
	}

	// 사례 15: A·B방이 각각 5/5이며 인구수 1씩 서로 이동 — 양쪽 출발·유입을 함께 계산하면 각각 5/5이므로 적용된다.
	[Test]
	public void Case15_SwapBetweenTwoFullRooms_PassesBecauseDeparturesAreCountedTogether()
	{
		var totals = new Dictionary<string, int> { ["A"] = 5, ["B"] = 5 };
		var max = new Dictionary<string, int> { ["A"] = 5, ["B"] = 5 };
		Assert.IsFalse(TryOverflow(totals, max, out _, Move(1, "A", "B"), Move(1, "B", "A")));
	}

	// 사례 15 후반: 한쪽에서 출발 없이 추가 유입이 생겨 6/5가 되면 새 명령 전체 거절.
	[Test]
	public void Case15_ExtraInflowWithoutDeparture_OverflowsTheReceivingRoom()
	{
		var totals = new Dictionary<string, int> { ["A"] = 5, ["B"] = 5, ["C"] = 2 };
		var max = new Dictionary<string, int> { ["A"] = 5, ["B"] = 5, ["C"] = 5 };
		Assert.IsTrue(TryOverflow(totals, max, out string room, Move(1, "A", "B"), Move(1, "C", "A"), Move(1, "C", "B")));
		Assert.AreEqual("B", room, "B는 A에서 1·C에서 1이 들어오고 나가는 인원이 없어 7/5");
	}

	// 사례 20: A방 5/5에서 인구 1이 B 이동을 승인하면 A는 4/5 — 그 유닛을 다시 A 인원수에 넣는 명령(취소·복귀·A 작업)은 다른 유입으로 찼으면 거절한다.
	[Test]
	public void Case20_ApprovedDepartureFreesASlot_ButReturningThereIsRejectedOnceTheSlotIsTaken()
	{
		var max = new Dictionary<string, int> { ["A"] = 5, ["B"] = 5, ["C"] = 5 };
		var afterFirstApproval = new Dictionary<string, int> { ["A"] = 4, ["B"] = 2, ["C"] = 3 };
		Assert.IsFalse(TryOverflow(afterFirstApproval, max, out _, Move(1, "C", "A")), "첫 승인 때 A 4/5 — C의 유닛이 A로 들어와 5/5");

		var afterSecondApproval = new Dictionary<string, int> { ["A"] = 5, ["B"] = 2, ["C"] = 2 };
		Assert.IsTrue(TryOverflow(afterSecondApproval, max, out string room, Move(1, "B", "A")), "첫 유닛(B 집계)이 A로 복귀하면 6/5 — 거절하고 기존 B 이동을 유지");
		Assert.AreEqual("A", room);
	}

	[Test]
	public void RoomsThatOnlyShrinkOrStayAreNeverChecked_EvenWhenAlreadyOverTheMaximum()
	{
		var totals = new Dictionary<string, int> { ["A"] = 7, ["B"] = 2 };
		var max = new Dictionary<string, int> { ["A"] = 5, ["B"] = 5 };
		Assert.IsFalse(TryOverflow(totals, max, out _, Move(1, "A", "B")), "A는 줄기만 한다");
		Assert.IsFalse(TryOverflow(totals, max, out _, Move(1, "A", "A")), "같은 방에 계속 집계 — 변화 없음");
		Assert.IsFalse(TryOverflow(totals, max, out _, Move(1, "B", "B")), "같은 목적지 재적용은 같은 인원을 두 번 세지 않는다");
	}

	[Test]
	public void StayingInTheCurrentRoom_ReincludesAUnitThatWasCountedElsewhere()
	{
		Assert.AreEqual(6, RoomPopulationMath.TotalIfUnitStays(roomTotal: 5, unitPopulation: 1, unitCountedElsewhere: true), "진화·작업을 현재 방에 머무르며 시작하면 이 유닛 몫을 다시 더해 검사한다");
		Assert.AreEqual(5, RoomPopulationMath.TotalIfUnitStays(5, 1, unitCountedElsewhere: false));
	}

	[Test]
	public void EvolutionExtra_CountsTowardTheRoomTotal_SoNoOneElseCanTakeTheReservedSpace()
	{
		// 방 정원 6, 방 내부 4, 진화 추가 확보 2 → 합계 6이라 인구 1 유닛이 들어올 수 없다.
		int total = new RoomPopulationBreakdown(inside: 4, incoming: 0, evolutionExtra: 2 /* 인구 1 → 3 진화의 추가 확보분 */).Total;
		var totals = new Dictionary<string, int> { ["B"] = total };
		Assert.AreEqual(6, total);
		Assert.IsTrue(TryOverflow(totals, new Dictionary<string, int> { ["B"] = 6 }, out _, Move(1, "A", "B")), "확보분 때문에 새 유닛을 받지 않는다");
	}

}
#endif
