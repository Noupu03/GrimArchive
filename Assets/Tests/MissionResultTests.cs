#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using GrimArchive.Wave;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 파티 임무 – 달성 결과(설계명세서 v0.1) — 8장 검증 사례. 수치는 party_composition.json의 missionResults(문서 값).
// ========================================================================

public class MissionResultTests
{
	int _killOrder;

	[SetUp]
	public void Reload() => PartyCompositionTable.ResetForTests();

	[TearDown]
	public void Reset() => PartyCompositionTable.ResetForTests();

	static MissionTicket Ticket(string id, MissionKind kind, int target, string species = null)
		=> new MissionTicket { Id = id, Kind = kind, Target = target, TargetSpecies = species, PartyName = id };

	static MissionRecordBook Tiles(MissionTicket t, int count, int from = 0)
	{
		var book = new MissionRecordBook();
		for (int i = 0; i < count; i++) book.NoteTile(t, new Vector3Int(from + i, 0, 1));
		return book;
	}

	void Kill(MissionRecordBook book, MissionTicket t, string species, int count)
	{
		for (int i = 0; i < count; i++)
		{
			_killOrder++;
			book.NoteKill(t, new KillFact("victim" + _killOrder, species, _killOrder));
		}
	}

	static CarriedItem Salvage(string id, string facility = "Research") => new CarriedItem { Id = id, Kind = CarriedKind.FacilityLoot, Units = 1, SourceKey = facility };

	static List<MissionSuccess> ExportSalvage(MissionLedger ledger, MissionTicket t, int count, string prefix)
	{
		var successes = new List<MissionSuccess>();
		for (int i = 0; i < count; i++)
		{
			var r = ledger.Export(Salvage(prefix + i), t);
			if (r.Success != null) successes.Add(r.Success);
		}
		return successes;
	}

	[TestCase(MissionKind.Explore, 0, 60)]
	[TestCase(MissionKind.Explore, 1, 70)]
	[TestCase(MissionKind.Explore, 2, 80)]
	[TestCase(MissionKind.Explore, 9, 80)] // 네 번째 단계부터는 미정 — 마지막 값 유지
	[TestCase(MissionKind.MopUpFixed, 0, 5)]
	[TestCase(MissionKind.MopUpFixed, 2, 7)]
	[TestCase(MissionKind.MopUpSpecific, 0, 3)]
	[TestCase(MissionKind.MopUpSpecific, 2, 5)]
	[TestCase(MissionKind.Recover, 0, 5)]
	[TestCase(MissionKind.Recover, 2, 7)]
	public void Targets_FollowTheStageTable(MissionKind kind, int stage, int expected)
		=> Assert.AreEqual(expected, MissionRules.TargetFor(kind, stage));

	// 사례 1
	[Test]
	public void Case01_TwoExploreMissions_EachSucceedOnce()
	{
		var ledger = new MissionLedger();
		var a = Ticket("a", MissionKind.Explore, 60);
		var b = Ticket("b", MissionKind.Explore, 60);
		var bookA = Tiles(a, 60); // 두 파티가 같은 좌표를 각각 본다
		var bookB = Tiles(b, 60);

		Assert.AreEqual(1, ledger.Report(bookA).Count);
		Assert.AreEqual(1, ledger.Report(bookB).Count);
		Assert.AreEqual(0, ledger.Report(bookA).Count, "재보고는 추가분이 없다");
		Assert.AreEqual(2, ledger.Stage(MissionTrack.Explore));
		Assert.AreEqual(80, MissionRules.TargetFor(MissionKind.Explore, ledger.Stage(MissionTrack.Explore)));
		Assert.AreEqual(260f, ledger.FacilityUnderstandingCap);
		Assert.AreEqual(1f, ledger.ExploreBonus(ExploreRewardKind.Vision), "확정된 보상은 첫 단계의 시야 +1뿐이다");
	}

	[Test]
	public void PartialReports_OfOneMission_AreMergedByDistinctTiles()
	{
		var ledger = new MissionLedger();
		var t = Ticket("a", MissionKind.Explore, 60);
		Assert.AreEqual(0, ledger.Report(Tiles(t, 40)).Count);
		Assert.AreEqual(0, ledger.Report(Tiles(t, 40, 10)).Count, "겹치는 타일은 한 번 — 합 50");
		Assert.AreEqual(1, ledger.Report(Tiles(t, 40, 20)).Count, "합 60");
	}

