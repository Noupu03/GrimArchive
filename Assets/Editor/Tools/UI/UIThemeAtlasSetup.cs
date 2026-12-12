#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// 테마 아틀라스(ui_theme.png)의 임포트 설정(Point·무압축·밉맵 없음)과 Addressables 등록을 맞춘다.
// PNG와 좌표표(UIThemeAtlasData.cs)는 gen_ui_theme.py가 만들고, 이 메뉴는 그 PNG를 게임이 읽을 수 있게 하는 일만 한다.
// 배치 실행: Unity -batchmode -nographics -executeMethod UIThemeAtlasSetup.Apply -quit
public static class UIThemeAtlasSetup
{
    public const string AtlasPath = "Assets/Art/Sprites/UI/Theme/ui_theme.png";

    [MenuItem("Tools(new)/UI/테마 아틀라스 적용")]
    public static void Apply()
    {
        AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[UIThemeAtlasSetup] '{AtlasPath}'가 없습니다 — 먼저 gen_ui_theme.py를 실행하세요.");
            return;
        }

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.isReadable = false;
        importer.SaveAndReimport();

        AddressablesEntryUtil.EnsureEntry(AtlasPath, AssetKeys.UIThemeAtlas);
        Debug.Log($"[UIThemeAtlasSetup] 적용 완료 — {AtlasPath} → 주소 '{AssetKeys.UIThemeAtlas}'");
    }
}
#endif
