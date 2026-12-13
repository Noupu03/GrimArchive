using System.IO;
using UnityEditor;
using UnityEngine;

// 1층 전용 그림을 Addressables 주소로 등록한다 — 파일만 정해진 폴더·이름으로 넣고 이 메뉴를 돌리면 코드 수정 없이 게임에 반영된다(FloorOneArt).
//  · 오브젝트 그림: Assets/Art/Sprites/Objects/FloorOne/f1_*.png → 주소 "obj/f1_*" (AssetKeys.F1*Sprite와 같은 이름).
//  · 환각이 풀린 장난감 모습: Assets/Art/Sprites/Units/ToyForm/{타입명}.spriteLib → 주소 "Units/ToyForm/{타입명}" (라벨 없음 — 유닛 프리팹 라벨 "Units"와 섞지 않는다).
//  · 1층 레이아웃 JSON 주소도 함께 보장한다.
public static class FloorOneResourceRegistrar
{
	public const string ObjectFolder = "Assets/Art/Sprites/Objects/FloorOne";
	public const string ToyFormFolder = "Assets/Art/Sprites/Units/ToyForm";

	[MenuItem("Tools(new)/1층/리소스 주소 등록")]
	public static void Register()
	{
		int sprites = 0, forms = 0;
		if (Directory.Exists(ObjectFolder))
			foreach (string file in Directory.GetFiles(ObjectFolder, "f1_*.png"))
			{
				string path = file.Replace('\\', '/');
				AddressablesEntryUtil.EnsureEntry(path, "obj/" + Path.GetFileNameWithoutExtension(path));
				sprites++;
			}
		if (Directory.Exists(ToyFormFolder))
			foreach (string file in Directory.GetFiles(ToyFormFolder, "*.spriteLib"))
			{
				string path = file.Replace('\\', '/');
				AddressablesEntryUtil.EnsureEntry(path, AssetKeys.F1ToyForm(Path.GetFileNameWithoutExtension(path)));
				forms++;
			}
		FloorLayoutAddressables.Register();
		AssetDatabase.SaveAssets();
		Debug.Log($"[FloorOneResourceRegistrar] 등록 — 오브젝트 그림 {sprites}개, 장난감 모습 {forms}개 (+ 1층 레이아웃).");
	}

	// 배치 모드 진입점: 주소 등록 + 유닛 리소스 자동 연결.
	public static void BatchApplyAll()
	{
		Register();
		UnitResourceAutoBinder.Run();
	}
}
