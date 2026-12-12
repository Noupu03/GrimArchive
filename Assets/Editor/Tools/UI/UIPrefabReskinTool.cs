#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Haare.Client.UI;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

// uGUI 패널 3종(타이틀·ESC 설정·키 가이드)을 테마(석재+청동+버건디)로 다시 입힌다. 프리팹 YAML은 손으로 고치지 않고 PrefabUtility로만 바꾼다.
// 1) 테마 아틀라스를 스프라이트 시트(ui_theme_sprites.png, 조각 24개·9분할 여백)로도 만든다 — IMGUI가 읽는 ui_theme.png(Texture2D)는 건드리지 않는다.
// 2) 버튼은 조각 3장(기본·호버·눌림)을 CustomImage에 꽂고 CustomButton의 호버 이미지 옵션을 켠다(알파 호버는 끈다).
// 3) 설정·키 가이드에는 가운데 석재 판(Frame)을 깔고, 글자색을 팔레트로 맞춘다. 여러 번 실행해도 같은 결과(멱등).
// 배치 실행: Unity -batchmode -nographics -executeMethod UIPrefabReskinTool.Apply -quit
public static class UIPrefabReskinTool
{
    const string AtlasPath = "Assets/Art/Sprites/UI/Theme/ui_theme.png";
    const string SheetPath = "Assets/Art/Sprites/UI/Theme/ui_theme_sprites.png";
    const string PrefabFolder = "Assets/Prefabs/UI/";
    const string FrameName = "Frame";

    [MenuItem("Tools(new)/UI/uGUI 패널 리스킨")]
    public static void Apply()
    {
        Dictionary<string, Sprite> sprites = EnsureSpriteSheet();
        if (sprites == null) return;

        ReskinTitle(sprites);
        ReskinSettings(sprites);
        ReskinKeyGuide(sprites);
        AssetDatabase.SaveAssets();
        Debug.Log("[UIPrefabReskinTool] 타이틀·설정·키 가이드 리스킨 완료");
    }

    // ── 스프라이트 시트 ──

    static Dictionary<string, Sprite> EnsureSpriteSheet()
    {
        if (!File.Exists(AtlasPath)) { Debug.LogError($"[UIPrefabReskinTool] '{AtlasPath}'가 없습니다 — gen_ui_theme.py를 먼저 실행하세요."); return null; }
        byte[] atlas = File.ReadAllBytes(AtlasPath);
        if (!File.Exists(SheetPath) || !File.ReadAllBytes(SheetPath).SequenceEqual(atlas)) File.WriteAllBytes(SheetPath, atlas);
        AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);

        var importer = (TextureImporter)AssetImporter.GetAtPath(SheetPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 50f; // 텍셀 1칸 = 캔버스 2단위(IMGUI의 텍셀 크기와 같다)
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        // 다시 실행해도 스프라이트 GUID가 바뀌지 않게 이름이 같은 기존 조각의 ID를 재사용한다(프리팹 참조 유지).
        Dictionary<string, GUID> existing = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        var rects = new List<SpriteRect>();
        for (int i = 0; i < UIThemeAtlasData.Slices.Length; i++)
        {
            UISliceInfo s = UIThemeAtlasData.Slices[i];
            string name = ((UISlice)i).ToString();
            rects.Add(new SpriteRect
            {
                name = name,
                spriteID = existing.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                rect = new Rect(s.X, UIThemeAtlasData.Height - (s.Y + s.H), s.W, s.H), // 시트는 좌하단 원점
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                border = new Vector4(s.BorderL, s.BorderB, s.BorderR, s.BorderT), // 좌·하·우·상
            });
        }
        provider.SetSpriteRects(rects.ToArray());
        var nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nameIds.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        provider.Apply();
        importer.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(sp => sp.name, sp => sp);
    }

    // ── 패널별 ──

    static void ReskinTitle(Dictionary<string, Sprite> sp)
    {
        Edit("GrimArchive_TitlePanel", root =>
        {
            // 일러스트(Background)는 그대로 두고 스크림만 버건디 계열 어둠으로.
            SetImageColor(Find(root, "Scrim"), new Color(UITheme.Burgundy0.r, UITheme.Burgundy0.g, UITheme.Burgundy0.b, 0.62f));
            StyleText(Find(root, "TitleText"), UITheme.Bronze4);
            StyleText(Find(root, "VersionLabel"), UITheme.TextOff);
            foreach (string b in new[] { "StartButton", "KeyGuideButton", "SettingsButton", "QuitButton" }) StyleButton(Find(root, b), sp);
        });
    }

