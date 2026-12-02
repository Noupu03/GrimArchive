using UnityEngine;

// 공용 지도·미니맵 기호용 자리표시자 도형 텍스처 — 코드로 한 번 만들어 GUI.color로 색을 입혀 쓴다(새 에셋·프리팹 없음, 전용 아트가 생기면 교체).
// 씬이 바뀌어도 살아남도록 HideAndDontSave로 만들고, 파괴됐으면 다시 만든다.
public static class MapIconTextures
{
	private const int Size = 24;
	private static Texture2D _circle, _square, _triangle, _diamond, _star;

	public static Texture2D Circle => Get(ref _circle, (x, y) => Dist(x, y) <= 0.5f);
	public static Texture2D Square => Get(ref _square, (x, y) => true);
	public static Texture2D Triangle => Get(ref _triangle, (x, y) => y >= 0f && Mathf.Abs(x - 0.5f) <= (1f - y) * 0.5f); // 위가 뾰족한 삼각형
	public static Texture2D Diamond => Get(ref _diamond, (x, y) => Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f) <= 0.5f);
	// 별 모양 근사 — 중심 근처가 굵은 십자 + 대각선(코어 표시).
	public static Texture2D Star => Get(ref _star, (x, y) => Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f) <= 0.5f || (Mathf.Abs(x - 0.5f) < 0.12f) || (Mathf.Abs(y - 0.5f) < 0.12f));

	private static float Dist(float x, float y) => Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (y - 0.5f) * (y - 0.5f));

	private static Texture2D Get(ref Texture2D cache, System.Func<float, float, bool> inside)
	{
		if (cache != null) return cache;
		var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
		var pixels = new Color32[Size * Size];
		for (int y = 0; y < Size; y++)
		{
			for (int x = 0; x < Size; x++)
			{
				float u = (x + 0.5f) / Size, v = (y + 0.5f) / Size;
				pixels[y * Size + x] = inside(u, v) ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
			}
		}
		tex.SetPixels32(pixels);
		tex.Apply(false, true);
		cache = tex;
		return tex;
	}

	// 분류별 기호 모양과 색(범례·정보창 공용).
	public static Texture2D ShapeOf(MapObjectCategory c)
	{
		switch (c)
		{
			case MapObjectCategory.Monster: return Circle;
			case MapObjectCategory.Trap: return Triangle;
			case MapObjectCategory.Facility: return Square;
			case MapObjectCategory.Loot: return Diamond;
			case MapObjectCategory.Core: return Star;
			default: return Circle;
		}
	}

	public static Color ColorOf(MapObjectCategory c)
	{
		switch (c)
		{
			case MapObjectCategory.Monster: return new Color(1f, 0.32f, 0.32f, 1f);
			case MapObjectCategory.Trap: return new Color(1f, 0.82f, 0.2f, 1f);
			case MapObjectCategory.Facility: return new Color(0.72f, 0.5f, 1f, 1f);
			case MapObjectCategory.Loot: return new Color(0.4f, 0.95f, 0.5f, 1f);
			case MapObjectCategory.Core: return new Color(1f, 0.6f, 0.15f, 1f);
			default: return Color.white;
		}
	}
}