	// 사례 3 — 보고 순서를 바꿔도 같다
	[TestCase(false)]
	[TestCase(true)]
	public void Case03_GeneralAndSpecificSweep_ShareOneStage(bool specificFirst)
	{
		var ledger = new MissionLedger();
		var general = Ticket("g", MissionKind.MopUpFixed, 5);
		var specific = Ticket("s", MissionKind.MopUpSpecific, 3, "C");
		var bookG = new MissionRecordBook();
		Kill(bookG, general, "A", 3);
		Kill(bookG, general, "B", 2);
		var bookS = new MissionRecordBook();
		Kill(bookS, specific, "C", 3);

		var results = new List<MissionSuccess>();
		results.AddRange(ledger.Report(specificFirst ? bookS : bookG));
		results.AddRange(ledger.Report(specificFirst ? bookG : bookS));

		Assert.AreEqual(2, results.Count);
		Assert.AreEqual(2, ledger.Stage(MissionTrack.MopUp));
		Assert.AreEqual(7, MissionRules.TargetFor(MissionKind.MopUpFixed, ledger.Stage(MissionTrack.MopUp)));
		Assert.AreEqual(5, MissionRules.TargetFor(MissionKind.MopUpSpecific, ledger.Stage(MissionTrack.MopUp)));
		var bonus = new Dictionary<string, float>();
		foreach (var r in results) foreach (var kv in r.BonusUnderstanding) bonus[kv.Key] = kv.Value;
		Assert.AreEqual(3f, bonus["A"], 0.001f);
		Assert.AreEqual(2f, bonus["B"], 0.001f);
		Assert.AreEqual(5f, bonus["C"], 0.001f);
	}

	// 사례 4
	[Test]
	public void Case04_SpecificSweep_MetByOffTargetKills_GivesBonusToDesignatedSpecies()
	{
		var ledger = new MissionLedger();
		var t = Ticket("s", MissionKind.MopUpSpecific, 3, "C");
		var book = new MissionRecordBook();
		Kill(book, t, "D", 5);
		Assert.AreEqual(0, ledger.Report(book).Count, "비지정종 5마리 = 2.5");
		Kill(book, t, "D", 1);
		var success = ledger.Report(book);
		Assert.AreEqual(1, success.Count, "6 × 0.5 = 3");
		Assert.AreEqual(1, success[0].BonusUnderstanding.Count);
		Assert.AreEqual(5f, success[0].BonusUnderstanding["C"], 0.001f);
	}

	[Test]
	public void KillsAfterTheTarget_DoNotChangeTheBonusSplit()
	{
		var ledger = new MissionLedger();
		var t = Ticket("g", MissionKind.MopUpFixed, 5);
		var book = new MissionRecordBook();
		Kill(book, t, "A", 5);
		Kill(book, t, "B", 5);
		var success = ledger.Report(book);
		Assert.AreEqual(5f, success[0].BonusUnderstanding["A"], 0.001f);
		Assert.IsFalse(success[0].BonusUnderstanding.ContainsKey("B"));
	}

	// 사례 5
	[TestCase(5, 5, 2, 7, 10)]
	[TestCase(5, 4, 1, 6, 9)]
	[TestCase(3, 2, 0, 5, 5)]
	public void Case05_TwoRecoverMissions(int first, int second, int successes, int nextTarget, int cumulative)
	{
		var ledger = new MissionLedger();
		ExportSalvage(ledger, Ticket("a", MissionKind.Recover, 5), first, "a");
		ExportSalvage(ledger, Ticket("b", MissionKind.Recover, 5), second, "b");
		Assert.AreEqual(successes, ledger.Stage(MissionTrack.Recover));
		Assert.AreEqual(nextTarget, MissionRules.TargetFor(MissionKind.Recover, ledger.Stage(MissionTrack.Recover)));
		Assert.AreEqual(cumulative, ledger.CumulativeExports);
	}

