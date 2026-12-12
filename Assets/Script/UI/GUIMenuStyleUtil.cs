using System.Collections.Generic;
using UnityEngine;

// 모든 OnGUI 패널이 공유하는 위젯·스타일 — 버튼·패널·목록 줄·진행 바·제목판·라벨. 겉모양은 UITheme의 조각(석재 프레임·청동·버건디)이 맡고,
// 이 클래스는 상태(호버·눌림·비활성·활성)를 골라 그리고 글자를 칸에 맞춘다(GUIMouseUtil/GUISpriteUtil과 같은 공용 유틸 관례).
// 글자 폭 측정은 Repaint에서만, 컨트롤 호출 순서는 이벤트와 무관하게 같게 — 이 규칙은 그대로다.
public static class GUIMenuStyleUtil
{
    // ── 호환용 색 상수: 예전 이름을 새 팔레트로 연결한다(호출부는 패널별 정리에서 UITheme로 옮긴다) ──
    public const float ButtonBorderThickness = 2f;
    public static readonly Color ButtonBorderColor = UITheme.Bronze2;
    public const int ButtonFontSize = 18;

    public static readonly Color ActiveColor = UITheme.Burgundy2;
    public static readonly Color InactiveColor = new Color(UITheme.Stone7.r, UITheme.Stone7.g, UITheme.Stone7.b, 0.95f);
    public static readonly Color DisabledColor = new Color(UITheme.Stone8.r, UITheme.Stone8.g, UITheme.Stone8.b, 0.7f);
    public static readonly Color ActiveBorderColor = UITheme.Bronze4;
    public static readonly Color CaptionColor = UITheme.TextDim;
    public static readonly Color WarningColor = UITheme.Warning;
    public static readonly Color DangerColor = UITheme.Danger;

    private const string Ellipsis = "…";

    // IMGUI는 마우스를 올리면 hover, 누르면 active 상태의 글자색을 쓴다. 스킨 기본 라벨은 이 색이 평상시와 달라 마우스를 올린 글자가 미세하게 변해 보이므로,
    // 모든 상태의 글자색을 평상시와 같게 고정한다. 라벨 스타일을 만들고 평상시 글자색을 정한 직후(색을 매 프레임 바꾸면 그때마다) 부른다.
    public static GUIStyle LockStateColors(GUIStyle style)
    {
        Color c = style.normal.textColor;
        style.hover.textColor = c;
        style.active.textColor = c;
        style.focused.textColor = c;
        style.onNormal.textColor = c;
        style.onHover.textColor = c;
        style.onActive.textColor = c;
        style.onFocused.textColor = c;
        return style;
    }
    private static readonly GUIContent _measure = new GUIContent();

    // 버튼 글자는 폭에 들어가도록 최소 크기까지 줄이고, 그래도 넘치면 …로 자른다(여러 줄은 높이도 맞춘다). 스타일은 Clip이라 버튼 밖으로 나가지 않는다.
    // 배경 없는(투명) 스타일인 이유는 DrawFlatButton이 배경을 조각으로 직접 그리고 GUI.Button은 클릭 판정+텍스트 렌더링에만 쓰기 때문
    // (안 그러면 Unity 기본 스킨이 조각 위에 겹쳐져 탁해짐). 캐시 키는 값 타입 튜플로 문자열 할당을 피하고,
    // 진행률처럼 계속 바뀌는 라벨이 무한히 쌓이지 않게 상한을 넘으면 비운다.
    private readonly struct FittedButton
    {
        public readonly GUIStyle Style;
        public readonly string Text;

        public FittedButton(GUIStyle style, string text)
        {
            Style = style;
            Text = text;
        }
    }

    private static readonly Dictionary<(string label, int width, int height, int maxFontSize, int minFontSize, int padding), FittedButton> _fittedButtonCache = new();
    private const int FittedButtonCacheLimit = 512;
    private const float FittedButtonHorizontalPadding = 24f; // 좌우 12씩 — 프레임 두께(6)를 빼고도 글자가 안쪽에 6 이상 뜬다

