#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

// 벽 오토타일 생성 — 원본 WallSample.png(읽기만 함)로 47조각 시트(WallAutoTileSheet.png)를 그리고, 유니티 기본 AutoTile(3×3 마스크) 에셋 WallAutoTile.asset에 연결해 Addressables에 등록한다.
// 게임 중 조각 선택은 AutoTile이 전부 한다. 시트를 손으로 고쳐 그렸으면 "그림 유지"로 연결만 다시 하면 되고, 마스크는 WallAutoTile.asset 인스펙터에서 직접 칠해도 된다.
// 여러 번 실행해도 스프라이트 ID·에셋 GUID가 유지된다. 배치 실행: Unity -batchmode -nographics -executeMethod WallAutoTileBuilder.BuildFromSource -quit
public static class WallAutoTileBuilder
{
    const string SourcePath = "Assets/Art/Sprites/Tiles/WallSample.png";
    const string SheetPath = "Assets/Art/Sprites/Tiles/WallAutoTileSheet.png";
    const string TilePath = "Assets/Art/Sprites/Tiles/WallAutoTile.asset";

    // 이웃 비트(켜짐 = 그 칸도 벽) — AutoTile의 3×3 마스크와 같은 순서.
    const int SW = 1, S = 2, SE = 4, W = 8, E = 32, NW = 64, N = 128, NE = 256, AllWalls = 511;
    const int TileSize = 32, SourceSize = 64, Columns = 12, Rows = 4;
    // 조각 둘레의 여백(px) — 가장자리 색을 그대로 늘려 채운다. 여백이 없으면 카메라 배율에 따라 시트의 옆 조각 색이 1px 선으로 샌다.
    const int Margin = 2, Stride = TileSize + Margin * 2, SheetWidth = Columns * Stride, SheetHeight = Rows * Stride;

    // 시트 배치(위 → 아래, 왼쪽 → 오른쪽, 0 = 빈칸). 왼쪽 4×4는 1칸 벽 세트, 나머지는 옆 조각끼리 그림이 이어지는 순서라 시트에서 바로 모양을 알아볼 수 있다.
    static readonly int[] SheetMasks =
    {
         50,  58,  26,  18,   504, 248, 190, 191, 187,  62,  59, 440,
        178, 186, 154, 146,    27,   0, 434, 510, 255, 443, 254,  63,
        176, 184, 152, 144,   218,  54, 155, 438, 511, 251, 446, 507,
         48,  56,  24,  16,   182, 447, 219, 432, 506, 250, 442, 216,
    };

    [MenuItem("Tools(new)/맵/벽 오토타일 생성")]
    static void BuildFromMenu()
    {
        if (!File.Exists(SheetPath)) { BuildFromSource(); return; }
        int choice = EditorUtility.DisplayDialogComplex("벽 오토타일 생성",
            "조각 시트(WallAutoTileSheet.png)가 이미 있습니다.\n\n다시 그리기: WallSample.png로 47조각을 새로 만들어 덮어씁니다(시트에 직접 그린 내용은 사라집니다).\n그림 유지: 지금 시트를 그대로 두고 자르기와 마스크 연결만 다시 합니다(여백은 자동으로 채웁니다).",
            "다시 그리기", "취소", "그림 유지");
        if (choice == 0) BuildFromSource();
        else if (choice == 2) LinkSheet();
    }

