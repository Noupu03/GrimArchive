#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using NUnit.Framework;
using GrimArchive.Wave;

// ========================================================================
// 파티 구성 설계명세서 v0.9(2026.11.19) — 편성 계산 엔진의 순수 계산. 부록 A·B의 숫자 예시를 그대로 고정한다. 세션 없이 EditMode에서 돈다.
// ========================================================================

public class PartyEngineTests
{
	static Func<float> Seq(params float[] values)
	{
		int i = 0;
		return () => values[Math.Min(i++, values.Length - 1)];
	}

	static Func<float> Seeded(int seed)
	{
		var r = new System.Random(seed);
		return () => (float)r.NextDouble();
	}

	// ── 위험도 기준점 사이 보간(2-6-4, 부록 A-2) ──

	[Test]
	public void ClassRatios_AreInterpolatedBetweenDangerAnchors()
	{
		var a = new DangerRatios { Danger = 100f };
		a.Values["전사"] = 60f; a.Values["궁수"] = 20f; a.Values["마법사"] = 10f; a.Values["힐러"] = 10f;
		var b = new DangerRatios { Danger = 200f };
		b.Values["전사"] = 40f; b.Values["궁수"] = 10f; b.Values["마법사"] = 20f; b.Values["힐러"] = 30f;

		var at115 = PartyDangerMath.EvaluateRatios(new[] { a, b }, 115f);
		Assert.AreEqual(57f, at115["전사"], 1e-3f);
		Assert.AreEqual(18.5f, at115["궁수"], 1e-3f);
		Assert.AreEqual(11.5f, at115["마법사"], 1e-3f);
		Assert.AreEqual(13f, at115["힐러"], 1e-3f);
		Assert.AreEqual(100f, at115["전사"] + at115["궁수"] + at115["마법사"] + at115["힐러"], 1e-3f, "합계 100%");

		Assert.AreEqual(60f, PartyDangerMath.EvaluateRatios(new[] { a, b }, 50f)["전사"], "첫 기준점 이전은 첫 값");
		Assert.AreEqual(40f, PartyDangerMath.EvaluateRatios(new[] { a, b }, 999f)["전사"], "마지막 기준점 이후는 마지막 값 유지(999를 넘어도 계속 계산)");
	}

	[Test]
	public void WholeDanger_DropsTheFraction()
	{
		Assert.AreEqual(114, PartyDangerMath.WholeDanger(114.99f));
		Assert.AreEqual(1500, PartyDangerMath.WholeDanger(1500.2f));
	}

	[Test]
	public void RollRounded_UsesTheFractionAsTheRoundUpChance()
	{
		Assert.AreEqual(3, PartyDangerMath.RollRounded(2.4f, () => 0.30f), "2.4명은 3명이 40%");
		Assert.AreEqual(2, PartyDangerMath.RollRounded(2.4f, () => 0.50f), "2.4명은 2명이 60%");
		Assert.AreEqual(9, PartyDangerMath.RollRounded(8.2f, () => 0.10f), "사례 16: 8.2명 = 8명 80%·9명 20%");
		Assert.AreEqual(8, PartyDangerMath.RollRounded(8.2f, () => 0.50f));
		Assert.AreEqual(5, PartyDangerMath.RollRounded(5f, () => 0.0f), "정수는 그대로");
	}

	// ── 컨셉 연속 출현(2-6-1, 부록 A-1, 사례 4) ──

	static List<(PartyConcept, float)> Two(float adventurer, float mercenary)
		=> new List<(PartyConcept, float)> { (PartyConcept.Adventurer, adventurer), (PartyConcept.Mercenary, mercenary) };

