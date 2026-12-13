#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using GrimArchive.Wave;
using NUnit.Framework;
using UnityEngine;

// 웨이브 출발 조건 — 편성 계획을 켠 웨이브는 계획이 없을 때 WaveData의 옛 수동 목록으로 대신하지 않고 기다린다.
public class WaveStartTests
{
	private WaveData _data;

	[SetUp]
	public void SetUp()
	{
		_data = ScriptableObject.CreateInstance<WaveData>();
		_data.parties.Add(new WavePartyConfig { faction = PartyFaction.Human, units = new List<WaveUnitGroup> { new WaveUnitGroup { unitTypeName = "도적", count = 1 } } });
	}

	[TearDown]
	public void TearDown() => Object.DestroyImmediate(_data);

	// 맵·방이 없어 계획을 만들 수 없는 상태의 매니저.
	private HumanWaveManager NewManager(bool usePlanner)
	{
		_data.useCompositionPlanner = usePlanner;
		return new HumanWaveManager { targetSpawner = new WaveSpawner { waveData = _data } };
	}

	private static bool IsWaitingForPlan(HumanWaveManager manager)
		=> (bool)typeof(HumanWaveManager).GetMethod("IsWaitingForPlan", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(manager, null);

	[Test]
	public void PlannerOn_WithoutPlan_WaitsInsteadOfUsingTheManualList()
	{
		GameSession previous = GameSession.Instance;
		SetSession(null);
		try
		{
			HumanWaveManager manager = NewManager(true);
			Assert.IsTrue(IsWaitingForPlan(manager), "계획이 없으면 출발을 미룬다");
			Assert.IsEmpty(manager.GetApproachingPartyTypeNames(3), "게이지도 옛 수동 목록을 그리지 않는다");
		}
		finally { SetSession(previous); }
	}

	[Test]
	public void PlannerOff_UsesTheManualList()
	{
		GameSession previous = GameSession.Instance;
		SetSession(null);
		try
		{
			HumanWaveManager manager = NewManager(false);
			Assert.IsFalse(IsWaitingForPlan(manager), "수동 편성은 기다리지 않는다");
			CollectionAssert.AreEqual(new[] { "도적" }, manager.GetApproachingPartyTypeNames(3));
		}
		finally { SetSession(previous); }
	}

	// 1층 1차는 게임 시작과 동시에 입구에 나타난다 — 일반 대기(60초)가 아무리 길어도 짧은 여유만 남기고, 더 짧은 대기는 그대로 따른다.
	[Test]
	public void FloorOneFirstWave_StartsAlmostImmediately()
	{
		Assert.AreEqual(FloorOneWaves.FirstWaveDelaySeconds, FloorOneWaves.FirstWaveCooldown(60f), 0.0001f);
		Assert.AreEqual(0.2f, FloorOneWaves.FirstWaveCooldown(0.2f), 0.0001f);
		Assert.Less(FloorOneWaves.FirstWaveDelaySeconds, 2f, "0층을 걷는 시간을 기다리지 않는다");
	}

	// 타이틀로 나가면(컨테이너 해제) 이전 판의 웨이브 루프가 멈추고, 다음 판의 화면이 이전 판을 읽지 않는다.
	[Test]
	public void Dispose_StopsTheWaveLoop_AndClearsInstance()
	{
		HumanWaveManager manager = NewManager(true);
		PropertyInfo instance = typeof(HumanWaveManager).GetProperty("Instance");
		object previous = instance.GetValue(null);
		instance.SetValue(null, manager);
		try
		{
			manager.Dispose();
			Assert.IsTrue(manager._cts.IsCancellationRequested);
			Assert.IsNull(HumanWaveManager.Instance);
		}
		finally { instance.SetValue(null, previous); }
	}

	// 빌드는 Addressables로만 데이터를 읽는다 — 주소 등록이 빠지면 빌드에서 표가 통째로 비므로 여기서 잡는다.
	[TestCase(AssetKeys.PartyComposition)]
	[TestCase(AssetKeys.LeaderCommands)]
	[TestCase(AssetKeys.WeightEvents)]
	public void DataTables_AreRegisteredInAddressables(string address)
	{
		string guid = File.ReadAllText($"Assets/{address}.json.meta").Split(new[] { "guid: " }, System.StringSplitOptions.None)[1].Substring(0, 32);
		string group = File.ReadAllText("Assets/AddressableAssetsData/AssetGroups/Default Local Group.asset").Replace("\r", string.Empty);
		StringAssert.Contains($"- m_GUID: {guid}\n    m_Address: {address}\n", group);
	}

	private static void SetSession(GameSession session) => typeof(GameSession).GetProperty("Instance").SetValue(null, session);
}
#endif
