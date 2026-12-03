using System;
using System.Collections.Generic;
using UnityEngine;

// 개체 진화(명세서 v0.2 15-1항, 15-2항, 24-2항). 연구 정의·원장·대기열은 연구 명세 v0.2 구현과 함께 Assets/Script/Research/ResearchEngine.cs로 옮겼다.

// ── 개체 진화 (명세서 v0.2 15-1항, 15-2항, 24-2항) ──

[Serializable]
public sealed class EvolutionDefinition
{
	public string EvolutionId;
	public string DisplayName;
	public string ResultSpeciesKey;
	public double BaseSoulShardCost = 100.0;
	public int PresentationDurationSeconds = 2;
	public float TotalMaxHpIncrease = 100f;
	public List<(DetailStat stat, float totalDelta)> TotalFlatStatIncreases = new List<(DetailStat, float)>();
	public Vector2Int PostEvolutionFootprint = Vector2Int.one;
	public int PostEvolutionPopulationCost = 1;
}

public enum EvolutionStartBlock
{
	None,
	AlreadyEvolving,
	NotQualifiedOrUnlocked,
	SoulShardLocked,
	InsufficientSoulShard,
	InsufficientSpace,
	InsufficientRoomPopulation,
}

[Serializable]
public struct SavedUnitCommandSnapshot
{
	public bool HadManualMove;
	public Vector2Int MoveTarget;
	public Unit AttackUnitTarget;
	public Vector3Int? AttackObjectTarget;
	public bool WasHalted;
	public bool WasStandGroundAttack;
	// 보관한 이동 명령이 자동 방어 복귀였는가 — 복원 뒤에도 전투·경계에 밀리는 이동으로 남겨 직접 이동 적용과 구분한다(배치모드 1-6).
	public bool WasDefenseAutoReturn;
}

[Serializable]
public struct EvolutionSessionSnapshot
{
	public string EvolutionId;
	public int PresentationDurationSeconds;
	public double ElapsedSeconds;
	public int AppliedStepCount;
	public float TotalMaxHpIncrease;
	public float AppliedHpSoFar;
	public bool IsCompleted;
	public bool WasKilledMidPresentation;
}

public sealed class EvolutionSession
{
	public const string SpaceInsufficientMessage = "공간이 부족합니다.";
	public const string RoomPopInsufficientMessage = "방 정원이 부족합니다.";

	private const double Epsilon = 1e-9;

	public EvolutionDefinition Definition { get; }
	public SavedUnitCommandSnapshot SavedCommand { get; }
	public int PaidSoulShardAmount { get; }

	public double ElapsedSeconds { get; private set; }
	public int AppliedStepCount { get; private set; }
	public float AppliedHpSoFar { get; private set; }
	public bool IsCompleted { get; private set; }
	public bool WasKilledMidPresentation { get; private set; }
	public bool IsActivePresentation => !IsCompleted && !WasKilledMidPresentation;

	private readonly float[] _appliedStatTotals;

	public EvolutionSession(
		EvolutionDefinition definition,
		int paidSoulShardAmount,
		SavedUnitCommandSnapshot savedCommand)
	{
		Definition = definition ?? throw new ArgumentNullException(nameof(definition));
		PaidSoulShardAmount = paidSoulShardAmount;
		SavedCommand = savedCommand;
		int statCount = Definition.TotalFlatStatIncreases != null ? Definition.TotalFlatStatIncreases.Count : 0;
		_appliedStatTotals = new float[statCount];
	}