	[Test]
	public void ConceptWeights_TwoConsecutiveDeparturesShiftTenPercentOfTheBaseToOthers()
	{
		var history = new ConceptHistory();
		history.RecordDeparture(PartyConcept.Adventurer, forcedSingle: false);
		var first = PartyConceptSelector.EffectiveWeights(Two(60f, 40f), history);
		Assert.AreEqual(60f, first[0].weight, 1e-3f, "한 번 출발했을 뿐이면 감소 없음");

		history.RecordDeparture(PartyConcept.Adventurer, false);
		var second = PartyConceptSelector.EffectiveWeights(Two(60f, 40f), history);
		Assert.AreEqual(54f, second[0].weight, 1e-3f, "모험가 60%×10% = 6%p를 용병에 이전 → 54·46");
		Assert.AreEqual(46f, second[1].weight, 1e-3f);

		history.RecordDeparture(PartyConcept.Adventurer, false);
		var third = PartyConceptSelector.EffectiveWeights(Two(60f, 40f), history);
		Assert.AreEqual(48f, third[0].weight, 1e-3f, "추가 반복마다 같은 보정(감소 횟수 상한 없음)");
		Assert.AreEqual(52f, third[1].weight, 1e-3f);
	}

	[Test]
	public void ConceptHistory_AnotherConceptReleasesTheReduction_AndForcedSingleKeepsTheCount()
	{
		var history = new ConceptHistory();
		history.RecordDeparture(PartyConcept.Adventurer, false);
		history.RecordDeparture(PartyConcept.Adventurer, false);
		Assert.AreEqual(1, history.ReductionsFor(PartyConcept.Adventurer));

		// 사례 4: 모험가만 가능한 편성(강제 출현)은 100%이며 감소 횟수를 보존하고 늘리지 않는다
		history.RecordDeparture(PartyConcept.Adventurer, forcedSingle: true);
		Assert.AreEqual(1, history.ReductionsFor(PartyConcept.Adventurer));
		var forced = PartyConceptSelector.EffectiveWeights(new List<(PartyConcept, float)> { (PartyConcept.Adventurer, 60f) }, history);
		Assert.AreEqual(60f, forced[0].weight, 1e-3f, "한 컨셉만 가능하면 100%");

		// 용병이 실제로 나오면 모험가 누적 감소를 해제한다
		history.RecordDeparture(PartyConcept.Mercenary, false);
		Assert.AreEqual(0, history.ReductionsFor(PartyConcept.Adventurer));
		Assert.AreEqual(0, history.ReductionsFor(PartyConcept.Mercenary), "새 컨셉은 첫 출현으로 기록");
	}

	[Test]
	public void ConceptWeights_ZeroBaseWeightConceptsNeverAppear()
	{
		var w = PartyConceptSelector.EffectiveWeights(Two(0f, 40f), new ConceptHistory());
		Assert.AreEqual(1, w.Count);
		Assert.AreEqual(PartyConcept.Mercenary, w[0].concept);
		Assert.IsFalse(PartyConceptSelector.TryPick(new List<(PartyConcept, float)>(), new ConceptHistory(), () => 0f, out _, out _));
	}

	// ── 힐러 상한(2-6-5, 사례 20) ──

	[TestCase(1, 0)]
	[TestCase(2, 1)]  // 2인 파티는 최대 1명
	[TestCase(3, 1)]
	[TestCase(5, 1)]
	[TestCase(6, 2)]
	[TestCase(9, 3)]
	public void HealerCap_IsATenthOfThePartyFlooredWithTwoPersonException(int size, int expected)
		=> Assert.AreEqual(expected, PartyShapeMath.HealerCap(size));

	[Test]
	public void Reinforcement_HealerCapUsesTheExpectedTotalAfterJoin()
	{
		Assert.IsFalse(ReinforcementMath.CanAddHealer(expectedTotalUnitsAfterJoin: 6, currentPrimaryHealers: 2), "사례 20: 총 6명이 될 파티에 힐러가 이미 2명이면 추가 힐러 제외");
		Assert.IsTrue(ReinforcementMath.CanAddHealer(6, 1));
		Assert.IsFalse(ReinforcementMath.CanAddHealer(6, 3), "손실로 상한을 넘겨도 기존 힐러는 남고 추가만 막는다");
	}

	// ── 인원·유형·주력(2-6-2~2-6-3, 사례 14·15·24) ──

	static Dictionary<string, ClassDef> Classes()
	{
		ClassDef Make(string name, params (string unit, bool healer)[] units)
		{
			var def = new ClassDef { Name = name };
			foreach (var (unit, healer) in units) def.Units.Add(new ClassUnit { UnitType = unit, Weight = 1f, HealerPrimary = healer });
			return def;
		}
		return new Dictionary<string, ClassDef>
		{
			["전사"] = Make("전사", ("전사", false)),
			["궁수"] = Make("궁수", ("아처형", false)),
			["마법사"] = Make("마법사", ("마법사", false)),
			["힐러"] = Make("힐러", ("사제", true)),
		};
	}

