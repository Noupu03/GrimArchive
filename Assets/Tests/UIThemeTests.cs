#if UNITY_INCLUDE_TESTS
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// UI 테마 아틀라스 계약 테스트 — 좌표표(UIThemeAtlasData)와 PNG가 맞는지, 9분할 계산이 사각형을 빈틈·겹침 없이 덮는지, 폴백이 모든 조각에서 도는지.
// 화면에 실제로 어떻게 보이는지는 플레이 확인 대상이다(스타일 갤러리).
// ========================================================================

public class UIThemeTests
{
	private static string AtlasFile => Path.Combine(Application.dataPath, "Art", "Sprites", "UI", "Theme", "ui_theme.png");

	[Test]
	public void Table_HasOneEntryPerSlice()
	{
		Assert.AreEqual(Enum.GetValues(typeof(UISlice)).Length, UIThemeAtlasData.Slices.Length);
	}

	[Test]
	public void Table_SlicesStayInsideAtlas_AndBordersFit()
	{
		for (int i = 0; i < UIThemeAtlasData.Slices.Length; i++)
		{
			UISliceInfo s = UIThemeAtlasData.Slices[i];
			string name = ((UISlice)i).ToString();
			Assert.GreaterOrEqual(s.X, 0, name); Assert.GreaterOrEqual(s.Y, 0, name);
			Assert.LessOrEqual(s.X + s.W, UIThemeAtlasData.Width, name);
			Assert.LessOrEqual(s.Y + s.H, UIThemeAtlasData.Height, name);
			Assert.LessOrEqual(s.BorderL + s.BorderR, s.W, name + " 좌우 여백이 폭을 넘음");
			Assert.LessOrEqual(s.BorderT + s.BorderB, s.H, name + " 상하 여백이 높이를 넘음");
		}
	}

	[Test]
	public void Table_SlicesDoNotOverlap()
	{
		var rects = new RectInt[UIThemeAtlasData.Slices.Length];
		for (int i = 0; i < rects.Length; i++)
		{
			UISliceInfo s = UIThemeAtlasData.Slices[i];
			rects[i] = new RectInt(s.X, s.Y, s.W, s.H);
		}
		for (int a = 0; a < rects.Length; a++)
			for (int b = a + 1; b < rects.Length; b++)
				Assert.IsFalse(rects[a].Overlaps(rects[b]), $"{(UISlice)a} 와 {(UISlice)b} 가 겹침");
	}

	// uGUI 프리팹이 읽는 스프라이트 시트(ui_theme_sprites.png)는 IMGUI 아틀라스(ui_theme.png)의 복사본이다 — 한쪽만 바뀌면 두 화면의 그림이 갈라진다.
	[Test]
	public void SpriteSheetCopy_IsIdenticalToAtlas()
	{
		string sheet = Path.Combine(Application.dataPath, "Art", "Sprites", "UI", "Theme", "ui_theme_sprites.png");
		Assert.IsTrue(File.Exists(sheet), "Tools(new)/UI/uGUI 패널 리스킨(UIPrefabReskinTool)이 만든다");
		CollectionAssert.AreEqual(File.ReadAllBytes(AtlasFile), File.ReadAllBytes(sheet), "gen_ui_theme.py 뒤에 uGUI 패널 리스킨을 다시 실행하세요");
	}

	[Test]
	public void AtlasPng_MatchesTable_AndEverySliceHasPixels()
	{
		Assert.IsTrue(File.Exists(AtlasFile), "gen_ui_theme.py를 실행해 ui_theme.png를 만들어야 한다");
		var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
		Assert.IsTrue(ImageConversion.LoadImage(tex, File.ReadAllBytes(AtlasFile)));
		Assert.AreEqual(UIThemeAtlasData.Width, tex.width);
		Assert.AreEqual(UIThemeAtlasData.Height, tex.height);
		for (int i = 0; i < UIThemeAtlasData.Slices.Length; i++)
		{
			UISliceInfo s = UIThemeAtlasData.Slices[i];
			int opaque = 0;
			// 텍스처는 좌하단 원점 — 표의 좌상단 원점 Y를 뒤집어 읽는다.
			for (int y = 0; y < s.H; y++)
				for (int x = 0; x < s.W; x++)
					if (tex.GetPixel(s.X + x, tex.height - 1 - (s.Y + y)).a > 0.01f) opaque++;
			Assert.Greater(opaque, 0, $"{(UISlice)i} 영역이 비어 있다(표와 PNG가 어긋남)");
		}
		UnityEngine.Object.DestroyImmediate(tex);
	}