	// 사례 6 — 미달성 수량은 다음 출정에 보태지 않지만 누적 반출량은 이어진다
	[Test]
	public void Case06_UnfinishedAmounts_DoNotCarryOver()
	{
		var ledger = new MissionLedger();
		Assert.AreEqual(0, ExportSalvage(ledger, Ticket("wave1", MissionKind.Recover, 5), 3, "x").Count);
		Assert.AreEqual(0, ExportSalvage(ledger, Ticket("wave2", MissionKind.Recover, 5), 2, "y").Count);
		Assert.AreEqual(5, ledger.CumulativeExports);
	}

	// 사례 7
	[Test]
	public void Case07_ReceivedRecord_CanBeReportedBySomeoneElse()
	{
		var t = Ticket("a", MissionKind.Explore, 60);
		var finder = Tiles(t, 60);
		var receiver = new MissionRecordBook();
		var ledger = new MissionLedger();
		Assert.AreEqual(0, ledger.Report(receiver).Count, "전달 전에는 보고할 것이 없다");
		Assert.IsTrue(receiver.MergeFrom(finder));
		Assert.IsFalse(receiver.MergeFrom(finder), "같은 기록은 다시 늘지 않는다");
		Assert.AreEqual(1, ledger.Report(receiver).Count);
		Assert.AreEqual(0, ledger.Report(finder).Count, "두 번째 대원의 보고로 단계가 다시 오르지 않는다");
	}

	// 사례 8
	[Test]
	public void Case08_ItemCountsForTheCarryingParty_AndOnlyOnce()
	{
		var ledger = new MissionLedger();
		var a = Ticket("a", MissionKind.Recover, 1);
		var b = Ticket("b", MissionKind.Recover, 1);
		var item = Salvage("shared");
		var result = ledger.Export(item, b);
		Assert.AreSame(b, result.Success.Ticket);
		Assert.IsFalse(ledger.Export(item, a).Accepted, "같은 실물의 반출은 한 번");
		Assert.AreEqual(0, ledger.ExportCountOf("a"));
		Assert.AreEqual(1, ledger.CumulativeExports);
	}

	// 사례 10 — 3×3 시체의 몫
	[Test]
	public void Case10_CorpsePortions_GiveHalfThenFullUnderstanding()
	{
		var ledger = new MissionLedger();
		float understanding = 0f;
		for (int i = 0; i < 3; i++)
			understanding += ledger.Export(new CarriedItem { Id = "c#" + i, CorpseId = "c", Kind = CarriedKind.MonsterCorpse, SourceKey = "ogre", PortionCount = 9 }, null).SpeciesUnderstanding;
		Assert.AreEqual(0.5f, understanding, 0.001f);
		Assert.AreEqual(3, ledger.CumulativeExports);
		for (int i = 3; i < 9; i++)
			understanding += ledger.Export(new CarriedItem { Id = "c#" + i, CorpseId = "c", Kind = CarriedKind.MonsterCorpse, SourceKey = "ogre", PortionCount = 9 }, null).SpeciesUnderstanding;
		Assert.AreEqual(1f, understanding, 0.001f);
		Assert.AreEqual(9, ledger.CumulativeExports);
	}

	// 사례 11 — 인류 시체는 임무 수량에만
	[Test]
	public void HumanCorpses_CountForTheMission_ButNotForCumulativeExports()
	{
		var ledger = new MissionLedger();
		var t = Ticket("a", MissionKind.Recover, 5);
		for (int i = 0; i < 5; i++) ledger.Export(new CarriedItem { Id = "h" + i, Kind = CarriedKind.HumanCorpse }, t);
		Assert.AreEqual(1, ledger.Stage(MissionTrack.Recover));
		Assert.AreEqual(0, ledger.CumulativeExports);
	}

	// 사례 13
	[Test]
	public void Case13_UpperUnitEligibility_OpensAtTenExports()
	{
		var ledger = new MissionLedger();
		var first = new UpperUnitDef { baseUnit = "a", upperUnit = "b" };
		ExportSalvage(ledger, null, 9, "x");
		Assert.IsFalse(ledger.IsUpperUnitUnlocked(first));
		ExportSalvage(ledger, null, 1, "y");
		Assert.IsTrue(ledger.IsUpperUnitUnlocked(first));
		Assert.IsFalse(ledger.IsUpperUnitUnlocked(new UpperUnitDef { requiredExports = 20 }));
	}

