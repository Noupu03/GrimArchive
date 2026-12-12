using Cysharp.Threading.Tasks;
using UnityEngine;

// UI 테마 — "어두운 석재 + 청동 + 버건디". 팔레트 상수와 9분할 조각 그리기를 한 곳에 둔다.
// 조각은 단일 아틀라스(Art/Sprites/UI/Theme/ui_theme.png, 좌표표는 UIThemeAtlasData)에서 읽고, 로드 전이거나 없으면 순색 폴백으로 그린다.
// 아틀라스는 GameSession.Initialize와 타이틀 부팅에서 미리 적재한다(CLAUDE.md의 Addressables 규칙).
public static class UITheme
{
    // ── 팔레트(gen_ui_theme.py의 C 표와 같은 값) ──
    private static Color Hex(string rgb, float a = 1f)
    {
        float r = System.Convert.ToInt32(rgb.Substring(0, 2), 16) / 255f;
        float g = System.Convert.ToInt32(rgb.Substring(2, 2), 16) / 255f;
        float b = System.Convert.ToInt32(rgb.Substring(4, 2), 16) / 255f;
        return new Color(r, g, b, a);
    }

    public static readonly Color Ink = Hex("0e0d12");
    public static readonly Color Stone9 = Hex("17151b"), Stone8 = Hex("201d26"), Stone7 = Hex("2b2731"), Stone6 = Hex("3a3541"), Stone5 = Hex("4a4452");
    public static readonly Color Rock1 = Hex("433738"), Rock2 = Hex("7c6c63"), Rock3 = Hex("a8a294"); // 웨이브 게이지 프레임의 웜그레이 석재
    public static readonly Color Bronze0 = Hex("3d2d17"), Bronze1 = Hex("5b4426"), Bronze2 = Hex("8c6a35"), Bronze3 = Hex("c49a52"), Bronze4 = Hex("e6c27a");
    public static readonly Color Burgundy0 = Hex("2a0f17"), Burgundy1 = Hex("3a1620"), Burgundy2 = Hex("6b2535"), Burgundy3 = Hex("9a3a4c"), Burgundy4 = Hex("c05a6c");
    public static readonly Color Blue1 = Hex("1f3047"), Blue2 = Hex("2f4867"), Blue3 = Hex("40628c"), Blue4 = Hex("7fa3cf"); // 인류 화면 강조

    public static readonly Color Text = Hex("e8dcc0");      // 양피지색 본문
    public static readonly Color TextDim = Hex("a89c84");   // 보조 설명
    public static readonly Color TextOff = Hex("6f6757");   // 비활성
    public static readonly Color Warning = Hex("e0a040");
    public static readonly Color Danger = Hex("d4483c");
    public static readonly Color Success = Hex("6f9a52");

