#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 도감 설계명세서 v0.1(2026.12.10) — 9장 검증 사례 1~5와 §2~§7 규칙. 세션 없이 도는 순수 로직 테스트다.
// ========================================================================

public class CodexTests
{
	const string Knight = "기사형";
	const string Smite = "집중 찌르기";

	static readonly System.Func<object, bool> Alive = _ => false;

	// 한 파티와의 전투 1회 — 교전하고 skillUses번 쓴 뒤 무교전 시간이 지나 끝난다.
	static void Battle(CodexPlayerBook book, string party, CodexGrade grade, int skillUses, ref float now)
	{
		book.Engage(party, party, Knight, grade, now);
		for (int i = 0; i < skillUses; i++) book.RecordSkillUse(Knight, grade, Smite);
		now += CodexRules.BattleEndSeconds;
		book.Tick(now, Alive);
	}

	static List<CodexFact> Facts(string pageId, params string[] names)
	{
		var list = new List<CodexFact>();
		foreach (string n in names) list.Add(new CodexFact(pageId, n));
		return list;
	}

	static CodexCatalog EmptyCatalog() => new CodexCatalog(new CodexCatalogData());

	static CodexCatalog MonsterCatalog(string key)
	{
		var data = new CodexCatalogData();
		var spec = new CodexFieldSpec { kind = "Monster", key = key, name = key, order = 1 };
		spec.texts.Add(new CodexLineSpec { id = "basic", stage = 1, requires = new List<string> { "seen" }, text = "기본" });
		spec.texts.Add(new CodexLineSpec { id = "stage3", stage = 3, requires = new List<string> { "killed" }, text = "3단계" });
		data.fieldPages.Add(spec);
		return new CodexCatalog(data);
	}

	// ── 사례 1. 일반·엘리트의 공통 스킬 ──

	[Test]
	public void Case1_SharedSkillOpensOnBothGradesWhenSecondBattleEnds()
	{
		var book = new CodexPlayerBook();
		float now = 0f;
		Battle(book, "A", CodexGrade.Normal, 3, ref now);
		Assert.IsFalse(book.Data.skills[0].revealed, "3회는 아직 부족");

		book.Engage("B", "B", Knight, CodexGrade.Elite, now);
		book.RecordSkillUse(Knight, CodexGrade.Elite, Smite);
		book.RecordSkillUse(Knight, CodexGrade.Elite, Smite);
		Assert.IsFalse(book.Data.skills[0].revealed, "전투 중에는 반영하지 않는다");
		now += CodexRules.BattleEndSeconds;
		book.Tick(now, Alive);

		CodexSkillEntry skill = book.Data.skills[0];
		Assert.IsTrue(skill.revealed);
		CollectionAssert.AreEquivalent(new[] { CodexGrade.Normal, CodexGrade.Elite }, skill.seenGrades);
		Assert.IsFalse(book.HumanOf(Knight, CodexGrade.Normal).statsRevealed, "등급별 1전");
		Assert.IsFalse(book.HumanOf(Knight, CodexGrade.Elite).statsRevealed, "등급별 1전");
	}

	[Test]
	public void Stats_OpenAfterTwoBattles()
	{
		var book = new CodexPlayerBook();
		float now = 0f;
		Battle(book, "A", CodexGrade.Normal, 0, ref now);
		Assert.IsTrue(book.HumanOf(Knight, CodexGrade.Normal).registered, "전투가 끝나면 그림 등록");
		Assert.IsFalse(book.HumanOf(Knight, CodexGrade.Normal).statsRevealed);
		Battle(book, "A", CodexGrade.Normal, 0, ref now);
		Assert.IsTrue(book.HumanOf(Knight, CodexGrade.Normal).statsRevealed);
	}

	[Test]
	public void Battle_SameSpeciesInOneParty_CountsOnce()
	{
		var book = new CodexPlayerBook();
		book.Engage("party", "a", Knight, CodexGrade.Normal, 0f);
		book.Engage("party", "b", Knight, CodexGrade.Normal, 1f);
		book.Tick(1f + CodexRules.BattleEndSeconds, Alive);
		Assert.AreEqual(1, book.HumanOf(Knight, CodexGrade.Normal).battles);
	}

