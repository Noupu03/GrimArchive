#if UNITY_INCLUDE_TESTS
using NUnit.Framework;

// 방어 계열 발동 확률(회피·패링 성공률, 막기 발동) 배율 — 게임이 루즈해서 거의 반토막 낸 값이 상·하한까지 같이 줄어드는지 본다.
public class DefenseProcTests
{
	[Test]
	public void Multiplier_IsAHalfLikeCut_NotZeroNotOne()
	{
		Assert.Greater(CombatConstants.DEFENSE_PROC_MULTIPLIER, 0.3f);
		Assert.LessOrEqual(CombatConstants.DEFENSE_PROC_MULTIPLIER, 0.6f);
	}

	[Test]
	public void ScaleProcChance_ScalesTheClampedRange()
	{
		float m = CombatConstants.DEFENSE_PROC_MULTIPLIER;
		Assert.AreEqual(CombatConstants.MAX_DEFENSE_SUCCESS_RATE * m, DefenseSystem.ScaleProcChance(CombatConstants.MAX_DEFENSE_SUCCESS_RATE), 1e-6f, "회피 최대 성공률도 같이 준다");
		Assert.AreEqual(CombatConstants.MIN_DEFENSE_SUCCESS_RATE * m, DefenseSystem.ScaleProcChance(CombatConstants.MIN_DEFENSE_SUCCESS_RATE), 1e-6f);
		Assert.AreEqual(0.35f * CombatConstants.PARRY_PROC_MULTIPLIER, DefenseSystem.ScaleProcChance(0.35f, CombatConstants.PARRY_PROC_MULTIPLIER), 1e-6f, "패링 상한 0.35");
		Assert.AreEqual(CombatConstants.BLOCK_PROC_MULTIPLIER, DefenseSystem.ScaleProcChance(1f, CombatConstants.BLOCK_PROC_MULTIPLIER), 1e-6f, "막기 발동 확률 = 배율 그대로");
	}

	[Test]
	public void ParryAndBlock_AreNerfedHarderThanDodge()
	{
		Assert.Less(CombatConstants.PARRY_PROC_MULTIPLIER, CombatConstants.DEFENSE_PROC_MULTIPLIER);
		Assert.Less(CombatConstants.BLOCK_PROC_MULTIPLIER, CombatConstants.DEFENSE_PROC_MULTIPLIER);
		Assert.Less(CombatConstants.BLOCK_REDUCTION_MULTIPLIER, 1f);
		Assert.Greater(CombatConstants.BLOCK_REDUCTION_MULTIPLIER, 0f);
	}

	[Test]
	public void AttackSpecMultiplier_IsASmallRaise()
	{
		Assert.Greater(CombatConstants.ATTACK_SPEC_MULTIPLIER, 1f);
		Assert.LessOrEqual(CombatConstants.ATTACK_SPEC_MULTIPLIER, 1.25f, "조금씩 — 한 번에 크게 올리지 않는다");
	}

	[Test]
	public void ScaleProcChance_StaysInUnitRange()
	{
		Assert.AreEqual(0f, DefenseSystem.ScaleProcChance(0f));
		Assert.LessOrEqual(DefenseSystem.ScaleProcChance(5f), 1f);
		Assert.GreaterOrEqual(DefenseSystem.ScaleProcChance(-1f), 0f);
	}
}
#endif
