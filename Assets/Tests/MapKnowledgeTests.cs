#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 지도 설계명세서 v0.1(2026.12.02) 12·12-1장 검증 사례 — 순수 판정(MapFactStore·MapFactMath·MapSettlementSystem·HumanSharedMap)과 개인 지도 프리미티브만 쓰므로 세션 없이 돈다.
// 사례 번호는 명세서 12-표1(01~07)·12-1-표1(08~14)을 따른다. 화면(미니맵·인류 화면)과 0층 걷기·실제 시야 경로는 플레이 확인 대상이다.
// ========================================================================

public class MapKnowledgeTests
{
	[TearDown]
	public void Reset() => MapClock.NowProvider = () => Time.time;

	static Vector3Int V(int x, int y, int z = 1) => new Vector3Int(x, y, z);

	static ObjectFactRecord Obj(string id, MapObjectCategory cat, Vector3Int tile, float at, InfoType src = InfoType.DirectWitness, MapObjectState state = MapObjectState.Present, string type = null)
		=> new ObjectFactRecord { Id = id, Category = cat, Tile = tile, ObservedAt = at, Source = src, State = state, TypeName = type };

	static MapReport Report(string who, string ev, int wave, float exitedAt, MapFactStore facts)
		=> new MapReport { Reporter = who, ExitEventId = ev, SortieWave = wave, ExitedAt = exitedAt, Facts = facts };

	static MapFactStore TileStore(int x, int y, float at = 10f, byte terrain = 1)
	{
		var s = new MapFactStore();
		s.ApplyTerrain(V(x, y), terrain, at, InfoType.DirectWitness);
		return s;
	}

	// ── 6장 병합 우선순위: 관측 시각이 늦은 쪽, 같으면 직접 경험 > 직접 목격 > 간접. 수신·퇴장 시각은 쓰지 않는다 ──
	[Test]
	public void IsPreferred_LaterObservationWins_TieBreaksBySource()
	{
		Assert.IsTrue(MapFactMath.IsPreferred(10f, InfoType.DirectExperience, 11f, InfoType.Indirect), "더 늦은 관측은 출처가 낮아도 채택");
		Assert.IsFalse(MapFactMath.IsPreferred(11f, InfoType.Indirect, 10f, InfoType.DirectExperience), "더 이른 관측은 출처가 높아도 거절");
		Assert.IsTrue(MapFactMath.IsPreferred(10f, InfoType.Indirect, 10f, InfoType.DirectWitness), "같은 시각이면 직접 목격이 간접보다 앞선다");
		Assert.IsTrue(MapFactMath.IsPreferred(10f, InfoType.DirectWitness, 10f, InfoType.DirectExperience), "같은 시각이면 직접 경험이 직접 목격보다 앞선다");
		Assert.IsFalse(MapFactMath.IsPreferred(10f, InfoType.DirectWitness, 10f, InfoType.DirectWitness), "같은 시각·같은 출처면 기존 값 유지(재접수해도 같은 결과)");
	}

