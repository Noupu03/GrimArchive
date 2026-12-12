#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// OnGUI 배율(UIScale) 순수 계산 테스트 — 기준 해상도 항등, 가로세로 중 빡빡한 쪽 맞춤, 클램프, 화면↔GUI 좌표 왕복, 도트 정수 칸.
// GUI.matrix 적용과 글자 선명도는 화면 확인 대상이다.
// ========================================================================

public class UIScaleTests
{
	[Test]
	public void Factor_AtReferenceResolution_IsOne()
	{
		Assert.AreEqual(1f, UIScale.ComputeFactor(1920f, 1080f), 1e-6f);
	}

	[Test]
	public void Factor_FollowsTheTighterAxis()
	{
		Assert.AreEqual(2f, UIScale.ComputeFactor(3840f, 2160f), 1e-6f);
		Assert.AreEqual(1280f / 1920f, UIScale.ComputeFactor(1280f, 720f), 1e-6f);
		// 21:9 — 가로는 넉넉해도 세로 기준으로 맞춘다.
		Assert.AreEqual(1440f / 1080f, UIScale.ComputeFactor(3440f, 1440f), 1e-6f);
		// 4:3 — 가로 기준.
		Assert.AreEqual(1600f / 1920f, UIScale.ComputeFactor(1600f, 1200f), 1e-6f);
	}

	[Test]
	public void Factor_IsClamped_AndSurvivesDegenerateSizes()
	{
		Assert.AreEqual(UIScale.MinFactor, UIScale.ComputeFactor(320f, 200f), 1e-6f);
		Assert.AreEqual(UIScale.MaxFactor, UIScale.ComputeFactor(15360f, 8640f), 1e-6f);
		Assert.AreEqual(1f, UIScale.ComputeFactor(0f, 0f));
		Assert.AreEqual(1f, UIScale.ComputeFactor(-5f, 1080f));
	}

	[Test]
	public void ToGui_AtFactorOne_OnlyFlipsY()
	{
		Vector2 gui = UIScale.ComputeToGui(new Vector2(100f, 30f), 1080f, 1f);
		Assert.AreEqual(100f, gui.x, 1e-4f);
		Assert.AreEqual(1050f, gui.y, 1e-4f);
	}

	[Test]
	public void ToGui_Scaled_DividesByFactor()
	{
		Vector2 gui = UIScale.ComputeToGui(new Vector2(3840f, 0f), 2160f, 2f);
		Assert.AreEqual(1920f, gui.x, 1e-4f); // 화면 오른쪽 끝 = GUI 폭
		Assert.AreEqual(1080f, gui.y, 1e-4f); // 화면 아래 끝 = GUI 높이
	}

	[Test]
	public void ToGui_ThenToScreen_RoundTrips()
	{
		foreach (float factor in new[] { 0.6f, 0.75f, 1f, 1.333f, 2f, 3f })
		{
			var screen = new Vector2(777.5f, 413.25f);
			Vector2 back = UIScale.ComputeToScreen(UIScale.ComputeToGui(screen, 1440f, factor), 1440f, factor);
			Assert.AreEqual(screen.x, back.x, 1e-3f, "factor " + factor);
			Assert.AreEqual(screen.y, back.y, 1e-3f, "factor " + factor);
		}
	}

	[Test]
	public void TexelPixels_IsAlwaysAWholeNumberOfPixels()
	{
		Assert.AreEqual(2, UIScale.TexelPixels(1f));
		Assert.AreEqual(3, UIScale.TexelPixels(1.333f)); // 2.67 → 3칸
		Assert.AreEqual(4, UIScale.TexelPixels(2f));
		Assert.AreEqual(1, UIScale.TexelPixels(0.6f)); // 1.2 → 1칸, 0 이하로 내려가지 않는다
		Assert.AreEqual(1, UIScale.TexelPixels(0.1f));
	}

	[Test]
	public void SnapToPixels_PutsEveryEdgeOnThePhysicalPixelGrid()
	{
		foreach (float factor in new[] { 1f, 0.667f, 1.5f, 2f })
		{
			Rect s = UIScale.SnapToPixels(new Rect(103.5f, 20.3f, 85.5f, 40.2f), factor);
			foreach (float edge in new[] { s.x, s.y, s.xMax, s.yMax })
			{
				float px = edge * factor;
				Assert.AreEqual(Mathf.Round(px), px, 1e-3f, "factor " + factor);
			}
		}
		Rect same = new Rect(10f, 20f, 100f, 50f);
		Assert.AreEqual(same, UIScale.SnapToPixels(same, 1f)); // 정수 격자 위의 사각형은 그대로
	}
}
#endif