	// 진화 버튼 클릭 시 자격·사용 가능 영혼 파편·진화 후 공간·진화 후 방 정원을 모두 검사하고 1회 차감한다(15-1-표1, 15-1-표2).
	public static EvolutionStartBlock TryBeginEvolution(
		EvolutionDefinition def,
		bool isAlreadyEvolving,
		bool isQualifiedAndUnlocked,
		bool isSoulShardSpendUnlocked,
		double costMultiplier,
		ResourceAccount soulShardAccount,
		bool hasPostEvolutionFootprintSpace,
		int currentRoomLivingPop,
		int currentUnitPopCost,
		int roomMaxPop,
		SavedUnitCommandSnapshot commandSnapshotToSave,
		ref double unitCumulativeBaseEvolutionSoulCost,
		out EvolutionSession startedSession,
		out string failureMessage)
	{
		startedSession = null;
		failureMessage = string.Empty;

		if (isAlreadyEvolving)
			return EvolutionStartBlock.AlreadyEvolving;

		if (def == null || !isQualifiedAndUnlocked)
		{
			failureMessage = "진화 자격을 충족하지 않았습니다.";
			return EvolutionStartBlock.NotQualifiedOrUnlocked;
		}

		if (!isSoulShardSpendUnlocked)
		{
			failureMessage = "최초 코어 완전 활성화 전에는 진화할 수 없습니다.";
			return EvolutionStartBlock.SoulShardLocked;
		}

		double discountedCost = Math.Max(0.0, def.BaseSoulShardCost * Math.Max(0.0, costMultiplier));
		int neededSoul = EconomyMath.CeilCost(discountedCost);
		if (soulShardAccount == null || !soulShardAccount.CanAffordInt(neededSoul))
		{
			int avail = soulShardAccount != null ? soulShardAccount.DisplayAvailable : 0;
			failureMessage = EconomyMath.FormatInsufficientNotice(ResourceType.SoulShard, neededSoul, avail);
			return EvolutionStartBlock.InsufficientSoulShard;
		}

		if (!hasPostEvolutionFootprintSpace)
		{
			failureMessage = SpaceInsufficientMessage;
			return EvolutionStartBlock.InsufficientSpace;
		}

		int popAfter = currentRoomLivingPop - currentUnitPopCost + def.PostEvolutionPopulationCost;
		if (popAfter > roomMaxPop)
		{
			failureMessage = RoomPopInsufficientMessage;
			return EvolutionStartBlock.InsufficientRoomPopulation;
		}

		if (!soulShardAccount.TrySpendImmediate(discountedCost, out int actualPaid))
		{
			failureMessage = EconomyMath.FormatInsufficientNotice(ResourceType.SoulShard, neededSoul, soulShardAccount.DisplayAvailable);
			return EvolutionStartBlock.InsufficientSoulShard;
		}

		// 시작 즉시 진화 상태와 누적 기준 진화 비용을 확정한다(연출 중 사망해도 14-1항 보상에 그대로 반영).
		unitCumulativeBaseEvolutionSoulCost += Math.Max(0.0, def.BaseSoulShardCost);
		startedSession = new EvolutionSession(def, actualPaid, commandSnapshotToSave);
		return EvolutionStartBlock.None;
	}