    public static void BuildFromSource()
    {
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!File.Exists(SourcePath) || !source.LoadImage(File.ReadAllBytes(SourcePath)) || source.width != SourceSize || source.height != SourceSize)
        {
            Debug.LogError($"[WallAutoTileBuilder] 원본 '{SourcePath}'이 없거나 {SourceSize}×{SourceSize}이 아닙니다.");
            return;
        }
        Color32[] pixels = source.GetPixels32();
        var sheet = new Texture2D(SheetWidth, SheetHeight, TextureFormat.RGBA32, false);
        sheet.SetPixels32(new Color32[SheetWidth * SheetHeight]);
        for (int i = 0; i < SheetMasks.Length; i++)
        {
            if (SheetMasks[i] == 0) continue;
            RectInt r = CellRect(i);
            sheet.SetPixels32(r.x, r.y, r.width, r.height, ComposeTile(pixels, SheetMasks[i]));
        }
        File.WriteAllBytes(SheetPath, sheet.EncodeToPNG());
        Object.DestroyImmediate(source);
        Object.DestroyImmediate(sheet);
        LinkSheet();
    }

    static RectInt CellRect(int i) => new RectInt(i % Columns * Stride + Margin, (Rows - 1 - i / Columns) * Stride + Margin, TileSize, TileSize);
    static string SpriteName(int mask) => "Wall_" + mask;

    // ── 조각 그리기 ──
    // 픽셀 색은 "가장 가까운 바닥까지의 거리"만으로 정한다. 그래서 맞닿은 두 조각의 경계는 어떤 조합에서도 색이 같고, 벽 두께와 무관하게 이어진다.
    // 바닥 쪽 SlopeWidth px = 원본 경사(32px)를 압축한 경사 → 밝은 테두리 → 그 안쪽 = 평평한 윗면. 1칸 벽의 윗면 폭은 32 - SlopeWidth × 2다.

    // 벽이 얇거나 두꺼워 보이면 이 값만 바꾸고 "다시 그리기"를 누른다 — 작을수록 윗면이 넓어진다(6~14).
    const int SlopeWidth = 10;
    const int RimBand = 30; // 원본 경사에서 가장 높은 밝은 띠
    const int TopBand = 25; // 윗면으로 쓰는 원본 띠
    const int BeamLength = 19; // 원본 안쪽 모서리의 대각선 보 길이

    static Color32[] ComposeTile(Color32[] source, int mask)
    {
        bool n = (mask & N) != 0, s = (mask & S) != 0, e = (mask & E) != 0, w = (mask & W) != 0;
        var tile = new Color32[TileSize * TileSize];
        for (int y = 0; y < TileSize; y++)
        {
            for (int x = 0; x < TileSize; x++)
            {
                int left = x, right = TileSize - 1 - x, down = y, up = TileSize - 1 - y;
                // 바닥과 맞닿은 변까지의 거리. 가로·세로 변이 함께 있으면 두 거리가 같은 선이 꺾이는 자리(crease 0)다.
                const int None = 999;
                int vertical = Mathf.Min(n ? None : up, s ? None : down), horizontal = Mathf.Min(w ? None : left, e ? None : right);
                int depth = Mathf.Min(vertical, horizontal);
                int crease = vertical != None && horizontal != None ? Mathf.Abs(vertical - horizontal) : None;
                // 대각선 칸만 바닥인 안쪽 모서리 — 그 칸까지의 거리는 두 축 중 먼 쪽이다.
                if (n && w && (mask & NW) == 0) Corner(left, up, ref depth, ref crease);
                if (n && e && (mask & NE) == 0) Corner(right, up, ref depth, ref crease);
                if (s && w && (mask & SW) == 0) Corner(left, down, ref depth, ref crease);
                if (s && e && (mask & SE) == 0) Corner(right, down, ref depth, ref crease);
                tile[y * TileSize + x] = Shade(source, depth, crease);
            }
        }
        return tile;
    }

    static void Corner(int dx, int dy, ref int depth, ref int crease)
    {
        int d = Mathf.Max(dx, dy), c = Mathf.Abs(dx - dy);
        if (d < depth) { depth = d; crease = c; }
        else if (d == depth) crease = Mathf.Min(crease, c);
    }

    // 꺾이는 자리의 대각선 보는 테두리에 닿기 전에 가늘어진다 — 모서리에서 테두리끼리 튀어나온 것 없이 바로 이어지게. 바닥과 맞닿은 첫 1px에는 그리지 않는다(옆 조각과 색이 달라진다).
    static Color32 Shade(Color32[] source, int depth, int crease)
    {
        if (depth >= SlopeWidth) return Band(source, Mathf.Max(TopBand, RimBand - 2 * (depth - SlopeWidth + 1)));
        Color32 slope = Band(source, DivRound(depth * RimBand, SlopeWidth - 1));
        if (depth == 0 || depth == SlopeWidth - 1) return slope;
        int k = Mathf.Min(BeamLength, DivRound(depth * BeamLength, SlopeWidth - 2));
        Color32 beam = source[(SourceSize - 1 - k) * SourceSize + k];
        if (crease == 0 || (crease == 1 && depth >= 2 && depth <= SlopeWidth / 2)) return Luma(beam) > Luma(slope) ? beam : slope;
        if (crease == 2 && depth == SlopeWidth / 2 - 1)
        {
            var edge = new Color32((byte)(beam.r * 0.8f), (byte)(beam.g * 0.8f), (byte)(beam.b * 0.8f), beam.a);
            return Luma(edge) < Luma(slope) ? edge : slope;
        }
        return slope;
    }

    // 원본의 가로 벽(오른쪽 위 조각)을 바닥 쪽부터 세로로 읽은 띠(0~31).
    static Color32 Band(Color32[] source, int index) => source[(TileSize + index) * SourceSize + TileSize + 8];
    static int DivRound(int a, int b) => (2 * a + b) / (2 * b);
    static int Luma(Color32 c) => c.r * 299 + c.g * 587 + c.b * 114;

    // ── 여백 채우기 → 시트 자르기 → AutoTile 마스크 연결 → Addressables 등록 ──

    static bool FillMargins()
    {
        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        bool valid = sheet.LoadImage(File.ReadAllBytes(SheetPath)) && sheet.width == SheetWidth && sheet.height == SheetHeight;
        if (valid)
        {
            Color32[] pixels = sheet.GetPixels32();
            for (int i = 0; i < SheetMasks.Length; i++)
            {
                if (SheetMasks[i] == 0) continue;
                RectInt r = CellRect(i);
                for (int y = r.yMin - Margin; y < r.yMax + Margin; y++)
                    for (int x = r.xMin - Margin; x < r.xMax + Margin; x++)
                        pixels[y * SheetWidth + x] = pixels[Mathf.Clamp(y, r.yMin, r.yMax - 1) * SheetWidth + Mathf.Clamp(x, r.xMin, r.xMax - 1)];
            }
            sheet.SetPixels32(pixels);
            File.WriteAllBytes(SheetPath, sheet.EncodeToPNG());
        }
        else Debug.LogError($"[WallAutoTileBuilder] '{SheetPath}'의 크기가 {SheetWidth}×{SheetHeight}이 아니라 연결하지 않았습니다.");
        Object.DestroyImmediate(sheet);
        return valid;
    }

    static void LinkSheet()
    {
        if (!FillMargins()) return;
        Dictionary<string, Sprite> sprites = SliceSheet();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(SheetPath);

        var tile = AssetDatabase.LoadAssetAtPath<AutoTile>(TilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<AutoTile>();
            AssetDatabase.CreateAsset(tile, TilePath);
        }
        tile.m_MaskType = AutoTile.AutoTileMaskType.Mask_3x3;
        tile.m_DefaultSprite = sprites[SpriteName(AllWalls)];
        tile.m_DefaultColliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
        tile.m_TextureList = new List<Texture2D> { texture };
        tile.m_TextureScaleList = new List<float> { 1f };

        // 마스크 표는 패키지 내부 필드라 직렬화 경로로 채운다(인스펙터에서 47조각을 손으로 칠한 것과 같은 결과).
        int[] masks = SheetMasks.Where(m => m != 0).OrderBy(m => m).ToArray();
        var so = new SerializedObject(tile);
        SerializedProperty keys = so.FindProperty("m_AutoTileDictionary.keyData"), values = so.FindProperty("m_AutoTileDictionary.valueData");
        keys.arraySize = values.arraySize = masks.Length;
        for (int i = 0; i < masks.Length; i++)
        {
            keys.GetArrayElementAtIndex(i).uintValue = (uint)masks[i];
            SerializedProperty spriteList = values.GetArrayElementAtIndex(i).FindPropertyRelative("spriteList"), textureList = values.GetArrayElementAtIndex(i).FindPropertyRelative("textureList");
            spriteList.arraySize = textureList.arraySize = 1;
            spriteList.GetArrayElementAtIndex(0).objectReferenceValue = sprites[SpriteName(masks[i])];
            textureList.GetArrayElementAtIndex(0).objectReferenceValue = texture;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        AddressablesEntryUtil.EnsureEntry(TilePath, AssetKeys.WallAutoTile);
        Debug.Log($"[WallAutoTileBuilder] {masks.Length}조각 연결 완료 — {TilePath}");
    }

    static Dictionary<string, Sprite> SliceSheet()
    {
        AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(SheetPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = TileSize;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        // 다시 실행해도 조각 ID가 바뀌지 않게 이름이 같은 기존 조각의 ID를 재사용한다.
        Dictionary<string, GUID> existing = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        var rects = new List<SpriteRect>();
        for (int i = 0; i < SheetMasks.Length; i++)
        {
            if (SheetMasks[i] == 0) continue;
            string name = SpriteName(SheetMasks[i]);
            RectInt r = CellRect(i);
            rects.Add(new SpriteRect
            {
                name = name,
                spriteID = existing.TryGetValue(name, out GUID id) ? id : GUID.Generate(),
                rect = new Rect(r.x, r.y, r.width, r.height),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
            });
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
        provider.Apply();
        importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToDictionary(sp => sp.name, sp => sp);
    }
}
#endif
