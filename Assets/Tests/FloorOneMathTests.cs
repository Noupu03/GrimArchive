#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 1층 장난감 왕국 순수 계산(FloorOneMath)·생산 규칙·유닛 종류 해석 테스트 — 문서 수치가 있는 것은 문서 값으로 고정한다.
// 스킬 시전·소환·함정 발동처럼 세션이 필요한 것은 플레이 확인 대상이다(구현현황 문서 체크리스트).
// ========================================================================
public class FloorOneMathTests
{
	[Test]
	public void Matryoshka_LayerBreaksOncePerHit_OverflowDiscarded()
	{
		var r = FloorOneMath.ApplyLayerHit(10f, 50f, 3, 999f);
		Assert.AreEqual(50f, r.hp);
		Assert.AreEqual(2, r.layersLeft);
		Assert.IsTrue(r.layerBroken);
	}

	[Test]
	public void Matryoshka_LastLayerTakesFullDamage()
	{
		var r = FloorOneMath.ApplyLayerHit(10f, 50f, 1, 30f);
		Assert.AreEqual(-20f, r.hp);
		Assert.AreEqual(1, r.layersLeft);
		Assert.IsFalse(r.layerBroken);
	}

	[Test]
	public void Barrier_AbsorbsFirst()
	{
		var r = FloorOneMath.AbsorbBarrier(40f, 25f);
		Assert.AreEqual(15f, r.barrierLeft);
		Assert.AreEqual(0f, r.remaining);
		r = FloorOneMath.AbsorbBarrier(10f, 25f);
		Assert.AreEqual(0f, r.barrierLeft);
		Assert.AreEqual(15f, r.remaining);
	}

	[Test]
	public void Decoy_SplitsByFraction()
	{
		var r = FloorOneMath.SplitDecoy(100f, 0.3f);
		Assert.AreEqual(70f, r.toKing, 1e-4f);
		Assert.AreEqual(30f, r.toDecoy, 1e-4f);
	}

	[Test]
	public void Kick_StopsAtFirstBlockedTile_ReportsSecondStepBlocker()
	{
		var blocked = new HashSet<Vector2Int> { new Vector2Int(3, 0) };
		var r = FloorOneMath.KnockbackPath(new Vector2Int(0, 0), new Vector2Int(1, 0), 2, p => !blocked.Contains(p));
		Assert.AreEqual(new Vector2Int(2, 0), r.final);
		Assert.AreEqual(new Vector2Int(3, 0), r.blockedTile);
		Assert.AreEqual(2, r.blockedStep);
	}

	[Test]
	public void Kick_FreePath_MovesFullDistance()
	{
		var r = FloorOneMath.KnockbackPath(new Vector2Int(0, 0), new Vector2Int(1, 1), 2, p => true);
		Assert.AreEqual(new Vector2Int(3, 3), r.final);
		Assert.IsNull(r.blockedTile);
	}

	[Test]
	public void Spin_StartsFromTargetDirection_Clockwise()
	{
		var order = FloorOneMath.SpinOrder(new Vector2Int(1, 0));
		Assert.AreEqual(8, order.Count);
		Assert.AreEqual(new Vector2Int(1, 0), order[0]);
		Assert.AreEqual(new Vector2Int(1, -1), order[1]);
		Assert.AreEqual(new Vector2Int(1, 1), order[7]);
	}

	[Test]
	public void RingAround_1x2Body_Has10Cells_StartsNorth()
	{
		var ring = FloorOneMath.RingAround(new Vector2Int(0, 0), new Vector2Int(1, 2), Vector2Int.up);
		Assert.AreEqual(10, ring.Count);
		Assert.AreEqual(new Vector2Int(0, 2), ring[0]);
	}

	[Test]
	public void Stagger_Base02_ShortenedByResistance()
	{
		Assert.AreEqual(0.2f, FloorOneMath.StaggerSeconds(0.2f, 0f), 1e-5f);
		Assert.AreEqual(0.1f, FloorOneMath.StaggerSeconds(0.2f, 100f), 1e-5f);
		Assert.AreEqual(0.2f, FloorOneMath.StaggerSeconds(0.2f, -50f), 1e-5f);
	}

	[Test]
	public void Stationary_IntervalShrinks_ToMinimum()
	{
		Assert.AreEqual(1f, FloorOneMath.StationaryIntervalMultiplier(0, 0.1f, 0.6f), 1e-5f);
		Assert.AreEqual(0.8f, FloorOneMath.StationaryIntervalMultiplier(2, 0.1f, 0.6f), 1e-5f);
		Assert.AreEqual(0.6f, FloorOneMath.StationaryIntervalMultiplier(9, 0.1f, 0.6f), 1e-5f);
	}

	[Test]
	public void LeapBack_MovesAwayUntilBlocked()
	{
		var blocked = new HashSet<Vector2Int> { new Vector2Int(-3, 0) };
		Assert.AreEqual(new Vector2Int(-2, 0), FloorOneMath.LeapBack(new Vector2Int(0, 0), new Vector2Int(1, 0), 3, p => !blocked.Contains(p)));
	}

	[Test]
	public void Behind_IsOppositeSideOfAttacker()
	{
		Assert.AreEqual(new Vector2Int(2, 0), FloorOneMath.BehindTile(new Vector2Int(0, 0), new Vector2Int(1, 0)));
	}

	[Test]
	public void Ultimate_OncePerBattle_BelowThreshold()
	{
		Assert.IsTrue(FloorOneMath.CanUseUltimate(0.5f, 0.5f, false));
		Assert.IsFalse(FloorOneMath.CanUseUltimate(0.51f, 0.5f, false));
		Assert.IsFalse(FloorOneMath.CanUseUltimate(0.1f, 0.5f, true));
	}