	[Test]
	public void Battle_EndsWhenEveryParticipantIsGone()
	{
		var book = new CodexPlayerBook();
		book.Engage("party", "a", Knight, CodexGrade.Normal, 0f);
		Assert.IsFalse(book.Tick(1f, Alive));
		Assert.IsTrue(book.Tick(1f, _ => true));
		Assert.IsFalse(book.InBattle);
	}

	[Test]
	public void Stats_OpenByOneKill_AfterBattleEnds()
	{
		var book = new CodexPlayerBook();
		book.Engage("party", "a", Knight, CodexGrade.Normal, 0f);
		book.RecordKill("party", Knight, CodexGrade.Normal);
		Assert.IsFalse(book.HumanOf(Knight, CodexGrade.Normal).statsRevealed);
		book.Tick(CodexRules.BattleEndSeconds, Alive);
		Assert.IsTrue(book.HumanOf(Knight, CodexGrade.Normal).statsRevealed);
	}

	[Test]
	public void Skill_OpensByTwoKills()
	{
		var book = new CodexPlayerBook();
		book.RecordSkillKill(Knight, CodexGrade.Normal, Smite);
		Assert.IsFalse(book.Data.skills[0].revealed);
		book.RecordSkillKill(Knight, CodexGrade.Normal, Smite);
		Assert.IsTrue(book.Data.skills[0].revealed);
	}

	// ── 사례 5. 인류 시설 ──

	[Test]
	public void Case5_FacilityRegistersOnlyWhenCompletedOneIsSeen_AfterBattle()
	{
		var book = new CodexPlayerBook();
		// 공사 중인 모습은 오브젝트가 없어 SeeFacility가 불리지 않는다 — 아무것도 없어야 한다.
		Assert.IsEmpty(book.Data.facilities);

		book.Engage("party", "a", Knight, CodexGrade.Normal, 0f);
		book.SeeFacility(CodexHumanFacility.Fence);
		Assert.IsEmpty(book.Data.facilities, "전투 중에는 보류");
		book.Tick(CodexRules.BattleEndSeconds, Alive);
		CollectionAssert.Contains(book.Data.facilities, CodexHumanFacility.Fence);

		book.SeeFacility(CodexHumanFacility.Door);
		CollectionAssert.Contains(book.Data.facilities, CodexHumanFacility.Door, "비전투 중이면 바로");
	}

	// ── 사례 2. 전달받은 만큼만 보고 ──

	[Test]
	public void Case2_OnlyWhatTheSurvivorKnowsIsRecorded()
	{
		var run = new CodexFieldBook();
		// 동료는 외형만 전해 들었다.
		run.ApplyReport(Facts(CodexPageId.Trap, "seen"));
		CodexFieldPage page = run.Find(CodexPageId.Trap);
		Assert.IsTrue(page.registered);
		Assert.IsFalse(page.nameRevealed, "발동·해제는 별도 보고가 필요하다");

		run.ApplyReport(Facts(CodexPageId.Trap, "disarmed"));
		Assert.IsTrue(page.nameRevealed);
	}

	[Test]
	public void Case2_NoReportNoRecord()
	{
		var run = new CodexFieldBook();
		run.ApplyReport(new List<CodexFact>());
		Assert.IsEmpty(run.Data.pages);
	}

	// ── 사례 3. 일반 몬스터와 고유 개체 ──

