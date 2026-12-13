using UnityEngine;

// 건물에서 유닛이 만들어져 나올 때의 가벼운 연출 — 프리팹·파티클·Addressables 없이 코드로 만든 작은 스프라이트 두 장(발밑 링 + 몸 뒤 빛 번짐)을 0.45초 동안 키우며 페이드한다.
// 순수 비주얼이고 게임 상태를 건드리지 않는다. 그림은 전용 아트가 생기기 전까지 쓰는 자리표시자다(CoreActivationVfx와 같은 방식).
public sealed class UnitSpawnVfx : MonoBehaviour
{
	public const float Seconds = 0.45f;
	private const float RingStartScale = 0.35f;
	private const float RingEndScale = 1.15f;
	private const float RingFlatten = 0.45f;     // 발밑 그림자(타원)와 같은 시점으로 보이게 링을 납작하게 누른다
	private const float RingPeakAlpha = 0.9f;
	private const float GlowStartScale = 0.6f;
	private const float GlowEndScale = 1.05f;
	private const float GlowPeakAlpha = 0.65f;
	private const float RingFadeInRatio = 0.08f;  // 첫 프레임에 튀어나오지 않게 수명 앞쪽 일부는 서서히 나타난다
	private const float GlowFadeInRatio = 0.05f;
	private const float GlowHeightRatio = 0.45f;  // 빛 번짐 중심 높이(풋프린트 세로 대비)
	private const float RingHeightOffset = 0.2f;  // 발밑 링 중심 높이(타일 아래쪽)
	private const int TextureSize = 64;

	private static Sprite _ringSprite;
	private static Sprite _glowSprite;

	private SpriteRenderer _ring;
	private SpriteRenderer _glow;
	private Color _tint;
	private float _radius;
	private float _elapsed;

	// tileOrigin = 유닛이 선 타일 좌하단(월드, 층 오프셋 포함), footprint = 유닛 크기(타일).
	public static void Play(Transform parent, Vector3 tileOrigin, Vector2 footprint, Color tint)
	{
		var go = new GameObject("UnitSpawnVfx");
		if (parent != null) go.transform.SetParent(parent);
		go.transform.position = new Vector3(tileOrigin.x + footprint.x * 0.5f, tileOrigin.y, tileOrigin.z);
		go.AddComponent<UnitSpawnVfx>().Init(footprint, tint);
	}

	private void Init(Vector2 footprint, Color tint)
	{
		_tint = tint;
		_radius = Mathf.Max(footprint.x, footprint.y) * 0.5f + 0.35f;

		_glow = NewRenderer("Glow", GetGlowSprite(), new Vector3(0f, footprint.y * GlowHeightRatio, 0f));
		_ring = NewRenderer("Ring", GetRingSprite(), new Vector3(0f, RingHeightOffset, 0f));
		Apply(0f);
	}

	private SpriteRenderer NewRenderer(string objectName, Sprite sprite, Vector3 localPosition)
	{
		var child = new GameObject(objectName);
		child.transform.SetParent(transform, false);
		child.transform.localPosition = localPosition;
		var sr = child.AddSpriteRenderer();
		sr.sprite = sprite;
		sr.sortingLayerID = 0;
		sr.sortingOrder = UnitVisualSorting.SpawnBurst;
		return sr;
	}

	private void Update()
	{
		_elapsed += Time.deltaTime;
		if (_elapsed >= Seconds) { Destroy(gameObject); return; }
		Apply(_elapsed / Seconds);
	}

	private void Apply(float t)
	{
		float ring = RingScale(t) * _radius;
		_ring.transform.localScale = new Vector3(ring, ring * RingFlatten, 1f);
		float glow = GlowScale(t) * _radius;
		_glow.transform.localScale = new Vector3(glow, glow, 1f);

		Color c = Color.Lerp(Color.white, _tint, EaseOut(t)); // 처음엔 흰빛, 퍼질수록 진영 색으로
		c.a = RingAlpha(t);
		_ring.color = c;
		c.a = GlowAlpha(t);
		_glow.color = c;
	}

	// ── 순수 곡선(테스트 대상) ──

	public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }
	public static float RingScale(float t) => Mathf.Lerp(RingStartScale, RingEndScale, EaseOut(t));
	public static float GlowScale(float t) => Mathf.Lerp(GlowStartScale, GlowEndScale, EaseOut(t));
	public static float RingAlpha(float t) => RingPeakAlpha * Mathf.Pow(1f - Mathf.Clamp01(t), 1.5f) * Mathf.Clamp01(t / RingFadeInRatio);
	public static float GlowAlpha(float t) => GlowPeakAlpha * Mathf.Pow(1f - Mathf.Clamp01(t), 2f) * Mathf.Clamp01(t / GlowFadeInRatio);

	// ── 자리표시자 스프라이트(64px 두 장, 반지름이 월드 1단위라 스케일 값이 곧 반경) ──

	private static Sprite GetRingSprite() => _ringSprite != null ? _ringSprite : _ringSprite = BuildSprite("UnitSpawnRing", r =>
	{
		const float peak = 0.82f, half = 0.14f;
		return r <= 1f ? Smooth(1f - Mathf.Abs(r - peak) / half) : 0f;
	});

	private static Sprite GetGlowSprite() => _glowSprite != null ? _glowSprite : _glowSprite = BuildSprite("UnitSpawnGlow", r =>
	{
		float inside = 1f - Mathf.Clamp01(r);
		return inside * inside;
	});

	private static Sprite BuildSprite(string spriteName, System.Func<float, float> alphaAtRadius)
	{
		var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
		{
			name = spriteName,
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		var pixels = new Color32[TextureSize * TextureSize];
		float half = TextureSize / 2f;
		for (int y = 0; y < TextureSize; y++)
		{
			for (int x = 0; x < TextureSize; x++)
			{
				float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
				pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alphaAtRadius(r)) * 255f));
			}
		}
		texture.SetPixels32(pixels);
		texture.Apply(false, true);
		var sprite = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), half, 0, SpriteMeshType.FullRect);
		sprite.name = spriteName;
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}

	private static float Smooth(float x)
	{
		x = Mathf.Clamp01(x);
		return x * x * (3f - 2f * x);
	}
}