	[Test]
	public void FacilityUnderstanding_IsCappedByTheTotalLimit()
	{
		var ledger = new MissionLedger();
		string[] facilities = { "Research", "LifeEnergy", "UnitProduction" };
		for (int i = 0; i < 30; i++) ledger.Export(Salvage("f" + i, facilities[i % 3]), null);
		Assert.AreEqual(240f, ledger.NonCombatFacilityUnderstandingTotal(), 0.001f);

		var t = Ticket("a", MissionKind.Explore, 60);
		ledger.Report(Tiles(t, 60));
		ledger.Export(Salvage("after", "Research"), null);
		Assert.AreEqual(250f, ledger.NonCombatFacilityUnderstandingTotal(), 0.001f, "탐색 성공으로 한도 +10");
	}

	// ── 파티 수량(유닛 연결) ──

	static Human NewHuman(string name)
	{
		var h = ScriptableObject.CreateInstance<Human>();
		h.name = name;
		h.currentFloor = 1;
		h.maxHp = h.hp = 100f;
		return h;
	}

	static Party MissionParty(PartyType type, MissionKind kind, int target, string name, params Human[] members)
	{
		var p = new Party(name, name) { Type = type };
		foreach (var m in members) { p.Members.Add(m); m.party = p; }
		p.Leader = members[0];
		p.SetQuota(PartyMissionQuota.Create(type, MissionQuotaMath.ForMission(type, target, 0, target, target)));
		p.Quota.Ticket = Ticket("Mission_" + name, kind, target);
		return p;
	}

	// 사례 2
	[Test]
	public void Case02_Kill_BelongsOnlyToTheLastHitParty()
	{
		var a = NewHuman("a");
		var b = NewHuman("b");
		var partyA = MissionParty(PartyType.MopUp, MissionKind.MopUpFixed, 5, "A", a);
		var partyB = MissionParty(PartyType.MopUp, MissionKind.MopUpFixed, 5, "B", b);
		var victim = ScriptableObject.CreateInstance<Monster>();

		MissionSystem.OnMonsterKilled(victim, b, "corpse1", "slime");
		MissionSystem.OnMonsterKilled(victim, b, "corpse1", "slime");

		Assert.AreEqual(0f, partyA.MissionKillCount);
		Assert.AreEqual(1f, partyB.MissionKillCount, "같은 개체는 한 번");
		Assert.IsTrue(b.missionRecords.TryGet("Mission_B", out var record));
		Assert.AreEqual(1, record.Kills.Count);
		Assert.IsTrue(a.missionRecords.IsEmpty);
	}

	[Test]
	public void Tile_AlreadyKnownBeforeSeeing_IsNotExplored()
	{
		var h = NewHuman("a");
		var party = MissionParty(PartyType.Explore, MissionKind.Explore, 60, "A", h);
		MissionSystem.OnTileSeen(h, new Vector3Int(1, 1, 1), true);
		MissionSystem.OnTileSeen(h, new Vector3Int(2, 1, 1), false);
		MissionSystem.OnTileSeen(h, new Vector3Int(2, 1, 1), false);
		Assert.AreEqual(1, party.Quota.TilesRevealed);
		Assert.IsTrue(h.missionRecords.TryGet("Mission_A", out var record));
		Assert.AreEqual(1, record.Tiles.Count);
	}

	[Test]
	public void RecoverFieldCount_FollowsWhatIsCarried()
	{
		var h = NewHuman("a");
		var party = MissionParty(PartyType.Recover, MissionKind.Recover, 2, "A", h);
		for (int i = 0; i < 2; i++) MissionSystem.OnItemPicked(h, new InteractableObject("loot" + i, new Vector3Int(i, 0, 1), 10f));
		Assert.AreEqual(2, h.carriedUnits);
		Assert.IsTrue(party.IsMissionGoalAchieved);

		MissionSystem.OnCarrierDied(h);
		Assert.AreEqual(0, h.carriedUnits);
		Assert.IsFalse(party.IsMissionGoalAchieved, "반출 전에 잃으면 현장 달성이 풀린다");
	}

