using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;

// 받은 유닛 리소스를 이름 규칙으로 기존 프리팹에 연결한다 — 프리팹을 다시 뽑지 않고 빈 자리만 채운다(작업자가 이미 꽂은 것은 덮어쓰지 않는다).
//  · 스프라이트 라이브러리: units.json의 visual.spriteLibrary 이름 → 프리팹 Visual 자식의 SpriteLibrary(다르면 교체).
//    1층 새 유닛 23종(FloorOneUnitNames.All)만 — 다른 유닛 프리팹은 손으로 맞춘 값이 units.json과 달라도 건드리지 않는다.
//  · 애니메이션 클립: Assets/Art/Animations/Units/{타입명}/{슬롯}.anim — 슬롯 이름은 AnimSlot 값(Idle, Walk, Hit, Stunned, Death, Dodge, Blink,
//    DefenseReady, Channel, Spawn, Investigate, DisarmTrap, UseStairs, PickUp, Rest, Flee). 스킬은 Skill_{스킬명}.anim(준비)·Skill_{스킬명}_Execute.anim(실행).
//  · 시체 그림: Assets/Art/Sprites/Death/Death_{타입명}.png → UnitVisualDefinition.corpseSprite(비어 있을 때만).
public static class UnitResourceAutoBinder
{
	private const string UnitsJsonPath = "Assets/Data/units.json";
	private const string PrefabFolder = "Assets/Prefabs/Units";
	public const string ClipRoot = "Assets/Art/Animations/Units";
	public const string DeathFolder = "Assets/Art/Sprites/Death";

	[System.Serializable] private class JVisual { public string spriteLibrary; }
	[System.Serializable] private class JUnit { public string typeName; public string unitClass; public string[] skills; public JVisual visual; }
	[System.Serializable] private class JDb { public JUnit[] units; }

	[MenuItem("Tools(new)/유닛/리소스 자동 연결 (이름 규칙)")]
	public static void Run()
	{
		var db = JsonUtility.FromJson<JDb>(File.ReadAllText(UnitsJsonPath));
		int changedPrefabs = 0, clips = 0, libs = 0, corpses = 0;
		foreach (var u in db.units)
		{
			string file = Sanitize(u.typeName);
			string path = $"{PrefabFolder}/{file}.prefab";
			if (!File.Exists(path)) continue;
			GameObject root = PrefabUtility.LoadPrefabContents(path);
			bool changed = false;
			try
			{
				changed |= AnimationSlotSync.ApplyTo(root, u.unitClass == "Human", u.skills ?? new string[0], u.typeName); // 슬롯 목록 보장(애니메이션 슬롯 동기화와 같음 — 꽂힌 클립은 보존)

				string libName = u.visual?.spriteLibrary;
				bool isFloorOneUnit = System.Array.IndexOf(FloorOneUnitNames.All, u.typeName) >= 0;
				if (isFloorOneUnit && !string.IsNullOrEmpty(libName))
				{
					var asset = FindByName<SpriteLibraryAsset>(libName);
					Transform vis = root.transform.Find("Visual");
					if (asset != null && vis != null)
					{
						var lib = vis.GetComponent<SpriteLibrary>(); // 유니티 가짜 null 때문에 ??를 쓰지 않는다
						if (lib == null) lib = vis.gameObject.AddComponent<SpriteLibrary>();
						if (vis.GetComponent<SpriteResolver>() == null) vis.gameObject.AddComponent<SpriteResolver>();
						if (lib.spriteLibraryAsset != asset) { lib.spriteLibraryAsset = asset; changed = true; libs++; }
					}
					else if (asset == null) Debug.LogWarning($"[UnitResourceAutoBinder] '{u.typeName}': 스프라이트 라이브러리 '{libName}'를 찾지 못했습니다.");
				}

				var driver = root.GetComponent<UnitAnimationDriver>();
				if (driver != null)
				{
					string dir = $"{ClipRoot}/{file}";
					foreach (var e in driver.Slots)
					{
						if (e.slot == AnimSlot.Skill)
						{
							if (e.clip == null && TryClip($"{dir}/Skill_{Sanitize(e.skillName)}.anim", out var prep)) { e.clip = prep; changed = true; clips++; }
							if (e.executionClip == null && TryClip($"{dir}/Skill_{Sanitize(e.skillName)}_Execute.anim", out var exe)) { e.executionClip = exe; changed = true; clips++; }
						}
						else if (e.clip == null && TryClip($"{dir}/{e.slot}.anim", out var c)) { e.clip = c; changed = true; clips++; }
					}
				}

				var def = root.GetComponent<UnitVisualDefinition>();
				if (def != null && def.corpseSprite == null)
				{
					var corpse = AssetDatabase.LoadAssetAtPath<Sprite>($"{DeathFolder}/Death_{file}.png");
					if (corpse != null) { def.corpseSprite = corpse; changed = true; corpses++; }
				}

				if (changed)
				{
					PrefabUtility.SaveAsPrefabAsset(root, path);
					changedPrefabs++;
				}
			}
			finally { PrefabUtility.UnloadPrefabContents(root); }
		}
		AssetDatabase.SaveAssets();
		Debug.Log($"[UnitResourceAutoBinder] 완료 — 프리팹 {changedPrefabs}개 갱신(스프라이트 라이브러리 {libs}, 클립 {clips}, 시체 그림 {corpses}).");
	}

	// 배치 모드 진입점(-executeMethod UnitResourceAutoBinder.BatchRun).
	public static void BatchRun() => Run();

	private static bool TryClip(string path, out AnimationClip clip)
	{
		clip = File.Exists(path) ? AssetDatabase.LoadAssetAtPath<AnimationClip>(path) : null;
		return clip != null;
	}

	private static T FindByName<T>(string name) where T : Object
	{
		foreach (string guid in AssetDatabase.FindAssets($"{name} t:{typeof(T).Name}"))
		{
			string p = AssetDatabase.GUIDToAssetPath(guid);
			if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<T>(p);
		}
		return null;
	}

	private static string Sanitize(string name)
	{
		foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
		return name;
	}
}