	// 초 단위(1.0s 간격) 성장 적용 — 현재 HP와 최대 HP를 같은 양만큼 올리고 마지막 단계에서 잔여분을 정확히 맞춘다(15-2-표1, 15-2-표2).
	public void Tick(
		double deltaGameSeconds,
		ref float currentHp,
		ref float maxHp,
		Action<IReadOnlyList<(DetailStat stat, float cumulativeAppliedDelta)>> onStatsUpdated = null)
	{
		if (!IsActivePresentation) return;

		if (currentHp <= 0f)
		{
			WasKilledMidPresentation = true;
			return;
		}

		if (deltaGameSeconds <= 0.0) return;

		int totalSteps = Math.Max(1, Definition.PresentationDurationSeconds);
		ElapsedSeconds += deltaGameSeconds;

		bool anyStepApplied = false;
		while (AppliedStepCount < totalSteps && ElapsedSeconds + Epsilon >= (AppliedStepCount + 1) * 1.0)
		{
			if (currentHp <= 0f)
			{
				WasKilledMidPresentation = true;
				return;
			}

			AppliedStepCount++;
			bool isFinalStep = AppliedStepCount >= totalSteps;

			float targetCumHp = ComputeStepTarget(Definition.TotalMaxHpIncrease, AppliedStepCount, totalSteps, isFinalStep);
			float hpDelta = targetCumHp - AppliedHpSoFar;
			AppliedHpSoFar = targetCumHp;

			maxHp += hpDelta;
			currentHp += hpDelta;

			if (Definition.TotalFlatStatIncreases != null)
			{
				for (int i = 0; i < Definition.TotalFlatStatIncreases.Count; i++)
				{
					float totalStat = Definition.TotalFlatStatIncreases[i].totalDelta;
					_appliedStatTotals[i] = ComputeStepTarget(totalStat, AppliedStepCount, totalSteps, isFinalStep);
				}
			}

			anyStepApplied = true;
			if (isFinalStep)
			{
				IsCompleted = true;
				break;
			}
		}

		if (anyStepApplied && onStatsUpdated != null && Definition.TotalFlatStatIncreases != null && Definition.TotalFlatStatIncreases.Count > 0)
		{
			var cumulativeList = new List<(DetailStat, float)>(Definition.TotalFlatStatIncreases.Count);
			for (int i = 0; i < Definition.TotalFlatStatIncreases.Count; i++)
				cumulativeList.Add((Definition.TotalFlatStatIncreases[i].stat, _appliedStatTotals[i]));
			onStatsUpdated(cumulativeList);
		}
	}

	public void NotifyKilled()
	{
		if (!IsCompleted)
			WasKilledMidPresentation = true;
	}

	public EvolutionSessionSnapshot CaptureSnapshot() => new EvolutionSessionSnapshot
	{
		EvolutionId = Definition.EvolutionId,
		PresentationDurationSeconds = Definition.PresentationDurationSeconds,
		ElapsedSeconds = ElapsedSeconds,
		AppliedStepCount = AppliedStepCount,
		TotalMaxHpIncrease = Definition.TotalMaxHpIncrease,
		AppliedHpSoFar = AppliedHpSoFar,
		IsCompleted = IsCompleted,
		WasKilledMidPresentation = WasKilledMidPresentation,
	};

	// 불러오기 복원 — 이미 적용된 단계·HP를 기록대로 복구해 비용·능력치 중복 적용이나 피해 초기화를 막는다(22-표1, 24-2-표1).
	public void RestoreSnapshot(EvolutionSessionSnapshot snapshot)
	{
		ElapsedSeconds = Math.Max(0.0, snapshot.ElapsedSeconds);
		AppliedStepCount = Math.Max(0, snapshot.AppliedStepCount);
		AppliedHpSoFar = snapshot.AppliedHpSoFar;
		IsCompleted = snapshot.IsCompleted;
		WasKilledMidPresentation = snapshot.WasKilledMidPresentation;

		int totalSteps = Math.Max(1, Definition.PresentationDurationSeconds);
		if (Definition.TotalFlatStatIncreases != null)
		{
			bool isFinal = AppliedStepCount >= totalSteps;
			for (int i = 0; i < Definition.TotalFlatStatIncreases.Count; i++)
			{
				_appliedStatTotals[i] = AppliedStepCount <= 0
					? 0f
					: ComputeStepTarget(Definition.TotalFlatStatIncreases[i].totalDelta, Math.Min(AppliedStepCount, totalSteps), totalSteps, isFinal);
			}
		}
	}

	private static float ComputeStepTarget(float totalIncrease, int step, int totalSteps, bool isFinalStep)
	{
		if (isFinalStep || totalSteps <= 1)
			return totalIncrease;

		bool isWholeNumber = Math.Abs(totalIncrease - MathF.Round(totalIncrease)) < 1e-4f;
		if (isWholeNumber && Math.Abs(totalIncrease) >= totalSteps)
		{
			float perTick = MathF.Truncate(totalIncrease / totalSteps);
			return perTick * step;
		}
		return (totalIncrease * step) / totalSteps;
	}
}
