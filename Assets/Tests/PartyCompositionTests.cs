#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using GrimArchive.Wave;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 파티 구성 설계 명세서 v0.9(2026.11.19) — 튜토리얼 편성표·정규 침공 편성(PartyPlanner)·생존자 합류·임무 수량. 편성 엔진의 순수 계산(컨셉 연속·유형·강한 유닛 등)은 PartyEngineTests가 맡는다.
// 표는 Assets/Data/party_composition.json(자리표시자)을 읽는다 — JsonUtility를 쓰므로 Unity에서만 돈다.
// ========================================================================

public class PartyCompositionTests
{
	private const string JsonPath = "Assets/Data/party_composition.json";

	[SetUp]
	public void LoadShippedTable() => PartyCompositionTable.LoadFromJson(File.ReadAllText(JsonPath));

	[TearDown]
	public void ResetTable()
	{
		PartyCompositionTable.ResetForTests();
		PartyPlanner.PopulationOf = unitType => 1;
	}

	private static Func<float> Seeded(int seed)
	{
		var r = new System.Random(seed);
		return () => (float)r.NextDouble();
	}

	private static PlannerContext Context(bool coreActivated = false, int occupyDestinations = 0)
		=> new PlannerContext
		{
			NextWaveNumber = 1, Danger = 100f, Interest = 100f, CoreActivated = coreActivated, OccupyDestinations = occupyDestinations,
			KnownNormalRooms = 4, UnfinishedNormalRooms = 3, RecoverableInterest = 20f, TotalInterest = 100f,
		};

	// ── 방 탐색 요구 수 B+E(3-2장) ───────────────────────────────────────

	[TestCase(5, 1, 1, 2)]   // B는 상한 1로 잘리고 E 1을 더한다 — 자리표시자 기본값이 옛 상수 2와 같다
	[TestCase(0, 1, 1, 1)]   // 미완료 방이 없으면 B=0, E만
	[TestCase(3, 10, 2, 5)]  // 상한이 넉넉하면 미완료 방 수 그대로
	public void RoomRequirement_IsBasePlusExtra(int unexplored, int cap, int extra, int expected)
		=> Assert.AreEqual(expected, MissionQuotaMath.RoomRequirement(unexplored, cap, extra));

	[Test]
	public void ForMission_ActivatesOnlyTheMissionsQuantityKinds()
	{
		var explore = MissionQuotaMath.ForMission(PartyType.Explore, 40, 2, 5, 1);
		Assert.AreEqual(40, explore.Tiles); Assert.AreEqual(2, explore.Rooms);
		Assert.AreEqual(0, explore.Kills); Assert.AreEqual(0, explore.Recovers);

		var mopUp = MissionQuotaMath.ForMission(PartyType.MopUp, 40, 2, 5, 1);
		Assert.AreEqual(5, mopUp.Kills); Assert.AreEqual(0, mopUp.Tiles);

		Assert.IsTrue(MissionQuotaMath.ForMission(PartyType.CoreDestroy, 0, 0, 0, 0).CoreDestroyed);
		Assert.IsTrue(MissionQuotaMath.ForMission(PartyType.Occupy, 0, 0, 0, 0).Occupied);
		Assert.IsTrue(MissionQuotaMath.ForMission(PartyType.Boss, 0, 0, 0, 0).BossDone);
	}

	[Test]
	public void IsAchieved_AllOfRequiresEveryActiveQuantity()
	{
		var targets = new QuotaTargets { Tiles = 10, Rooms = 2 };
		Assert.IsFalse(MissionQuotaMath.IsAchieved(targets, new QuotaProgress { Tiles = 10, Rooms = 1 }, false));
		Assert.IsTrue(MissionQuotaMath.IsAchieved(targets, new QuotaProgress { Tiles = 10, Rooms = 2 }, false));
		Assert.IsTrue(MissionQuotaMath.IsAchieved(targets, new QuotaProgress { Tiles = 10, Rooms = 1 }, true)); // 옛 동작(하나만 달성)
		Assert.IsFalse(MissionQuotaMath.IsAchieved(default, new QuotaProgress { Tiles = 99 }, false)); // 요구가 없으면 달성할 수 없다
	}

