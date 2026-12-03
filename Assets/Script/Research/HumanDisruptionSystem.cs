using System;
using System.Collections.Generic;
using UnityEngine;

public enum HumanDisruptionKind
{
	None,
	ArrivalDelay,  // 해당 파티의 이동시간을 늘린다
	WeakenHp,      // 체력이 가득 찬 대원의 체력을 낮춘다
	DisruptMental, // 정신력이 가득 찬 대원의 정신력을 낮춘다
}

// 인류 방해(연구 명세 §10-1) — 연구로 기능을 연 뒤 다음 웨이브가 출정하기 전에 인류 진영 화면에서 한 종류를 쓴다. 웨이브 전체에 최대 한 번이고 출전 대원은 제거하지 않는다. 화면은 HumanWaveManager.TryUseDisruption을 거친다(출정 전인지 확인).
// 도착 지연은 쓰는 순간 웨이브 타이머·입구 대기를 늘려 게이지가 뒤로 밀리고, 체력 약화·정신력 교란은 성문을 떠난 뒤 던전에 도착하기 전 이동 중(HumanWaveManager.OnDungeonEntranceArrivedAtStairs)에 적용한다.
// 지연량·감소율·비용·사건 연출은 문서가 후속 밸런싱·컨셉 작업으로 미뤄 아래 수치는 전부 자리표시자다.
public static class HumanDisruptionSystem
{
	public const float ArrivalDelaySeconds = 10f;
	public const float HpReductionRate = 0.3f;        // 최대 체력의 30%
	public const float MentalReductionRate = 0.3f;    // 정신력 범위(−100~+100)의 30%
	public const float FullMentalRatioPercent = 40f;  // 정신력 '가득 참' 기준 — 인류 시작 정신력(저작 스케일 40%)을 기준값으로 둔 내부 판단

	static int _plannedWave = -1;
	static HumanDisruptionKind _plannedKind = HumanDisruptionKind.None;

	public static void Reset() { _plannedWave = -1; _plannedKind = HumanDisruptionKind.None; }

	public static HumanDisruptionKind PlannedKindFor(int wave) => _plannedWave == wave ? _plannedKind : HumanDisruptionKind.None;

	// 다음 웨이브에 쓸 방해를 정한다 — 웨이브당 한 번만 되고 다른 종류를 다시 시도하면 거부한다(사례 10).
	public static bool TryPlan(HumanDisruptionKind kind, int wave, bool featureUnlocked, out string message)
	{
		message = string.Empty;
		if (kind == HumanDisruptionKind.None) { message = "방해 종류를 고르세요."; return false; }
		if (!featureUnlocked) { message = "인류 방해 연구를 마쳐야 사용할 수 있습니다."; return false; }
		if (_plannedWave == wave && _plannedKind != HumanDisruptionKind.None)
		{
			message = "이번 웨이브에는 이미 방해를 사용했습니다.";
			return false;
		}
		_plannedWave = wave;
		_plannedKind = kind;
		return true;
	}

	public static float ArrivalDelayFor(int wave) => PlannedKindFor(wave) == HumanDisruptionKind.ArrivalDelay ? ArrivalDelaySeconds : 0f;

	// ── 순수 판정 ──

	// 체력이 가득 찬 대상만 최대 체력의 비율만큼 낮춘다 — 죽이지 않도록 최소 1을 남긴다.
	public static float ReduceHpIfFull(float hp, float maxHp, float rate)
	{
		if (maxHp <= 0f || hp < maxHp - 1e-3f) return hp;
		return Mathf.Max(1f, hp - maxHp * Mathf.Clamp01(rate));
	}

	public static bool IsMentalFull(float rawMental) => MentalMath.ToRatioPercent(rawMental) >= FullMentalRatioPercent;

	// 출정하는 파티의 대원들에게 체력 약화·정신력 교란을 적용한다 — 도착 지연은 여기서 다루지 않는다(HumanWaveManager.TryUseDisruption). 인원은 그대로다.
	public static int ApplyToDepartingMembers(IEnumerable<Human> members, int wave)
	{
		HumanDisruptionKind kind = PlannedKindFor(wave);
		if (kind != HumanDisruptionKind.WeakenHp && kind != HumanDisruptionKind.DisruptMental) return 0;
		int affected = 0;
		foreach (Human m in members)
		{
			if (m == null || m.hp <= 0f) continue;
			if (kind == HumanDisruptionKind.WeakenHp)
			{
				float after = ReduceHpIfFull(m.hp, m.maxHp, HpReductionRate);
				if (after < m.hp) { m.hp = after; affected++; }
			}
			else if (IsMentalFull(m.mental))
			{
				MentalSystem.ApplyChange(m, -MentalReductionRate * 200f);
				affected++;
			}
		}
		return affected;
	}
}