	static ConceptDef Concept(params int[] sizes)
	{
		var c = new ConceptDef { Concept = PartyConcept.Adventurer, MinSize = 2 };
		foreach (int s in sizes) c.Sizes.Add(new SizeOption { Size = s, Weight = 1f });
		var ratios = new DangerRatios { Danger = 0f };
		ratios.Values["전사"] = 40f; ratios.Values["궁수"] = 30f; ratios.Values["마법사"] = 20f; ratios.Values["힐러"] = 10f;
		c.ClassRatios.Add(ratios);
		return c;
	}

	// 사례 14: 6명 편중은 주력 4명 또는 5명이 각각 50%, 2명에게 가능한 배치는 2명 단일 또는 1명씩 혼합이므로 편중을 제외한다.
	[Test]
	public void Case14_SixPersonSkewedHasMainCountFourOrFiveWithEqualChance_AndTwoPersonSkewedIsImpossible()
	{
		var classes = Classes();
		var six = Concept(6); six.SingleWeight = 0f; six.MixedWeight = 0f;
		int four = 0, five = 0;
		var rand = Seeded(1);
		for (int i = 0; i < 4000; i++)
		{
			Assert.IsTrue(PartyShapeMath.TryBuildShape(six, classes, 0f, rand, out PartyShape shape));
			Assert.AreEqual(PartyShapeType.Skewed, shape.Type);
			int main = shape.CountOf(shape.MainClass);
			if (main == 4) four++; else if (main == 5) five++; else Assert.Fail("주력은 4명 또는 5명이어야 한다: " + main);
		}
		Assert.AreEqual(0.5, four / 4000.0, 0.04);
		Assert.AreEqual(0.5, five / 4000.0, 0.04);

		var two = Concept(2); two.SingleWeight = 0f; two.MixedWeight = 0f;
		Assert.IsFalse(PartyShapeMath.TryBuildShape(two, classes, 0f, Seeded(2), out _), "2명 편중은 성립하지 않아 컨셉이 후보에서 제외된다");
		var twoAny = Concept(2);
		var types = PartyShapeMath.FeasibleTypes(twoAny, PartyShapeMath.UsableClasses(twoAny, classes, 0f), 2);
		CollectionAssert.AreEquivalent(new[] { PartyShapeType.Single, PartyShapeType.Mixed }, types, "2명은 단일 또는 1명씩 혼합");
	}

	// 사례 24: 2·3·4명 확률 20·30·50%, 편중만 허용 — 2명은 제외하고 3명 37.5%·4명 62.5%.
	[Test]
	public void Case24_OnlyBuildableSizesAreDrawn_AndRenormalized()
	{
		var classes = Classes();
		var c = Concept(2, 3, 4);
		c.Sizes[0].Weight = 20f; c.Sizes[1].Weight = 30f; c.Sizes[2].Weight = 50f;
		c.SingleWeight = 0f; c.MixedWeight = 0f;
		var rand = Seeded(3);
		int three = 0, fourCount = 0;
		for (int i = 0; i < 6000; i++)
		{
			Assert.IsTrue(PartyShapeMath.TryBuildShape(c, classes, 0f, rand, out PartyShape shape));
			if (shape.Size == 3) three++; else if (shape.Size == 4) fourCount++; else Assert.Fail("2명은 편중이 불가능해 제외돼야 한다: " + shape.Size);
		}
		Assert.AreEqual(0.375, three / 6000.0, 0.03);
		Assert.AreEqual(0.625, fourCount / 6000.0, 0.03);

		var onlyTwo = Concept(2); onlyTwo.SingleWeight = 0f; onlyTwo.MixedWeight = 0f;
		Assert.IsFalse(PartyShapeMath.TryBuildShape(onlyTwo, classes, 0f, rand, out _), "2명만 허용하면 해당 컨셉을 제외");
	}

