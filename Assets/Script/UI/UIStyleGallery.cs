using UnityEngine;

// 디버그 > UI 스타일 갤러리 — 팔레트·조각·상태·글자를 한 화면에 늘어놓고, 배율을 강제로 바꿔 볼 수 있다.
// 새 UI 스킨을 확인하는 기준 화면이다(스크롤 영역 안에 그린다).
public class UIStyleGallery : MonoBehaviour
{
    private bool _open;
    private Vector2 _scroll;
    private float _bar = 0.6f;
    private int _tab;
    private int _row = 1;
    private GUIStyle _label, _small, _title;

    public bool IsOpen => _open;
    public void Toggle() => _open = !_open;
    public bool IsMouseOver() => _open && GUIMouseUtil.IsMouseOverRect(PanelRect());

    private static Rect PanelRect()
    {
        float w = Mathf.Min(1000f, UIScale.W - 60f), h = Mathf.Min(780f, UIScale.H - 140f);
        return new Rect(30f, 56f, w, h);
    }

    private void EnsureStyles()
    {
        if (_label != null) return;
        _label = new GUIStyle(GUI.skin.label) { fontSize = 14, font = LevelUpFontTheme.SemiBoldFont, alignment = TextAnchor.MiddleLeft, richText = true };
        _label.normal.textColor = UITheme.Text;
        GUIMenuStyleUtil.LockStateColors(_label);
        _small = new GUIStyle(_label) { fontSize = 12 };
        _small.normal.textColor = UITheme.TextDim;
        GUIMenuStyleUtil.LockStateColors(_small);
        _title = new GUIStyle(_label) { fontSize = 18, font = LevelUpFontTheme.BoldFont };
        GUIMenuStyleUtil.LockStateColors(_title);
    }

    private bool SliceButton(Rect r, string text, bool active = false, bool enabled = true, bool blue = false)
    {
        bool clicked = false;
        bool repaint = Event.current.type == EventType.Repaint;
        bool hover = repaint && r.Contains(Event.current.mousePosition);
        bool pressed = hover && GUIUtility.hotControl != 0;
        UITheme.DrawSlice(r, UITheme.ButtonSliceFor(active, enabled, hover, pressed, blue));
        GUI.enabled = enabled;
        clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
        GUI.enabled = true;
        _label.alignment = TextAnchor.MiddleCenter;
        Color c = _label.normal.textColor;
        _label.normal.textColor = enabled ? UITheme.Text : UITheme.TextOff;
        GUIMenuStyleUtil.LockStateColors(_label);
        GUI.Label(r, text, _label);
        _label.normal.textColor = c;
        GUIMenuStyleUtil.LockStateColors(_label);
        _label.alignment = TextAnchor.MiddleLeft;
        return clicked;
    }