	[Test]
	public void Case3_KillingNormalDoesNotNameUnique_AndStage3NeedsItsObservation()
	{
		string species = CodexPageId.Monster("놀", 0);
		string unique = CodexPageId.Unique("놀", "놀_1_2_1");
		var run = new CodexFieldBook();
		run.ApplyReport(Facts(species, "seen", "killed"));
		run.ApplyReport(Facts(unique, "seen"));

		Assert.IsTrue(run.Find(species).nameRevealed);
		Assert.IsFalse(run.Find(unique).nameRevealed);

		var data = new CodexCatalogData();
		var spec = new CodexFieldSpec { kind = "Unique", key = "놀", name = "고유 놀", order = 1 };
		spec.texts.Add(new CodexLineSpec { id = "stage3", stage = 3, requires = new List<string> { "killed" }, text = "x" });
		data.fieldPages.Add(spec);
		run.Evaluate(new CodexCatalog(data), _ => 60f);
		CollectionAssert.DoesNotContain(run.Find(unique).openTexts, "stage3", "이해도 60이어도 그 개체의 관찰이 없으면 잠김");
	}

	// ── 사례 4. 늦은 보고, 그리고 닫히지 않는 글 ──

	[Test]
	public void Case4_LateReportOpensNewText_ButOpenPageStaysAsItWas()
	{
		string facility = CodexPageId.Facility("Research");
		var data = new CodexCatalogData();
		var spec = new CodexFieldSpec { kind = "Facility", key = "Research", name = "연구 시설", order = 1 };
		spec.texts.Add(new CodexLineSpec { id = "basic", stage = 0, requires = new List<string> { "investigated" }, text = "조사" });
		spec.texts.Add(new CodexLineSpec { id = "gone", stage = 0, requires = new List<string> { "destroyed" }, text = "파괴" });
		data.fieldPages.Add(spec);
		var catalog = new CodexCatalog(data);

		var run = new CodexFieldBook();
		run.ApplyReport(Facts(facility, "investigated"));
		run.Evaluate(catalog, _ => 0f);
		CodexPage reading = CodexViews.FieldPage(run.Data, catalog, facility);
		Assert.AreEqual(1, reading.Sections.Count);

		run.ApplyReport(Facts(facility, "destroyed"));
		run.Evaluate(catalog, _ => 0f);
		Assert.AreEqual(1, reading.Sections.Count, "읽고 있는 페이지는 그대로");
		Assert.AreEqual(2, CodexViews.FieldPage(run.Data, catalog, facility).Sections.Count, "다시 들어가면 새 글");
	}

	[Test]
	public void UnderstandingGate_AndDropDoesNotCloseOpenedText()
	{
		string page = CodexPageId.Monster("놀", 0);
		CodexCatalog catalog = MonsterCatalog("놀");
		var run = new CodexFieldBook();
		run.ApplyReport(Facts(page, "seen"));

		run.Evaluate(catalog, _ => 19f);
		Assert.IsEmpty(run.Find(page).openTexts);
		run.Evaluate(catalog, _ => 20f);
		CollectionAssert.Contains(run.Find(page).openTexts, "basic");
		run.Evaluate(catalog, _ => 0f);
		CollectionAssert.Contains(run.Find(page).openTexts, "basic");
	}

	[Test]
	public void Core_NeedsInvestigationReport()
	{
		var run = new CodexFieldBook();
		run.ApplyReport(Facts(CodexPageId.Core, "seen", "destroyed", "salvaged"));
		Assert.IsFalse(run.Find(CodexPageId.Core).registered);
		run.ApplyReport(Facts(CodexPageId.Core, "investigated"));
		Assert.IsTrue(run.Find(CodexPageId.Core).registered);
		Assert.IsTrue(run.Find(CodexPageId.Core).nameRevealed);
	}

	[Test]
	public void MonsterName_HiddenUntilKillReport()
	{
		string page = CodexPageId.Monster("놀", 0);
		var run = new CodexFieldBook();
		run.ApplyReport(Facts(page, "seen", "fought"));
		Assert.AreEqual("???", CodexViews.FieldList(run.Data, MonsterCatalog("놀"))[0].Label);
		run.ApplyReport(Facts(page, "killed"));
		Assert.AreEqual("놀", CodexViews.FieldList(run.Data, MonsterCatalog("놀"))[0].Label);
	}