    private static FittedButton GetFittedButton(string label, Rect rect, int maxFontSize, int minFontSize, float horizontalPadding)
    {
        label ??= string.Empty;
        bool multiLine = label.IndexOf('\n') >= 0;
        var key = (label, Mathf.RoundToInt(rect.width), multiLine ? Mathf.RoundToInt(rect.height) : 0, maxFontSize, minFontSize, Mathf.RoundToInt(horizontalPadding));
        if (_fittedButtonCache.TryGetValue(key, out var cached)) return cached;
        if (_fittedButtonCache.Count >= FittedButtonCacheLimit) _fittedButtonCache.Clear();

        var style = new GUIStyle(GUIStyle.none)
        {
            fontSize = maxFontSize,
            font = LevelUpFontTheme.SemiBoldFont,
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleCenter,
            richText = true,
            clipping = TextClipping.Clip,
        };
        style.normal.textColor = UITheme.Text;
        style.hover.textColor = UITheme.Text;
        style.active.textColor = UITheme.Text;
        style.focused.textColor = UITheme.Text;

        float maxWidth = rect.width - horizontalPadding;
        float maxHeight = rect.height - 4f;
        _measure.text = label;
        int fontSize = maxFontSize;
        while (fontSize > minFontSize
            && (style.CalcSize(_measure).x > maxWidth || (multiLine && style.CalcHeight(_measure, rect.width) > maxHeight)))
        {
            fontSize--;
            style.fontSize = fontSize;
        }

        // 서식 태그가 든 라벨은 중간에서 자르면 태그가 깨지므로 Clip에 맡긴다.
        string shown = label;
        if (label.IndexOf('<') < 0 && style.CalcSize(_measure).x > maxWidth)
            shown = EllipsizeLines(label, style, maxWidth);

        var fitted = new FittedButton(style, shown);
        _fittedButtonCache[key] = fitted;
        return fitted;
    }

