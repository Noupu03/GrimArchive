using UnityEditor;

// 1층 고정 레이아웃 JSON(Assets/Data/floor1_layout.json)을 Addressables 주소 "Data/floor1_layout"로 등록한다 — FixedFloorLayoutLoader가 이 주소로 읽는다.
public static class FloorLayoutAddressables
{
    public const string Floor1LayoutPath = "Assets/Data/floor1_layout.json";

    [MenuItem("Tools(new)/맵/1층 레이아웃 Addressables 등록")]
    public static void Register()
    {
        AssetDatabase.ImportAsset(Floor1LayoutPath);
        AddressablesEntryUtil.EnsureEntry(Floor1LayoutPath, AssetKeys.Floor1Layout);
        AssetDatabase.SaveAssets();
        UnityEngine.Debug.Log($"[FloorLayoutAddressables] {Floor1LayoutPath} → 주소 {AssetKeys.Floor1Layout} 등록");
    }
}
