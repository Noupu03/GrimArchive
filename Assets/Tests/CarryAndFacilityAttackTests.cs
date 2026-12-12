#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 회의록 12.02 — 인류의 회수물 소지 한도(일반 회수물 3개분, 2×2 이상 시설의 회수물 2개분, 시체 1구 1개분)와 비전투 시설 공격(대상 선택·유지·중단) 순수 판정.
// 순수 계산만 쓰므로 세션 없이 돈다.
// ========================================================================

public class CarryAndFacilityAttackTests
{
	// ── 소지 한도 ──

	[Test]
	public void FacilityLoot_IsTwoUnitsFrom2x2Up_AndOneUnitBelow()
	{
		Assert.AreEqual(1, CarryMath.FacilityLootUnits(new Vector2Int(1, 1)));
		Assert.AreEqual(1, CarryMath.FacilityLootUnits(new Vector2Int(2, 1)), "한 변이 1이면 2×2 미만");
		Assert.AreEqual(2, CarryMath.FacilityLootUnits(new Vector2Int(2, 2)));
		Assert.AreEqual(2, CarryMath.FacilityLootUnits(new Vector2Int(3, 2)));
	}

	[Test]
	public void CanCarry_ThreeGeneralUnits_ThenFull()
	{
		Assert.IsTrue(CarryMath.CanCarry(0, 1));
		Assert.IsTrue(CarryMath.CanCarry(2, 1), "3번째 회수물까지 든다");
		Assert.IsFalse(CarryMath.CanCarry(3, 1), "4번째는 들 수 없다");
	}

	[Test]
	public void CanCarry_BigFacilityLootTakesTwoUnits()
	{
		Assert.IsTrue(CarryMath.CanCarry(1, CarryMath.BigFacilityLootUnits), "1 + 2 = 3은 가능");
		Assert.IsFalse(CarryMath.CanCarry(2, CarryMath.BigFacilityLootUnits), "2 + 2 = 4는 불가 — 남겨 두고 위치를 전파한다");
		Assert.AreEqual(1, CarryMath.RemainingUnits(2));
		Assert.AreEqual(0, CarryMath.RemainingUnits(5), "음수로 내려가지 않는다");
	}

	[Test]
	public void Corpse_FillsBothHands()
	{
		Assert.AreEqual(CarryMath.CapacityUnits, CarryMath.CorpseUnits, "임무 결과 명세 6-1 — 12.02의 '시체 1구 = 1개분'을 바꿨다");
		Assert.IsTrue(CarryMath.CanCarry(0, CarryMath.CorpseUnits));
		Assert.IsFalse(CarryMath.CanCarry(1, CarryMath.CorpseUnits));
	}

	// ── 시설 공격 대상 ──

	[Test]
	public void OnlyExploreRecoverAndMopUpPartiesAttackFacilities()
	{
		Assert.IsTrue(FacilityAttackMath.CanPartyTypeAttackFacilities(PartyType.Explore));
		Assert.IsTrue(FacilityAttackMath.CanPartyTypeAttackFacilities(PartyType.Recover));
		Assert.IsTrue(FacilityAttackMath.CanPartyTypeAttackFacilities(PartyType.MopUp));
		Assert.IsFalse(FacilityAttackMath.CanPartyTypeAttackFacilities(PartyType.Occupy));
		Assert.IsFalse(FacilityAttackMath.CanPartyTypeAttackFacilities(PartyType.CoreDestroy));
		Assert.IsFalse(FacilityAttackMath.CanPartyTypeAttackFacilities(PartyType.Boss));
	}

	static FacilityAttackMath.Candidate C(string id, int dist) => new FacilityAttackMath.Candidate { Id = id, Distance = dist };

	[Test]
	public void ChooseTarget_PicksNearestWhenNoCurrentTarget_TiesBreakById()
	{
		var list = new List<FacilityAttackMath.Candidate> { C("F2", 6), C("F1", 3), C("F3", 3) };
		Assert.AreEqual("F1", FacilityAttackMath.ChooseTarget(null, false, list), "가까운 쪽이 앞서고 동점이면 ID 순서");
	}

	[Test]
	public void ChooseTarget_KeepsCurrentTarget_EvenIfHigherScoreAppears()
	{
		var list = new List<FacilityAttackMath.Candidate> { C("F1", 9), C("F9", 1) };
		Assert.AreEqual("F1", FacilityAttackMath.ChooseTarget("F1", true, list), "공격 중에는 더 높은 점수의 시설을 발견해도 현재 대상을 유지한다");
	}

	[Test]
	public void ChooseTarget_DropsInvalidCurrentTarget_AndPicksAgain()
	{
		var list = new List<FacilityAttackMath.Candidate> { C("F1", 9), C("F9", 1) };
		Assert.AreEqual("F9", FacilityAttackMath.ChooseTarget("F1", false, list), "대상이 사라졌으면 다시 고른다");
	}

	[Test]
	public void ChooseTarget_NoCandidates_ReturnsNull()
	{
		Assert.IsNull(FacilityAttackMath.ChooseTarget(null, false, new List<FacilityAttackMath.Candidate>()));
		Assert.IsNull(FacilityAttackMath.ChooseTarget(null, false, null));
	}

	[Test]
	public void Score_FallsWithDistance()
	{
		Assert.Greater(FacilityAttackMath.Score(40f, 1), FacilityAttackMath.Score(40f, 5));
		Assert.AreEqual(40f, FacilityAttackMath.Score(40f, 0), 1e-4);
		Assert.AreEqual(40f, FacilityAttackMath.Score(40f, -3), 1e-4, "음수 거리는 0으로 본다");
	}

	// ── 중단 판정 ──

	[Test]
	public void Activity_IsActiveWithinGrace_StaleAfterLimit()
	{
		float activeUntil = 10f;
		Assert.IsTrue(FacilityAttackMath.IsActive(9.9f, activeUntil));
		Assert.IsTrue(FacilityAttackMath.IsActive(10f, activeUntil));
		Assert.IsFalse(FacilityAttackMath.IsActive(10.1f, activeUntil), "행동이 멈추면 채널링 피해도 곧 멈춘다");
		Assert.IsFalse(FacilityAttackMath.IsStale(10f + FacilityAttackMath.StaleSeconds, activeUntil));
		Assert.IsTrue(FacilityAttackMath.IsStale(10f + FacilityAttackMath.StaleSeconds + 0.01f, activeUntil), "오래 안 돌면 중단된 것으로 보고 대상을 비운다");
	}

	[Test]
	public void PostCombatAlert_AfterFacilityAttack_IsFiveSeconds()
	{
		Assert.AreEqual(5f, FacilityAttackMath.PostCombatAlertSeconds, 1e-6);
	}

	// ── 시체 부패 제거 ──

	[Test]
	public void CorpseRecord_RefinableDependsOnlyOnSpecies()
	{
		Assert.IsTrue(new CorpseRecord { CorpseId = "a", IsSpeciesRefinable = true }.CanBeRefined);
		Assert.IsFalse(new CorpseRecord { CorpseId = "b", IsSpeciesRefinable = false }.CanBeRefined);
	}
}
#endif