    static void ReskinSettings(Dictionary<string, Sprite> sp)
    {
        Edit("GrimArchive_SettingsPanel", root =>
        {
            SetImageColor(Find(root, "Background"), new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.92f));
            EnsureFrame(root, sp, new Vector2(860f, 700f), new Vector2(0f, -35f));
            StyleText(Find(root, "TitleText"), UITheme.Bronze4);
            StyleText(Find(root, "SubText"), UITheme.TextDim);
            foreach (string b in new[] { "ResumeButton", "KeyGuideButton", "QuitToTitleButton" }) StyleButton(Find(root, b), sp);
        });
    }

    static void ReskinKeyGuide(Dictionary<string, Sprite> sp)
    {
        Edit("GrimArchive_KeyGuidePanel", root =>
        {
            SetImageColor(Find(root, "Background"), new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.92f));
            EnsureFrame(root, sp, new Vector2(860f, 900f), new Vector2(0f, -30f));
            StyleText(Find(root, "TitleText"), UITheme.Bronze4);
            StyleText(Find(root, "BodyText"), UITheme.Text);
            StyleButton(Find(root, "CloseButton"), sp);
        });
    }

    // ── 공통 ──

    static void Edit(string prefabName, System.Action<Transform> apply)
    {
        string path = PrefabFolder + prefabName + ".prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            apply(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static Transform Find(Transform root, string name)
    {
        Transform t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
        if (t == null) Debug.LogWarning($"[UIPrefabReskinTool] '{name}'을 찾지 못했습니다(건너뜀).");
        return t;
    }

    static void SetImageColor(Transform t, Color c)
    {
        if (t == null) return;
        Image img = t.GetComponent<Image>();
        if (img != null) img.color = c;
    }

    static void StyleText(Transform t, Color c)
    {
        if (t == null) return;
        TMP_Text text = t.GetComponent<TMP_Text>();
        if (text != null) text.color = c;
    }

    // 버튼: 이미지는 조각 3장(기본·호버·눌림), 글자는 양피지색. CustomImage가 색을 되돌릴 때 쓰는 기준색이 흰색이 되게 한다.
    static void StyleButton(Transform button, Dictionary<string, Sprite> sp)
    {
        if (button == null) return;
        Image img = button.GetComponent<Image>();
        img.sprite = sp[nameof(UISlice.BtnNormal)];
        img.type = Image.Type.Sliced;
        img.fillCenter = true;
        img.color = Color.white;

        var customImage = button.GetComponent<CustomImage>();
        if (customImage != null)
        {
            var so = new SerializedObject(customImage);
            so.FindProperty("CommonSprite").objectReferenceValue = sp[nameof(UISlice.BtnNormal)];
            so.FindProperty("HoveredSprite").objectReferenceValue = sp[nameof(UISlice.BtnHover)];
            so.FindProperty("ClickedSprite").objectReferenceValue = sp[nameof(UISlice.BtnPressed)];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        var customButton = button.GetComponent<CustomButton>();
        if (customButton != null)
        {
            customButton.OPTION_HOVERIMAGE = true;
            customButton.OPTION_HOVERALPHA = false;
            EditorUtility.SetDirty(customButton);
        }

        foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true)) text.color = UITheme.Text;
    }

    // 가운데 석재 판 — Background 바로 위(뒤쪽 형제)에 하나만 둔다. 이미 있으면 크기·위치만 다시 맞춘다.
    static void EnsureFrame(Transform root, Dictionary<string, Sprite> sp, Vector2 size, Vector2 pos)
    {
        Transform frame = root.Find(FrameName);
        if (frame == null)
        {
            var go = new GameObject(FrameName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            frame = go.transform;
            frame.SetParent(root, false);
        }
        var rt = (RectTransform)frame;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Image img = frame.GetComponent<Image>();
        img.sprite = sp[nameof(UISlice.PanelMain)];
        img.type = Image.Type.Sliced;
        img.fillCenter = true;
        img.color = Color.white;
        img.raycastTarget = false;

        Transform bg = root.Find("Background");
        frame.SetSiblingIndex(bg != null ? bg.GetSiblingIndex() + 1 : 0);
    }
}
#endif