	// ── 수량 집계(3-2·5-1장) ───────────────────────────────────────────

	[Test]
	public void Quota_TileCount_DeduplicatesAndIgnoresLobby()
	{
		var q = PartyMissionQuota.Create(PartyType.Explore, new QuotaTargets { Tiles = 3 });
		Assert.IsTrue(q.CountTile(new Vector3Int(4, 5, 1)));
		Assert.IsFalse(q.CountTile(new Vector3Int(4, 5, 1)), "같은 타일은 한 번만 센다");
		Assert.IsFalse(q.CountTile(new Vector3Int(4, 5, 0)), "0층(던전 밖)은 이번 진입 이후 확인한 타일이 아니다");
		Assert.AreEqual(1, q.TilesRevealed);
	}

	[Test]
	public void Quota_AchievementIsReportedOnce_AndLaterGrowthDoesNotRetrigger()
	{
		var q = PartyMissionQuota.Create(PartyType.MopUp, new QuotaTargets { Kills = 5 });
		Assert.IsFalse(q.HasPendingAchievement(4f));
		Assert.IsTrue(q.HasPendingAchievement(5f));
		q.ConsumeAchievement();
		Assert.IsFalse(q.HasPendingAchievement(9f), "5-1장: 이후 처치 수가 늘어도 같은 집결을 새로 발령하지 않는다");
		Assert.IsTrue(q.IsAchieved(0f), "달성은 되돌아가지 않는다");
	}

	[Test]
	public void Quota_RecoverCountsDistinctObjects()
	{
		var q = PartyMissionQuota.Create(PartyType.Recover, new QuotaTargets { Recovers = 2 });
		q.OnRecovered("loot-a");
		q.OnRecovered("loot-a");
		Assert.IsFalse(q.IsAchieved(0f));
		q.OnRecovered("loot-b");
		Assert.IsTrue(q.IsAchieved(0f));
	}

	[Test]
	public void Quota_CoreDestroyAndOccupyUseCompletionEvents()
	{
		var core = PartyMissionQuota.Create(PartyType.CoreDestroy, new QuotaTargets { CoreDestroyed = true });
		Assert.IsFalse(core.IsAchieved(0f));
		core.OnCoreDestroyed();
		Assert.IsTrue(core.IsAchieved(0f));

		var occupy = PartyMissionQuota.Create(PartyType.Occupy, new QuotaTargets { Occupied = true });
		Assert.IsFalse(occupy.IsAchieved(0f));
		occupy.OnOccupied();
		Assert.IsTrue(occupy.IsAchieved(0f));
	}

	[Test]
	public void Party_LegacyQuota_KeepsOldRoomTwoBehavior()
	{
		var party = new Party("p", "legacy");
		party.OnRoomExploreCompleted(1);
		party.OnRoomExploreCompleted(1); // 같은 방은 한 번만
		Assert.AreEqual(1, party.CompletedRoomExploreCount);
		Assert.IsFalse(party.IsMissionGoalAchieved);
		party.OnRoomExploreCompleted(2);
		Assert.IsTrue(party.IsMissionGoalAchieved);
		Assert.IsTrue(party.Quota.HasPendingAchievement(0f));
		party.Quota.ConsumeAchievement();
		Assert.IsFalse(party.Quota.HasPendingAchievement(0f));
		Assert.IsTrue(party.IsMissionGoalAchieved, "소비해도 달성 사실은 남는다(후퇴 뒤 귀환/재탐험 분기가 읽는다)");
	}

	[Test]
	public void Party_PlannedQuota_RoomTargetIsFixedAtIssue()
	{
		var party = new Party("p", "planned");
		party.SetQuota(PartyMissionQuota.Create(PartyType.Explore, new QuotaTargets { Rooms = 3 }));
		party.OnRoomExploreCompleted(1);
		party.OnRoomExploreCompleted(2);
		Assert.IsFalse(party.IsMissionGoalAchieved, "요구 수 3은 진행 중 바뀌지 않는다");
		party.OnRoomExploreCompleted(3);
		Assert.IsTrue(party.IsMissionGoalAchieved);
	}