	[Test]
	public void FullLoad_LetsTheRecoverPartyReturn_OnlyWhenEveryoneIsFull()
	{
		var a = NewHuman("a");
		var b = NewHuman("b");
		var party = MissionParty(PartyType.Recover, MissionKind.Recover, 7, "A", a, b);
		a.carriedUnits = CarryMath.CapacityUnits;
		Assert.IsFalse(MissionSystem.ShouldReturnWithFullLoad(party));
		b.carriedUnits = CarryMath.CapacityUnits;
		Assert.IsTrue(MissionSystem.ShouldReturnWithFullLoad(party));
	}

	// ── 운반 규칙(6장) ──

	[TestCase(1, 1, 1, 3)]
	[TestCase(2, 1, 2, 3)]
	[TestCase(2, 2, 4, 6)]
	[TestCase(3, 3, 9, 9)]
	public void SizeTable_PortionsAndMonsterCapacity(int w, int h, int portions, int capacity)
	{
		Assert.AreEqual(portions, CarryMath.PortionCount(new Vector2Int(w, h)));
		Assert.AreEqual(capacity, CarryMath.MonsterCapacityUnits(new Vector2Int(w, h)));
	}

	static InteractableObject MonsterCorpse(string id, int size, Vector3Int pos)
	{
		var obj = new InteractableObject(id, pos, 80f, 0f, new List<string> { "Object/Passable/Corpse", "Monster" });
		obj.CorpseEconomyData = new CorpseRecord
		{
			CorpseId = id, SpeciesKey = "ogre", OriginFaction = CorpseOriginFaction.WildMonster,
			Footprint = new Vector2Int(size, size), ConfiguredRefineLifeReward = 90.0,
		};
		return obj;
	}

	static InteractableObject FacilitySalvage(string id, Vector3Int pos)
	{
		var obj = new InteractableObject(id, pos, 120f);
		obj.FacilityLootKey = "Research";
		return obj;
	}

	// 사례 10
	[Test]
	public void Case10_EachHumanTakesOnePortion_AndTheRestStaysForRefining()
	{
		var corpse = MonsterCorpse("big", 3, new Vector3Int(1, 1, 1));
		var takers = new[] { NewHuman("a"), NewHuman("b"), NewHuman("c") };
		foreach (var h in takers)
		{
			Assert.IsTrue(CarrySystem.CanTakeSomething(h, corpse));
			Assert.IsFalse(CarrySystem.PickUp(h, corpse), "몫을 떼면 시체는 남는다");
			Assert.AreEqual(3, h.carriedUnits, "한 몫이 두 손을 채운다");
			Assert.IsFalse(CarrySystem.CanTakeSomething(h, corpse));
		}
		Assert.AreEqual(6, corpse.CorpseEconomyData.Portions);
		Assert.AreEqual(60.0, CorpseRefineMath.CalculateReward(corpse.CorpseEconomyData).LifeEnergy, 0.001, "남은 6/9만 정제된다");

		var ledger = new MissionLedger();
		float understanding = 0f;
		foreach (var h in takers) understanding += ledger.Export(h.carriedItems[0], null).SpeciesUnderstanding;
		Assert.AreEqual(0.5f, understanding, 0.001f);
		Assert.AreEqual(3, ledger.CumulativeExports);
	}

	[Test]
	public void LastPortion_TakesTheWholeObject_AndAllItemIdsDiffer()
	{
		var corpse = MonsterCorpse("mid", 2, new Vector3Int(1, 1, 1));
		var ids = new HashSet<string>();
		for (int i = 0; i < 4; i++)
		{
			var h = NewHuman("h" + i);
			Assert.AreEqual(i == 3, CarrySystem.PickUp(h, corpse));
			ids.Add(h.carriedItems[0].Id);
			Assert.AreEqual("mid", h.carriedItems[0].CorpseId);
			Assert.AreEqual(4, h.carriedItems[0].PortionCount);
		}
		Assert.AreEqual(4, ids.Count);
		Assert.IsTrue(corpse.IsCollected);
	}