	// 사례 15: 공동 주력이 전사·궁수인 6인 혼합 — 두 주력은 각각 1명 이상이고 합계 4명 이상(과반), 각 클래스는 3명 이하.
	[Test]
	public void Case15_CoMainMixedKeepsEveryClassAtHalfOrLess_AndTheComboAboveHalf()
	{
		var classes = Classes();
		var c = Concept(6);
		c.SingleWeight = 0f; c.SkewedWeight = 0f;
		c.CoMainChance = 1f;
		var combo = new CoMainCombo();
		combo.Classes.Add("전사"); combo.Classes.Add("궁수");
		c.CoMainCombos.Add(combo);

		var rand = Seeded(4);
		for (int i = 0; i < 500; i++)
		{
			Assert.IsTrue(PartyShapeMath.TryBuildShape(c, classes, 0f, rand, out PartyShape shape));
			Assert.AreEqual(PartyShapeType.Mixed, shape.Type);
			Assert.AreEqual(6, TotalOf(shape));
			Assert.GreaterOrEqual(shape.CountOf("전사"), 1);
			Assert.GreaterOrEqual(shape.CountOf("궁수"), 1);
			Assert.GreaterOrEqual(shape.CountOf("전사") + shape.CountOf("궁수"), 4, "합계는 과반");
			foreach (var kv in shape.ClassCounts) Assert.LessOrEqual(kv.Value, 3, "각 클래스는 절반 이하: " + kv.Key);
		}
	}

	static int TotalOf(PartyShape shape)
	{
		int n = 0;
		foreach (var kv in shape.ClassCounts) n += kv.Value;
		return n;
	}

	[Test]
	public void PickUnits_NeverExceedsTheHealerCap()
	{
		var classes = Classes();
		var shape = new PartyShape { Size = 6, Type = PartyShapeType.Mixed };
		shape.ClassCounts["전사"] = 2; shape.ClassCounts["궁수"] = 2; shape.ClassCounts["힐러"] = 2;
		var rand = Seeded(5);
		for (int i = 0; i < 100; i++)
		{
			Assert.IsTrue(PartyShapeMath.TryPickUnits(shape, classes, rand, out var units));
			int healers = 0, total = 0;
			foreach (var u in units) { total++; if (u.UnitType == "사제") healers++; }
			Assert.AreEqual(6, total);
			Assert.LessOrEqual(healers, PartyShapeMath.HealerCap(6));
		}

		shape.ClassCounts["힐러"] = 3; shape.ClassCounts["전사"] = 1; shape.ClassCounts["궁수"] = 2;
		Assert.IsFalse(PartyShapeMath.TryPickUnits(shape, classes, rand, out _), "힐러만 있는 클래스를 상한(2) 넘게 요구하면 구성할 수 없다");
	}

	// ── 강한 유닛(2-7, 사례 5·16, 부록 A-2) ──

	[Test]
	public void Case16_StrongUnitTargetsFollowTheAverageTotalAndTheEightyPercentScale()
	{
		float avg = 32f * 0.25f + 44f * 0.75f;
		Assert.AreEqual(41f, avg, 1e-3f);

		float baseTarget = StrongUnitMath.BaseTarget(41f, 0.25f);
		Assert.AreEqual(10.25f, baseTarget, 1e-3f);
		Assert.AreEqual(10.25f, StrongUnitMath.ScaledTarget(baseTarget, 4, 4, 8), 1e-3f);
		Assert.AreEqual(9.225f, StrongUnitMath.ScaledTarget(baseTarget, 6, 4, 8), 1e-3f, "4·6·8파티의 목표가 10·9·8명");
		Assert.AreEqual(8.2f, StrongUnitMath.ScaledTarget(baseTarget, 8, 4, 8), 1e-3f, "최대 규모의 목표는 기준의 80%");
	}

	[Test]
	public void ExpectedPartySize_AveragesConceptAndSizeChances()
	{
		var a = new List<SizeOption> { new SizeOption { Size = 2, Weight = 1f }, new SizeOption { Size = 4, Weight = 1f } };
		var b = new List<SizeOption> { new SizeOption { Size = 6, Weight = 1f } };
		float e = StrongUnitMath.ExpectedPartySize(new List<(float, IReadOnlyList<SizeOption>)> { (1f, a), (1f, b) });
		Assert.AreEqual(4.5f, e, 1e-3f, "(평균 3 + 6) ÷ 2");
	}