	// ── 이전 웨이브 생존자 합류(17-3장 부족분 충원 정신) ─────────────────

	[Test]
	public void ApplySurvivors_SameTypeFillsItsSlotFirst()
	{
		var plan = new List<UnitCount> { new UnitCount("전사", 2), new UnitCount("마법사", 1) };
		var spawn = PartyCompositionMath.ApplySurvivors(plan, new[] { "전사" }, out int surplus);
		Assert.AreEqual(0, surplus);
		Assert.AreEqual(2, PartyCompositionMath.Total(spawn));
		Assert.AreEqual(1, spawn.Find(u => u.UnitType == "전사").Count);
	}

	[Test]
	public void ApplySurvivors_UnplannedTypeStillConsumesBudget_SoPartyDoesNotGrow()
	{
		var plan = new List<UnitCount> { new UnitCount("전사", 2), new UnitCount("마법사", 1) };
		var spawn = PartyCompositionMath.ApplySurvivors(plan, new[] { "도적" }, out int surplus);
		Assert.AreEqual(0, surplus);
		Assert.AreEqual(2, PartyCompositionMath.Total(spawn), "계획 규모 3 − 생존자 1 = 신규 2");
	}

	[Test]
	public void ApplySurvivors_SurplusSurvivorsAreKept_NotDiscarded()
	{
		var plan = new List<UnitCount> { new UnitCount("전사", 1) };
		var spawn = PartyCompositionMath.ApplySurvivors(plan, new[] { "전사", "도적", "사제" }, out int surplus);
		Assert.AreEqual(0, PartyCompositionMath.Total(spawn));
		Assert.AreEqual(2, surplus);
	}

	// ── 튜토리얼 편성표(1-1·2-1·2-2·2-8) ───────────────────────────────

	[Test]
	public void Tutorial_TableIsLoaded_AndLeaderlessEarlyHumansHaveNoHealer()
	{
		// 1층 인류 유닛 컨셉(2026-12-13): 1~5차 명단·리더 고정(1·2·4·5·5명, 총 17명), 6차부터 정규 편성.
		Assert.AreEqual(5, PartyCompositionTable.Tutorial.Count);
		var first = PartyPlanner.BuildTutorialPlan(0, Context(), out bool advance);
		Assert.IsTrue(advance);
		Assert.IsTrue(first.Primary.IsIndependent, "1차 도망자는 리더 없이 등장한다");
		Assert.IsFalse(first.Primary.Members.Exists(m => m.UnitType == "사제"), "이 단계에는 치료 역할을 배정하지 않는다(2-1)");
		Assert.AreEqual(PartyConcept.Vagrant, first.Primary.Concept);
		Assert.IsTrue(first.Primary.IsTutorial);

		int[] sizes = { 1, 2, 4, 5, 5 };
		string[] leaders = { null, "지방 호송병", "나무 방패잡이", "도끼잡이 두목", "꼬마 영주" };
		for (int wave = 0; wave < 5; wave++)
		{
			var party = PartyPlanner.BuildTutorialPlan(wave, Context(), out _).Primary;
			Assert.AreEqual(sizes[wave], party.MemberTotal, $"{wave + 1}차 인원");
			Assert.AreEqual(leaders[wave], party.LeaderUnitType, $"{wave + 1}차 리더");
		}
	}