	[Test]
	public void CarrierDeath_LeavesGoodsInTheCorpse_ForOthersToTakeOut()
	{
		var carrier = NewHuman("carrier");
		CarrySystem.PickUp(carrier, FacilitySalvage("s1", new Vector3Int(1, 0, 1)));
		CarrySystem.PickUp(carrier, FacilitySalvage("s2", new Vector3Int(2, 0, 1)));
		var body = new InteractableObject("body", new Vector3Int(3, 0, 1), 80f, 0f, new List<string> { "Object/Passable/Corpse", "Human" });

		CarrySystem.OnHumanDied(carrier, body);
		Assert.AreEqual(0, carrier.carriedUnits);
		Assert.AreEqual(2, body.ContainedItems.Count);

		var other = NewHuman("other");
		other.carriedUnits = 2;
		Assert.IsTrue(CarrySystem.CanTakeSomething(other, body), "시체는 못 들어도 안의 물품 하나는 꺼낼 수 있다");
		Assert.IsFalse(CarrySystem.PickUp(other, body));
		Assert.AreEqual("s1", other.carriedItems[0].Id, "같은 실물");
		Assert.AreEqual(1, body.ContainedItems.Count);
		Assert.IsFalse(body.IsCollected);
	}

	static GameSession FieldSession()
	{
		var session = new GameSession();
		var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
		typeof(GameSession).GetField("_objectSpawner", flags).SetValue(session, new ObjectSpawner());
		typeof(GameSession).GetField("_unitRegistry", flags).SetValue(session, new UnitRegistry());
		return session;
	}