	// 사례 5: 받을 수 있는 파티가 3개이고 목표가 2명이면 서로 다른 2파티에 1명씩, 목표가 3명 이상이면 가능한 각 파티에 1명씩 먼저.
	[Test]
	public void Case5_FirstAssignmentSpreadsAcrossDifferentParties()
	{
		var slots = new List<IReadOnlyList<float>> { new float[] { 1, 1 }, new float[] { 1, 1 }, new float[] { 1, 1 } };

		var rand = Seeded(6);
		for (int i = 0; i < 200; i++)
		{
			var two = StrongUnitMath.Allocate(2, slots, rand);
			int partiesWithOne = 0;
			foreach (var p in two) { Assert.LessOrEqual(p.Count, 1); if (p.Count == 1) partiesWithOne++; }
			Assert.AreEqual(2, partiesWithOne, "목표 2명 — 서로 다른 2파티에 1명씩");
		}

		var three = StrongUnitMath.Allocate(3, slots, rand);
		foreach (var p in three) Assert.AreEqual(1, p.Count, "목표가 충분하면 가능한 각 파티에 먼저 1명");
	}

	// 부록 A-2: 5명·2명 파티가 1명씩 받은 상태에서 자리별 후보 비율이 같으면 다음 배정 비율은 4:1(80%·20%).
	[Test]
	public void AdditionalAssignmentFollowsTheSumOfRemainingSlotRatios()
	{
		var slots = new List<IReadOnlyList<float>> { new float[] { 1, 1, 1, 1, 1 }, new float[] { 1, 1 } };
		var rand = Seeded(7);
		int bigParty = 0, runs = 5000;
		for (int i = 0; i < runs; i++)
		{
			var result = StrongUnitMath.Allocate(3, slots, rand);
			if (result[0].Count == 2) bigParty++;
		}
		Assert.AreEqual(0.8, bigParty / (double)runs, 0.025, "다음 1명은 80%·20%");
	}

	// ── 출발 파티 수·우선 임무(2-5, 3-1~3-2, 사례 1·17) ──

	static List<DangerCountWeights> CountTable(params (float danger, float[] weights)[] rows)
	{
		var list = new List<DangerCountWeights>();
		foreach (var (danger, weights) in rows)
		{
			var a = new DangerCountWeights { Danger = danger };
			a.Weights.AddRange(weights);
			list.Add(a);
		}
		return list;
	}

	[Test]
	public void PartyCount_UsesTheDangerTableAndNeverPicksZeroWeightCounts()
	{
		var table = CountTable((0f, new float[] { 80, 20 }));
		Assert.AreEqual(1, PartyCountMath.Pick(table, 0f, () => 0.5f), "1파티 80%·2파티 20% 시험값");
		Assert.AreEqual(2, PartyCountMath.Pick(table, 0f, () => 0.9f));

		var noSingle = CountTable((0f, new float[] { 0, 60, 40 }));
		Assert.AreEqual(2, PartyCountMath.Pick(noSingle, 0f, () => 0.0f), "1파티 확률이 0%가 되면 최소 2파티가 출발한다");

		var moving = CountTable((0f, new float[] { 100, 0 }), (100f, new float[] { 0, 100 }));
		var half = PartyCountMath.Evaluate(moving, 50f);
		Assert.AreEqual(50f, half[0], 1e-3f);
		Assert.AreEqual(50f, half[1], 1e-3f);
	}

	[Test]
	public void Case1_PriorityMissionsTakeSlotsBeforeGeneralParties()
	{
		var both = new PriorityMissionContext { TotalParties = 2, BossNeeded = true, OccupyDestinations = 1, BossBaseWeight = 3f, OccupyBaseWeight = 2f };
		var r2 = PriorityMissionMath.Assign(both, () => 0.5f);
		Assert.AreEqual(1, r2.Boss);
		Assert.AreEqual(1, r2.Occupy);
		Assert.AreEqual(0, r2.General, "총 2파티를 보스·새 점령이 모두 차지하면 일반 임무 판정은 0회");

		both.TotalParties = 4;
		var r4 = PriorityMissionMath.Assign(both, () => 0.5f);
		Assert.AreEqual(2, r4.General, "일반 파티를 2개 더 배정할 수 있는 경우");

		var none = new PriorityMissionContext { TotalParties = 3 };
		Assert.AreEqual(3, PriorityMissionMath.Assign(none, () => 0.5f).General);
	}