	[Test]
	public void Tutorial_FirstFormalPartiesStartWithALeaderWhoseBaseLeadershipIsTenToNineteen()
	{
		foreach (int wave in new[] { 2, 3 })
		{
			var party = PartyPlanner.BuildTutorialPlan(wave, Context(), out _).Primary;
			Assert.IsFalse(party.IsIndependent, "첫 정식 파티부터는 초기 리더를 포함해 편성한다");
			Assert.AreEqual(10f, party.InitialLeaderMinLeadership);
			Assert.AreEqual(19f, party.InitialLeaderMaxLeadership);
		}
		Assert.AreEqual(PartyConcept.Adventurer, PartyPlanner.BuildTutorialPlan(2, Context(), out _).Primary.Concept);
		var rogue = PartyPlanner.BuildTutorialPlan(3, Context(), out _).Primary;
		Assert.AreEqual(PartyConcept.Rogue, rogue.Concept);
		Assert.GreaterOrEqual(rogue.MemberTotal, 4);
		Assert.LessOrEqual(rogue.MemberTotal, 6, "초기 도적 파티 4~6명");
	}

	[Test]
	public void Tutorial_FifthWaveEndsTheTutorial_OccupyComesFromTheRegularEngine()
	{
		// 1층 방별설계 5장: 점령 파티는 튜토리얼 회차가 아니라 코어 잔해 반출 뒤 3번째 정규 침공부터(FloorOneWaves) — 편성표에 점령 회차가 없다.
		int last = PartyCompositionTable.Tutorial.Count - 1;
		Assert.IsTrue(PartyCompositionTable.Tutorial[last].EndsTutorial);
		Assert.IsFalse(PartyCompositionTable.Tutorial[last].RequiresActivatedCore);

		var fifth = PartyPlanner.BuildTutorialPlan(last, Context(coreActivated: false), out bool advance);
		Assert.IsTrue(advance);
		Assert.AreNotEqual(PartyType.Occupy, fifth.Primary.Mission);

		Assert.IsNull(PartyPlanner.BuildTutorialPlan(last + 1, Context(), out _), "표를 다 쓰면 튜토리얼이 끝났다 — 첫 정규 침공부터 위험도표");
	}

	// ── 정규 침공 편성(2-5~2-8, 3장) ───────────────────────────────────

	[Test]
	public void RegularPlan_EveryPartyIsBuildableFromTheTable_AcrossManySeeds()
	{
		var classes = PartyCompositionTable.Classes;
		var history = new ConceptHistory();
		for (int seed = 0; seed < 300; seed++)
		{
			var plan = PartyPlanner.BuildRegularPlan(Context(coreActivated: true, occupyDestinations: 1), history, null, Seeded(seed));
			Assert.IsNotNull(plan, "seed " + seed);
			Assert.GreaterOrEqual(plan.Parties.Count, 1);
			Assert.LessOrEqual(plan.Parties.Count, PartyCompositionTable.Regular.MaxParties);

			foreach (var party in plan.Parties)
			{
				Assert.AreEqual(party.TargetSize, party.MemberTotal, "인원 합계 = 계획 규모");
				Assert.GreaterOrEqual(party.MemberTotal, 2, "일반 원정은 리더 포함 최소 2명");
				int healers = 0;
				foreach (var m in party.Members)
				{
					Assert.IsTrue(UnitExistsInClasses(classes, m.UnitType), m.UnitType);
					if (IsPrimaryHealer(classes, m.UnitType)) healers += m.Count;
				}
				Assert.LessOrEqual(healers, PartyShapeMath.HealerCap(party.MemberTotal), "힐러 상한(총인원 ÷ 3)");
				Assert.IsFalse(party.IsIndependent);
			}
		}
	}

	static bool UnitExistsInClasses(IReadOnlyDictionary<string, ClassDef> classes, string unitType)
	{
		foreach (var c in classes.Values) foreach (var u in c.Units) if (u.UnitType == unitType) return true;
		return false;
	}

	static bool IsPrimaryHealer(IReadOnlyDictionary<string, ClassDef> classes, string unitType)
	{
		foreach (var c in classes.Values) foreach (var u in c.Units) if (u.UnitType == unitType && u.HealerPrimary) return true;
		return false;
	}

