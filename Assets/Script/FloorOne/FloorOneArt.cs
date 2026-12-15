using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.U2D.Animation;

// 1층 전용 그림(선택 에셋) — GameSession.Initialize가 미리 불러 둔다. 등록돼 있지 않으면 null이라 호출부가 자리표시자를 쓴다.
// 주소는 AssetKeys.F1*. 리소스를 받으면 정해진 폴더·이름으로 넣고 Tools(new)/1층/리소스 주소 등록만 돌리면 코드 수정 없이 바뀐다.
public static class FloorOneArt
{
	private static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
	private static readonly Dictionary<string, SpriteLibraryAsset> _toyForms = new Dictionary<string, SpriteLibraryAsset>();

	private static readonly string[] SpriteKeys =
	{
		AssetKeys.F1ClockTowerSprite, AssetKeys.F1CarouselSprite, AssetKeys.F1WorkshopSprite, AssetKeys.F1PopupStudioSprite,
		AssetKeys.F1KeyCoreSprite, AssetKeys.F1BlockWallSprite, AssetKeys.F1RelicSprite,
		AssetKeys.F1TrapBookSprite, AssetKeys.F1TrapBoxSprite, AssetKeys.F1TrapLegoSprite,
	};

	public static readonly string[] ToyTypeNames =
	{
		FloorOneUnitNames.Tumbler, FloorOneUnitNames.Signaler, FloorOneUnitNames.Nutcracker, FloorOneUnitNames.Ballerina,
		FloorOneUnitNames.Matryoshka, FloorOneUnitNames.Ambulance, FloorOneUnitNames.King,
	};

	public static async UniTask PreloadAsync()
	{
		_sprites.Clear();
		_toyForms.Clear();
		var spriteTasks = new List<UniTask<Sprite>>();
		foreach (var k in SpriteKeys) spriteTasks.Add(GameAssets.LoadOptionalSpriteAsync(k));
		var formTasks = new List<UniTask<SpriteLibraryAsset>>();
		foreach (var t in ToyTypeNames) formTasks.Add(GameAssets.LoadAsync<SpriteLibraryAsset>(AssetKeys.F1ToyForm(t), warnIfMissing: false));
		Sprite[] sprites = await UniTask.WhenAll(spriteTasks);
		SpriteLibraryAsset[] forms = await UniTask.WhenAll(formTasks);
		for (int i = 0; i < SpriteKeys.Length; i++) if (sprites[i] != null) _sprites[SpriteKeys[i]] = sprites[i];
		for (int i = 0; i < ToyTypeNames.Length; i++) if (forms[i] != null) _toyForms[ToyTypeNames[i]] = forms[i];
	}

	public static Sprite Get(string key) => key != null && _sprites.TryGetValue(key, out var s) ? s : null;

	public static SpriteLibraryAsset ToyForm(string typeName) => typeName != null && _toyForms.TryGetValue(typeName, out var a) ? a : null;

	// 레이아웃 배치 종류 → 그림 주소
	public static string KeyFor(string layoutType) => layoutType switch
	{
		"obj_clock" => AssetKeys.F1ClockTowerSprite,
		"obj_carousel" => AssetKeys.F1CarouselSprite,
		"obj_workshop" => AssetKeys.F1WorkshopSprite,
		"obj_popup" => AssetKeys.F1PopupStudioSprite,
		"obj_wall" => AssetKeys.F1BlockWallSprite,
		"mark_relic" => AssetKeys.F1RelicSprite,
		"mark_core" => AssetKeys.F1KeyCoreSprite,
		"trap_book" => AssetKeys.F1TrapBookSprite,
		"trap_box" => AssetKeys.F1TrapBoxSprite,
		"trap_brick" => AssetKeys.F1TrapLegoSprite,
		_ => null,
	};

	// 오브젝트 비주얼에 전용 그림이 있으면 바꿔 끼운다 — 바꿨으면 true(색 자리표시자를 쓰지 않는다).
	// 비주얼은 점유 칸 중심에 있으므로 그림을 칸 크기(cells)에 맞춰 늘린다 — 해상도·PPU가 달라도 칸에 꼭 맞는다(시설과 같은 방식).
	public static bool TryApply(GameObject visual, string layoutType, Vector2Int cells)
	{
		Sprite s = Get(KeyFor(layoutType));
		if (s == null || visual == null || !visual.TryGetComponent(out SpriteRenderer sr)) return false;
		sr.sprite = s;
		sr.color = Color.white;
		// 그림책은 가로로 두 칸을 점유해도 중앙에 세워 그린다. 위아래 투명 여백까지 포함한 원본은 1×2다.
		if (layoutType == "trap_book" && cells.x > cells.y)
			cells = new Vector2Int(cells.y, cells.x);
		Vector2 b = s.bounds.size;
		visual.transform.localScale = new Vector3(b.x > 0f ? cells.x / b.x : 1f, b.y > 0f ? cells.y / b.y : 1f, 1f);
		return true;
	}
}
