using UnityEngine;

// 건물의 자식으로 붙어 이동·숨김·철거를 함께 따르는 발밑 타원 그림자.
public sealed class BuildingGroundShadow : MonoBehaviour
{
    public const float SizeMultiplier = 1.5f;
    private const float WidthRatio = 0.85f;
    private const float HeightRatio = 0.28f;
    private const float GroundOffsetY = 0.2f;
    private const float Opacity = 0.45f;

    private SpriteRenderer _building;
    private SpriteRenderer _shadow;

    public static void Create(SpriteRenderer building)
    {
        if (building == null || building.sprite == null) return;

        var go = new GameObject("GroundShadow");
        go.transform.SetParent(building.transform, false);

        // 점유 칸 수 대신 실제 스프라이트 크기를 사용해 PPU로 조절한 건물 외형에 맞춘다.
        Bounds bounds = building.sprite.bounds;
        go.transform.localPosition = new Vector3(bounds.center.x, bounds.min.y + GroundOffsetY, 0f);
        go.transform.localScale = new Vector3(
            bounds.size.x * WidthRatio * SizeMultiplier,
            bounds.size.y * HeightRatio * SizeMultiplier, 1f);

        var shadow = go.AddComponent<SpriteRenderer>();
        shadow.sprite = UnitGroundShadow.GetSprite();

        var view = go.AddComponent<BuildingGroundShadow>();
        view._building = building;
        view._shadow = shadow;
        view.SyncAppearance();
    }

    private void LateUpdate() => SyncAppearance();

    private void SyncAppearance()
    {
        if (_building == null || _shadow == null) return;
        _shadow.enabled = _building.enabled;
        _shadow.sortingLayerID = _building.sortingLayerID;
        _shadow.sortingOrder = _building.sortingOrder - 1;
        // 건설 청사진 → 완공 → 재설치 때 바뀌는 투명도도 몸체와 함께 갱신한다.
        _shadow.color = new Color(0f, 0f, 0f, Opacity * _building.color.a);
    }
}