	static Human FieldHuman(GameSession session, Vector2Int pos)
	{
		var h = NewHuman("field" + pos);
		h.unitType = new Knight { footprint = new Vector2(1, 1) };
		h.position = pos;
		typeof(Unit).GetField("_gameSession", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(h, session);
		session.unitGrid[new Vector3Int(pos.x, pos.y, 1)] = h;
		return h;
	}

	// 사례 11 — 도주하면 놓는다 / 시설 회수물 칸은 막힌다
	[Test]
	public void Flee_DropsEverything_AndSalvageBlocksItsTile()
	{
		var session = FieldSession();
		var h = FieldHuman(session, new Vector2Int(5, 5));
		var salvage = FacilitySalvage("s1", new Vector3Int(9, 9, 1));
		CarrySystem.Place(session, salvage);
		Assert.IsTrue(session.IsBlockedBySalvage(salvage.Position));
		int version = session.DoorStateVersion;
		Assert.IsTrue(CarrySystem.PickUp(h, salvage));
		Assert.IsFalse(session.IsBlockedBySalvage(salvage.Position));
		Assert.Greater(session.DoorStateVersion, version, "길 판정 메모가 다시 계산된다");

		CarrySystem.OnFleeConfirmed(h);
		Assert.AreEqual(0, h.carriedUnits);
		Assert.AreEqual(1, session.objectGrid.Count);
		foreach (var kv in session.objectGrid)
		{
			Assert.AreEqual(1, Mathf.Max(Mathf.Abs(kv.Key.x - 5), Mathf.Abs(kv.Key.y - 5)), "빈 인접 바닥");
			Assert.AreEqual("s1", kv.Value.ItemId);
			Assert.AreNotEqual("s1", kv.Value.Id, "수거된 것으로 기억한 번호를 다시 쓰지 않는다");
			Assert.IsTrue(session.IsBlockedBySalvage(kv.Key));
		}
	}

	[Test]
	public void PiledObjects_SurviveWhenTheTopOneIsTaken()
	{
		var session = FieldSession();
		var tile = new Vector3Int(3, 3, 1);
		var first = MonsterCorpse("c1", 1, tile);
		CarrySystem.Place(session, first);
		CarrySystem.Place(session, FacilitySalvage("s1", tile));
		Assert.IsTrue(session.IsBlockedBySalvage(tile), "겹쳐 놓인 회수물도 막는다");

		CarrySystem.Remove(session, first);
		Assert.AreEqual("s1", session.objectGrid[tile].Id);
		Assert.IsTrue(session.IsBlockedBySalvage(tile));
	}

	[Test]
	public void DropTile_IsUnavailable_WhenEveryNeighbourIsTaken()
	{
		var session = FieldSession();
		var origin = new Vector2Int(5, 5);
		Assert.IsTrue(CarrySystem.TryFindDropTile(session, origin, Vector2Int.one, 1, out _));
		int n = 0;
		for (int dx = -1; dx <= 1; dx++)
			for (int dy = -1; dy <= 1; dy++)
				if (dx != 0 || dy != 0) CarrySystem.Place(session, MonsterCorpse("w" + n++, 1, new Vector3Int(5 + dx, 5 + dy, 1)));
		Assert.IsFalse(CarrySystem.TryFindDropTile(session, origin, Vector2Int.one, 1, out var tile));
		Assert.AreEqual(new Vector3Int(5, 5, 1), tile);
	}

	// 사례 12 — 능력치 40% 감소와 원상 복구
	[Test]
	public void Case12_Burden_CutsAttackDefenseAndSpeedBy40Percent()
	{
		var h = NewHuman("a");
		h.unitType = new Knight { footprint = new Vector2(1, 1) };
		h.CombatStat.physicalAttack = 50f;
		h.CombatStat.physicalDefense = 20f;
		h.BaseStat.walkSpeed = 10f;

		CarrySystem.SetBurden(h, true);
		CarrySystem.SetBurden(h, true); // 거듭 걸어도 중첩되지 않는다
		Assert.AreEqual(30f, h.CombatStat.physicalAttack, 0.001f);
		Assert.AreEqual(12f, h.CombatStat.physicalDefense, 0.001f);
		Assert.AreEqual(6f, h.BaseStat.walkSpeed, 0.001f);

		CarrySystem.SetBurden(h, false);
		Assert.AreEqual(50f, h.CombatStat.physicalAttack, 0.001f);
		Assert.AreEqual(20f, h.CombatStat.physicalDefense, 0.001f);
		Assert.AreEqual(10f, h.BaseStat.walkSpeed, 0.001f);
	}

	// ── 발급 ──

	static Func<float> Seeded(int seed)
	{
		var r = new System.Random(seed);
		return () => (float)r.NextDouble();
	}

	static PlannerContext PlanContext(bool shared)
	{
		var ctx = new PlannerContext
		{
			NextWaveNumber = 1, Danger = 600f, Interest = 600f, KnownNormalRooms = 4, UnfinishedNormalRooms = 3, RecoverableInterest = 50f, TotalInterest = 100f,
			MissionStages = new[] { 1, 0, 2 }, SharedGeneralMission = shared,
		};
		ctx.SpeciesDanger["slime"] = 10f;
		ctx.SpeciesDanger["orc"] = 30f;
		return ctx;
	}

	[Test]
	public void RegularPlan_RollsAMissionPerParty_WithStageTargets()
	{
		bool mixedSeen = false;
		for (int seed = 0; seed < 40; seed++)
		{
			var plan = PartyPlanner.BuildRegularPlan(PlanContext(false), new ConceptHistory(), null, Seeded(seed));
			var kinds = new HashSet<MissionKind>();
			foreach (var p in plan.Parties)
			{
				if (!MissionRules.TryGetTrack(p.Kind, out MissionTrack track)) continue;
				kinds.Add(p.Kind);
				int expected = MissionRules.TargetFor(p.Kind, new[] { 1, 0, 2 }[(int)track]);
				int actual = track == MissionTrack.Explore ? p.Quota.Tiles : track == MissionTrack.MopUp ? p.Quota.Kills : p.Quota.Recovers;
				Assert.AreEqual(expected, actual, $"{p.Kind} (seed {seed})");
				Assert.AreEqual(0, p.Quota.Rooms, "탐색 달성 수량에는 타일만 센다");
			}
			mixedSeen |= kinds.Count > 1;
		}
		Assert.IsTrue(mixedSeen, "파티마다 따로 추첨하므로 한 웨이브에 다른 임무가 섞일 수 있다");
	}

	// 사례 2 보강 — 숨통을 끊은 쪽이 아군 몬스터면, 앞서 때린 인류 파티에 처치를 세지 않는다
	[Test]
	public void FinalBlowHuman_FollowsTheLastDamageDealer_NotTheLastHumanAttacker()
	{
		var human = NewHuman("human");
		var ally = ScriptableObject.CreateInstance<Monster>();
		var victim = ScriptableObject.CreateInstance<Monster>();

		victim.lastAttacker = human; // 인류↔몬스터 교차 피격 기록
		victim.lastDamageDealer = human;
		Assert.AreSame(human, MissionSystem.FinalBlowHuman(victim));

		victim.lastDamageDealer = ally; // 그 뒤 아군 몬스터가 숨통을 끊었다
		Assert.IsNull(MissionSystem.FinalBlowHuman(victim));
		Assert.IsNull(MissionSystem.FinalBlowHuman(null));
	}

	// 문서 9-1 — 방어 건물 반출은 이해도 +1이고 비전투 시설 총량 한도를 쓰지 않는다
	[Test]
	public void DefenseFacilityExport_GivesOnePoint_AndSkipsTheNonCombatTotal()
	{
		var ledger = new MissionLedger();
		var defense = FacilitySalvage("d1", new Vector3Int(3, 3, 1));
		defense.FacilityLootKey = "Turret";
		defense.FacilityLootFromDefense = true;
		var plain = FacilitySalvage("p1", new Vector3Int(4, 4, 1));

		var defenseResult = ledger.Export(CarriedItem.From(defense), null);
		Assert.AreEqual(MissionRules.Data.defenseExportUnderstanding, defenseResult.FacilityUnderstanding);
		Assert.AreEqual(0f, ledger.NonCombatFacilityUnderstandingTotal(), "방어 건물은 총량 한도에 들어가지 않는다");

		var plainResult = ledger.Export(CarriedItem.From(plain), null);
		Assert.AreEqual(MissionRules.Data.facilityExportUnderstanding, plainResult.FacilityUnderstanding);
		Assert.AreEqual(plainResult.FacilityUnderstanding, ledger.NonCombatFacilityUnderstandingTotal());
		Assert.AreEqual(2, ledger.CumulativeExports, "방어 건물도 누적 반출량 +1");
	}

	[Test]
	public void DefenseFlag_ReachesTheCarriedItem_AndNoCurrentKindIsDefense()
	{
		var obj = FacilitySalvage("s1", new Vector3Int(2, 2, 1));
		obj.FacilityLootFromDefense = true;
		Assert.IsTrue(CarriedItem.From(obj).FromDefenseFacility);
		Assert.IsFalse(CarriedItem.From(FacilitySalvage("s2", new Vector3Int(2, 3, 1))).FromDefenseFacility);
		foreach (FacilityKind kind in Enum.GetValues(typeof(FacilityKind)))
			Assert.IsFalse(CarrySystem.IsDefenseFacility(kind), kind + ": 전투 건물 종류가 생기면 이 단정과 분류를 함께 고친다");
	}

	// 우클릭이 시체로만 가던 문제 — 시체 아래 깔린 시설 회수물을 찾을 수 있다
	[Test]
	public void FindBuriedSalvage_FindsSalvageUnderACorpse()
	{
		var session = FieldSession();
		var pos = new Vector3Int(7, 7, 1);
		var corpse = MonsterCorpse("c1", 1, pos);
		var salvage = FacilitySalvage("s1", pos);
		CarrySystem.Place(session, corpse);
		CarrySystem.Place(session, salvage);

		Assert.AreSame(corpse, session.objectGrid[pos], "먼저 놓인 시체가 대표다");
		Assert.AreSame(salvage, CarrySystem.FindBuriedSalvage(corpse));
		Assert.IsNull(CarrySystem.FindBuriedSalvage(salvage), "대표 자신은 깔린 것이 아니다");

		CarrySystem.Remove(session, corpse);
		Assert.AreSame(salvage, session.objectGrid[pos], "시체를 치우면 회수물이 대표가 된다");
		Assert.IsNull(CarrySystem.FindBuriedSalvage(salvage));
	}

	[Test]
	public void RegularPlan_SharedMode_KeepsOneGeneralMissionPerWave()
	{
		for (int seed = 0; seed < 20; seed++)
		{
			var plan = PartyPlanner.BuildRegularPlan(PlanContext(true), new ConceptHistory(), null, Seeded(seed));
			var kinds = new HashSet<MissionKind>();
			foreach (var p in plan.Parties) if (MissionRules.TryGetTrack(p.Kind, out _)) kinds.Add(p.Kind);
			Assert.LessOrEqual(kinds.Count, 1, "seed " + seed);
		}
	}
}
#endif