	[Test]
	public void RegularPlan_NewOccupyPartyHasPriority_OnlyAfterTheCoreIsActivated()
	{
		for (int seed = 0; seed < 100; seed++)
		{
			var with = PartyPlanner.BuildRegularPlan(Context(coreActivated: true, occupyDestinations: 1), new ConceptHistory(), null, Seeded(seed));
			Assert.IsTrue(with.Parties.Exists(p => p.Mission == PartyType.Occupy), "새 점령이 필요하면 우선 배정한다(seed " + seed + ")");

			var without = PartyPlanner.BuildRegularPlan(Context(coreActivated: false, occupyDestinations: 1), new ConceptHistory(), null, Seeded(seed));
			Assert.IsFalse(without.Parties.Exists(p => p.Mission == PartyType.Occupy), "코어 활성화 전에는 점령 파티가 나오지 않는다");
		}
	}

	[Test]
	public void RegularPlan_ForcedMission_IsOnePartyWithThatMission()
	{
		var plan = PartyPlanner.BuildRegularPlan(Context(), new ConceptHistory(), PartyType.Recover, Seeded(1));
		Assert.AreEqual(1, plan.Parties.Count);
		Assert.AreEqual(PartyType.Recover, plan.Primary.Mission);
		Assert.AreEqual(PartyType.Recover, plan.Primary.Mission);
	}

	[Test]
	public void RegularPlan_ExploreQuota_FixesRoomRequirementFromTheContext()
	{
		var ctx = Context();
		ctx.UnfinishedNormalRooms = 5;
		var plan = PartyPlanner.BuildRegularPlan(ctx, new ConceptHistory(), PartyType.Explore, Seeded(2));
		Assert.AreEqual(2, plan.Primary.Quota.Rooms, "B(상한 1) + E(1) — 자리표시자 기본값");
		Assert.AreEqual(40, plan.Primary.Quota.Tiles);
	}

	[Test]
	public void RegularPlan_EmptyTable_ReturnsNull_SoTheCallerFallsBackToTheManualWave()
	{
		PartyCompositionTable.LoadFromJson("{}");
		Assert.IsNull(PartyPlanner.BuildRegularPlan(Context(), new ConceptHistory(), null, Seeded(3)));
		Assert.IsNull(PartyPlanner.BuildTutorialPlan(0, Context(), out _));
	}

	[Test]
	public void RegularPlan_DoesNotMutateTheRealConceptHistory_UntilTheDepartureIsRecorded()
	{
		var history = new ConceptHistory();
		PartyPlanner.BuildRegularPlan(Context(), history, null, Seeded(4));
		Assert.IsFalse(history.Last.HasValue, "출발 기록은 실제로 출발한 파티만 남긴다(2-6-1 ⑥)");
	}

	// ── 외부 충원(4-2~4-4) ─────────────────────────────────────────────

	[Test]
	public void RegularPlan_ExternalReinforcement_RespectsTheTwentyPercentLimit_AndFillsTheFrontFirst()
	{
		for (int seed = 0; seed < 50; seed++)
		{
			// 계획이 거점 상태(도착 예정 인구·확보 개체 수)를 갱신하므로 시드마다 새로 만든다.
			var ctx = Context(coreActivated: true);
			ctx.ExternalReinforcementDue = true;
			ctx.GarrisonConcept = PartyConcept.Adventurer;
			var front = new GarrisonSlot { Id = 0, IsFront = true, Capacity = 10, Belonging = 4 };
			front.TargetByClass["전사"] = 5; front.HaveByClass["전사"] = 2;
			front.TargetByClass["궁수"] = 3; front.HaveByClass["궁수"] = 1;
			front.TargetByClass["힐러"] = 2; front.HaveByClass["힐러"] = 1;
			ctx.FrontGarrisons.Add(front);
			ctx.GarrisonRooms[0] = (1, 7);

			var plan = PartyPlanner.BuildRegularPlan(ctx, new ConceptHistory(), null, Seeded(seed));
			int pop = 0;
			foreach (var party in plan.Parties)
				foreach (var r in party.Reinforcements) { pop += r.Population; Assert.AreEqual(7, r.GarrisonRoomId); Assert.AreEqual(1, r.GarrisonFloor); Assert.IsFalse(string.IsNullOrEmpty(r.UnitType)); }
			Assert.GreaterOrEqual(pop, 1, "부족분이 있으면 최소 1인구");
			Assert.LessOrEqual(pop, 2, "같은 컨셉 거점 정원 10의 20% = 2인구 한도(사례 8)");
		}
	}

