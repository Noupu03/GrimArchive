#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 문 재설치·함정 설치가 시설 건설과 같은 현장 작업으로 처리되는 데 쓰는 순수 규칙 — 계획 객체 분류·비용·이름·문 묶음 직사각형.
public class SiteWorkTests
{
	[Test]
	public void SiteKinds_AreSiteWork_AndFacilityKindsAreNot()
	{
		Assert.IsTrue(new BuildingData { Kind = FacilityKind.DoorSite }.IsSiteWork);
		Assert.IsTrue(new BuildingData { Kind = FacilityKind.TrapSite }.IsSiteWork);
		foreach (FacilityKind facility in new[] { FacilityKind.LifeEnergy, FacilityKind.UnitProduction, FacilityKind.CorpseRefinery, FacilityKind.Research, FacilityKind.Dummy })
			Assert.IsFalse(new BuildingData { Kind = facility }.IsSiteWork, facility + "는 시설이다");
	}

	[Test]
	public void SitePlan_IsNeverOperational_AndNotADummy()
	{
		// 계획 객체는 정식 설치 전이라 가동하지 않는다 — 더미가 아니라서 진행 바·작업 현황 대상에서 빠지지 않는다.
		var plan = new BuildingData { Kind = FacilityKind.DoorSite, IsFormallyInstalled = false };
		Assert.IsFalse(plan.IsOperational);
		Assert.IsFalse(plan.IsDummy);
	}

	[Test]
	public void Cost_FollowsTheExistingDoorAndTrapPrices()
	{
		Assert.AreEqual(ResourceManager.DoorRepairLifeEnergyCost, BuildingManager.GetBuildLifeEnergyCostForKind(FacilityKind.DoorSite));
		Assert.AreEqual(ResourceManager.TrapPlaceLifeEnergyCost, BuildingManager.GetBuildLifeEnergyCostForKind(FacilityKind.TrapSite));
		Assert.Greater(ResourceManager.DoorRepairLifeEnergyCost, 0);
		Assert.Greater(ResourceManager.TrapPlaceLifeEnergyCost, 0);
	}

	[Test]
	public void WorkSeconds_ArePositivePlaceholders()
	{
		Assert.AreEqual(BuildingManager.DefaultReinstallSeconds, BuildingManager.DoorSiteWorkSeconds, 1e-9);
		Assert.Greater(BuildingManager.TrapSiteWorkSeconds, 0.0);
	}

	[Test]
	public void Names_AndTaskLabels_AreDistinctFromFacilities()
	{
		Assert.AreEqual("문 재설치", BuildingManager.GetDisplayNameForKind(FacilityKind.DoorSite));
		Assert.AreEqual("함정 설치", BuildingManager.GetDisplayNameForKind(FacilityKind.TrapSite));

		var door = new BuildingData { Kind = FacilityKind.DoorSite, ActiveFieldTask = FacilityFieldTaskKind.Construction };
		var facility = new BuildingData { Kind = FacilityKind.Research, ActiveFieldTask = FacilityFieldTaskKind.Construction };
		Assert.AreEqual("설치", BuildingManager.DescribeTaskName(door));
		Assert.AreEqual("건설", BuildingManager.DescribeTaskName(facility));
	}

	[Test]
	public void DoorGroupBounds_VerticalAndHorizontalLines()
	{
		Assert.IsTrue(DoorSystem.TryGetBounds(new List<Vector2Int> { new Vector2Int(5, 3), new Vector2Int(5, 4) }, out Vector2Int min, out Vector2Int size));
		Assert.AreEqual(new Vector2Int(5, 3), min);
		Assert.AreEqual(new Vector2Int(1, 2), size);

		Assert.IsTrue(DoorSystem.TryGetBounds(new List<Vector2Int> { new Vector2Int(8, 9), new Vector2Int(7, 9) }, out min, out size), "타일 순서와 무관하다");
		Assert.AreEqual(new Vector2Int(7, 9), min);
		Assert.AreEqual(new Vector2Int(2, 1), size);

		var widened = new List<Vector2Int>();
		for (int i = 0; i < 4; i++) widened.Add(new Vector2Int(2, 10 + i));
		Assert.IsTrue(DoorSystem.TryGetBounds(widened, out min, out size), "확장된 1×4 문 묶음");
		Assert.AreEqual(new Vector2Int(1, 4), size);

		Assert.IsTrue(DoorSystem.TryGetBounds(new List<Vector2Int> { new Vector2Int(1, 1) }, out _, out size));
		Assert.AreEqual(Vector2Int.one, size);
	}

	[Test]
	public void DoorGroupBounds_RejectsEmptyOrGappyGroups()
	{
		Assert.IsFalse(DoorSystem.TryGetBounds(null, out _, out _));
		Assert.IsFalse(DoorSystem.TryGetBounds(new List<Vector2Int>(), out _, out _));
		Assert.IsFalse(DoorSystem.TryGetBounds(new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(0, 2) }, out _, out _), "빈 칸이 끼면 직사각형이 아니다");
		Assert.IsFalse(DoorSystem.TryGetBounds(new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 1) }, out _, out _), "대각선");
	}
}
#endif
