#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;

// ========================================================================
// 연구와 오브젝트 업그레이드 설계명세서 v0.2(2026.12.02) — 12·13장 검증 사례 1~10과 §2~§9 규칙을 가짜 세계(IResearchWorld)로 고정한다. 세션 없이 도는 순수 엔진 테스트다.
// ========================================================================

public class ResearchSystemTests
{
	sealed class FakeWorld : IResearchWorld
	{
		public bool AnyCore = true;
		public HashSet<int> FloorCores = new HashSet<int> { 1, 2, 3 };
		public HashSet<string> Species = new HashSet<string>();
		public HashSet<FacilityKind> Kinds = new HashSet<FacilityKind>();
		public bool IsAnyCoreEverActivated => AnyCore;
		public bool IsFloorCoreEverActivated(int floor) => FloorCores.Contains(floor);
		public bool IsMonsterSpeciesAcquired(string t) => Species.Contains(t);
		public bool IsFacilityKindAcquired(FacilityKind k) => Kinds.Contains(k);
		public string CivilizationOfFloor(int floor) => FloorCivilizationTable.CivilizationOfFloor(floor);
	}

	static Dictionary<ResourceType, ResourceAccount> Accounts(double life = 1000, double soul = 1000)
		=> new Dictionary<ResourceType, ResourceAccount>
		{
			{ ResourceType.LifeEnergy, new ResourceAccount(ResourceType.LifeEnergy, life) },
			{ ResourceType.SoulShard, new ResourceAccount(ResourceType.SoulShard, soul) },
		};

	static ResearchDefinition Def(string id, double life = 100, double soul = 0, double seconds = 10.0, string name = null)
		=> new ResearchDefinition { ResearchId = id, DisplayName = name ?? id, BaseLifeEnergyCost = life, BaseSoulShardCost = soul, RequiredWorkSeconds = seconds };

	static readonly float[] OneWorker = { 1.0f };

	static ResearchEnqueueContext Ctx(FakeWorld w, int floor = -1) => new ResearchEnqueueContext { World = w, FacilityFloor = floor };

	// ── 사례 1. 발견과 새 표시 ──

	[Test]
	public void Case1_UnrevealedResearch_CannotBeReserved_AndRevealsWhenSpeciesAcquired()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var def = Def("r_tank");
		def.RevealRules.Add(RevealRule.Species("Orc"));
		ledger.RegisterDefinition(def);
		var q = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();

		Assert.AreEqual(ResearchEnqueueBlock.NotRevealed, q.TryEnqueue(def, Ctx(w), acc, 1.0, out _), "획득 전에는 예약할 수 없다");
		Assert.IsFalse(ledger.IsRevealed(def, w));
		Assert.AreEqual(0, acc[ResourceType.LifeEnergy].ReservedAmount);