	// 사례 17: 보스와 새 점령이 한 자리 — 보스 기본 비중과 보고된 점령 상황으로 확률을 구한다.
	[Test]
	public void Case17_OneSlotForBossAndOccupyUsesWeightsAndReportedProgress()
	{
		var c = new PriorityMissionContext { TotalParties = 1, BossNeeded = true, OccupyDestinations = 1, BossBaseWeight = 3f, OccupyBaseWeight = 2f, ReportedProgressFactor = 0.5f };
		Assert.AreEqual(1, PriorityMissionMath.Assign(c, () => 0.55f).Boss, "보스 60% — 0.55는 보스");
		Assert.AreEqual(1, PriorityMissionMath.Assign(c, () => 0.70f).Occupy, "점령 40%");

		c.OccupyProgressReported = true; // 점령 2 × 0.5 = 1 → 보스 75%
		Assert.AreEqual(1, PriorityMissionMath.Assign(c, () => 0.70f).Boss, "보고된 진척은 점령 확률을 낮춘다");

		c.BossBaseWeight = 1f; c.OccupyBaseWeight = 6f; c.OccupyProgressReported = false;
		Assert.AreEqual(1, PriorityMissionMath.Assign(c, () => 0.5f).Occupy, "점령 확률이 보스보다 높을 수도 있다(역전 허용)");
	}

	[Test]
	public void BossOnly_AllPartiesMayAttackTheSameBossUpToTheDangerCap()
	{
		var c = new PriorityMissionContext { TotalParties = 3, BossNeeded = true, BossPartyCountWeights = new float[] { 0, 0, 1 } };
		var r = PriorityMissionMath.Assign(c, () => 0.5f);
		Assert.AreEqual(3, r.Boss);
		Assert.AreEqual(0, r.General);
	}

	// ── 일반 임무 확률(3-3, 부록 A-1, 사례 2·3·25) ──

	[Test]
	public void GeneralMissionShares_FollowTheDangerInterestAndComparisonValues()
	{
		var c = new GeneralMissionContext
		{
			Danger = 600f, Interest = 400f,
			KnownNormalRooms = 4, UnfinishedNormalRooms = 2,        // 탐색 비교값 0.5
			RecoverableInterest = 200f, TotalInterest = 400f,        // 회수 비교값 0.5
			HasSpeciesRecords = true, MopUpDangerSum = 100f, MopUpSpeciesMax = 75f, // 특정 소탕 M/T = 0.75
		};
		var s = GeneralMissionMath.Shares(c);
		Assert.AreEqual(0.20f, s[MissionKind.Explore], 1e-4f);
		Assert.AreEqual(0.20f, s[MissionKind.Recover], 1e-4f);
		Assert.AreEqual(0.15f, s[MissionKind.MopUpFixed], 1e-4f, "일정 수량 소탕 15%");
		Assert.AreEqual(0.45f, s[MissionKind.MopUpSpecific], 1e-4f, "특정 소탕 45%");
	}

	[Test]
	public void Case2_NewNormalRoomDoorAddsOneToNumeratorAndDenominator()
	{
		// 탐색이 완료된 일반 방 3개 + 새 일반 방 문 → 1/4, 확인된 보스방만 추가되면 0/3(탐색 후보 없음)
		var withRoom = new GeneralMissionContext { Danger = 1f, Interest = 1f, KnownNormalRooms = 4, UnfinishedNormalRooms = 1, RecoverableInterest = 100f, TotalInterest = 100f };
		var s = GeneralMissionMath.Shares(withRoom);
		Assert.AreEqual(0.25f / (0.25f + 1f) * 1f, s[MissionKind.Explore] / (s[MissionKind.Explore] + s[MissionKind.Recover]), 1e-4f, "탐색 비교값 0.25 : 회수 비교값 1");

		var bossOnly = new GeneralMissionContext { Danger = 1f, Interest = 1f, KnownNormalRooms = 3, UnfinishedNormalRooms = 0, RecoverableInterest = 100f, TotalInterest = 100f };
		Assert.IsFalse(GeneralMissionMath.Shares(bossOnly).ContainsKey(MissionKind.Explore), "미완료 일반 방이 없으면 탐색은 발급되지 않는다");
	}

