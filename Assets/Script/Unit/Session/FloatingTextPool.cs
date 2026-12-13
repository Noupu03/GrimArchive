using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// 전투 텍스트는 두 TMP 메시와 두 공유 재질을 사용한다. 각 메시의 색과 알파만 바꿔 재사용한다.
public sealed class FloatingTextPool : MonoBehaviour
{
    // 월드 플로팅 텍스트의 TMP 기준 크기. 한글과 전투 숫자에 공통 적용된다.
    private const float BaseFontSize = 6f;

    private sealed class Entry
    {
        public GameObject Root;
        public TextMeshPro WhiteOutline;
        public TextMeshPro Front;
        public Sequence Animation;
    }

    private readonly Stack<Entry> _available = new Stack<Entry>();
    private readonly List<Entry> _entries = new List<Entry>();
    private TMP_FontAsset _font;
    private bool _ownsFont;
    private Material _whiteMaterial;
    private Material _frontMaterial;
    private float _sizeScale;

    public void Initialize(TMP_FontAsset font)
    {
        _font = font != null ? font : TMP_Settings.defaultFontAsset;
        if (_font == null)
        {
            Debug.LogError("Floating text requires a TMP font asset.", this);
            return;
        }

        // 기본 TMP 아틀라스의 9px 여백은 작은 월드 텍스트에서 굵은 외곽선을 제한한다.
        // 전투 텍스트에만 더 넓은 SDF 여백을 가진 동적 폰트를 사용한다.
        Font source = _font.sourceFontFile;
        if (source != null)
        {
            TMP_FontAsset outlinedFont = TMP_FontAsset.CreateFontAsset(
                source, 48, 18, GlyphRenderMode.SDFAA, 1024, 1024);
            if (outlinedFont != null)
            {
                outlinedFont.name = source.name + " Floating Text";
                if (outlinedFont.fallbackFontAssetTable == null)
                    outlinedFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
                outlinedFont.fallbackFontAssetTable.Add(_font);
                _font = outlinedFont;
                _ownsFont = true;
            }
        }

        // 두 레이어의 바깥쪽 선 폭을 비슷하게 유지한다.
        _whiteMaterial = CreateOutlineMaterial(Color.white, 0.86f);
        _frontMaterial = CreateOutlineMaterial(Color.black, 0.48f);
        _sizeScale = _font.faceInfo.pointSize / Mathf.Max(1f, _font.faceInfo.capLine * _font.faceInfo.scale);
    }

    public void Show(Vector3 worldPos, string message, Color color, float duration, float characterSize, Room sourceRoom = null)
    {
        if (_font == null) return;

        Entry entry = _available.Count > 0 ? _available.Pop() : CreateEntry();
        entry.Root.transform.position = worldPos;
        entry.Root.transform.localScale = Vector3.one * (Mathf.Max(0.001f, characterSize) * _sizeScale);
        entry.WhiteOutline.text = message ?? string.Empty;
        entry.Front.text = message ?? string.Empty;
        entry.WhiteOutline.color = new Color(1f, 1f, 1f, color.a);
        entry.Front.color = color;
        entry.Root.SetActive(true);

        float fadeDuration = duration * 0.65f;
        entry.Animation = DOTween.Sequence()
            .SetTarget(entry.Root)
            .AppendInterval(duration - fadeDuration)
            .Append(entry.Root.transform.DOMoveY(worldPos.y + 0.4f, fadeDuration).SetEase(Ease.OutQuad))
            .Join(DOVirtual.Float(0f, 1f, fadeDuration, progress =>
            {
                // 흰 선은 먼저 사라지고, 글자 면은 검게 변하면서 투명해진다.
                entry.WhiteOutline.alpha = color.a * (1f - Mathf.Clamp01(progress / 0.12f));
                Color fading = Color.Lerp(color, Color.black, progress);
                fading.a = color.a * (1f - progress);
                entry.Front.color = fading;
            }))
            .OnComplete(() => Release(entry));

        // Text can rise above the tile it came from. Keep its original room as the visibility gate.
        if (sourceRoom != null)
            entry.Animation.OnUpdate(() =>
            {
                if (!sourceRoom.FogRevealed) entry.Root.SetActive(false);
            });
    }

    private Material CreateOutlineMaterial(Color outlineColor, float outlineWidth)
    {
        Material material = new Material(_font.material);
        material.name = "FloatingText " + (outlineColor == Color.black ? "Black" : "White");
        material.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        material.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
        material.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
        material.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);
        return material;
    }

    private Entry CreateEntry()
    {
        var entry = new Entry();
        entry.Root = new GameObject("FloatingText");
        entry.Root.transform.SetParent(transform, false);
        entry.WhiteOutline = CreateText("WhiteOutline", _whiteMaterial, UnitVisualSorting.TextOutline, entry.Root.transform);
        entry.Front = CreateText("Front", _frontMaterial, UnitVisualSorting.Text, entry.Root.transform);
        _entries.Add(entry);
        return entry;
    }

    private TextMeshPro CreateText(string objectName, Material material, int sortingOrder, Transform parent)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        TextMeshPro text = textObject.AddComponent<TextMeshPro>();
        text.font = _font;
        text.fontSharedMaterial = material;
        text.fontSize = BaseFontSize;
        text.isOrthographic = true;
        text.enableAutoSizing = false;
        text.richText = true;
        text.rectTransform.sizeDelta = Vector2.zero;
        text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
        return text;
    }

    private void Release(Entry entry)
    {
        entry.Animation = null;
        entry.Root.SetActive(false);
        _available.Push(entry);
    }

    private void OnDestroy()
    {
        foreach (Entry entry in _entries)
            entry.Animation?.Kill(false);
        if (_whiteMaterial != null) Destroy(_whiteMaterial);
        if (_frontMaterial != null) Destroy(_frontMaterial);
        if (_ownsFont && _font != null)
        {
            foreach (Texture2D atlas in _font.atlasTextures)
                if (atlas != null) Destroy(atlas);
            if (_font.material != null) Destroy(_font.material);
            Destroy(_font);
        }
    }
}