		w.Species.Add("Orc");
		Assert.AreEqual(1, ledger.RefreshReveals(w));
		Assert.IsTrue(ledger.IsNew("r_tank"), "새로 공개되면 점이 붙는다");
		Assert.AreEqual(ResearchEnqueueBlock.None, q.TryEnqueue(def, Ctx(w), acc, 1.0, out _));
	}

	[Test]
	public void Case1_NewDot_ClearsOnlyForSeenItems_AndIsSharedAcrossFacilities()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		foreach (string id in new[] { "a", "b", "c" }) ledger.RegisterDefinition(Def(id));
		ledger.RefreshReveals(w);
		Assert.IsTrue(ledger.IsNew("a") && ledger.IsNew("b") && ledger.IsNew("c"));

		ledger.MarkSeen(new[] { "a" }); // 화면에 보인 항목만 지운다 — 스크롤 밖 b, c는 남는다
		Assert.IsFalse(ledger.IsNew("a"));
		Assert.IsTrue(ledger.IsNew("b"));
		Assert.IsTrue(ledger.IsNew("c"));
		// 다른 시설에서 다시 열어도 같은 원장이라 확인 상태가 공유된다.
		Assert.IsFalse(ledger.IsNew("a"));
	}

	// ── 사례 2. 선행과 작업자 ──

	[Test]
	public void Case2_SecondStageNeedsFirstStageComplete_NoReservationNoHold()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var hp1 = Def("hp1", life: 100, seconds: 10, name: "체력 1단계");
		var hp2 = Def("hp2", life: 200, seconds: 10, name: "체력 2단계");
		hp2.PrerequisiteIds.Add("hp1");
		ledger.RegisterDefinition(hp1); ledger.RegisterDefinition(hp2);
		var q = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();

		Assert.AreEqual(ResearchEnqueueBlock.None, q.TryEnqueue(hp1, Ctx(w), acc, 1.0, out _));
		var block = q.TryEnqueue(hp2, Ctx(w), acc, 1.0, out string msg);
		Assert.AreEqual(ResearchEnqueueBlock.PrerequisiteMissing, block, "1단계가 예약 중이어도 2단계는 안 된다");
		Assert.AreEqual("체력 1단계 연구를 먼저 완료해야 합니다.", msg);
		Assert.AreEqual(100, acc[ResourceType.LifeEnergy].ReservedAmount, "2단계 추가 선점 0");

		q.TickResearch(5.0, OneWorker, true, 1.0, 1.0, acc); // 1단계 진행 중
		Assert.AreEqual(ResearchEnqueueBlock.PrerequisiteMissing, q.TryEnqueue(hp2, Ctx(w), acc, 1.0, out _), "진행 중에도 안 된다");

		q.TickResearch(5.0, OneWorker, true, 1.0, 1.0, acc); // 1단계 완료
		Assert.IsTrue(ledger.IsCompleted("hp1"));
		Assert.AreEqual(ResearchEnqueueBlock.None, q.TryEnqueue(hp2, Ctx(w), acc, 1.0, out _), "완료 뒤에는 등록·선점이 한 번 생긴다");
		Assert.AreEqual(200, acc[ResourceType.LifeEnergy].ReservedAmount);
		Assert.AreEqual(900, acc[ResourceType.LifeEnergy].DisplayBalance, "1단계 실제 지불 100만 차감");

		// 작업자가 들어와 착수하는 순간 한 번 지불한다.
		q.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc);
		Assert.AreEqual(0, acc[ResourceType.LifeEnergy].ReservedAmount);
		Assert.AreEqual(700, acc[ResourceType.LifeEnergy].DisplayBalance);
	}

	[Test]
	public void AnyGroupPrerequisite_NeedsOneOfTheGroup_AndLaterStageWaitsForAll()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var a = Def("a", name: "A"); var b = Def("b", name: "B"); var root = Def("root", name: "뿌리");
		var tail = Def("tail");
		tail.PrerequisiteIds.Add("root");
		tail.RequiredAnyGroups.Add(new[] { "a", "b" });
		foreach (var d in new[] { a, b, root, tail }) ledger.RegisterDefinition(d);
		var q = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();

		Assert.AreEqual(ResearchEnqueueBlock.PrerequisiteMissing, q.TryEnqueue(tail, Ctx(w), acc, 1.0, out string msg));
		StringAssert.Contains("뿌리", msg);
		StringAssert.Contains("A 또는 B", msg);

		ledger.MarkCompleted(root);
		Assert.AreEqual(ResearchEnqueueBlock.PrerequisiteMissing, q.TryEnqueue(tail, Ctx(w), acc, 1.0, out _), "공통 선행만 완료해서는 부족하다");
		ledger.MarkCompleted(b);
		Assert.AreEqual(ResearchEnqueueBlock.None, q.TryEnqueue(tail, Ctx(w), acc, 1.0, out _), "공통 선행 + 둘 중 하나");
	}

	[Test]
	public void NoWorkers_HeadWaitsAndTheNextResearchDoesNotOvertake()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var gate = Def("gate"); var head = Def("head"); var next = Def("next");
		head.PrerequisiteIds.Add("gate");
		ledger.RegisterDefinition(gate); ledger.RegisterDefinition(head); ledger.RegisterDefinition(next);
		var q = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();
		ledger.MarkCompleted(gate);
		q.TryEnqueue(head, Ctx(w), acc, 1.0, out _);
		q.TryEnqueue(next, Ctx(w), acc, 1.0, out _);
		ledger.MarkCompleted(gate); // no-op: 이미 완료
		// 헤드의 선행을 일부러 되돌릴 수는 없으니, 헤드가 작업자 부재로 멈춰도 뒤 연구가 추월하지 않는지 본다.
		bool done = q.TickResearch(5.0, new float[0], true, 1.0, 1.0, acc);
		Assert.IsFalse(done);
		Assert.AreEqual(0.0, ledger.GetProgress01("next"), 1e-9);
		Assert.AreEqual("head", q.Head.Definition.ResearchId);
	}

	[Test]
	public void UndefinedResearch_IsNotTreatedAsFreeOrInstant()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var undefinedDef = new ResearchDefinition { ResearchId = "u", DisplayName = "미정", RequiredWorkSeconds = 0.0 };
		var q = new FacilityResearchQueue(1, ledger);
		Assert.AreEqual(ResearchEnqueueBlock.Undefined, q.TryEnqueue(undefinedDef, Ctx(w), Accounts(), 1.0, out _));
		var free = new ResearchDefinition { ResearchId = "f", DisplayName = "무료", RequiredWorkSeconds = 5.0, ExplicitlyFree = true };
		Assert.IsTrue(free.IsDefined, "무료는 명시했을 때만 인정한다");
		var noCost = new ResearchDefinition { ResearchId = "n", DisplayName = "빈 비용", RequiredWorkSeconds = 5.0 };
		Assert.IsFalse(noCost.IsDefined, "빈 비용을 무료로 해석하지 않는다");
	}

	// ── 사례 3. 층·문명과 점령 전 예약 ──

	[Test]
	public void Case3_CivilizationResearch_OnlyOnItsFloor_CommonResearchAnywhere()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var civ = Def("civ1"); civ.Scope = ResearchScope.Civilization; civ.CivilizationId = FloorCivilizationTable.Floor1;
		var common = Def("common");
		ledger.RegisterDefinition(civ); ledger.RegisterDefinition(common);
		var f1 = new FacilityResearchQueue(1, ledger) { FacilityFloor = 1 };
		var f2 = new FacilityResearchQueue(2, ledger) { FacilityFloor = 2 };
		var acc = Accounts();

		Assert.AreEqual(ResearchEnqueueBlock.FloorNotAllowed, f2.TryEnqueue(civ, Ctx(w, 2), acc, 1.0, out _), "문명별 연구는 다른 문명의 층에서 예약할 수 없다");
		Assert.AreEqual(ResearchEnqueueBlock.None, f1.TryEnqueue(civ, Ctx(w, 1), acc, 1.0, out _));
		Assert.AreEqual(ResearchEnqueueBlock.None, f2.TryEnqueue(common, Ctx(w, 2), acc, 1.0, out _), "공통 연구는 어느 층에서나");
	}

	[Test]
	public void Case3_MoveReservation_KeepsSingleHoldAndOrder_CivilizationStaysOnItsFloor()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var civ = Def("civ1", life: 100); civ.Scope = ResearchScope.Civilization; civ.CivilizationId = FloorCivilizationTable.Floor1;
		var common = Def("common", life: 200);
		var other = Def("other", life: 50);
		foreach (var d in new[] { civ, common, other }) ledger.RegisterDefinition(d);
		var f1 = new FacilityResearchQueue(1, ledger) { FacilityFloor = 1 };
		var f2 = new FacilityResearchQueue(2, ledger) { FacilityFloor = 1 };
		var f3 = new FacilityResearchQueue(3, ledger) { FacilityFloor = 2 };
		var acc = Accounts();
		f2.TryEnqueue(other, Ctx(w, 1), acc, 1.0, out _);
		f1.TryEnqueue(civ, Ctx(w, 1), acc, 1.0, out _);
		f1.TryEnqueue(common, Ctx(w, 1), acc, 1.0, out _);
		int reservedBefore = acc[ResourceType.LifeEnergy].ReservedAmount;
		long seqCiv = ledger.GetReservationSeq("civ1");

		// 같은 층의 다른 시설 — 대상 맨 뒤 한 건, 같은 선점 총액, 최초 순서 보존
		Assert.AreEqual(ReservationMoveBlock.None, ResearchReservationService.TryMove(ledger, f1, f2, "civ1", w, out _));
		Assert.AreEqual(-1, f1.FindIndex("civ1"));
		Assert.AreEqual(1, f2.FindIndex("civ1"), "대상 대기열 맨 뒤에 한 번만");
		Assert.AreEqual(reservedBefore, acc[ResourceType.LifeEnergy].ReservedAmount, "선점 총액 그대로");
		Assert.AreEqual(seqCiv, ledger.GetReservationSeq("civ1"));
		Assert.AreEqual(f2.FacilityId, ledger.QueuedFacilityId("civ1"));

		// 문명별 연구는 다른 문명의 층으로 옮길 수 없다. 공통 연구는 가능하다.
		Assert.AreEqual(ReservationMoveBlock.FloorNotAllowed, ResearchReservationService.TryMove(ledger, f2, f3, "civ1", w, out _));
		Assert.AreEqual(ReservationMoveBlock.None, ResearchReservationService.TryMove(ledger, f1, f3, "common", w, out _));
	}

	[Test]
	public void Case3_CancelUnstartedReservationFromAnotherFacility_ReleasesHold()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var d = Def("r", life: 300);
		ledger.RegisterDefinition(d);
		var f1 = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();
		f1.TryEnqueue(d, Ctx(w), acc, 1.0, out _);
		Assert.AreEqual(300, acc[ResourceType.LifeEnergy].ReservedAmount);

		Assert.IsTrue(ResearchReservationService.TryCancelUnstartedReservation(ledger, "r", acc));
		Assert.AreEqual(0, acc[ResourceType.LifeEnergy].ReservedAmount, "취소하면 선점을 풀어 즉시 다시 쓸 수 있다");
		Assert.IsFalse(ledger.IsQueuedAnywhere("r"));
	}

	[Test]
	public void StartedResearch_CannotBeMovedAsReservation()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var d = Def("r", life: 100);
		ledger.RegisterDefinition(d);
		var f1 = new FacilityResearchQueue(1, ledger);
		var f2 = new FacilityResearchQueue(2, ledger);
		var acc = Accounts();
		f1.TryEnqueue(d, Ctx(w), acc, 1.0, out _);
		f1.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc);
		Assert.AreEqual(ReservationMoveBlock.AlreadyStarted, ResearchReservationService.TryMove(ledger, f1, f2, "r", w, out _));
	}

	// ── 사례 4. 특화 동시 착수 ──

	static (ResearchDefinition a, ResearchDefinition b) Pair(GlobalResearchLedger ledger, double lifeA = 100, double lifeB = 100)
	{
		var a = Def("spec_a", life: lifeA, seconds: 10); var b = Def("spec_b", life: lifeB, seconds: 10);
		a.ExclusiveWithIds.Add("spec_b"); b.ExclusiveWithIds.Add("spec_a");
		ledger.RegisterDefinition(a); ledger.RegisterDefinition(b);
		return (a, b);
	}

	[Test]
	public void Case4_SimultaneousStart_EarlierReservationWins_AndOppositeHoldReleasedOnce()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var (a, b) = Pair(ledger);
		var f1 = new FacilityResearchQueue(1, ledger);
		var f2 = new FacilityResearchQueue(2, ledger);
		var acc = Accounts();
		// ②(b)를 먼저, ①(a)을 나중에 예약 — 최초 예약 순서는 b가 빠르다.
		f2.TryEnqueue(b, Ctx(w), acc, 1.0, out _);
		f1.TryEnqueue(a, Ctx(w), acc, 1.0, out _);
		Assert.AreEqual(200, acc[ResourceType.LifeEnergy].ReservedAmount, "시작 전 양쪽을 예약할 수 있다");

		ledger.BeginTick();
		ResearchStartArbiter.Resolve(ledger, q => true);
		bool bDone = f2.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc);
		bool aDone = f1.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc);

		Assert.IsFalse(bDone || aDone);
		Assert.IsTrue(ledger.IsStarted("spec_b"), "먼저 예약한 ②가 시작된다");
		Assert.IsFalse(ledger.IsStarted("spec_a"));
		Assert.IsFalse(ledger.IsQueuedAnywhere("spec_a"), "반대 미시작 예약은 자동 취소");
		Assert.AreEqual(0, acc[ResourceType.LifeEnergy].ReservedAmount, "반대편 선점은 한 번만 풀린다");
		Assert.AreEqual(900, acc[ResourceType.LifeEnergy].DisplayBalance, "b만 실제 지불");
		CollectionAssert.Contains(ledger.DrainAutoCancelNotices(), "spec_a");
	}

	[Test]
	public void Case4_MovedReservationKeepsOriginalOrder_CancelAndReRegisterGetsNewOrder()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var (a, b) = Pair(ledger);
		var f1 = new FacilityResearchQueue(1, ledger);
		var f2 = new FacilityResearchQueue(2, ledger);
		var f3 = new FacilityResearchQueue(3, ledger);
		var acc = Accounts();
		f2.TryEnqueue(b, Ctx(w), acc, 1.0, out _);
		f1.TryEnqueue(a, Ctx(w), acc, 1.0, out _);
		Assert.AreEqual(ReservationMoveBlock.None, ResearchReservationService.TryMove(ledger, f2, f3, "spec_b", w, out _));

		ledger.BeginTick();
		ResearchStartArbiter.Resolve(ledger, q => true);
		f1.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc);
		f3.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc);
		Assert.IsTrue(ledger.IsStarted("spec_b"), "옮긴 뒤에도 ③의 특화가 먼저 시작된다");
		Assert.IsFalse(ledger.IsStarted("spec_a"));

		// 취소 후 재등록하면 새 순서 — 이번엔 a가 먼저 등록돼 있던 쪽이다.
		var ledger2 = new GlobalResearchLedger();
		var (a2, b2) = Pair(ledger2);
		var g1 = new FacilityResearchQueue(1, ledger2);
		var g2 = new FacilityResearchQueue(2, ledger2);
		var acc2 = Accounts();
		g2.TryEnqueue(b2, Ctx(w), acc2, 1.0, out _);
		g1.TryEnqueue(a2, Ctx(w), acc2, 1.0, out _);
		g2.CancelManually("spec_b", acc2);
		g2.TryEnqueue(b2, Ctx(w), acc2, 1.0, out _);
		ledger2.BeginTick();
		ResearchStartArbiter.Resolve(ledger2, q => true);
		g1.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc2);
		g2.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc2);
		Assert.IsTrue(ledger2.IsStarted("spec_a"), "취소 후 재등록한 쪽은 새 순서라 ①이 먼저다");
	}

	[Test]
	public void Exclusive_RunningBlocksOpposite_StopUnblocks_CompletionBlocksForeverAndRefundsOnce()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var (a, b) = Pair(ledger);
		var f1 = new FacilityResearchQueue(1, ledger);
		var f2 = new FacilityResearchQueue(2, ledger);
		var acc = Accounts();
		f1.TryEnqueue(a, Ctx(w), acc, 1.0, out _);
		ledger.BeginTick();
		f1.TickResearch(2.0, OneWorker, true, 1.0, 1.0, acc); // a 착수·가동 중
		Assert.AreEqual(ResearchEnqueueBlock.ExclusiveBlocked, f2.TryEnqueue(b, Ctx(w), acc, 1.0, out _), "착수한 특화는 반대편을 차단한다");

		ledger.BeginTick(); ledger.BeginTick(); // 중단(진척이 더 오르지 않음)
		Assert.AreEqual(ResearchEnqueueBlock.None, f2.TryEnqueue(b, Ctx(w), acc, 1.0, out _), "특화를 중단하면 반대편의 임시 차단이 풀린다");

		// 완료: 반대편 영구 차단 + 반대의 미시작 선점 해제
		f1.TickResearch(10.0, OneWorker, true, 1.0, 1.0, acc);
		Assert.IsTrue(ledger.IsCompleted("spec_a"));
		Assert.IsTrue(ledger.IsPermanentlyBlocked("spec_b"));
		Assert.IsFalse(ledger.IsQueuedAnywhere("spec_b"));
		Assert.AreEqual(0, acc[ResourceType.LifeEnergy].ReservedAmount);
		Assert.AreEqual(ResearchEnqueueBlock.ExclusiveBlocked, f2.TryEnqueue(b, Ctx(w), acc, 1.0, out _));
	}

	[Test]
	public void Exclusive_CompletionRefundsOppositeActualPaymentExactlyOnce()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var (a, b) = Pair(ledger, lifeA: 100, lifeB: 80);
		var f1 = new FacilityResearchQueue(1, ledger);
		var f2 = new FacilityResearchQueue(2, ledger);
		var acc = Accounts();
		f2.TryEnqueue(b, Ctx(w), acc, 1.0, out _);
		ledger.BeginTick();
		f2.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc); // b 착수(80 지불) 후 곧 정지
		Assert.AreEqual(920, acc[ResourceType.LifeEnergy].DisplayBalance);
		ledger.BeginTick(); ledger.BeginTick();

		f1.TryEnqueue(a, Ctx(w), acc, 1.0, out _);
		ledger.BeginTick();
		f1.TickResearch(10.0, OneWorker, true, 1.0, 1.0, acc); // a 완료
		Assert.IsTrue(ledger.IsCompleted("spec_a"));
		Assert.AreEqual(900, acc[ResourceType.LifeEnergy].DisplayBalance, "b의 실제 지불 80은 한 번 환급되고 a의 100만 남는다");
		Assert.IsFalse(ledger.HasPreservedPayment("spec_b"));
		Assert.IsTrue(ledger.IsPermanentlyBlocked("spec_b"));
	}

	// ── 사례 12-1. 중단과 비용 ──

	[Test]
	public void Cost100At60Percent_CancelRefundsPaid_KeepsProgress_FacilityLossKeepsPaymentAndResumesFree()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var d = Def("r", life: 100, seconds: 10);
		ledger.RegisterDefinition(d);
		var f1 = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();
		f1.TryEnqueue(d, Ctx(w), acc, 1.0, out _);
		f1.TickResearch(6.0, OneWorker, true, 1.0, 1.0, acc);
		Assert.AreEqual(0.6, ledger.GetProgress01("r"), 1e-6);

		f1.CancelManually("r", acc);
		Assert.AreEqual(1000, acc[ResourceType.LifeEnergy].DisplayBalance, "직접 취소는 실제 지불액 100 환급");
		Assert.AreEqual(0.6, ledger.GetProgress01("r"), 1e-6, "진척 60% 보존");

		// 다시 등록해 착수한 뒤 시설 파괴 — 지불과 진척 보존, 새 시설에서 추가 결제 없이 60%부터.
		var f2 = new FacilityResearchQueue(2, ledger);
		f2.TryEnqueue(d, Ctx(w), acc, 1.0, out _);
		f2.TickResearch(0.5, OneWorker, true, 1.0, 1.0, acc);
		f2.OnFacilityLost(acc);
		Assert.IsTrue(ledger.HasPreservedPayment("r"));
		var f3 = new FacilityResearchQueue(3, ledger);
		Assert.AreEqual(ResearchEnqueueBlock.None, f3.TryEnqueue(d, Ctx(w), acc, 1.0, out _));
		Assert.AreEqual(0, acc[ResourceType.LifeEnergy].ReservedAmount, "추가 선점 없음");
		Assert.AreEqual(900, acc[ResourceType.LifeEnergy].DisplayBalance, "지불 100은 이미 보존된 상태");
	}

	[Test]
	public void CompletionAndDirectCancelOnSameMoment_AppliesEffectWithoutRefund()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var d = Def("r", life: 100, seconds: 10);
		ledger.RegisterDefinition(d);
		var f1 = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();
		f1.TryEnqueue(d, Ctx(w), acc, 1.0, out _);
		f1.TickResearch(5.0, OneWorker, true, 1.0, 1.0, acc);
		f1.CancelManually("r", acc, completedOnSameTick: true);
		Assert.IsTrue(ledger.IsCompleted("r"));
		Assert.AreEqual(900, acc[ResourceType.LifeEnergy].DisplayBalance, "환급하지 않는다");
	}

	// ── 비용 할인(§4-1) ──

	[Test]
	public void Discount_AppliesPerResourceAtStart_RoundsUpOnce_AndReleasesTheDifference()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var d = Def("r", life: 150, soul: 10, seconds: 10);
		ledger.RegisterDefinition(d);
		var f1 = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();
		f1.TryEnqueue(d, Ctx(w), acc, 1.0, out _);
		Assert.AreEqual(150, acc[ResourceType.LifeEnergy].ReservedAmount);

		// 대기 중 할인 연구가 완료된다 — 생명 에너지 10% + 5%(합산 15%).
		var discA = Def("da", life: 1); discA.Effects.Add(ResearchEffect.Discount(EconomyTarget.ResearchCost, ResourceType.LifeEnergy, 0.10));
		var discB = Def("db", life: 1); discB.Effects.Add(ResearchEffect.Discount(EconomyTarget.ResearchCost, ResourceType.LifeEnergy, 0.05));
		ledger.RegisterDefinition(discA); ledger.RegisterDefinition(discB);
		ledger.MarkCompleted(discA); ledger.MarkCompleted(discB);
		Assert.AreEqual(0.15, ledger.Effects.DiscountRate(EconomyTarget.ResearchCost, ResourceType.LifeEnergy), 1e-9);

		f1.TickResearch(1.0, OneWorker, true, 1.0, 1.0, acc);
		// 150 × 0.85 = 127.5 → 올림 128. 소울은 할인 없음 10.
		Assert.AreEqual(872, acc[ResourceType.LifeEnergy].DisplayBalance, "실제 지불 128");
		Assert.AreEqual(0, acc[ResourceType.LifeEnergy].ReservedAmount, "차액 22는 선점에서 풀린다");
		Assert.AreEqual(990, acc[ResourceType.SoulShard].DisplayBalance);
	}

	// ── 사례 6. 최대 체력 + 피해 ──

	[Test]
	public void Case6_MaxHpResearchAppliesBeforeDamage_SurvivesAt20Of120_DiesWhenDamageIs30()
	{
		var survive = ResearchEffectMath.ApplyMaxHpBonusThenDamage(10f, 100f, 20f, 10f);
		Assert.IsFalse(survive.Dead);
		Assert.AreEqual(20f, survive.Hp, 1e-4);
		Assert.AreEqual(120f, survive.MaxHp, 1e-4);

		var dies = ResearchEffectMath.ApplyMaxHpBonusThenDamage(10f, 100f, 20f, 30f);
		Assert.IsTrue(dies.Dead);
		Assert.AreEqual(0f, dies.Hp, 1e-4);
	}

	[Test]
	public void MaxHpEffect_IsAppliedPerSourceOnlyOnce_AndRaisesCurrentAndMaxByTheSameAmount()
	{
		var unit = UnityEngine.ScriptableObject.CreateInstance<Monster>();
		try
		{
			unit.maxHp = 100f; unit.hp = 60f;
			unit.ApplyResearchMaxHp("Research:hp1", 20f);
			unit.ApplyResearchMaxHp("Research:hp1", 20f); // 같은 출처 거듭 적용은 무시
			Assert.AreEqual(100f, unit.maxHp, "반영은 사망 판정 직전(GameSession)에 한다");
			unit.ConsumePendingMaxHpBonus();
			Assert.AreEqual(120f, unit.maxHp, 1e-4);
			Assert.AreEqual(80f, unit.hp, 1e-4, "현재 체력도 같은 양만큼");

			// 같은 순간 피해가 hp를 0 아래로 깎았어도 연구가 먼저 반영돼 생존한다.
			unit.hp = 10f - 10f; // 피해 10 — 아직 사망 판정 전
			unit.ApplyResearchMaxHp("Research:hp2", 20f);
			unit.ConsumePendingMaxHpBonus();
			Assert.Greater(unit.hp, 0f, "10/100에서 +20, 피해 10 → 20/140대 생존");
		}
		finally { UnityEngine.Object.DestroyImmediate(unit); }
	}

	// ── 사례 7·8. 개별 강화 · 건설 한도 ──

	[Test]
	public void Case7_UpgradeKeepsHpRatio_40Of100To80Of200()
	{
		Assert.AreEqual(80f, ConstructionRules.HpAfterMaxChange(40f, 100f, 200f), 1e-4);
	}

	[Test]
	public void UpgradeUnlock_OpensOnlyTheListedKindAndTier()
	{
		var ledger = new GlobalResearchLedger();
		var d = Def("up", life: 1);
		d.Effects.Add(ResearchEffect.UpgradeUnlock(FacilityKind.LifeEnergy, 1));
		ledger.RegisterDefinition(d);
		Assert.IsFalse(ledger.Effects.IsUpgradeUnlocked(FacilityKind.LifeEnergy, 1));
		ledger.MarkCompleted(d);
		Assert.IsTrue(ledger.Effects.IsUpgradeUnlocked(FacilityKind.LifeEnergy, 1));
		Assert.IsFalse(ledger.Effects.IsUpgradeUnlocked(FacilityKind.LifeEnergy, 2), "더 높은 단계는 별도 연구");
		Assert.IsFalse(ledger.Effects.IsUpgradeUnlocked(FacilityKind.CorpseRefinery, 1), "다른 종류는 해금되지 않는다");
	}

	[Test]
	public void Case8_BuildLimitResearch_RaisesGroupKinds_NotTheResearchFacility()
	{
		var ledger = new GlobalResearchLedger();
		var d = Def("lim", life: 1);
		d.Effects.Add(ResearchEffect.BuildLimit(BuildLimitGroup.ProductionOps.ToString(), 2));
		ledger.RegisterDefinition(d);
		int lifeBase = BuildLimitTable.MaxFor(FacilityKind.LifeEnergy, ledger.Effects);
		ledger.MarkCompleted(d);

		Assert.AreEqual(lifeBase + 2, BuildLimitTable.MaxFor(FacilityKind.LifeEnergy, ledger.Effects));
		Assert.AreEqual(BuildLimitTable.CorpseRefineryPerFloor + 2, BuildLimitTable.MaxFor(FacilityKind.CorpseRefinery, ledger.Effects), "종류별로 따로 유지한다");
		Assert.AreEqual(BuildLimitTable.UnitProductionPerFloor + 2, BuildLimitTable.MaxFor(FacilityKind.UnitProduction, ledger.Effects));
		Assert.AreEqual(BuildLimitTable.ResearchFacilityPerFloor, BuildLimitTable.MaxFor(FacilityKind.Research, ledger.Effects), "연구시설 한도는 그대로");
		Assert.IsFalse(BuildLimitTable.CanBuildMore(2, 2));
		Assert.IsTrue(BuildLimitTable.CanBuildMore(1, 2));
	}

	// ── 사례 9. 손상 속도 ──

	[Test]
	public void Case9_DamagedFacility_ResearchesAt80PercentSpeedAt60PercentHp()
	{
		Assert.AreEqual(0.8, ConstructionRules.DamageCoefficient(60f, 100f), 1e-6);

		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var d = Def("r", life: 100, seconds: 10);
		ledger.RegisterDefinition(d);
		var f1 = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();
		f1.TryEnqueue(d, Ctx(w), acc, 1.0, out _);
		f1.TickResearch(5.0, OneWorker, true, 0.8, 1.0, acc);
		Assert.AreEqual(0.4, ledger.GetProgress01("r"), 1e-6, "정상 0.5 대신 80% 속도로 0.4");

		bool done = f1.TickResearch(5.0, OneWorker, false, 0.8, 1.0, acc); // 실제 수리 중 — 가동하지 않는다
		Assert.IsFalse(done);
		Assert.AreEqual(0.4, ledger.GetProgress01("r"), 1e-6, "수리 중에는 멈춘다");
	}

	// ── 운영·경제 · 인류 진영 효과 ──

	[Test]
	public void EconomyRatesAndHumanFeatures_FollowCompletedResearch()
	{
		var ledger = new GlobalResearchLedger();
		foreach (var def in ResearchCatalog.CreateDefault()) ledger.RegisterDefinition(def);
		Assert.IsFalse(ledger.IsHumanIntelUnlocked);
		Assert.AreEqual(0.0, ledger.Effects.Rate(EconomyTarget.LifeEnergyOutput));

		ledger.MarkCompleted(ledger.GetDefinition("res_ops_life_output_1"));
		Assert.AreEqual(0.2, ledger.Effects.Rate(EconomyTarget.LifeEnergyOutput), 1e-9);

		ledger.MarkCompleted(ledger.GetDefinition("res_human_intel_basic"));
		Assert.IsTrue(ledger.IsHumanIntelUnlocked, "인류 진영 화면 해금");
		Assert.IsTrue(ledger.Effects.Has(HumanFeature.FieldGuide));
		Assert.IsFalse(ledger.IsHumanMapViewUnlocked);
		Assert.IsFalse(ledger.Effects.Has(HumanFeature.DispatchInfo));
		ledger.MarkCompleted(ledger.GetDefinition("res_human_map_view"));
		Assert.IsTrue(ledger.IsHumanMapViewUnlocked);
		ledger.MarkCompleted(ledger.GetDefinition("res_human_dispatch_info"));
		Assert.IsTrue(ledger.Effects.Has(HumanFeature.DispatchInfo));
		ledger.MarkCompleted(ledger.GetDefinition("res_human_disruption"));
		Assert.IsTrue(ledger.Effects.Has(HumanFeature.Disruption));
	}

	[Test]
	public void UnitEffects_AreCollectedBySpecies()
	{
		var ledger = new GlobalResearchLedger();
		foreach (var def in ResearchCatalog.CreateDefault()) ledger.RegisterDefinition(def);
		ledger.MarkCompleted(ledger.GetDefinition("res_melee_tank_tier1"));
		ledger.MarkCompleted(ledger.GetDefinition("res_melee_tank_hp1"));

		int statSources = 0;
		foreach (var _ in ledger.Effects.UnitStatSources("MeleeTank")) statSources++;
		Assert.AreEqual(1, statSources);
		Assert.AreEqual(20.0, ledger.Effects.MaxHpBonusFor("MeleeTank"), 1e-9);
		Assert.AreEqual(0.0, ledger.Effects.MaxHpBonusFor("Other"), 1e-9);
	}

	// ── 카탈로그 검증(§2-1 끝, §11-1) ──

	[Test]
	public void DefaultCatalog_PassesValidation()
	{
		var problems = ResearchCatalogValidator.Validate(ResearchCatalog.CreateDefault());
		Assert.AreEqual(0, problems.Count, string.Join("\n", problems));
	}

	[Test]
	public void Validator_FindsCyclesUnreachableExclusivesAndMissingFinalStage()
	{
		var a = Def("a"); var b = Def("b");
		a.PrerequisiteIds.Add("b"); b.PrerequisiteIds.Add("a");
		Assert.IsTrue(ResearchCatalogValidator.Validate(new[] { a, b }).Exists(p => p.Contains("순환")));

		var x = Def("x"); var y = Def("y"); var both = Def("both");
		x.ExclusiveWithIds.Add("y"); y.ExclusiveWithIds.Add("x");
		both.PrerequisiteIds.Add("x"); both.PrerequisiteIds.Add("y");
		Assert.IsTrue(ResearchCatalogValidator.Validate(new[] { x, y, both }).Exists(p => p.Contains("도달할 수 없습니다")));

		var s1 = Def("s1"); s1.SeriesId = "s"; s1.Stage = 1; s1.IsFinalStage = false;
		var s2 = Def("s2"); s2.SeriesId = "s"; s2.Stage = 2; s2.IsFinalStage = false;
		Assert.IsTrue(ResearchCatalogValidator.Validate(new[] { s1, s2 }).Exists(p => p.Contains("최종 단계")));

		var speed = Def("speed"); speed.Category = ResearchCategory.Unit; speed.Effects.Add(ResearchEffect.EconomyRate(EconomyTarget.ResearchSpeed, 0.1));
		Assert.IsTrue(ResearchCatalogValidator.Validate(new[] { speed }).Exists(p => p.Contains("유닛 작업 특화")));
	}

	[Test]
	public void LegacyQueueSignature_StillWorksAndRequiresCompletedPrerequisite()
	{
		var ledger = new GlobalResearchLedger();
		var one = Def("one"); var two = Def("two"); two.PrerequisiteIds.Add("one");
		ledger.RegisterDefinition(one); ledger.RegisterDefinition(two);
		var q = new FacilityResearchQueue(1, ledger);
		var acc = Accounts();
		Assert.AreEqual(ResearchEnqueueBlock.None, q.TryEnqueue(one, acc, true, true, 1.0, out _));
		Assert.AreEqual(ResearchEnqueueBlock.PrerequisiteMissing, q.TryEnqueue(two, acc, true, true, 1.0, out _), "명세 §13-1 — 선행 예약 중 후속 예약 허용 문구는 완료 기준으로 맞췄다");
	}

	// ── 연구 창 뷰모델 · 트리 배치 ──

	[Test]
	public void TreeLayout_ColumnsFollowVisiblePrerequisiteDepth_HiddenPrerequisitesDoNotCount()
	{
		var a = Def("a"); var b = Def("b"); var c = Def("c");
		b.PrerequisiteIds.Add("a"); c.PrerequisiteIds.Add("b");
		var layout = ResearchTreeLayout.Compute(new[] { a, b, c });
		Assert.AreEqual(0, layout["a"].col);
		Assert.AreEqual(1, layout["b"].col);
		Assert.AreEqual(2, layout["c"].col);

		var x = Def("x"); x.PrerequisiteIds.Add("hidden_root"); // 공개되지 않은 선행은 열 계산에도 쓰지 않는다
		Assert.AreEqual(0, ResearchTreeLayout.Compute(new[] { x })["x"].col);
	}

	[Test]
	public void ViewModel_DescribesAvailableLockedReservedWaitingAndCompletedCards()
	{
		var w = new FakeWorld();
		var ledger = new GlobalResearchLedger();
		var first = Def("first", name: "체력 1단계"); var second = Def("second", name: "체력 2단계"); second.PrerequisiteIds.Add("first");
		ledger.RegisterDefinition(first); ledger.RegisterDefinition(second);
		var q = new FacilityResearchQueue(7, ledger) { FacilityFloor = 1 };
		var acc = Accounts();

		var avail = ResearchViewModel.Describe(first, ledger, w, 1, id => 2, null);
		Assert.AreEqual(ResearchCardKind.Available, avail.Kind);
		var locked = ResearchViewModel.Describe(second, ledger, w, 1, id => 2, null);
		Assert.AreEqual(ResearchCardKind.PrerequisiteLocked, locked.Kind);
		StringAssert.Contains("체력 1단계", locked.Message);

		q.TryEnqueue(first, Ctx(w, 1), acc, 1.0, out _);
		var reserved = ResearchViewModel.Describe(first, ledger, w, 1, id => 2, queue => string.Empty);
		Assert.AreEqual(ResearchCardKind.Reserved, reserved.Kind);
		Assert.AreEqual(2, reserved.FacilityNumber, "카드에 시설 번호가 상시 표시된다");
		Assert.AreEqual(1, reserved.QueueOrder);

		var waiting = ResearchViewModel.Describe(first, ledger, w, 1, id => 2, queue => "작업자 없음");
		Assert.AreEqual(ResearchCardKind.Waiting, waiting.Kind);
		Assert.AreEqual("작업자 없음", waiting.WaitReason);

		q.TickResearch(5.0, OneWorker, true, 1.0, 1.0, acc);
		var running = ResearchViewModel.Describe(first, ledger, w, 1, id => 2, queue => string.Empty);
		Assert.AreEqual(ResearchCardKind.InProgress, running.Kind);
		Assert.AreEqual(0.5, running.Progress01, 1e-6);

		q.TickResearch(5.0, OneWorker, true, 1.0, 1.0, acc);
		Assert.AreEqual(ResearchCardKind.Completed, ResearchViewModel.Describe(first, ledger, w, 1, id => 2, null).Kind);
	}

	// ── 사례 10. 인류 방해 ──

	[Test]
	public void Case10_DisruptionIsLimitedToOneKindPerWave_AndKeepsHeadcount()
	{
		HumanDisruptionSystem.Reset();
		Assert.IsFalse(HumanDisruptionSystem.TryPlan(HumanDisruptionKind.WeakenHp, 3, false, out _), "연구 전에는 사용할 수 없다");
		Assert.IsTrue(HumanDisruptionSystem.TryPlan(HumanDisruptionKind.WeakenHp, 3, true, out _));
		Assert.IsFalse(HumanDisruptionSystem.TryPlan(HumanDisruptionKind.DisruptMental, 3, true, out string msg), "같은 웨이브에 다른 종류를 다시 시도하면 거부");
		StringAssert.Contains("이미", msg);
		Assert.AreEqual(HumanDisruptionKind.WeakenHp, HumanDisruptionSystem.PlannedKindFor(3));
		Assert.AreEqual(HumanDisruptionKind.None, HumanDisruptionSystem.PlannedKindFor(4), "다음 웨이브에는 영향이 없다");
		Assert.IsTrue(HumanDisruptionSystem.TryPlan(HumanDisruptionKind.ArrivalDelay, 4, true, out _));
		Assert.Greater(HumanDisruptionSystem.ArrivalDelayFor(4), 0f);
		Assert.AreEqual(0f, HumanDisruptionSystem.ArrivalDelayFor(3));

		Assert.AreEqual(70f, HumanDisruptionSystem.ReduceHpIfFull(100f, 100f, 0.3f), 1e-4);
		Assert.AreEqual(50f, HumanDisruptionSystem.ReduceHpIfFull(50f, 100f, 0.3f), 1e-4, "가득 차지 않은 대상은 그대로");
		Assert.AreEqual(1f, HumanDisruptionSystem.ReduceHpIfFull(100f, 100f, 5f), 1e-4, "죽이지 않는다");

		var full = UnityEngine.ScriptableObject.CreateInstance<Human>();
		var hurt = UnityEngine.ScriptableObject.CreateInstance<Human>();
		try
		{
			full.maxHp = 100f; full.hp = 100f; hurt.maxHp = 100f; hurt.hp = 40f;
			int affected = HumanDisruptionSystem.ApplyToDepartingMembers(new[] { full, hurt }, 3);
			Assert.AreEqual(1, affected);
			Assert.AreEqual(70f, full.hp, 1e-4);
			Assert.AreEqual(40f, hurt.hp, 1e-4);
		}
		finally { UnityEngine.Object.DestroyImmediate(full); UnityEngine.Object.DestroyImmediate(hurt); HumanDisruptionSystem.Reset(); }
	}

	// 도착 지연은 쓰는 순간 웨이브 타이머를 되돌려 게이지가 뒤로 밀리고, 파티가 성문을 떠나면 방해는 닫힌다.
	[Test]
	public void ArrivalDelay_PushesTheWaveGaugeBack_AndClosesAfterDeparture()
	{
		HumanDisruptionSystem.Reset();
		var data = UnityEngine.ScriptableObject.CreateInstance<GrimArchive.Wave.WaveData>();
		try
		{
			data.waveCooldown = 60f;
			var manager = new GrimArchive.Wave.HumanWaveManager { targetSpawner = new GrimArchive.Wave.WaveSpawner { waveData = data } };
			manager.cooldownTimer = 30f;
			Assert.AreEqual(0.5f, manager.WaveProgress01, 1e-4);

			Assert.IsTrue(manager.TryUseDisruption(HumanDisruptionKind.ArrivalDelay, true, out _));
			Assert.AreEqual(30f + HumanDisruptionSystem.ArrivalDelaySeconds, manager.cooldownTimer, 1e-4);
			Assert.AreEqual(1f / 3f, manager.WaveProgress01, 1e-4, "게이지가 뒤로 밀린다");
			Assert.IsFalse(manager.TryUseDisruption(HumanDisruptionKind.ArrivalDelay, true, out _), "웨이브당 한 번");
			Assert.AreEqual(40f, manager.cooldownTimer, 1e-4, "두 번 밀리지 않는다");

			HumanDisruptionSystem.Reset();
			var departed = typeof(GrimArchive.Wave.HumanWaveManager).GetMethod("OnDungeonEntranceArrivedAtStairs",
				System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
			departed.Invoke(manager, new object[] { new List<Human>() });
			Assert.IsFalse(manager.TryUseDisruption(HumanDisruptionKind.WeakenHp, true, out _), "성문을 떠난 뒤에는 쓸 수 없다");

			manager.currentState = GrimArchive.Wave.WaveState.Running;
			Assert.IsFalse(manager.CanUseDisruption, "진행 중인 웨이브에는 쓸 수 없다");
		}
		finally { UnityEngine.Object.DestroyImmediate(data); HumanDisruptionSystem.Reset(); }
	}

	// 입구 시퀀스 중에 지연을 쓰면 계단으로 나서는 시점도 같은 만큼 늦어진다.
	[Test]
	public void ArrivalDelay_ExtendsTheEntranceWait()
	{
		var session = new GameSession();
		var human = UnityEngine.ScriptableObject.CreateInstance<Human>();
		try
		{
			human.maxHp = 100f; human.hp = 100f;
			var party = new Party("p", "테스트 파티");
			party.Members.Add(human);
			human.party = party;

			int departures = 0;
			System.Action<List<Human>> onDeparture = _ => departures++;
			var entrance = new GrimArchive.Wave.DungeonEntranceSystem();
			entrance.Begin(session, party, 6, 24, 40);
			entrance.Update(session, 1000f, 100f, onDeparture); // 집결 상한을 넘겨 대기 단계로
			entrance.Delay(10f);
			entrance.Update(session, GrimArchive.Wave.DungeonEntranceSystem.WaitSeconds + 9.9f, 100f, onDeparture);
			Assert.AreEqual(0, departures, "늘어난 대기가 끝나기 전에는 나서지 않는다");
			entrance.Update(session, 0.2f, 100f, onDeparture);
			Assert.AreEqual(1, departures);
		}
		finally { UnityEngine.Object.DestroyImmediate(human); }
	}
}
#endif