    // 폭에 들어가지 않으면 뒤를 잘라 …를 붙인다. 글자 폭 측정이 들어 있어 Repaint에서만 부른다.
    public static string Ellipsize(string text, GUIStyle style, float maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (maxWidth <= 0f) return string.Empty;

        _measure.text = text;
        if (style.CalcSize(_measure).x <= maxWidth) return text;

        int lo = 0;
        int hi = text.Length - 1; // 앞에서 lo글자를 남기고 …를 붙였을 때 들어가는 가장 큰 lo
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            _measure.text = text.Substring(0, mid) + Ellipsis;
            if (style.CalcSize(_measure).x <= maxWidth) lo = mid;
            else hi = mid - 1;
        }
        return lo <= 0 ? Ellipsis : text.Substring(0, lo) + Ellipsis;
    }

    private static string EllipsizeLines(string text, GUIStyle style, float maxWidth)
    {
        if (text.IndexOf('\n') < 0) return Ellipsize(text, style, maxWidth);
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++) lines[i] = Ellipsize(lines[i], style, maxWidth);
        return string.Join("\n", lines);
    }

    // 마우스가 rect 위에 있는지 — 그릴 때(Repaint)만 본다. 다른 창이 위에 겹쳐 있어도 가리지 못하므로 겹치지 않는 자리의 위젯에만 의미가 있다.
    private static bool IsHover(Rect rect) => Event.current.type == EventType.Repaint && rect.Contains(Event.current.mousePosition);

    // 누르는 중(다른 컨트롤이 잡고 있으면 이 칸에서도 눌린 것처럼 보일 수 있다 — 겉모양뿐이다).
    private static bool IsPressed(bool hover) => hover && GUIUtility.hotControl != 0;

    // 하단 메뉴 바/서브메뉴/정보 탭이 공유하는 버튼 하나(조각 배경 + 글자 자동 축소 텍스트)를 그리고 클릭 여부를 돌려준다.
    // 상태: 비활성 > 활성(선택=버건디, blue면 청색) > 눌림 > 호버 > 기본.
    // maxFontSize/minFontSize/horizontalPadding는 월드 배율로 크기가 바뀌는 버튼(배치모드 방 패널)용 — 기본값이면 기존 버튼과 같다.
    public static bool DrawFlatButton(Rect rect, string label, bool active, bool interactable = true,
        int maxFontSize = ButtonFontSize, int minFontSize = 11, float horizontalPadding = FittedButtonHorizontalPadding, bool blue = false)
    {
        bool hover = interactable && IsHover(rect);
        UITheme.DrawSlice(rect, UITheme.ButtonSliceFor(active, interactable, hover, IsPressed(hover), blue));
        // 프레임(위아래 각 6)을 뺀 높이에 글자가 들어가도록 큰 글자는 낮은 버튼에서 줄인다.
        maxFontSize = Mathf.Max(minFontSize, Mathf.Min(maxFontSize, Mathf.FloorToInt(rect.height - 12f)));

        FittedButton fitted = GetFittedButton(label, rect, maxFontSize, minFontSize, horizontalPadding);
        bool wasEnabled = GUI.enabled;
        GUI.enabled = interactable;
        bool clicked = GUI.Button(rect, fitted.Text, fitted.Style);
        GUI.enabled = wasEnabled;
        return clicked;
    }

    // 버튼 밖의 한 줄 제목(소제목 판 등) — 폭에 들어가도록 글자를 줄이고, 최소 크기에서도 넘치면 …로 자른다. 버튼과 같은 맞춤 규칙·캐시를 쓴다.
    public static void DrawFittedLabel(Rect rect, string label, int maxFontSize = ButtonFontSize, int minFontSize = 11, float horizontalPadding = FittedButtonHorizontalPadding)
    {
        FittedButton fitted = GetFittedButton(label, rect, maxFontSize, minFontSize, horizontalPadding);
        GUI.Label(rect, fitted.Text, fitted.Style);
    }

    private static readonly GUILayoutOption[] DefaultLayoutButtonOptions = { GUILayout.Height(24f) };

    // GUILayout 흐름 안에서 DrawFlatButton을 쓰기 위한 래퍼 — GUILayoutUtility.GetRect로 흐름상의 Rect만 받아와
    // 그 위에 기존 DrawFlatButton을 그대로 그린다. 글자 길이로 최소 폭을 요청하면 긴 라벨이 스크롤 영역 자체를
    // 가로로 넓혀 글자가 화면 밖으로 밀리므로, 폭은 배치가 정하고 글자가 그 안에 맞춘다.
    public static bool DrawFlatButtonLayout(string label, bool active = false, bool interactable = true, params GUILayoutOption[] options)
    {
        if (options == null || options.Length == 0) options = DefaultLayoutButtonOptions;
        Rect rect = GUILayoutUtility.GetRect(GUIContent.none, GUIStyle.none, options);
        return DrawFlatButton(rect, label, active, interactable);
    }

    // 탭 한 칸 — 활성 탭은 아래가 열려 내용 패널과 이어진다. blue는 인류 화면용(조각은 같고 글자색만 다르다).
    public static bool DrawTabButton(Rect rect, string label, bool active, bool interactable = true)
    {
        bool hover = interactable && !active && IsHover(rect);
        UITheme.DrawSlice(rect, active ? UISlice.TabActive : UISlice.TabNormal, hover ? new Color(1.18f, 1.12f, 1.12f, 1f) : (Color?)null);
        GUIStyle style = active ? TabActiveStyle : TabStyle;
        GUI.Label(rect, label, style);
        bool wasEnabled = GUI.enabled;
        GUI.enabled = interactable;
        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        GUI.enabled = wasEnabled;
        return clicked;
    }

    // 버튼이 아닌 상시 표시 텍스트(배속 안내, 자원 보유량 등)도 같은 스타일 언어(제목 강조 + 어두운 석재 박스)를 쓴다.
    public const int LabelFontSize = 20;
    public static readonly Color PanelBackgroundColor = new Color(UITheme.Stone8.r, UITheme.Stone8.g, UITheme.Stone8.b, 0.95f);

    private static GUIStyle _labelStyle;

    public static GUIStyle LabelStyle
    {
        get
        {
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = LabelFontSize, font = LevelUpFontTheme.BoldFont, fontStyle = FontStyle.Normal, richText = true };
                _labelStyle.normal.textColor = UITheme.Text;
                LockStateColors(_labelStyle);
            }
            return _labelStyle;
        }
    }

    // 정보량이 많은 패널은 LabelStyle(20px)이 너무 커서 줄바꿈/잘림이 심해지므로,
    // 본문용 SemiBold와 줄바꿈을 쓰는 보조 스타일.
    public const int BodyLabelFontSize = 14;
    private static GUIStyle _bodyLabelStyle;

    public static GUIStyle BodyLabelStyle
    {
        get
        {
            if (_bodyLabelStyle == null)
            {
                _bodyLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = BodyLabelFontSize, font = LevelUpFontTheme.SemiBoldFont, fontStyle = FontStyle.Normal, richText = true, wordWrap = true };
                _bodyLabelStyle.normal.textColor = UITheme.Text;
                LockStateColors(_bodyLabelStyle);
            }
            return _bodyLabelStyle;
        }
    }

    private static GUIStyle MakeCompactLabel(int fontSize, FontStyle fontStyle, Color color, bool wordWrap, TextAnchor anchor, bool richText = true)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            font = fontStyle == FontStyle.Bold ? LevelUpFontTheme.BoldFont : LevelUpFontTheme.SemiBoldFont,
            fontStyle = FontStyle.Normal,
            richText = richText,
            wordWrap = wordWrap,
            alignment = anchor,
            margin = new RectOffset(0, 0, 0, 1),
            padding = new RectOffset(2, 2, 0, 1),
        };
        style.normal.textColor = color;
        return LockStateColors(style);
    }

    // 여백을 줄인 패널용 스타일 — 본문(줄바꿈)·보조 설명·경고, 그리고 한 줄 고정 칸용(넘치면 DrawClippedLabel이 …로 줄인다).
    private static GUIStyle _compactBodyLabelStyle, _captionLabelStyle, _warningLabelStyle, _lineLabelStyle, _headerLabelStyle, _tabStyle, _tabActiveStyle;
    public static GUIStyle CompactBodyLabelStyle => _compactBodyLabelStyle ??= MakeCompactLabel(BodyLabelFontSize, FontStyle.Normal, UITheme.Text, true, TextAnchor.UpperLeft);
    public static GUIStyle CaptionLabelStyle => _captionLabelStyle ??= MakeCompactLabel(12, FontStyle.Normal, CaptionColor, true, TextAnchor.UpperLeft);
    public static GUIStyle WarningLabelStyle => _warningLabelStyle ??= MakeCompactLabel(13, FontStyle.Bold, WarningColor, true, TextAnchor.UpperLeft);
    public static GUIStyle LineLabelStyle => _lineLabelStyle ??= MakeCompactLabel(BodyLabelFontSize, FontStyle.Normal, UITheme.Text, false, TextAnchor.MiddleLeft, richText: false);
    public static GUIStyle HeaderLabelStyle => _headerLabelStyle ??= MakeCompactLabel(16, FontStyle.Bold, UITheme.Text, false, TextAnchor.MiddleLeft, richText: false);
    private static GUIStyle TabStyle => _tabStyle ??= MakeCompactLabel(14, FontStyle.Normal, UITheme.TextDim, false, TextAnchor.MiddleCenter, richText: false);
    private static GUIStyle TabActiveStyle => _tabActiveStyle ??= MakeCompactLabel(14, FontStyle.Bold, UITheme.Text, false, TextAnchor.MiddleCenter, richText: false);

    // 고정 칸 안의 한 줄 글자 — 넘치면 …로 줄인다. 글자 폭 측정은 그릴 때(Repaint)만 하고, 호출 순서는 이벤트와 무관하게 같다.
    // richColor(예 "#c8c8c8")를 주면 줄인 뒤에 색 태그로 감싼다 - 태그를 먼저 붙이면 자르다가 깨진다(richText 스타일에서만 쓴다).
    public static void DrawClippedLabel(Rect rect, string text, GUIStyle style, string richColor = null)
    {
        bool repaint = Event.current.type == EventType.Repaint;
        string shown = repaint ? Ellipsize(text, style, rect.width - style.padding.horizontal) : text;
        if (richColor != null) shown = string.Concat("<color=", richColor, ">", shown, "</color>");
        GUI.Label(rect, shown, style);
    }

    // 마우스·시설 곁에 띄우는 한 줄 안내 상자 - 바탕 + 넘치면 …로 줄이는 글자. center는 상자 중심(OnGUI 좌표)이다.
    public static void DrawCaptionBox(Vector2 center, string text, float width)
    {
        var rect = new Rect(center.x - width * 0.5f, center.y - 16f, width, 32f);
        DrawPanelBox(rect, PanelKind.Thin);
        DrawClippedLabel(new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, rect.height - 8f), text, LineLabelStyle);
    }

    // ── 목록 한 줄(두 줄 높이) — 왼쪽 제목 + 오른쪽 보조 글자 + 아래 설명 한 줄. 모든 글자는 칸 안에서 …로 줄어든다 ──
    public const float ListRowHeight = 36f;
    private const float ListRowPadX = 8f;
    private static GUIStyle _rowTitleStyle, _rowRightStyle, _rowRightDangerStyle, _rowDetailStyle, _rowWarnStyle;
    private static GUIStyle RowTitleStyle => _rowTitleStyle ??= MakeCompactLabel(13, FontStyle.Normal, UITheme.Text, false, TextAnchor.UpperLeft, richText: false);
    private static GUIStyle RowRightStyle => _rowRightStyle ??= MakeCompactLabel(12, FontStyle.Normal, CaptionColor, false, TextAnchor.UpperRight, richText: false);
    private static GUIStyle RowRightDangerStyle => _rowRightDangerStyle ??= MakeCompactLabel(12, FontStyle.Bold, DangerColor, false, TextAnchor.UpperRight, richText: false);
    private static GUIStyle RowDetailStyle => _rowDetailStyle ??= MakeCompactLabel(12, FontStyle.Normal, CaptionColor, false, TextAnchor.UpperLeft, richText: false);
    private static GUIStyle RowWarnStyle => _rowWarnStyle ??= MakeCompactLabel(12, FontStyle.Bold, WarningColor, false, TextAnchor.UpperLeft, richText: false);

    // rightDanger: 오른쪽 글자를 빨강으로(예: 다른 작업 중이라 배정하면 그 일에서 빠지는 유닛)
    public static bool DrawListRow(Rect rect, string left, string right, string detail, bool active, bool interactable = true, bool warnDetail = false, bool rightDanger = false)
    {
        bool hover = interactable && IsHover(rect);
        UITheme.DrawSlice(rect, active ? UISlice.RowSelected : (hover ? UISlice.RowHover : UISlice.RowNormal));
        bool wasEnabled = GUI.enabled;
        GUI.enabled = interactable;
        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        GUI.enabled = wasEnabled;

        bool repaint = Event.current.type == EventType.Repaint; // 글자 폭 측정은 그릴 때만 한다(라벨 호출 순서는 이벤트와 무관하게 같다)
        float innerWidth = rect.width - ListRowPadX * 2f;
        GUIStyle titleStyle = RowTitleStyle;
        GUIStyle rightStyle = rightDanger ? RowRightDangerStyle : RowRightStyle;
        GUIStyle detailStyle = warnDetail ? RowWarnStyle : RowDetailStyle;

        string leftShown = left;
        float leftWidth = 0f;
        if (repaint)
        {
            leftShown = Ellipsize(left, titleStyle, innerWidth - titleStyle.padding.horizontal);
            if (!string.IsNullOrEmpty(leftShown))
            {
                _measure.text = leftShown;
                leftWidth = titleStyle.CalcSize(_measure).x;
            }
        }

        // 비활성 줄은 글자를 흐리게(GUI.enabled=false의 반투명에 맡기지 않고 알파를 직접 낮춘다)
        Color prevColor = GUI.color;
        if (!interactable) GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * 0.55f);

        var titleRect = new Rect(rect.x + ListRowPadX, rect.y + 2f, innerWidth, 17f);
        GUI.Label(titleRect, leftShown, titleStyle);

        float rightMax = innerWidth - leftWidth - 10f;
        bool showRight = !repaint || (!string.IsNullOrEmpty(right) && rightMax > 24f);
        GUI.Label(titleRect, showRight ? (repaint ? Ellipsize(right, rightStyle, rightMax - rightStyle.padding.horizontal) : right) : string.Empty, rightStyle);

        var detailRect = new Rect(rect.x + ListRowPadX, rect.y + 19f, innerWidth, 15f);
        GUI.Label(detailRect, repaint ? Ellipsize(detail, detailStyle, innerWidth - detailStyle.padding.horizontal) : detail, detailStyle);
        GUI.color = prevColor;
        return clicked;
    }

    // 패널 높이를 내용에 맞출 때 쓴다 — 내용 높이를 Repaint에서 재 두고 다음 프레임부터 패널 높이로 쓴다(한 프레임 안에서 Layout과 Repaint의 Rect가 달라지지 않게).
    // GUILayout.EndVertical() 바로 뒤에서 부른다.
    public static void MeasureContent(ref float contentHeight)
    {
        Rect last = GUILayoutUtility.GetLastRect();
        if (Event.current.type == EventType.Repaint) contentHeight = last.height;
    }

    // ── 패널·프레임 ──
    // Main = 두꺼운 석재 프레임(창·큰 패널), Thin = 얇은 프레임(툴팁·작은 상자), Inset = 안쪽으로 파인 바탕(목록·본문), Auto = 짧은 변이 64 미만이면 Thin.
    public enum PanelKind { Auto, Main, Thin, Inset }

    // 큰 프레임(Main) 안쪽에 글자를 놓을 때 띄울 간격(OnGUI 단위) — 프레임 두께 12(6텍셀×2) + 여유.
    public const float PanelPadding = 18f;
    // Thin 프레임(두께 8) 안쪽 간격.
    public const float ThinPadding = 12f;

    public static void DrawPanelBox(Rect r) => DrawPanelBox(r, PanelKind.Auto);

    public static void DrawPanelBox(Rect r, PanelKind kind)
    {
        if (kind == PanelKind.Auto) kind = Mathf.Min(r.width, r.height) < 64f ? PanelKind.Thin : PanelKind.Main;
        UISlice slice = kind == PanelKind.Main ? UISlice.PanelMain : (kind == PanelKind.Inset ? UISlice.PanelInset : UISlice.Tooltip);
        UITheme.DrawSlice(r, slice);
    }

    // 제목판(버건디, 인류 화면은 blue) + 제목 글자.
    public static void DrawHeader(Rect r, string title, bool blue = false)
    {
        UITheme.DrawSlice(r, blue ? UISlice.PanelHeaderBlue : UISlice.PanelHeader);
        DrawClippedLabel(new Rect(r.x + 12f, r.y, r.width - 24f, r.height), title, HeaderLabelStyle);
    }

    // 진행 바 — 트랙 위에 채움을 안쪽 여백만큼 들여 그린다. value01은 0~1.
    public enum BarTone { Red, Blue, Bronze }

    public static void DrawProgressBar(Rect r, float value01, BarTone tone = BarTone.Red)
    {
        UITheme.DrawSlice(r, UISlice.BarTrack);
        float inset = UITheme.TexelGui * 2f; // 트랙 테두리 두께
        float fullW = r.width - inset * 2f;
        float w = fullW * Mathf.Clamp01(value01);
        if (w < UITheme.TexelGui * 2f || r.height <= inset * 2f) return; // 너무 짧으면 그리지 않는다(9분할이 깨진다)
        UISlice fill = tone == BarTone.Blue ? UISlice.BarFillBlue : (tone == BarTone.Bronze ? UISlice.BarFillBronze : UISlice.BarFillRed);
        UITheme.DrawSlice(new Rect(r.x + inset, r.y + inset, w, r.height - inset * 2f), fill);
    }

    // 구분선(양 끝 마름모). 높이는 조각 그대로 10 안팎을 쓴다.
    public static void DrawDivider(Rect r) => UITheme.DrawSlice(r, UISlice.Divider);

    // ── 예전 API(호출부 호환) ──
    public static void DrawButtonBorder(Rect r) => DrawButtonBorder(r, ButtonBorderColor);

    // 임의 사각형의 단색 외곽선 — 데이터 표시(지도·월드 오버레이)나 선택 강조처럼 조각이 어울리지 않는 곳에 쓴다.
    public static void DrawButtonBorder(Rect r, Color color)
    {
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, ButtonBorderThickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.yMax - ButtonBorderThickness, r.width, ButtonBorderThickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x, r.y, ButtonBorderThickness, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax - ButtonBorderThickness, r.y, ButtonBorderThickness, r.height), Texture2D.whiteTexture);
        GUI.color = prev;
    }
}
