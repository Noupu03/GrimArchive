using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.U2D.Animation;

// 받은 유닛 리소스를 이름 규칙으로 기존 프리팹에 연결한다 — 프리팹을 다시 뽑지 않고 빈 자리만 채운다(작업자가 이미 꽂은 것은 덮어쓰지 않는다).
//  · 스프라이트 라이브러리: units.json의 visual.spriteLibrary 이름 → 프리팹 Visual 자식의 SpriteLibrary(다르면 교체).
//    1층 새 유닛 23종(FloorOneUnitNames.All)만 — 다른 유닛 프리팹은 손으로 맞춘 값이 units.json과 달라도 건드리지 않는다.
//  · 애니메이션 클립: Assets/Art/Animations/Units/{타입명}/{슬롯}.anim — 슬롯 이름은 AnimSlot 값(Idle, Walk, Hit, Stunned, Death, Dodge, Blink,
//    DefenseReady, Channel, Spawn, Investigate, DisarmTrap, UseStairs, PickUp, Rest, Flee). 스킬은 Skill_{스킬명}.anim(준비)·Skill_{스킬명}_Execute.anim(실행).
//    전용 클립이 없는 동작형 시트(Idle·Walk1… 라벨) 유닛은 공용 클립(Units/Common)으로 채운다 — 클립도 그림도 없으면 몸이 안 보인다.
//  · 시체 그림: Assets/Art/Sprites/Death/Death_{타입명}.png → UnitVisualDefinition.corpseSprite(비어 있을 때만).
public static class UnitResourceAutoBinder
{
	private const string UnitsJsonPath = "Assets/Data/units.json";
	private const string PrefabFolder = "Assets/Prefabs/Units";
	public const string ClipRoot = "Assets/Art/Animations/Units";
	public const string CommonClipFolder = ClipRoot + "/Common";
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
			bool changed = false, sheetReplaced = false;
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
						if (lib.spriteLibraryAsset != asset) { lib.spriteLibraryAsset = asset; changed = sheetReplaced = true; libs++; }
					}
					else if (asset == null) Debug.LogWarning($"[UnitResourceAutoBinder] '{u.typeName}': 스프라이트 라이브러리 '{libName}'를 찾지 못했습니다.");
				}

				changed |= FillBody(root, sheetReplaced);

				var driver = root.GetComponent<UnitAnimationDriver>();
				if (driver != null)
				{
					string dir = $"{ClipRoot}/{file}";
					foreach (var e in driver.Slots)
					{
						if (e.slot == AnimSlot.Skill)
						{
							if (IsReplaceable(e.clip) && TryClip($"{dir}/Skill_{Sanitize(e.skillName)}.anim", out var prep)) { e.clip = prep; e.readyVariants = new AnimationClip[0]; changed = true; clips++; }
							if (IsReplaceable(e.executionClip) && TryClip($"{dir}/Skill_{Sanitize(e.skillName)}_Execute.anim", out var exe)) { e.executionClip = exe; changed = true; clips++; }
						}
						else if (IsReplaceable(e.clip) && TryClip($"{dir}/{e.slot}.anim", out var c)) { e.clip = c; e.readyVariants = new AnimationClip[0]; changed = true; clips++; }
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

	// 비어 있는 몸 그림을 채운다. 바뀐 게 있으면 true. 프리팹 생성 도구(JsonToUnitPrefabConverter)도 같이 쓴다.
	//  · 대표 그림(SpriteRenderer.sprite)이 비어 있으면 Idle(동작형) 또는 정면(방향형) 그림 — 웨이브 게이지·도감 아이콘도 이 값을 쓴다.
	//  · 동작형 시트인데 슬롯이 전부 비어 있으면 공용 클립을 꽂는다. 하나라도 꽂혀 있으면 작업자가 정한 구성이라 건드리지 않는다.
	//  · 시트가 바뀌었으면(sheetReplaced) 대표 그림도 새 시트 것으로 바꾼다. 새 시트가 방향형이면 공용 클립을 뺀다 —
	//    공용 클립은 동작 라벨만 부르므로 남겨 두면 방향형 시트에서 몸이 안 보인다.
	public static bool FillBody(GameObject root, bool sheetReplaced = false)
	{
		Transform vis = root.transform.Find("Visual");
		var library = vis != null ? vis.GetComponent<SpriteLibrary>() : null;
		var resolver = vis != null ? vis.GetComponent<SpriteResolver>() : null;
		var renderer = vis != null ? vis.GetComponent<SpriteRenderer>() : null;
		SpriteLibraryAsset sheet = library != null ? library.spriteLibraryAsset : null;
		if (sheet == null || resolver == null || renderer == null) return false;

		string category = sheet.GetCategoryNames().FirstOrDefault();
		if (category == null) return false;
		bool actionSheet = sheet.GetSprite(category, SpriteFacingMath.FrontLabel) == null;
		string label = actionSheet ? nameof(AnimSlot.Idle) : SpriteFacingMath.FrontLabel;
		Sprite body = sheet.GetSprite(category, label);
		if (body == null) return false;

		bool changed = false;
		if (renderer.sprite == null || sheetReplaced)
		{
			resolver.SetCategoryAndLabel(category, label);
			renderer.sprite = body;
			changed = true;
		}

		var driver = root.GetComponent<UnitAnimationDriver>();
		if (driver == null) return changed;
		if (!actionSheet)
		{
			if (!sheetReplaced) return changed;
			foreach (var e in driver.Slots)
			{
				if (IsReplaceable(e.clip)) { e.clip = null; e.readyVariants = new AnimationClip[0]; }
				if (IsReplaceable(e.executionClip)) e.executionClip = null;
			}
			return true;
		}
		if (driver.Slots.Any(e => e.clip != null || e.executionClip != null)) return changed;

		// 공용 클립의 경로는 Visual 기준이다(UnitAnimationDriver는 프리팹의 첫 Animator에 출력한다).
		if (root.GetComponentInChildren<Animator>(true) == null) vis.gameObject.AddComponent<Animator>();
		AnimationClip ready = Common("Ready");
		AnimationClip[] variants = new[] { "Ready2", "Ready3" }.Where(n => sheet.GetSprite(category, n) != null).Select(Common).ToArray();
		foreach (var e in driver.Slots)
		{
			switch (e.slot)
			{
				case AnimSlot.Idle:
				case AnimSlot.Walk:
				case AnimSlot.Hit:
				case AnimSlot.Death:
				case AnimSlot.Spawn:        e.clip = Common(e.slot.ToString()); break;
				case AnimSlot.Stunned:      e.clip = Common("Hit"); break;
				case AnimSlot.Dodge:
				case AnimSlot.Blink:        e.clip = Common("Evade"); break;
				case AnimSlot.Channel:
				case AnimSlot.Investigate:
				case AnimSlot.DisarmTrap:
				case AnimSlot.PickUp:       e.clip = ready; break;
				case AnimSlot.DefenseReady: e.clip = ready; e.readyVariants = variants; break;
				case AnimSlot.Skill:        e.clip = ready; e.executionClip = Common("Fight"); e.readyVariants = variants; break;
				// UseStairs·Rest·Flee는 공용 클립이 없어 비워 둔다(비어 있으면 Idle/Walk로 보인다).
			}
		}
		return true;
	}

	private static AnimationClip Common(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CommonClipFolder}/{name}.anim");

	// 전용 클립은 빈 칸과 공용 클립 자리에만 넣는다.
	private static bool IsReplaceable(AnimationClip clip) => clip == null || AssetDatabase.GetAssetPath(clip).StartsWith(CommonClipFolder + "/");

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
