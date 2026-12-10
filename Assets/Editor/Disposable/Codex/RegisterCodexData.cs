#if UNITY_EDITOR
using UnityEditor;

// 도감 원고(Data/codex_manuscripts.json)를 Addressables에 등록한다. 한 번 등록하면 다시 쓸 일이 없다.
public static class RegisterCodexData
{
    [MenuItem("Disposable/도감/원고 데이터 Addressables 등록")]
    public static void Run()
    {
        AssetDatabase.Refresh();
        AddressablesEntryUtil.EnsureEntry("Assets/Data/codex_manuscripts.json", AssetKeys.CodexManuscripts);
        AssetDatabase.SaveAssets();
    }
}
#endif