	[Test]
	public void Summon_MaxTwoPerKind()
	{
		Assert.IsTrue(FloorOneMath.CanSummonMore(1, FloorOneTuning.SummonMaxPerKind));
		Assert.IsFalse(FloorOneMath.CanSummonMore(2, FloorOneTuning.SummonMaxPerKind));
	}

	[Test]
	public void SummonSpot_PreferredBlocked_PicksNearestPlaceable()
	{
		var room = new RectInt(0, 0, 10, 10);
		var spot = FloorOneMath.FindSummonSpot(new Vector2Int(1, 1), new Vector2Int(3, 3), room, p => p.x >= 5);
		Assert.IsTrue(spot.HasValue);
		Assert.AreEqual(5, spot.Value.x, "막힌 쪽을 넘어 가장 가까운(체비셰프 4) 자리");
		Assert.LessOrEqual(Mathf.Abs(spot.Value.y - 1), 4);
		Assert.IsNull(FloorOneMath.FindSummonSpot(new Vector2Int(1, 1), new Vector2Int(3, 3), room, p => false));
	}

	[Test]
	public void ToyRules_TumblerUnlocked_GolemAndTowerExcluded_KingCostsMore()
	{
		var rules = FloorOneBuildings.CreateToyRules();
		var byClass = new Dictionary<string, ProductionRule>();
		foreach (var r in rules) byClass[r.targetUnitTypeName] = r;
		Assert.IsFalse(byClass[nameof(ToyTumblerGuard)].requiresSpeciesUnlock);
		Assert.IsTrue(byClass[nameof(ToyNutcracker)].requiresSpeciesUnlock);
		Assert.IsFalse(byClass.ContainsKey(nameof(ToyRagGolem)));
		Assert.IsFalse(byClass.ContainsKey(nameof(ToyMarbleTower)));
		Assert.Greater(byClass[nameof(ToyKing)].costs[0].amount, byClass[nameof(ToyTumblerGuard)].costs[0].amount);
		// 1×2 유닛(반창고 구급차)은 임시 차단 중이면 생산 목록에 없고, 풀리면 1×2 몸체로 돌아온다.
		if (FloorOneUnitNames.TwoTileUnitSpawnBlocked) Assert.IsFalse(byClass.ContainsKey(nameof(ToyBandageAmbulance)));
		else Assert.AreEqual(new Vector2Int(1, 2), byClass[nameof(ToyBandageAmbulance)].footprint);
	}

	[Test]
	public void TwoTileUnitSpawnBlock_OnlyHitsOneByTwoMobileUnits()
	{
		Assert.AreEqual(FloorOneUnitNames.TwoTileUnitSpawnBlocked, FloorOneUnitNames.IsSpawnBlocked(new ToyBandageAmbulance()));
		Assert.IsFalse(FloorOneUnitNames.IsSpawnBlocked(new ToyMarbleTower()), "구조물인 망루는 1×2여도 대상이 아니다");
		Assert.IsFalse(FloorOneUnitNames.IsSpawnBlocked(new ToyTumblerGuard()));
		Assert.IsFalse(FloorOneUnitNames.IsSpawnBlocked(new ToyRagGolem()));
		Assert.IsFalse(FloorOneUnitNames.IsSpawnBlocked(null));
	}

	[Test]
	public void UnitTypeFactory_ResolvesClassNames()
	{
		Assert.IsInstanceOf<ToyBallerina>(FloorOneBuildings.CreateUnitType(nameof(ToyBallerina)));
		Assert.IsNull(FloorOneBuildings.CreateUnitType("NoSuchUnitType"));
		Assert.IsNull(FloorOneBuildings.CreateUnitType(nameof(FloorOneBuildings)));
	}

	[Test]
	public void LayoutTypes_MapToToyUnits()
	{
		Assert.IsInstanceOf<ToyTumblerGuard>(FloorOneUnitNames.FromLayoutType("toy_guard"));
		Assert.IsInstanceOf<ToyKing>(FloorOneUnitNames.FromLayoutType("toy_king"));
		Assert.IsNull(FloorOneUnitNames.FromLayoutType("obj_clock"));
		Assert.AreEqual(FacilityKind.UnitProduction, FloorOneBuildings.KindOf("obj_clock"));
		Assert.AreEqual(FacilityKind.LifeEnergy, FloorOneBuildings.KindOf("obj_carousel"));
		Assert.AreEqual(FacilityKind.CorpseRefinery, FloorOneBuildings.KindOf("obj_workshop"));
	}

	[Test]
	public void OccupyGate_ThirdRegularInvasionAfterExport()
	{
		var saved = FixedFloorLayout.Current;
		try
		{
			FixedFloorLayout.Current = null;
			Assert.IsTrue(FloorOneWaves.OccupyAllowed(0)); // 레이아웃이 없으면 기존 규칙

			FixedFloorLayout.Current = new FixedFloorLayoutPlan { FloorIndex = 1 };
			FloorOneWaves.Reset();
			Assert.IsFalse(FloorOneWaves.OccupyAllowed(10)); // 반출 전엔 불가
			FloorOneWaves.OnSalvageExported(4); // 정규 침공 4회 출발 뒤 반출
			FloorOneWaves.OnSalvageExported(9); // 첫 반출만 기준
			Assert.IsFalse(FloorOneWaves.OccupyAllowed(4)); // 다음 = 반출 뒤 1번째
			Assert.IsFalse(FloorOneWaves.OccupyAllowed(5)); // 2번째
			Assert.IsTrue(FloorOneWaves.OccupyAllowed(6));  // 3번째 정규 침공
		}
		finally
		{
			FixedFloorLayout.Current = saved;
			FloorOneWaves.Reset();
		}
	}
}
#endif
