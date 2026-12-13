#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;

// 유닛 프리팹의 몸 그림이 비어 있으면 게임에서 체력바·그림자만 보인다 — 리소스 자동 연결 도구(UnitResourceAutoBinder.FillBody)가 채운다.
public class UnitBodySpriteTests
{
	private static GameObject[] PrefabsWithSheet() => Directory.GetFiles("Assets/Prefabs/Units", "*.prefab")
		.Select(AssetDatabase.LoadAssetAtPath<GameObject>)
		.Where(p => p.transform.Find("Visual")?.GetComponent<SpriteLibrary>() != null)
		.ToArray();

	[Test]
	public void EveryUnitPrefab_HasBodySprite()
	{
		string[] empty = PrefabsWithSheet()
			.Where(p => p.transform.Find("Visual").GetComponent<SpriteRenderer>().sprite == null)
			.Select(p => p.name).ToArray();
		CollectionAssert.IsEmpty(empty, "몸 그림이 빈 유닛: " + string.Join(", ", empty) + " — Tools(new)/유닛/리소스 자동 연결을 실행한다.");
	}

	// 방향 라벨이 없는 동작형 시트는 클립만이 그림을 바꾼다 — Idle·Walk·Death 클립과 그 출력 대상(Animator)이 있어야 한다.
	[Test]
	public void ActionSheetUnits_HaveCoreClips()
	{
		AnimSlot[] core = { AnimSlot.Idle, AnimSlot.Walk, AnimSlot.Hit, AnimSlot.Death };
		string[] broken = PrefabsWithSheet().Where(p =>
		{
			SpriteLibraryAsset sheet = p.transform.Find("Visual").GetComponent<SpriteLibrary>().spriteLibraryAsset;
			if (sheet.GetCategoryNames().Any(c => sheet.GetSprite(c, SpriteFacingMath.FrontLabel) != null)) return false;
			var driver = p.GetComponent<UnitAnimationDriver>();
			return p.transform.Find("Visual").GetComponent<Animator>() == null
				|| core.Any(slot => !driver.Slots.Any(e => e.slot == slot && e.clip != null));
		}).Select(p => p.name).ToArray();
		CollectionAssert.IsEmpty(broken, "동작 클립이 빠진 유닛: " + string.Join(", ", broken));
	}
}
#endif