	[Test]
	public void RegularPlan_NoReinforcementOutsideTheCycle()
	{
		var ctx = Context(coreActivated: true);
		ctx.ExternalReinforcementDue = false;
		ctx.FrontGarrisons.Add(new GarrisonSlot { Id = 0, IsFront = true, Capacity = 10, Belonging = 2 });
		var plan = PartyPlanner.BuildRegularPlan(ctx, new ConceptHistory(), null, Seeded(5));
		foreach (var party in plan.Parties) Assert.AreEqual(0, party.ReinforcementCount);
	}

	// ── 이전 웨이브 생존자 합류가 여러 파티에 걸칠 때 ──────────────────

	[Test]
	public void DistributeSurvivors_FillsTheFirstPartyWithAMatchingSlotFirst_AndKeepsTheRest()
	{
		var a = new PartyPlan(); a.Members.Add(new UnitCount("전사", 1)); a.Members.Add(new UnitCount("마법사", 1));
		var b = new PartyPlan(); b.Members.Add(new UnitCount("전사", 2));
		var split = PartyCompositionMath.DistributeSurvivors(new[] { a, b }, new[] { "전사", "전사", "마법사" });

		Assert.AreEqual(0, split.Surplus);
		Assert.AreEqual(2, split.SurvivorsByParty[0].Count, "첫 파티가 전사 1·마법사 1을 채운다");
		Assert.AreEqual(1, split.SurvivorsByParty[1].Count, "남은 전사는 둘째 파티의 전사 슬롯으로");
		int total = split.SurvivorsByParty[0].Count + split.SurvivorsByParty[1].Count;
		Assert.AreEqual(3, total, "생존자는 한 명도 버리지 않는다");
		Assert.AreEqual(1, PartyCompositionMath.Total(split.Spawn[0]) + PartyCompositionMath.Total(split.Spawn[1]), "계획 규모 4 − 생존자 3 = 신규 1");
	}

	// ── 표 로드 ────────────────────────────────────────────────────────

	[Test]
	public void Table_LoadsShippedJson_WithDisabledFutureConcepts()
	{
		Assert.IsTrue(PartyCompositionTable.FindConcept(PartyConcept.Adventurer).Enabled);
		Assert.IsTrue(PartyCompositionTable.FindConcept(PartyConcept.Rogue).Enabled);
		Assert.IsFalse(PartyCompositionTable.FindConcept(PartyConcept.Mercenary).Enabled, "용병·군대·용사는 콘텐츠가 정해질 때까지 꺼 둔다");
		Assert.IsFalse(PartyCompositionTable.FindConcept(PartyConcept.Army).Enabled);
		Assert.AreEqual(4, PartyCompositionTable.Classes.Count);
		Assert.IsTrue(PartyCompositionTable.Classes["힐러"].Units.Exists(u => u.UnitType == "사제" && u.HealerPrimary));
		Assert.AreEqual(8, PartyCompositionTable.Regular.MaxParties);
		Assert.IsFalse(PartyCompositionTable.Regular.BossEnabled, "보스 임무 절차는 후속 콘텐츠라 기본 꺼짐");
	}

	[Test]
	public void Table_UnknownEnumNamesAreSkipped()
	{
		PartyCompositionTable.LoadFromJson(@"{ ""concepts"": [ { ""concept"": ""Nonsense"", ""enabled"": true } ], ""tutorial"": [ { ""parties"": [ { ""concept"": ""Nonsense"", ""members"": [ { ""unitType"": ""전사"", ""count"": 1 } ] } ] } ] }");
		Assert.AreEqual(0, PartyCompositionTable.Concepts.Count);
		Assert.AreEqual(1, PartyCompositionTable.Tutorial.Count);
		Assert.AreEqual(0, PartyCompositionTable.Tutorial[0].Parties.Count);
	}
}
#endif