    // ── 아틀라스 ──
    private static Texture2D _atlas;
    public static bool IsLoaded => _atlas != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        _atlas = null; // 도메인 리로드 없이 Play를 다시 시작해도 새로 읽는다
        _skinApplied = false;
        _scrollTrack = _scrollThumbV = _scrollThumbH = null;
    }

    // 텍셀 한 칸의 OnGUI 단위 크기 — 화면에서 정수 픽셀이 되도록 맞춘 값(1080p에서 2).
    public static float TexelGui
    {
        get
        {
            float f = UIScale.Factor;
            return UIScale.TexelPixels(f) / f;
        }
    }

    // ── 기본 스킨 ──
    // IMGUI 기본 스킨의 글자색과 스크롤바를 테마에 맞춘다. GUILayout.BeginScrollView가 이 스킨을 쓰므로 패널 코드는 그대로 둔다.
    private static bool _skinApplied;
    private static Texture2D _scrollTrack, _scrollThumbV, _scrollThumbH;
    private const float ScrollbarSize = 12f;

    public static void ApplySkin()
    {
        if (_skinApplied) return;
        _skinApplied = true;
        GUISkin skin = GUI.skin;

        foreach (GUIStyle s in new[] { skin.label, skin.box, skin.button, skin.toggle, skin.textField, skin.textArea })
        {
            s.normal.textColor = Text;
            GUIMenuStyleUtil.LockStateColors(s);
        }

        _scrollTrack = MakeTexture(new[,]
        {
            { Ink, Ink, Ink, Ink },
            { Ink, Stone9, Stone9, Ink },
            { Ink, Stone9, Stone9, Ink },
            { Ink, Ink, Ink, Ink },
        });
        Color[,] thumb =
        {
            { Ink, Ink, Ink, Ink },
            { Ink, Bronze3, Bronze3, Ink },
            { Ink, Bronze2, Bronze2, Ink },
            { Ink, Bronze1, Bronze1, Ink },
            { Ink, Ink, Ink, Ink },
        };
        _scrollThumbV = MakeTexture(thumb);
        _scrollThumbH = MakeTexture(Transpose(thumb));

        StyleScrollbar(skin.verticalScrollbar, skin.verticalScrollbarThumb, skin.verticalScrollbarUpButton, skin.verticalScrollbarDownButton, _scrollThumbV, new RectOffset(2, 2, 4, 4), vertical: true);
        StyleScrollbar(skin.horizontalScrollbar, skin.horizontalScrollbarThumb, skin.horizontalScrollbarLeftButton, skin.horizontalScrollbarRightButton, _scrollThumbH, new RectOffset(4, 4, 2, 2), vertical: false);
    }

    private static void StyleScrollbar(GUIStyle track, GUIStyle thumb, GUIStyle lessButton, GUIStyle moreButton, Texture2D thumbTex, RectOffset thumbBorder, bool vertical)
    {
        SetBackground(track, _scrollTrack, new RectOffset(2, 2, 2, 2));
        SetBackground(thumb, thumbTex, thumbBorder);
        foreach (GUIStyle s in new[] { track, thumb })
        {
            s.margin = new RectOffset(0, 0, 0, 0);
            s.padding = new RectOffset(0, 0, 0, 0);
            s.overflow = new RectOffset(0, 0, 0, 0);
            if (vertical) s.fixedWidth = ScrollbarSize; else s.fixedHeight = ScrollbarSize;
        }
        foreach (GUIStyle s in new[] { lessButton, moreButton }) // 위·아래 화살표 버튼은 쓰지 않는다
        {
            SetBackground(s, null, new RectOffset(0, 0, 0, 0));
            s.fixedWidth = 0f;
            s.fixedHeight = 0f;
        }
    }

    private static void SetBackground(GUIStyle style, Texture2D tex, RectOffset border)
    {
        style.normal.background = tex;
        style.hover.background = tex;
        style.active.background = tex;
        style.focused.background = tex;
        style.onNormal.background = tex;
        style.onHover.background = tex;
        style.onActive.background = tex;
        style.onFocused.background = tex;
        style.border = border;
    }

    private static Color[,] Transpose(Color[,] src)
    {
        int h = src.GetLength(0), w = src.GetLength(1);
        var dst = new Color[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) dst[x, y] = src[y, x];
        return dst;
    }

    // 텍셀 격자(좌상단 원점)를 가로세로 2배 도트로 펴서 Point 텍스처로 만든다 — 화면에서 텍셀 한 칸이 2px.
    private static Texture2D MakeTexture(Color[,] texels)
    {
        int h = texels.GetLength(0), w = texels.GetLength(1);
        var tex = new Texture2D(w * 2, h * 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                        tex.SetPixel(x * 2 + dx, (h - 1 - y) * 2 + dy, texels[y, x]);
        tex.Apply(false, true);
        return tex;
    }

    public static async UniTask LoadAsync()
    {
        if (_atlas != null) return;
        _atlas = await GameAssets.LoadAsync<Texture2D>(AssetKeys.UIThemeAtlas);
    }

    // ── 9분할 계산(순수) ──
    public struct Piece
    {
        public Rect Dst;
        public Rect Uv;
    }

    private static readonly float[] _xs = new float[4], _ys = new float[4];
    private static readonly int[] _sx = new int[4], _sy = new int[4];

    // 조각 한 장을 rect에 맞춰 최대 9조각으로 나눈다. texelGui = 텍셀 한 칸의 OnGUI 단위 크기(모서리는 이 크기로 고정, 변은 늘어난다).
    // rect가 모서리 두 개보다 작으면 모서리를 비례해 줄인다. 반환: 채운 조각 수(0~9).
    public static int ComputePieces(Rect rect, UISliceInfo s, float texelGui, int atlasW, int atlasH, Piece[] pieces)
    {
        float L = s.BorderL * texelGui, R = s.BorderR * texelGui, T = s.BorderT * texelGui, B = s.BorderB * texelGui;
        if (L + R > rect.width && L + R > 0f) { float k = rect.width / (L + R); L *= k; R *= k; }
        if (T + B > rect.height && T + B > 0f) { float k = rect.height / (T + B); T *= k; B *= k; }

        _xs[0] = rect.x; _xs[1] = rect.x + L; _xs[2] = rect.xMax - R; _xs[3] = rect.xMax;
        _ys[0] = rect.y; _ys[1] = rect.y + T; _ys[2] = rect.yMax - B; _ys[3] = rect.yMax;
        _sx[0] = s.X; _sx[1] = s.X + s.BorderL; _sx[2] = s.X + s.W - s.BorderR; _sx[3] = s.X + s.W;
        _sy[0] = s.Y; _sy[1] = s.Y + s.BorderT; _sy[2] = s.Y + s.H - s.BorderB; _sy[3] = s.Y + s.H;

        int n = 0;
        for (int j = 0; j < 3; j++)
        {
            for (int i = 0; i < 3; i++)
            {
                float dw = _xs[i + 1] - _xs[i], dh = _ys[j + 1] - _ys[j];
                int sw = _sx[i + 1] - _sx[i], sh = _sy[j + 1] - _sy[j];
                if (dw <= 0f || dh <= 0f || sw <= 0 || sh <= 0) continue;
                pieces[n].Dst = new Rect(_xs[i], _ys[j], dw, dh);
                // 아틀라스 좌표는 좌상단 원점, 텍스처 UV는 좌하단 원점이다.
                pieces[n].Uv = new Rect(_sx[i] / (float)atlasW, 1f - _sy[j + 1] / (float)atlasH, sw / (float)atlasW, sh / (float)atlasH);
                n++;
            }
        }
        return n;
    }

    // 버튼 상태 → 조각. 비활성 > 활성(선택) > 눌림 > 호버 > 기본 순이다.
    public static UISlice ButtonSliceFor(bool active, bool enabled, bool hover, bool pressed, bool blue = false)
    {
        if (!enabled) return UISlice.BtnDisabled;
        if (active) return blue ? UISlice.BtnActiveBlue : UISlice.BtnActive;
        if (pressed) return UISlice.BtnPressed;
        return hover ? UISlice.BtnHover : UISlice.BtnNormal;
    }

    private static readonly Piece[] _pieces = new Piece[9];

    // 조각을 그린다. tint는 GUI.color에 곱해진다(페이드 중인 패널의 알파가 그대로 먹는다).
    public static void DrawSlice(Rect rect, UISlice slice, Color? tint = null)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color prev = GUI.color;
        GUI.color = tint.HasValue ? prev * tint.Value : prev;
        if (_atlas == null) DrawFallback(rect, slice);
        else
        {
            float f = UIScale.Factor;
            float texelGui = UIScale.TexelPixels(f) / f; // 텍셀 한 칸이 화면에서 정수 픽셀이 되게
            int n = ComputePieces(UIScale.SnapToPixels(rect, f), UIThemeAtlasData.Slices[(int)slice], texelGui, UIThemeAtlasData.Width, UIThemeAtlasData.Height, _pieces);
            for (int i = 0; i < n; i++) GUI.DrawTextureWithTexCoords(_pieces[i].Dst, _atlas, _pieces[i].Uv, true);
        }
        GUI.color = prev;
    }

    // 아틀라스가 없을 때의 순색 폴백 — 모양은 거칠어도 화면이 비거나 예외가 나지 않는다.
    private static void DrawFallback(Rect rect, UISlice slice)
    {
        FallbackColors(slice, out Color fill, out Color edge);
        Color prev = GUI.color;
        GUI.color = prev * edge;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        var inner = new Rect(rect.x + 2f, rect.y + 2f, Mathf.Max(0f, rect.width - 4f), Mathf.Max(0f, rect.height - 4f));
        GUI.color = prev * fill;
        GUI.DrawTexture(inner, Texture2D.whiteTexture);
        GUI.color = prev;
    }

    public static void FallbackColors(UISlice slice, out Color fill, out Color edge)
    {
        edge = Bronze2;
        switch (slice)
        {
            case UISlice.BtnActive: case UISlice.TabActive: case UISlice.PanelHeader: case UISlice.RowSelected: case UISlice.BarFillRed:
                fill = Burgundy2; break;
            case UISlice.BtnActiveBlue: case UISlice.PanelHeaderBlue: case UISlice.BarFillBlue:
                fill = Blue2; break;
            case UISlice.BtnHover: fill = Stone6; break;
            case UISlice.BtnPressed: case UISlice.BtnDisabled: case UISlice.PanelInset: case UISlice.BarTrack: case UISlice.Slot: case UISlice.ScrollTrack:
                fill = Stone9; break;
            case UISlice.BarFillBronze: case UISlice.ScrollThumb: case UISlice.Divider:
                fill = Bronze2; break;
            default: fill = Stone7; break;
        }
    }
}
