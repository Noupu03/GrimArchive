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
		Assert.AreEqual(0.35f * m, DefenseSystem.ScaleProcChance(0.35f), 1e-6f, "패링 상한 0.35");
		Assert.AreEqual(m, DefenseSystem.ScaleProcChance(1f), 1e-6f, "막기 발동 확률 = 배율 그대로");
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