	private static UITheme.Piece[] Buf() => new UITheme.Piece[9];

	[Test]
	public void Pieces_CoverTheRectExactly()
	{
		var s = UIThemeAtlasData.Slices[(int)UISlice.PanelMain];
		var rect = new Rect(10f, 20f, 300f, 180f);
		UITheme.Piece[] p = Buf();
		int n = UITheme.ComputePieces(rect, s, 2f, UIThemeAtlasData.Width, UIThemeAtlasData.Height, p);
		Assert.AreEqual(9, n);
		float area = 0f;
		for (int i = 0; i < n; i++)
		{
			area += p[i].Dst.width * p[i].Dst.height;
			Assert.GreaterOrEqual(p[i].Dst.x, rect.x - 1e-3f); Assert.LessOrEqual(p[i].Dst.xMax, rect.xMax + 1e-3f);
			Assert.GreaterOrEqual(p[i].Dst.y, rect.y - 1e-3f); Assert.LessOrEqual(p[i].Dst.yMax, rect.yMax + 1e-3f);
			Assert.GreaterOrEqual(p[i].Uv.x, 0f); Assert.LessOrEqual(p[i].Uv.xMax, 1f + 1e-5f);
			Assert.GreaterOrEqual(p[i].Uv.y, 0f); Assert.LessOrEqual(p[i].Uv.yMax, 1f + 1e-5f);
		}
		Assert.AreEqual(rect.width * rect.height, area, 0.5f);
	}

	[Test]
	public void Pieces_CornersKeepTheirTexelSize()
	{
		var s = UIThemeAtlasData.Slices[(int)UISlice.BtnNormal];
		UITheme.Piece[] p = Buf();
		UITheme.ComputePieces(new Rect(0f, 0f, 200f, 60f), s, 2f, UIThemeAtlasData.Width, UIThemeAtlasData.Height, p);
		Assert.AreEqual(s.BorderL * 2f, p[0].Dst.width, 1e-4f); // 왼쪽 위 모서리
		Assert.AreEqual(s.BorderT * 2f, p[0].Dst.height, 1e-4f);
	}

	[Test]
	public void Pieces_ShrinkCornersWhenTheRectIsTooSmall()
	{
		var s = UIThemeAtlasData.Slices[(int)UISlice.PanelMain];
		var rect = new Rect(0f, 0f, 10f, 10f); // 모서리 두 개(2×6×2=24)보다 작다
		UITheme.Piece[] p = Buf();
		int n = UITheme.ComputePieces(rect, s, 2f, UIThemeAtlasData.Width, UIThemeAtlasData.Height, p);
		float area = 0f;
		for (int i = 0; i < n; i++) { Assert.Greater(p[i].Dst.width, 0f); area += p[i].Dst.width * p[i].Dst.height; }
		Assert.AreEqual(100f, area, 0.01f);
	}

	[Test]
	public void Pieces_HorizontalOnlySlice_HasThreePieces()
	{
		var s = UIThemeAtlasData.Slices[(int)UISlice.Divider]; // 상하 여백 0, 좌우만 나뉜다
		UITheme.Piece[] p = Buf();
		int n = UITheme.ComputePieces(new Rect(0f, 0f, 200f, 10f), s, 2f, UIThemeAtlasData.Width, UIThemeAtlasData.Height, p);
		Assert.AreEqual(3, n);
	}

	[Test]
	public void Fallback_CoversEverySlice()
	{
		foreach (UISlice slice in Enum.GetValues(typeof(UISlice)))
		{
			UITheme.FallbackColors(slice, out Color fill, out Color edge);
			Assert.Greater(fill.a, 0f, slice.ToString());
			Assert.Greater(edge.a, 0f, slice.ToString());
		}
	}
}
#endif