	[Test]
	public void Case3_SingleCandidateTakesItsWholeShare_AndZeroComparisonValuesSplitEvenly()
	{
		var single = new GeneralMissionContext { Danger = 0f, Interest = 10f, KnownNormalRooms = 2, UnfinishedNormalRooms = 1 };
		var s1 = GeneralMissionMath.Shares(single);
		Assert.AreEqual(1f, s1[MissionKind.Explore], 1e-4f, "가능 임무 1개는 100%");

		var zeros = new GeneralMissionContext { Danger = 0f, Interest = 10f, KnownNormalRooms = 0, UnfinishedNormalRooms = 1, RecoverableInterest = 5f, TotalInterest = 0f };
		var s2 = GeneralMissionMath.Shares(zeros);
		Assert.AreEqual(0.5f, s2[MissionKind.Explore], 1e-4f, "두 후보의 비교값이 모두 0이면 해당 단계 50%씩");
		Assert.AreEqual(0.5f, s2[MissionKind.Recover], 1e-4f);
	}

	[Test]
	public void Case25_WithoutSpeciesRecordsOnlyTheFixedCountMopUpSurvivesAfterAWipe()
	{
		var none = new GeneralMissionContext { Danger = 10f, Interest = 0f, HasSpeciesRecords = false };
		Assert.AreEqual(0, GeneralMissionMath.Shares(none).Count, "몬스터 종류 기록이 없으면 위험도 기록만으로 소탕을 발급하지 않는다");

		var wiped = new GeneralMissionContext { Danger = 10f, Interest = 0f, HasSpeciesRecords = false, AllWipedException = true };
		var s = GeneralMissionMath.Shares(wiped);
		Assert.AreEqual(1f, s[MissionKind.MopUpFixed], 1e-4f, "전멸 확인 예외는 일정 수량 소탕만 허용");
		Assert.IsFalse(s.ContainsKey(MissionKind.MopUpSpecific));
	}

	// ── 점령 충원(4장, 부록 A-3, 사례 8·9·10·12·19) ──

	static GarrisonSlot Garrison(int id, bool front, int capacity, int belonging, int incoming = 0)
		=> new GarrisonSlot { Id = id, IsFront = front, Capacity = capacity, Belonging = belonging, AssignedIncoming = incoming };

	[Test]
	public void Case19_ExternalCycleCountsEverySecondRegularInvasionAfterTheFirstConstruction()
	{
		Assert.IsFalse(ReinforcementMath.IsExternalCycle(0));
		Assert.IsFalse(ReinforcementMath.IsExternalCycle(1), "건설 시작 뒤 첫 정규 침공은 건너뛴다");
		Assert.IsTrue(ReinforcementMath.IsExternalCycle(2), "5번째 정규 침공");
		Assert.IsFalse(ReinforcementMath.IsExternalCycle(3));
		Assert.IsTrue(ReinforcementMath.IsExternalCycle(4), "7번째 정규 침공 — 5번째 한도는 이월하지 않는다");
	}

	[Test]
	public void ExternalLimit_IsTwentyPercentOfTheSameConceptGarrisonCapacity()
	{
		Assert.AreEqual(4, ReinforcementMath.ExternalLimit(totalCapacityOfConcept: 20, totalShortfall: 5), "부록 A-3: 정원 10+10 → 20×0.2 = 4인구");
		Assert.AreEqual(1, ReinforcementMath.ExternalLimit(3, 1), "부족분이 있고 계산 결과가 0이면 최소 1인구");
		Assert.AreEqual(0, ReinforcementMath.ExternalLimit(3, 0), "부족분이 없으면 보내지 않는다");
	}

