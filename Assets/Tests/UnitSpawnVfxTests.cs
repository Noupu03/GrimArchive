#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using UnityEngine;

// 건물에서 유닛이 나올 때의 가벼운 연출 — 곡선이 튀지 않고(처음·끝은 투명) 링이 커지는 방향으로만 가는지 본다.
public class UnitSpawnVfxTests
{
	[Test]
	public void Alpha_IsInvisibleAtStartAndEnd_AndNeverExceedsOne()
	{
		Assert.AreEqual(0f, UnitSpawnVfx.RingAlpha(0f), 0.0001f);
		Assert.AreEqual(0f, UnitSpawnVfx.GlowAlpha(0f), 0.0001f);
		Assert.AreEqual(0f, UnitSpawnVfx.RingAlpha(1f), 0.0001f);
		Assert.AreEqual(0f, UnitSpawnVfx.GlowAlpha(1f), 0.0001f);

		float ringPeak = 0f, glowPeak = 0f;
		for (int i = 0; i <= 100; i++)
		{
			float t = i / 100f;
			ringPeak = Mathf.Max(ringPeak, UnitSpawnVfx.RingAlpha(t));
			glowPeak = Mathf.Max(glowPeak, UnitSpawnVfx.GlowAlpha(t));
		}
		Assert.Greater(ringPeak, 0.3f, "링이 보일 만큼은 불투명해진다");
		Assert.Greater(glowPeak, 0.3f);
		Assert.LessOrEqual(ringPeak, 1f);
		Assert.LessOrEqual(glowPeak, 1f);
	}

	[Test]
	public void Scale_OnlyGrows()
	{
		float ring = UnitSpawnVfx.RingScale(0f), glow = UnitSpawnVfx.GlowScale(0f);
		for (int i = 1; i <= 100; i++)
		{
			float t = i / 100f;
			Assert.GreaterOrEqual(UnitSpawnVfx.RingScale(t), ring);
			Assert.GreaterOrEqual(UnitSpawnVfx.GlowScale(t), glow);
			ring = UnitSpawnVfx.RingScale(t);
			glow = UnitSpawnVfx.GlowScale(t);
		}
	}

	[Test]
	public void Curves_ClampOutsideZeroToOne()
	{
		Assert.AreEqual(UnitSpawnVfx.RingScale(0f), UnitSpawnVfx.RingScale(-3f), 0.0001f);
		Assert.AreEqual(UnitSpawnVfx.RingScale(1f), UnitSpawnVfx.RingScale(5f), 0.0001f);
		Assert.AreEqual(0f, UnitSpawnVfx.RingAlpha(5f), 0.0001f);
	}

	// 소환 연출이 파티클·프리팹 없이 코드 스프라이트라는 점 — 수명이 짧아야 가볍다.
	[Test]
	public void Lifetime_IsShort() => Assert.LessOrEqual(UnitSpawnVfx.Seconds, 0.6f);
}
#endif