    private void OnGUI()
    {
        UIScale.Begin();
        if (!_open) return;
        GUI.depth = -900;
        EnsureStyles();

        Rect panel = PanelRect();
        UITheme.DrawSlice(panel, UISlice.PanelMain);
        var header = new Rect(panel.x + 12f, panel.y + 12f, panel.width - 24f, 36f);
        UITheme.DrawSlice(header, UISlice.PanelHeader);
        GUI.Label(new Rect(header.x + 14f, header.y, 300f, header.height), $"UI 스타일 갤러리  (배율 {UIScale.Factor:0.00})", _title);

        // 헤더 오른쪽: 배율 강제 + 닫기
        float bx = header.xMax - 8f - 64f;
        if (SliceButton(new Rect(bx, header.y + 4f, 64f, 28f), "닫기")) _open = false;
        float[] scales = { 0f, 0.75f, 1f, 1.5f, 2f };
        string[] names = { "자동", "0.75", "1.0", "1.5", "2.0" };
        for (int i = scales.Length - 1; i >= 0; i--)
        {
            bx -= 52f;
            if (SliceButton(new Rect(bx, header.y + 4f, 48f, 28f), names[i], Mathf.Approximately(UIScale.DebugOverride, scales[i]))) UIScale.DebugOverride = scales[i];
        }

        var view = new Rect(panel.x + 16f, panel.y + 58f, panel.width - 32f, panel.height - 74f);
        UITheme.DrawSlice(view, UISlice.PanelInset);
        var inner = new Rect(view.x + 8f, view.y + 8f, view.width - 16f, view.height - 16f);
        var content = new Rect(0f, 0f, inner.width - 20f, 860f);
        _scroll = GUI.BeginScrollView(inner, _scroll, content);
        DrawContent(content.width);
        GUI.EndScrollView();

        Event e = Event.current;
        if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && panel.Contains(e.mousePosition)) { if (e.type == EventType.MouseDown) e.Use(); }
    }

    private void DrawContent(float w)
    {
        float y = 0f;

        // 팔레트
        GUI.Label(new Rect(0f, y, w, 22f), "팔레트", _title); y += 26f;
        (string, Color)[] swatches =
        {
            ("Ink", UITheme.Ink), ("Stone9", UITheme.Stone9), ("Stone8", UITheme.Stone8), ("Stone7", UITheme.Stone7), ("Stone6", UITheme.Stone6), ("Stone5", UITheme.Stone5),
            ("Rock1", UITheme.Rock1), ("Rock2", UITheme.Rock2), ("Rock3", UITheme.Rock3),
            ("Bronze1", UITheme.Bronze1), ("Bronze2", UITheme.Bronze2), ("Bronze3", UITheme.Bronze3), ("Bronze4", UITheme.Bronze4),
            ("Burg1", UITheme.Burgundy1), ("Burg2", UITheme.Burgundy2), ("Burg3", UITheme.Burgundy3), ("Burg4", UITheme.Burgundy4),
            ("Blue1", UITheme.Blue1), ("Blue2", UITheme.Blue2), ("Blue3", UITheme.Blue3), ("Blue4", UITheme.Blue4),
            ("Text", UITheme.Text), ("Dim", UITheme.TextDim), ("Warn", UITheme.Warning), ("Danger", UITheme.Danger), ("OK", UITheme.Success),
        };
        float sx = 0f, sy = y;
        foreach (var (name, color) in swatches)
        {
            if (sx + 62f > w) { sx = 0f; sy += 40f; }
            var r = new Rect(sx, sy, 58f, 34f);
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
            GUI.Label(r, name, _small);
            sx += 62f;
        }
        y = sy + 48f;

        // 버튼
        GUI.Label(new Rect(0f, y, w, 22f), "버튼 — 기본 / 호버(마우스 올림) / 눌림 / 비활성 / 활성 / 활성(인류)", _title); y += 28f;
        UISlice[] kinds = { UISlice.BtnNormal, UISlice.BtnHover, UISlice.BtnPressed, UISlice.BtnDisabled, UISlice.BtnActive, UISlice.BtnActiveBlue };
        string[] kindNames = { "기본", "호버", "눌림", "비활성", "활성", "인류 활성" };
        for (int i = 0; i < kinds.Length; i++)
        {
            var r = new Rect(i * 124f, y, 118f, 34f);
            UITheme.DrawSlice(r, kinds[i]);
            _label.alignment = TextAnchor.MiddleCenter;
            GUI.Label(r, kindNames[i], _label);
            _label.alignment = TextAnchor.MiddleLeft;
        }
        y += 44f;
        GUI.Label(new Rect(0f, y, w, 20f), "실제 상호작용 버튼 (마우스를 올리고 눌러 보세요)", _small); y += 22f;
        SliceButton(new Rect(0f, y, 118f, 34f), "명령");
        SliceButton(new Rect(124f, y, 118f, 34f), "설치", active: true);
        SliceButton(new Rect(248f, y, 118f, 34f), "debug", enabled: false);
        y += 50f;

        // 탭 + 목록
        GUI.Label(new Rect(0f, y, w, 22f), "탭 · 목록 줄", _title); y += 28f;
        string[] tabs = { "기본 정보", "세부 스탯", "스킬" };
        for (int i = 0; i < tabs.Length; i++)
        {
            var r = new Rect(i * 104f, y, 100f, 30f);
            bool on = _tab == i;
            UITheme.DrawSlice(r, on ? UISlice.TabActive : UISlice.TabNormal);
            _label.alignment = TextAnchor.MiddleCenter;
            _label.normal.textColor = on ? UITheme.Text : UITheme.TextDim; GUIMenuStyleUtil.LockStateColors(_label);
            GUI.Label(r, tabs[i], _label);
            _label.normal.textColor = UITheme.Text; GUIMenuStyleUtil.LockStateColors(_label);
            _label.alignment = TextAnchor.MiddleLeft;
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) _tab = i;
        }
        y += 32f;
        var list = new Rect(0f, y, 430f, 150f);
        UITheme.DrawSlice(list, UISlice.PanelInset);
        string[] rows = { "생명 에너지 정제 I", "시체 보존 기술", "영혼 파편 증폭", "함정 은닉 II" };
        for (int i = 0; i < rows.Length; i++)
        {
            var r = new Rect(list.x + 6f, list.y + 6f + i * 34f, list.width - 12f, 34f);
            bool hover = Event.current.type == EventType.Repaint && r.Contains(Event.current.mousePosition);
            UITheme.DrawSlice(r, _row == i ? UISlice.RowSelected : (hover ? UISlice.RowHover : UISlice.RowNormal));
            GUI.Label(new Rect(r.x + 10f, r.y + 2f, r.width - 20f, 18f), rows[i], _label);
            GUI.Label(new Rect(r.x + 10f, r.y + 17f, r.width - 20f, 16f), i == 0 ? "진행 62%" : "선행 필요", _small);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) _row = i;
        }

        // 바 (오른쪽)
        float bx = 460f;
        GUI.Label(new Rect(bx, y - 4f, 300f, 22f), "진행 바 (슬라이더로 조절)", _small);
        _bar = GUI.HorizontalSlider(new Rect(bx, y + 18f, 260f, 18f), _bar, 0f, 1f);
        DrawBar(new Rect(bx, y + 44f, 260f, 18f), _bar, UISlice.BarFillRed);
        DrawBar(new Rect(bx, y + 70f, 260f, 18f), _bar, UISlice.BarFillBlue);
        DrawBar(new Rect(bx, y + 96f, 260f, 18f), _bar, UISlice.BarFillBronze);
        y += 164f;

        // 슬롯·툴팁·구분선·스크롤바
        GUI.Label(new Rect(0f, y, w, 22f), "슬롯 · 툴팁 · 구분선 · 스크롤바", _title); y += 28f;
        for (int i = 0; i < 5; i++) UITheme.DrawSlice(new Rect(i * 56f, y, 48f, 48f), UISlice.Slot);
        var tip = new Rect(300f, y, 240f, 30f);
        UITheme.DrawSlice(tip, UISlice.Tooltip);
        GUI.Label(new Rect(tip.x + 10f, tip.y, tip.width - 20f, tip.height), "방 정원 3/5 · 이동 중 1", _label);
        UITheme.DrawSlice(new Rect(300f, y + 38f, 240f, 10f), UISlice.Divider);
        UITheme.DrawSlice(new Rect(570f, y, 10f, 90f), UISlice.ScrollTrack);
        UITheme.DrawSlice(new Rect(570f, y + 8f, 10f, 34f), UISlice.ScrollThumb);
        y += 100f;

        // 글자
        GUI.Label(new Rect(0f, y, w, 22f), "글자 색", _title); y += 28f;
        (string, Color)[] texts = { ("본문 Text — 양피지색", UITheme.Text), ("보조 TextDim — 설명·캡션", UITheme.TextDim), ("비활성 TextOff", UITheme.TextOff), ("경고 Warning — 효율 85% · 수리 필요", UITheme.Warning), ("위험 Danger — 코어 파괴됨", UITheme.Danger), ("성공 Success — 연구 완료", UITheme.Success) };
        foreach (var (t, c) in texts)
        {
            _label.normal.textColor = c; GUIMenuStyleUtil.LockStateColors(_label);
            GUI.Label(new Rect(0f, y, w, 22f), t, _label);
            y += 22f;
        }
        _label.normal.textColor = UITheme.Text; GUIMenuStyleUtil.LockStateColors(_label);
        y += 10f;

        // 패널 샘플
        GUI.Label(new Rect(0f, y, w, 22f), "창 샘플 — 플레이어(버건디) / 인류(청색)", _title); y += 28f;
        DrawSamplePanel(new Rect(0f, y, 300f, 120f), "건물 정보", UISlice.PanelHeader, UISlice.BtnActive);
        DrawSamplePanel(new Rect(320f, y, 300f, 120f), "인류 도감", UISlice.PanelHeaderBlue, UISlice.BtnActiveBlue);
    }

    private void DrawBar(Rect r, float value, UISlice fill)
    {
        UITheme.DrawSlice(r, UISlice.BarTrack);
        float inset = 4f; // 트랙 테두리(2텍셀 × 2px)
        var f = new Rect(r.x + inset, r.y + inset, Mathf.Max(0f, (r.width - inset * 2f) * Mathf.Clamp01(value)), r.height - inset * 2f);
        if (f.width > 0f) UITheme.DrawSlice(f, fill);
    }

    private void DrawSamplePanel(Rect r, string title, UISlice headerSlice, UISlice buttonSlice)
    {
        UITheme.DrawSlice(r, UISlice.PanelMain);
        var h = new Rect(r.x + 10f, r.y + 10f, r.width - 20f, 28f);
        UITheme.DrawSlice(h, headerSlice);
        GUI.Label(new Rect(h.x + 12f, h.y, h.width - 24f, h.height), title, _label);
        GUI.Label(new Rect(r.x + 16f, r.y + 46f, r.width - 32f, 20f), "생명 에너지 시설 Lv.2", _label);
        var b = new Rect(r.x + 16f, r.y + 76f, 96f, 30f);
        UITheme.DrawSlice(b, buttonSlice);
        _label.alignment = TextAnchor.MiddleCenter; GUI.Label(b, "확인", _label); _label.alignment = TextAnchor.MiddleLeft;
    }
}
