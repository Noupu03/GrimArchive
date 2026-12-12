using UnityEngine;

// 유닛 루트의 발밑에 붙는 타원 그림자. 공유 스프라이트 한 장을 쓰며 Visual 애니메이션과 분리한다.
public static class UnitGroundShadow
{
    // 현재 정렬: 시설 6 < 그림자 7 < 뒤쪽 무기 8 / 선택 링 9 < 몸체 10 또는 100.
    // 렌더 정렬 배정안은 아직 미적용이므로 현재 프로젝트 값에 맞춘다.
    public const int SortingOrder = 7;
    private const int TextureSize = 64;
    private static Sprite _sprite;

    public static SpriteRenderer Create(Transform unitRoot, Vector2 footprint, UnitVisualDefinition definition)
    {
        if (definition != null && !definition.groundShadowEnabled) return null;

        Vector2 size = definition != null ? definition.groundShadowSize : new Vector2(0.85f, 0.28f);
        Vector2 offset = definition != null ? definition.groundShadowOffset : new Vector2(0f, 0.1f);
        float opacity = definition != null ? definition.groundShadowOpacity : 0.35f;

        var shadow = new GameObject("GroundShadow");
        shadow.transform.SetParent(unitRoot, false);

        // footprint를 다시 부모 배율로 곱하지 않는다. 보스처럼 루트 배율이 1인 유닛도 같은 기준이다.
        Vector3 scale = unitRoot.lossyScale;
        float invX = Mathf.Abs(scale.x) > 0.0001f ? 1f / scale.x : 1f;
        float invY = Mathf.Abs(scale.y) > 0.0001f ? 1f / scale.y : 1f;
        float width = Mathf.Max(0.01f, footprint.x) * Mathf.Max(0.01f, size.x);
        float height = Mathf.Max(0.01f, footprint.y) * Mathf.Max(0.01f, size.y);
        shadow.transform.localPosition = new Vector3(offset.x * invX, offset.y * invY, 0f);
        shadow.transform.localScale = new Vector3(width * invX, height * invY, 1f);

        var renderer = shadow.AddComponent<SpriteRenderer>();
        renderer.sprite = GetSprite();
        renderer.color = new Color(0f, 0f, 0f, Mathf.Clamp01(opacity));
        renderer.sortingLayerID = 0;
        renderer.sortingOrder = SortingOrder;
        return renderer;
    }

    // 건물도 같은 부드러운 타원 원본을 공유한다.
    internal static Sprite GetSprite()
    {
        if (_sprite != null) return _sprite;

        var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            name = "UnitGroundShadow",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var pixels = new Color[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float nx = (x + 0.5f) / TextureSize * 2f - 1f;
                float ny = (y + 0.5f) / TextureSize * 2f - 1f;
                float radius = Mathf.Sqrt(nx * nx + ny * ny);
                float edge = Mathf.InverseLerp(0.55f, 1f, radius);
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, edge);
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        _sprite = Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f), TextureSize, 0, SpriteMeshType.FullRect);
        _sprite.name = "UnitGroundShadow";
        _sprite.hideFlags = HideFlags.HideAndDontSave;
        return _sprite;
    }
}
