// 자동 생성 — Assets/Editor/Tools/UI/ThemeGen/gen_ui_theme.py가 쓴다. 직접 고치지 않는다.
// 좌표는 아틀라스 PNG의 좌상단 원점 텍셀이다. 여백은 좌·우·상·하 순서의 9분할 경계(텍셀).

public enum UISlice
{
    PanelMain = 0,
    PanelInset = 1,
    PanelHeader = 2,
    PanelHeaderBlue = 3,
    Tooltip = 4,
    BtnNormal = 5,
    BtnHover = 6,
    BtnPressed = 7,
    BtnDisabled = 8,
    BtnActive = 9,
    BtnActiveBlue = 10,
    TabNormal = 11,
    TabActive = 12,
    RowNormal = 13,
    RowHover = 14,
    RowSelected = 15,
    BarTrack = 16,
    BarFillRed = 17,
    BarFillBlue = 18,
    BarFillBronze = 19,
    Slot = 20,
    ScrollTrack = 21,
    ScrollThumb = 22,
    Divider = 23,
}

public readonly struct UISliceInfo
{
    public readonly int X, Y, W, H, BorderL, BorderR, BorderT, BorderB;
    public UISliceInfo(int x, int y, int w, int h, int l, int r, int t, int b)
    {
        X = x; Y = y; W = w; H = h; BorderL = l; BorderR = r; BorderT = t; BorderB = b;
    }
}

public static class UIThemeAtlasData
{
    public const int Width = 128;
    public const int Height = 128;

    // UISlice 값이 곧 인덱스다.
    public static readonly UISliceInfo[] Slices =
    {
        new UISliceInfo(2, 2, 24, 24, 6, 6, 6, 6), // PanelMain
        new UISliceInfo(28, 2, 12, 12, 3, 3, 3, 3), // PanelInset
        new UISliceInfo(42, 2, 24, 16, 6, 6, 6, 6), // PanelHeader
        new UISliceInfo(68, 2, 24, 16, 6, 6, 6, 6), // PanelHeaderBlue
        new UISliceInfo(94, 2, 12, 12, 4, 4, 4, 4), // Tooltip
        new UISliceInfo(108, 2, 16, 16, 4, 4, 4, 4), // BtnNormal
        new UISliceInfo(2, 28, 16, 16, 4, 4, 4, 4), // BtnHover
        new UISliceInfo(20, 28, 16, 16, 4, 4, 4, 4), // BtnPressed
        new UISliceInfo(38, 28, 16, 16, 4, 4, 4, 4), // BtnDisabled
        new UISliceInfo(56, 28, 16, 16, 4, 4, 4, 4), // BtnActive
        new UISliceInfo(74, 28, 16, 16, 4, 4, 4, 4), // BtnActiveBlue
        new UISliceInfo(92, 28, 16, 16, 4, 4, 4, 2), // TabNormal
        new UISliceInfo(110, 28, 16, 16, 4, 4, 4, 2), // TabActive
        new UISliceInfo(2, 46, 8, 8, 2, 2, 2, 2), // RowNormal
        new UISliceInfo(12, 46, 8, 8, 2, 2, 2, 2), // RowHover
        new UISliceInfo(22, 46, 8, 8, 2, 2, 2, 2), // RowSelected
        new UISliceInfo(32, 46, 8, 8, 2, 2, 2, 2), // BarTrack
        new UISliceInfo(42, 46, 8, 8, 2, 2, 2, 2), // BarFillRed
        new UISliceInfo(52, 46, 8, 8, 2, 2, 2, 2), // BarFillBlue
        new UISliceInfo(62, 46, 8, 8, 2, 2, 2, 2), // BarFillBronze
        new UISliceInfo(72, 46, 16, 16, 4, 4, 4, 4), // Slot
        new UISliceInfo(90, 46, 6, 6, 2, 2, 2, 2), // ScrollTrack
        new UISliceInfo(98, 46, 6, 6, 2, 2, 2, 2), // ScrollThumb
        new UISliceInfo(2, 64, 24, 5, 8, 8, 0, 0), // Divider
    };
}
