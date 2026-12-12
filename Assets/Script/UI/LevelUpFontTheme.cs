using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 소스 폰트는 Resources에 포함한다. TMP 에셋은 실행 중 한 번만 만들어 모든 패널이 공유한다.
public static class LevelUpFontTheme
{
    private const string BoldPath = "Fonts/LevelUp/LevelUp-Bold";
    private const string SemiBoldPath = "Fonts/LevelUp/LevelUp-SemiBold";

    private static Font _boldFont;
    private static Font _semiBoldFont;
    private static TMP_FontAsset _boldTextFont;
    private static TMP_FontAsset _semiBoldTextFont;
    private static bool _boldTextFontAttempted;
    private static bool _semiBoldTextFontAttempted;

    public static Font BoldFont
    {
        get
        {
            if (_boldFont == null) _boldFont = Resources.Load<Font>(BoldPath);
            return _boldFont;
        }
    }

    public static Font SemiBoldFont
    {
        get
        {
            if (_semiBoldFont == null) _semiBoldFont = Resources.Load<Font>(SemiBoldPath);
            return _semiBoldFont;
        }
    }

    public static TMP_FontAsset BoldTextFont
    {
        get
        {
            if (!_boldTextFontAttempted)
            {
                _boldTextFontAttempted = true;
                _boldTextFont = CreateTextFont(BoldFont, "LevelUp Bold TMP");
            }
            return _boldTextFont;
        }
    }

    public static TMP_FontAsset SemiBoldTextFont
    {
        get
        {
            if (!_semiBoldTextFontAttempted)
            {
                _semiBoldTextFontAttempted = true;
                _semiBoldTextFont = CreateTextFont(SemiBoldFont, "LevelUp SemiBold TMP");
            }
            return _semiBoldTextFont;
        }
    }

    private static TMP_FontAsset CreateTextFont(Font source, string assetName)
    {
        if (source == null) return null;
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source);
        if (asset != null) asset.name = assetName;
        return asset;
    }

    public static TMP_FontAsset GetTextFont(bool emphasis, TMP_FontAsset fallback)
    {
        TMP_FontAsset font = emphasis ? BoldTextFont : SemiBoldTextFont;
        if (font == null) return fallback;
        if (fallback != null && fallback != font)
        {
            List<TMP_FontAsset> fallbacks = font.fallbackFontAssetTable;
            if (fallbacks == null) font.fallbackFontAssetTable = fallbacks = new List<TMP_FontAsset>();
            if (!fallbacks.Contains(fallback)) fallbacks.Add(fallback);
        }
        return font;
    }

    public static void Apply(TMP_Text text, bool emphasis)
    {
        if (text == null) return;
        TMP_FontAsset font = GetTextFont(emphasis, text.font);
        if (font == null) return;
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.fontStyle &= ~FontStyles.Bold;
    }

    public static void ApplyHierarchy(GameObject root)
    {
        if (root == null) return;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            string name = text.gameObject.name;
            bool emphasis = name.IndexOf("Title", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Header", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Heading", StringComparison.OrdinalIgnoreCase) >= 0;
            Apply(text, emphasis);
        }
    }

    public static void Apply(TextMesh text, bool emphasis)
    {
        if (text == null) return;
        Font font = emphasis ? BoldFont : SemiBoldFont;
        if (font == null) return;
        text.font = font;
        MeshRenderer renderer = text.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sharedMaterial = font.material;
    }

    public static void ApplyImGuiSkin()
    {
        Font font = SemiBoldFont;
        if (font != null && GUI.skin.font != font) GUI.skin.font = font;
    }

    public static void Apply(GUIStyle style, bool emphasis)
    {
        if (style == null) return;
        Font font = emphasis ? BoldFont : SemiBoldFont;
        if (font == null) return;
        style.font = font;
        style.fontStyle = FontStyle.Normal;
    }
}