	[Test]
	public void RearTransfer_AimsAtSixtyPercentOfTheFrontCapacityMinusWhatIsAlreadySecured()
	{
		Assert.AreEqual(0, ReinforcementMath.RearTransferNeed(Garrison(1, true, 10, 4, 2)), "부록 A-3: 정원 10·기존 4·이동 중 2 → 목표 6, 확보 6, 추가 전출 0");
		Assert.AreEqual(2, ReinforcementMath.RearTransferNeed(Garrison(1, true, 10, 4)), "사례 10: 6인구에 이르도록 2인구");
		Assert.AreEqual(1, ReinforcementMath.RearTransferNeed(Garrison(1, true, 3, 0)), "목표 소수점은 버린다(3×0.6 = 1.8 → 1)");
	}

	[Test]
	public void Case9_TheLowestFillRatioFrontComesFirst_AndTiesAreRandom()
	{
		var low = Garrison(1, true, 10, 4);
		var high = Garrison(2, true, 10, 6);
		Assert.AreSame(low, ReinforcementMath.PickFront(new[] { high, low }, () => 0.9f));

		var a = Garrison(3, true, 10, 5);
		var b = Garrison(4, true, 10, 5);
		Assert.AreSame(a, ReinforcementMath.PickFront(new[] { a, b }, () => 0.1f), "비율이 같을 때만 무작위");
		Assert.AreSame(b, ReinforcementMath.PickFront(new[] { a, b }, () => 0.9f));
		Assert.IsNull(ReinforcementMath.PickFront(new[] { Garrison(5, true, 10, 10) }, () => 0f), "부족분이 없으면 제외");
	}

	[Test]
	public void PickClass_PicksTheClassWithTheLowestHaveOverTarget()
	{
		var g = Garrison(1, true, 10, 5);
		g.TargetByClass["전사"] = 10; g.HaveByClass["전사"] = 8;
		g.TargetByClass["궁수"] = 4; g.HaveByClass["궁수"] = 1;
		Assert.AreEqual("궁수", ReinforcementMath.PickClass(g, null), "8/10과 1/4이면 1/4 먼저");
	}

	// 사례 8: 같은 컨셉의 주둔 정원 10짜리 거점 2개가 모두 부족 — 두 거점에 합계 4인구까지 배정한다.
	[Test]
	public void Case8_ExternalPlanStopsAtTheConceptLimit_AndFillsFrontsFirst()
	{
		var front = Garrison(1, true, 10, 2);
		var rear = Garrison(2, false, 10, 2);
		front.TargetByClass["전사"] = 10; rear.TargetByClass["전사"] = 10;

		int limit = ReinforcementMath.ExternalLimit(20, 16);
		var orders = ReinforcementMath.PlanExternal(new[] { front }, new[] { rear }, limit, (g, cls, room) => ("전사", 1), Seeded(8));
		int total = 0, toFront = 0;
		foreach (var o in orders) { total += o.Population; if (o.Garrison == front) toFront += o.Population; }
		Assert.AreEqual(4, total);
		Assert.AreEqual(4, toFront, "전방 부족분(8)이 한도(4)보다 커서 후방은 채우지 못한다");
	}

	// 사례 12: 거점 여유 1인구, 필요한 클래스의 대형 후보는 2인구·소형은 1인구 — 소형을 보내 정원을 넘기지 않는다.
	[Test]
	public void Case12_ALargeCandidateDoesNotFitSoASmallerOneOfTheSameClassIsSent()
	{
		var g = Garrison(1, true, 10, 9);
		g.TargetByClass["전사"] = 10;
		var orders = ReinforcementMath.PlanExternal(new[] { g }, new GarrisonSlot[0], 5, (gs, cls, room) => room >= 2 ? ("기사형", 2) : ("전사", 1), Seeded(9));
		Assert.AreEqual(1, orders.Count);
		Assert.AreEqual(1, orders[0].Population);
	}

	[Test]
	public void ExternalPlan_SkipsABaseWhenNoCandidateFits_AndLeavesTheRemainingLimitUnused()
	{
		var g = Garrison(1, true, 10, 9);
		g.TargetByClass["전사"] = 10;
		var orders = ReinforcementMath.PlanExternal(new[] { g }, new GarrisonSlot[0], 5, (gs, cls, room) => ((string, int)?)null, Seeded(10));
		Assert.AreEqual(0, orders.Count, "적합한 후보가 없으면 남은 한도 미사용");
	}
}
#endif