	[Test]
	public void List_BaseFormComesBeforeEvolvedForm()
	{
		var run = new CodexFieldBook();
		run.ApplyReport(Facts(CodexPageId.Monster("놀", 1), "seen", "killed"));
		run.ApplyReport(Facts(CodexPageId.Monster("놀", 0), "seen", "killed"));
		List<CodexListItem> list = CodexViews.FieldList(run.Data, MonsterCatalog("놀"));
		Assert.AreEqual("놀", list[0].Label);
		Assert.AreEqual("놀 1차 진화", list[1].Label);
	}

	[Test]
	public void Archive_CollectsAcrossRuns()
	{
		string page = CodexPageId.Monster("놀", 0);
		var archive = new CodexFieldBook();
		var first = new CodexFieldBook();
		first.ApplyReport(Facts(page, "seen"));
		first.MergeInto(archive);
		var second = new CodexFieldBook();
		second.ApplyReport(Facts(page, "seen", "killed"));
		second.MergeInto(archive);

		Assert.AreEqual(1, archive.Data.pages.Count);
		Assert.IsTrue(archive.Find(page).nameRevealed);
		Assert.IsFalse(second.MergeInto(archive), "같은 내용을 다시 합쳐도 변화 없음");
	}

	[Test]
	public void HumanPage_ShowsOnlyRevealedSkills()
	{
		var book = new CodexPlayerBook();
		float now = 0f;
		Battle(book, "A", CodexGrade.Normal, CodexRules.SkillUsesRequired, ref now);
		book.RecordSkillUse(Knight, CodexGrade.Normal, "전방 베기");
		CodexPage page = CodexViews.HumanPage(book.Data, EmptyCatalog(), CodexViews.HumanUnitId(Knight));
		CollectionAssert.AreEqual(new[] { Smite }, page.Skills);
		Assert.IsFalse(page.StatsRevealed);
	}

	[Test]
	public void Storage_RoundTrip()
	{
		string dir = Path.Combine(Path.GetTempPath(), "codex_test_" + System.Guid.NewGuid().ToString("N"));
		CodexStorage.DirectoryOverride = dir;
		try
		{
			var save = new CodexSaveData();
			var book = new CodexPlayerBook(save.player);
			float now = 0f;
			Battle(book, "A", CodexGrade.Normal, 2, ref now);
			new CodexFieldBook(save.archive).ApplyReport(Facts(CodexPageId.Trap, "seen"));
			Assert.IsTrue(CodexStorage.Save(save));

			CodexSaveData loaded = CodexStorage.Load();
			Assert.AreEqual(1, loaded.player.humans[0].battles);
			Assert.AreEqual(2, loaded.player.skills[0].uses, "미완성 횟수도 이어진다");
			Assert.AreEqual(CodexPageId.Trap, loaded.archive.pages[0].pageId);
		}
		finally
		{
			CodexStorage.DirectoryOverride = null;
			if (Directory.Exists(dir)) Directory.Delete(dir, true);
		}
	}

	[Test]
	public void ManuscriptFile_ParsesAndCoversCurrentSubjects()
	{
		CodexCatalog catalog = CodexCatalog.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "Data/codex_manuscripts.json")));
		Assert.AreEqual(10, catalog.Data.humanUnits.Count);
		Assert.AreEqual(CodexHumanFacility.Count, catalog.Data.humanFacilities.Count);
		Assert.AreEqual("보스 골렘", catalog.SpecFor(CodexPageId.Unique("보스 골렘", "보스 골렘_1_1_1")).name);
		Assert.AreEqual("놀", catalog.SpecFor(CodexPageId.Monster("놀", 0)).name);
		Assert.AreEqual("함정", catalog.SpecFor(CodexPageId.Trap).name);
		Assert.AreEqual("코어", catalog.SpecFor(CodexPageId.Core).name);
		Assert.AreEqual("연구 시설", catalog.SpecFor(CodexPageId.Facility(nameof(FacilityKind.Research))).name);
	}
}
#endif