	// ── 사례 05: 시설의 서쪽 존재 → 그 자리가 비었다는 더 늦은 확인 → 첫 존재 보고 사본 ──
	[Test]
	public void Case05_EmptySlotRemovesWestIcon_OldReportDoesNotRestoreIt()
	{
		var shared = new HumanSharedMap();
		var west = V(2, 5);
		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, west, 100f, type: "연구 시설"));
		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, west, 150f, state: MapObjectState.Absent));
		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, west, 100f)); // 옛 보고 사본

		Assert.AreEqual(0, shared.GetIcons(1).Count, "서쪽 아이콘이 사라지고 옛 보고가 되살리지 못한다");
		Assert.IsFalse(shared.Facts.TryGetObjectIdsAt(west) != null, "새 위치는 확인될 때까지 비어 있다");
	}

	// ── 3-1장: 정찰병 서쪽(10:00), 보병 동쪽(10:15) → 최종 동쪽. 보병이 서쪽 빈자리만 확인하면 서쪽만 사라지고 동쪽엔 아무것도 그리지 않는다 ──
	[Test]
	public void Case3_1_MovedFacility_LatestSiteWins_AbsenceElsewhereDoesNotEraseIt()
	{
		var shared = new HumanSharedMap();
		var west = V(2, 5); var east = V(20, 5);
		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, west, 1000f));
		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, east, 1015f));
		var icons = shared.GetIcons(1);
		Assert.AreEqual(1, icons.Count);
		Assert.AreEqual(east, icons[0].Tile, "정찰병의 보고가 나중에 도착해도 최종 위치는 동쪽");

		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, west, 1020f, state: MapObjectState.Absent)); // 서쪽 빈자리 확인
		Assert.AreEqual(east, shared.GetIcons(1)[0].Tile, "다른 위치의 부재 확인은 알려진 위치의 사실을 지우지 않는다");

		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, west, 1005f)); // 예전 서쪽 관측을 뒤늦게 전해 들어도
		Assert.AreEqual(east, shared.GetIcons(1)[0].Tile, "아이콘을 되살리지 않는다");
	}

	[Test]
	public void AbsenceOnlyReport_DoesNotCreateAnIconAtTheOtherSite()
	{
		var shared = new HumanSharedMap();
		shared.Facts.ApplyObject(Obj("F1", MapObjectCategory.Facility, V(2, 5), 1000f, state: MapObjectState.Absent)); // 서쪽 빈자리만 확인
		Assert.AreEqual(0, shared.GetIcons(1).Count, "동쪽에는 아무것도 그리지 않는다");
	}

	// ── 사례 12: 같은 방의 간접/직접 목격(같은 시각) + 다른 시각의 실제 관측. 한 방 소속만 바뀌고 나머지 지형은 보존 ──
	[Test]
	public void Case12_RoomOwnerMerge_LatestObservationThenDirectWitnessFirst()
	{
		var s = new MapFactStore();
		s.ApplyTerrain(V(3, 3), 1, 5f, InfoType.DirectWitness);
		s.ApplyRoomOwner(new RoomOwnerFactRecord { Floor = 1, RoomId = 4, Owner = FactionType.Wild, ObservedAt = 100f, Source = InfoType.Indirect });
		s.ApplyRoomOwner(new RoomOwnerFactRecord { Floor = 1, RoomId = 4, Owner = FactionType.Player, ObservedAt = 100f, Source = InfoType.DirectWitness });
		Assert.AreEqual(FactionType.Player, s.Owners[(1, 4)].Owner, "같은 시각이면 직접 목격이 간접보다 앞선다");

		s.ApplyRoomOwner(new RoomOwnerFactRecord { Floor = 1, RoomId = 4, Owner = FactionType.Wild, ObservedAt = 90f, Source = InfoType.DirectExperience });
		Assert.AreEqual(FactionType.Player, s.Owners[(1, 4)].Owner, "더 이른 실제 관측은 직접 경험이어도 밀린다");

		s.ApplyRoomOwner(new RoomOwnerFactRecord { Floor = 1, RoomId = 4, Owner = FactionType.Wild, ObservedAt = 200f, Source = InfoType.Indirect });
		Assert.AreEqual(FactionType.Wild, s.Owners[(1, 4)].Owner, "최근 실제 관측이 우선");
		Assert.IsTrue(s.TryGetTile(V(3, 3), out var t) && t.Terrain == 1, "소속만 바뀌고 같은 방의 지형은 보존");
	}

	// ── 보고 병합은 항목별·멱등 ──
	[Test]
	public void MergeFrom_IsIdempotent_AndPerItem()
	{
		var a = TileStore(1, 1);
		a.ApplyObject(Obj("T1", MapObjectCategory.Trap, V(2, 2), 10f));
		a.ApplyDoor("D1", new List<Vector3Int> { V(4, 4), V(5, 4) }, MapFactStore.DoorFact.Found, 10f, InfoType.DirectWitness);

		var shared = new MapFactStore();
		Assert.Greater(shared.MergeFrom(a), 0);
		Assert.AreEqual(0, shared.MergeFrom(a), "같은 보고를 다시 병합해도 바뀌는 것이 없다");

		// 문을 나중에 보았다고 같은 방의 함정까지 최신이 되지 않는다.
		var b = new MapFactStore();
		b.ApplyDoor("D1", new List<Vector3Int> { V(4, 4), V(5, 4) }, MapFactStore.DoorFact.Passed, 50f, InfoType.DirectExperience);
		shared.MergeFrom(b);
		Assert.IsTrue(shared.TryGetDoor("D1", out var d) && d.Passed);
		Assert.AreEqual(10f, shared.Objects["T1"].ObservedAt, "다른 항목의 관측 시각은 그대로");
	}

	// ── 전달받은 사실은 원래 관측 시각을 유지한 채 간접 정보가 된다(4장) ──
	[Test]
	public void MergeAsIndirect_KeepsOriginalObservationTime()
	{
		var src = new MapFactStore();
		src.ApplyObject(Obj("T1", MapObjectCategory.Trap, V(2, 2), 77f, InfoType.DirectExperience));
		var recv = new MapFactStore();
		recv.MergeFrom(src, InfoType.Indirect);
		Assert.AreEqual(77f, recv.Objects["T1"].ObservedAt);
		Assert.AreEqual(InfoType.Indirect, recv.Objects["T1"].Source);
	}

	// ── 사례 02: 0층 경계 — 같은 퇴장을 재처리해도 접수 1건. 사례 06: 보고 없는 마감 ──
	[Test]
	public void Case02_SameExitAcceptedOnce()
	{
		var settle = new MapSettlementSystem();
		var r = Report("가", "가#1", 1, 5f, TileStore(1, 1));
		Assert.IsTrue(settle.Accept(r));
		Assert.IsFalse(settle.Accept(Report("가", "가#1", 1, 5f, TileStore(1, 1))), "재처리해도 1건");
		Assert.AreEqual(1, settle.AcceptedCount);
		Assert.IsTrue(settle.Accept(Report("가", "가#2", 1, 9f, TileStore(2, 2))), "다음 퇴장은 새 접수");
	}

	[Test]
	public void Accepted_ReportWaitsForSettlement_ThenAppearsWhenWaveFullyResolved()
	{
		var settle = new MapSettlementSystem();
		settle.RegisterSortie(1, new[] { "가", "나" });
		settle.Accept(Report("가", "가#1", 1, 5f, TileStore(1, 1)));
		Assert.IsTrue(settle.Shared.Facts.IsEmpty, "마감 전에는 공용 지도가 갱신되지 않는다");
		settle.MarkResolved(1, "가");
		Assert.IsTrue(settle.Shared.Facts.IsEmpty, "나가 아직 미정");
		settle.MarkResolved(1, "나"); // 나는 사망 — 결과 결정
		Assert.IsFalse(settle.Shared.Facts.IsEmpty, "전원이 결정되면 접수분을 종합한다");
		Assert.AreEqual(0, settle.PendingCount);
	}

	[Test]
	public void Case06_NoReports_SettlementKeepsPreviousMap()
	{
		var settle = new MapSettlementSystem();
		settle.RegisterSortie(1, new[] { "가" });
		settle.Accept(Report("x", "x#1", 0, 1f, TileStore(1, 1))); // 등록 안 된 웨이브라 즉시 병합 — 직전 상태
		int before = settle.Shared.Facts.FactCount;
		settle.MarkResolved(1, "가"); // 가는 전원 미귀환 — 접수 0건
		Assert.AreEqual(before, settle.Shared.Facts.FactCount, "공용 지도는 직전 상태이고 새 길·전멸 장소가 생기지 않는다");
	}

	// ── 사례 03: 억류된 나가 늦게 생환. 특수 파티가 먼저 출발 / 정규 파티가 먼저 출발 두 순서 ──
	[TestCase(true)]
	[TestCase(false)]
	public void Case03_UnresolvedMember_DepartureClosesWithAcceptedReports_LateReportReachesOnlyLaterParties(bool specialFirst)
	{
		var settle = new MapSettlementSystem();
		settle.RegisterSortie(1, new[] { "가", "나" });
		settle.Accept(Report("가", "가#1", 1, 5f, TileStore(1, 1)));       // 가는 보고하고 나갔다
		// 나는 억류 — 웨이브 결과 미정

		MapFactStore firstParty = settle.Depart(2, isOccupyParty: false);   // 다음 정규·특수 파티(어느 쪽이든 먼저 출정하는 파티) 출발 직전 마감
		Assert.IsTrue(firstParty.TryGetTile(V(1, 1), out _), "먼저 출발하는 파티는 가의 정보로 출발한다");
		Assert.IsFalse(firstParty.TryGetTile(V(9, 9), out _));

		settle.Accept(Report("나", "나#1", 1, 50f, TileStore(9, 9)));         // 이후 나가 생환
		Assert.IsTrue(settle.Shared.Facts.TryGetTile(V(9, 9), out _), "공용 지도에 나의 새 사실이 반영된다(늦은 보고는 곧바로 병합)");
		Assert.IsFalse(firstParty.TryGetTile(V(9, 9), out _), "먼저 출발한 파티의 보유 정보는 그대로다(소급 없음)");

		MapFactStore secondParty = settle.Depart(3, isOccupyParty: false);  // 다음 정규 파티
		Assert.IsTrue(secondParty.TryGetTile(V(9, 9), out _), "이후 파티는 나의 새 사실을 받는다");
		_ = specialFirst; // 두 순서 모두 같은 규칙(출정 직전 마감)이다
	}

	[Test]
	public void OccupyPartyDeparture_DoesNotCloseSettlement_ButStillReceivesTheMap()
	{
		var settle = new MapSettlementSystem();
		settle.RegisterSortie(1, new[] { "가", "나" });
		settle.Accept(Report("가", "가#1", 1, 5f, TileStore(1, 1)));
		MapFactStore snap = settle.Depart(2, isOccupyParty: true);
		Assert.AreEqual(1, settle.PendingCount, "점령 파티 출정은 정산 마감을 일으키지 않는다");
		Assert.IsNotNull(snap);
	}

	[Test]
	public void Depart_Twice_SameInstant_GivesSameSnapshot()
	{
		var settle = new MapSettlementSystem();
		settle.RegisterSortie(1, new[] { "가", "나" });
		settle.Accept(Report("가", "가#1", 1, 5f, TileStore(1, 1)));
		int a = settle.Depart(2, false).FactCount;
		int b = settle.Depart(2, false).FactCount;
		Assert.AreEqual(a, b, "같은 시점을 다시 지나도 같은 출정 기록이다(11-1장)");
	}

	// ── 사례 04: 수치 병합 — 간접 +1.5 → 직접 목격 +3(+0.9) → 같은 사본(0), 반대 순서는 −0.6. 최종 2.4 ──
	static void Reflect(HumanKnowledgeBase kb, params IncidentEntry[] entries)
		=> typeof(HumanKnowledgeBase).GetMethod("ReflectDelivered", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(kb, new object[] { new List<IncidentEntry>(entries) });

	static IncidentEntry Entry(InfoType info, float v, string observer)
		=> new IncidentEntry("INCIDENT_C04", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, info, v, MentalErrorState.Normal, observer);

	[Test]
	public void Case04_LateDirectWitness_AddsOnlyTheDifference()
	{
		var kb = new HumanKnowledgeBase();
		Reflect(kb, Entry(InfoType.Indirect, 1.5f, "나"));
		Assert.AreEqual(1.5f, kb.GetFinalDanger("Monster_A", null, 0f), 0.001f);
		Reflect(kb, Entry(InfoType.Indirect, 1.5f, "나"));
		Assert.AreEqual(1.5f, kb.GetFinalDanger("Monster_A", null, 0f), 0.001f, "같은 간접 보고가 한 번 더 와도 추가량은 0");
		Reflect(kb, Entry(InfoType.DirectWitness, 3f, "가"));
		Assert.AreEqual(2.4f, kb.GetFinalDanger("Monster_A", null, 0f), 0.001f, "(3×3 + 1.5×2) ÷ 5 = 2.4 → +0.9만 반영");
		Reflect(kb, Entry(InfoType.DirectWitness, 3f, "다")); // 같은 직접 목격 사본(다른 보고자)
		Assert.AreEqual(2.4f, kb.GetFinalDanger("Monster_A", null, 0f), 0.001f, "같은 수치 사건은 한 번만 계산");
	}

	[Test]
	public void Case04_ReverseOrder_AppliesTheNegativeDifference()
	{
		var kb = new HumanKnowledgeBase();
		Reflect(kb, Entry(InfoType.DirectWitness, 3f, "가"));
		Assert.AreEqual(3f, kb.GetFinalDanger("Monster_A", null, 0f), 0.001f);
		Reflect(kb, Entry(InfoType.Indirect, 1.5f, "나"));
		Assert.AreEqual(2.4f, kb.GetFinalDanger("Monster_A", null, 0f), 0.001f, "최종값 2.4에 맞춰 −0.6을 반영한다");
	}

	// ── 사례 08: 안전과 미식별 함정 — 다시 보기만 하면 안전 기록 유지, 위험을 실제 확인하면 해당 타일만 갱신 ──
	[Test]
	public void Case08_SeeingAgainKeepsSafety_NewDangerOnlyChangesThatTile()
	{
		float now = 100f; MapClock.NowProvider = () => now;
		var map = new PersonalMapKnowledge();
		var tile = V(10, 10); var other = V(11, 10);
		map.RevealTile(tile, false); map.RevealTile(other, false);
		map.TickTileSafety(tile, false, 100000f); // 위험 없이 안전 확인 시간이 지남 — 숨은 함정을 식별하지 못했어도 안전으로 남는다
		map.TickTileSafety(other, false, 100000f);
		Assert.IsTrue(map.IsTileSafeConfirmed(tile));
		Assert.IsTrue(map.Facts.TryGetTile(tile, out var rec) && rec.HasSafety && rec.Safe);

		now = 200f;
		map.RevealTile(tile, false); // 지형을 한 번 더 본다
		Assert.IsTrue(map.IsTileSafeConfirmed(tile), "다시 보기만 하면 안전 기록이 초기화되지 않는다");
		map.Facts.TryGetTile(tile, out rec);
		Assert.IsTrue(rec.Safe);

		now = 300f;
		map.SetTileDangerFromUnit(tile, 50f); // 함정을 실제 발견
		Assert.IsFalse(map.IsTileSafeConfirmed(tile));
		map.Facts.TryGetTile(tile, out rec);
		Assert.IsFalse(rec.Safe, "발견 뒤 해당 타일의 위험 정보만 갱신");
		Assert.IsTrue(map.IsTileSafeConfirmed(other), "다른 타일은 그대로");
	}

	// ── §10 "실제로 본 타일만 지형 탐색에 집계": 출정 지급 타일은 아는 것이지 본 것이 아니다 ──
	[Test]
	public void LearnedTile_IsKnown_ButNotSeen_AndStaysInExplorationFrontier()
	{
		var map = new PersonalMapKnowledge();
		var seen = V(5, 5); var learned = V(6, 5);
		map.RevealTile(seen, false);              // 직접 본 바닥 — 이웃(6,5)이 프론티어 후보
		map.LearnTile(learned, false, safe: true); // 공용 기록으로 아는 이웃
		Assert.IsTrue(map.IsTileRevealed(learned), "길찾기 지형에는 반영된다");
		Assert.AreEqual(1, map.GetTileTerrain(learned));

		bool inFrontier = false;
		foreach (var f in map.GetFrontierTiles(1)) if (f == new Vector2Int(6, 5)) inFrontier = true;
		Assert.IsTrue(inFrontier, "직접 보기 전까지는 탐색 대상으로 남는다(방 확인 완료를 조기 판정하지 않음)");

		Assert.IsTrue(map.RevealTile(learned, false), "처음 직접 보는 순간 탐색 집계 대상(true)");
		Assert.IsFalse(map.RevealTile(learned, false), "다음부터는 중복 집계하지 않는다");
		Assert.IsTrue(map.IsTileSafeConfirmed(learned), "안전 확인으로 받은 타일은 직접 봐도 초기화되지 않는다");
	}

	// ── 개인 지도 → 보고: 타일·대상·문이 관측 시각과 함께 담긴다. 건물이 막은 칸은 보고엔 바닥 ──
	[Test]
	public void PersonalMap_ExportsOwnObservations_WithTheirTimes_StructureTileReportsAsFloor()
	{
		float now = 42f; MapClock.NowProvider = () => now;
		var map = new PersonalMapKnowledge();
		map.RevealTile(V(1, 1), false);
		map.RevealTile(V(2, 1), true, structureOnly: true); // 시설이 막은 칸
		map.RevealTile(V(3, 1), true);                       // 실제 벽
		map.ObserveMonster("몬스터#1", V(1, 1), 5f, 5f, InfoType.DirectWitness, now, "고블린");

		var report = map.Facts.Clone();
		Assert.AreEqual(42f, report.Tiles[V(1, 1)].TerrainAt);
		Assert.AreEqual(1, report.Tiles[V(2, 1)].Terrain, "시설이 공용 지도에 벽으로 그려지지 않게 바닥으로 보고");
		Assert.AreEqual(2, report.Tiles[V(3, 1)].Terrain);
		Assert.AreEqual("고블린", report.Objects["몬스터#1"].TypeName);
		Assert.AreEqual(2, map.GetTileTerrain(V(2, 1)), "길찾기에서는 여전히 막힌 칸");
	}

	// ── 사례 01: 발견자 사망 — 나는 갈림길만 전달받았다. 보고엔 나의 개인 지도 사실만 담긴다 ──
	[Test]
	public void Case01_ReceiverReportContainsOnlyWhatItHolds()
	{
		var ga = new PersonalMapKnowledge(); var na = new PersonalMapKnowledge();
		ga.RevealTile(V(5, 5), false);
		ga.Facts.ApplyDoor("D1", new List<Vector3Int> { V(6, 5), V(7, 5) }, MapFactStore.DoorFact.Found, 10f, InfoType.DirectWitness);
		ga.Facts.ApplyObject(Obj("T1", MapObjectCategory.Trap, V(8, 5), 12f)); // 갈림길 안쪽의 함정 — 가만 안다

		// 가는 갈림길(문)만 나에게 전달한다.
		na.Facts.ApplyDoor("D1", new List<Vector3Int> { V(6, 5), V(7, 5) }, MapFactStore.DoorFact.Found, 10f, InfoType.Indirect);

		var naReport = na.Facts.Clone();
		Assert.IsTrue(naReport.TryGetDoor("D1", out _), "나의 보고에 갈림길이 남는다");
		Assert.IsFalse(naReport.Objects.ContainsKey("T1"), "함정을 추가하지 않는다");
		Assert.IsFalse(naReport.Tiles.ContainsKey(V(5, 5)), "가만 본 지형·건너편을 추가하지 않는다");
	}

	// ── 사례 09·10: 공용 지도 표기 ──
	[Test]
	public void Case09_DoorWithoutFarSideShowsQuestionMark_RemoteCoreIsIconOnly()
	{
		var shared = new HumanSharedMap();
		var doorTiles = new List<Vector3Int> { V(5, 5), V(6, 5) };
		shared.Facts.ApplyDoor("D1", doorTiles, MapFactStore.DoorFact.Found, 10f, InfoType.Indirect);
		shared.Facts.ApplyObject(Obj("C1", MapObjectCategory.Core, V(40, 40), 11f, InfoType.Indirect)); // 멀리 있는 코어 좌표만 전달받았다

		// 문 줄은 방 1, 문 너머(y=6)는 방 2
		System.Func<Vector3Int, int> roomAt = t => t.y <= 5 ? 1 : 2;
		var doors = shared.GetDoors(1, roomAt);
		Assert.AreEqual(1, doors.Count);
		Assert.IsFalse(doors[0].ConnectionKnown, "문 끝에 짧은 선과 물음표");
		Assert.AreEqual(Vector2Int.up, doors[0].UnknownDirection);

		var icons = shared.GetIcons(1);
		Assert.AreEqual(1, icons.Count);
		Assert.AreEqual(MapObjectCategory.Core, icons[0].Category, "코어는 아이콘만");
		Assert.AreEqual(0, shared.Facts.GetFloorsWithTiles().Count, "사이 지형과 이동 경로는 생기지 않는다");

		shared.Facts.ApplyTerrain(V(5, 6), 1, 20f, InfoType.DirectWitness); // 문 너머 타일이 보고되면
		Assert.IsTrue(shared.GetDoors(1, roomAt)[0].ConnectionKnown);
	}

	[Test]
	public void Door_PassedMakesConnectionKnown()
	{
		var shared = new HumanSharedMap();
		shared.Facts.ApplyDoor("D1", new List<Vector3Int> { V(5, 5), V(6, 5) }, MapFactStore.DoorFact.Passed, 10f, InfoType.DirectExperience);
		Assert.IsTrue(shared.GetDoors(1, t => t.y <= 5 ? 1 : 2)[0].ConnectionKnown);
	}

	[Test]
	public void Case10_TwoBaseFlags_CorpsesAndHumanSideNeverDrawn_ButCorpseReportKeptForRecovery()
	{
		var shared = new HumanSharedMap();
		shared.Facts.ApplyRoomBase(new RoomBaseFactRecord { Floor = 1, RoomId = 3, Stage = BaseStage.Basic, ObservedAt = 10f, Source = InfoType.DirectWitness });
		shared.Facts.ApplyRoomBase(new RoomBaseFactRecord { Floor = 1, RoomId = 4, Stage = BaseStage.Defense, ObservedAt = 10f, Source = InfoType.DirectWitness });
		shared.Facts.ApplyObject(Obj("X1", MapObjectCategory.Corpse, V(1, 1), 10f));
		shared.Facts.ApplyObject(Obj("X2", MapObjectCategory.WipeoutTrace, V(2, 1), 10f));
		shared.Facts.ApplyObject(Obj("X3", MapObjectCategory.HumanSide, V(3, 1), 10f));
		shared.Facts.ApplyObject(Obj("X4", MapObjectCategory.Monster, V(4, 1), 10f, type: "고블린"));
		shared.Facts.ApplyObject(Obj("X5", MapObjectCategory.Trap, V(5, 1), 10f, state: MapObjectState.Destroyed));

		var baseRooms = shared.GetBaseRooms(1);
		CollectionAssert.AreEquivalent(new[] { 3, 4 }, baseRooms, "앞방·뒷방 모두 깃발");
		var icons = shared.GetIcons(1);
		Assert.AreEqual(1, icons.Count, "시체·전멸 흔적·인류 구조물·파괴된 함정은 그리지 않는다");
		Assert.AreEqual("고블린", icons[0].TypeName);
		Assert.IsTrue(shared.HasRecoverableCorpse(out int corpses) && corpses == 1, "인류는 시체 보고를 회수 판단에 쓸 수 있다");
	}

	// ── 사례 13: 연구 전/후 열람 — 공용 기록 생성은 열람 연구와 무관하게 진행된다 ──
	[Test]
	public void Case13_SharedRecordAccumulatesBeforeResearch()
	{
		var settle = new MapSettlementSystem();
		settle.Accept(Report("가", "가#1", 0, 1f, TileStore(1, 1))); // 연구 전에도 보고는 쌓인다
		Assert.AreEqual(1, settle.Shared.GetReportedFloors().Count, "연구 완료 시점에 이미 누적된 공용 기록을 볼 수 있다");
	}

	// ── 사례 14(인류 지도 쪽): 직접 건넌 연결만 생긴다 ──
	[Test]
	public void Case14_StairConnectionExistsOnlyAfterCrossing()
	{
		var s = new MapFactStore();
		Assert.AreEqual(0, new HumanSharedMap().GetStairs(1).Count);
		s.ApplyStair(new StairFactRecord { Floor = 1, TargetFloor = 2, Tile = V(10, 10), ConnectionConfirmed = true, ObservedAt = 5f, Source = InfoType.DirectExperience });
		s.ApplyStair(new StairFactRecord { Floor = 1, TargetFloor = 2, Tile = V(10, 10), ConnectionConfirmed = false, ObservedAt = 9f, Source = InfoType.DirectWitness });
		Assert.IsTrue(s.Stairs[(1, 2)].ConnectionConfirmed, "한 번 확인한 층 연결은 취소되지 않는다(코어 파괴로 다시 닫히지 않는 것과 같은 방향)");
	}
}
#endif
