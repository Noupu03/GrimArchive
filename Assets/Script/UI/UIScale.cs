using UnityEngine;

// OnGUI 배율 — 기준 1920×1080에서 1.0이고, 화면이 커지거나 작아지면 GUI 좌표계를 그만큼 늘이고 줄인다.
// 패널은 Screen.width/height 대신 W/H를 쓰고, 화면(좌하단 원점, 픽셀) 좌표는 ToGui로 바꿔 쓴다.
// OnGUI 맨 앞에서 Begin()을 부른다(폰트 스킨 적용 포함). 계산은 순수 함수(Compute*)로 나눠 테스트한다.
public static class UIScale
{
    public const float RefWidth = 1920f;
    public const float RefHeight = 1080f;
    public const float MinFactor = 0.6f;
    public const float MaxFactor = 3f;

    // 가로·세로 중 더 빡빡한 쪽에 맞춘다 — 21:9에서도 패널이 세로로 잘리지 않는다.
    public static float ComputeFactor(float screenWidth, float screenHeight)
    {
        if (screenWidth <= 0f || screenHeight <= 0f) return 1f;
        return Mathf.Clamp(Mathf.Min(screenWidth / RefWidth, screenHeight / RefHeight), MinFactor, MaxFactor);
    }

    public static Vector2 ComputeToGui(Vector2 screenPos, float screenHeight, float factor)
        => new Vector2(screenPos.x / factor, (screenHeight - screenPos.y) / factor);

    public static Vector2 ComputeToScreen(Vector2 guiPos, float screenHeight, float factor)
        => new Vector2(guiPos.x * factor, screenHeight - guiPos.y * factor);

    // 도트 텍셀 한 칸이 차지하는 화면 픽셀(정수) — 배율이 소수여도 도트가 뭉개지지 않게 정수로 맞춘다.
    public static int TexelPixels(float factor) => Mathf.Max(1, Mathf.RoundToInt(2f * factor));

    // 사각형의 네 변을 화면 물리 픽셀 격자에 맞춘다 — 소수 폭(예: 85.5)의 탭·버튼에서 9조각 사이에 한 픽셀 이음선이 생기는 것을 막는다.
    public static Rect SnapToPixels(Rect r, float factor)
    {
        if (factor <= 0f) return r;
        float x0 = Mathf.Round(r.x * factor) / factor, y0 = Mathf.Round(r.y * factor) / factor;
        float x1 = Mathf.Round(r.xMax * factor) / factor, y1 = Mathf.Round(r.yMax * factor) / factor;
        return new Rect(x0, y0, x1 - x0, y1 - y0);
    }

    // 디버그: 0보다 크면 화면 크기와 무관하게 이 배율로 강제한다(스타일 갤러리에서 1080p 화면으로 4K 모습을 미리 본다).
    public static float DebugOverride;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => DebugOverride = 0f; // 도메인 리로드 없이 Play를 다시 시작해도 강제 배율을 끈다

    public static float Factor => DebugOverride > 0f ? Mathf.Clamp(DebugOverride, MinFactor, MaxFactor) : ComputeFactor(Screen.width, Screen.height);
    public static float W => Screen.width / Factor;
    public static float H => Screen.height / Factor;

    // 화면 좌표(좌하단 원점) → OnGUI 좌표(좌상단 원점, 배율 적용).
    public static Vector2 ToGui(Vector2 screenPos) => ComputeToGui(screenPos, Screen.height, Factor);

    // 화면 좌표 두 점이 이룬 사각형 → OnGUI 사각형(드래그 선택 상자용).
    public static Rect ToGuiRect(Vector2 screenA, Vector2 screenB)
    {
        Vector2 a = ToGui(screenA);
        Vector2 b = ToGui(screenB);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    // OnGUI 진입 때 부른다 — 폰트 스킨을 입히고 GUI 좌표계를 배율만큼 키운다. 1920×1080이면 항등이라 현재와 같다.
    public static void Begin()
    {
        LevelUpFontTheme.ApplyImGuiSkin();
        UITheme.ApplySkin();
        float f = Factor;
        GUI.matrix = Mathf.Approximately(f, 1f) ? Matrix4x4.identity : Matrix4x4.Scale(new Vector3(f, f, 1f));
    }
}
