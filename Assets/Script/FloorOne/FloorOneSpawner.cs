using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D.Animation;
using Haare.Util.Logger;

// 1층 유닛 생성 공용 경로 — 레이아웃 배치·왕의 소환·시계탑의 첫 신호수가 같은 절차(격자 등록·방 소속·행동 주기 지터)를 거친다.
public static class FloorOneSpawner
{
	public static Monster Spawn(GameSession s, UnitType type, Vector2Int pos, int floor, IFactionBehavior faction)
	{
		if (s == null || s.unitGenerate == null || type == null) return null;
		if (FloorOneUnitNames.IsSpawnBlocked(type)) return null; // 1×2 유닛 임시 차단 — FloorOneUnitNames.TwoTileUnitSpawnBlocked
		Monster m = s.unitGenerate.GenerateUnitAtPos<Monster>(type, pos, floor);
		m.FactionBehavior = faction;
		m.MovementAlgorithm = new RoomConfinedMovement();
		m.summonPosition = pos;
		InitTypeState(m);
		s.units.Add(m);
		m.CombatState.State.actionCooldown = m.BaseStat.walkSpeed > 0f ? Random.Range(0f, 1f / m.BaseStat.walkSpeed) : Random.Range(0f, 1f);
		s.RegisterUnitPos(m, m.position);
		if (s.roomGrid.TryGetValue(new Vector3Int(pos.x, pos.y, floor), out Room room) && room != null) room.AddUnit(m);
		return m;
	}

	// 종류별 고정 상태 — 겹 구조 3겹, 구조물(망루)은 고정·전방위 시야·정원 제외.
	public static void InitTypeState(Unit u)
	{
		if (u?.unitType == null) return;
		string t = u.unitType.typeName;
		if (t == FloorOneUnitNames.Matryoshka) { u.FloorOne.layersTotal = 3; u.FloorOne.layersLeft = 3; }
		if (t == FloorOneUnitNames.Tower)
		{
			u.FloorOne.isStructure = true;
			u.isImmobile = true;
			u.hasOmnidirectionalVision = true;
			u.populationCost = 0;
		}
		if (t == FloorOneUnitNames.King) u.hasOmnidirectionalVision = true; // 보스방 중앙에서 소환·명령을 내리는 지휘자 — 시야각 때문에 등 뒤 침입자를 놓치지 않게
		EnsurePlaceholderBody(u);
		FloorOneIllusion.ApplyIfBroken(u);
	}

	// 스프라이트 라이브러리가 없는 유닛(구슬 망루)은 몸체 크기의 단색 사각형을 붙인다 — 전용 아트가 오면 프리팹에 스프라이트를 넣고 이 자리표시자는 자동으로 빠진다.
	private static Sprite _placeholderSprite;
	private static void EnsurePlaceholderBody(Unit u)
	{
		var go = u.Generate?.GetVisual(u);
		if (go == null) return;
		var ownLib = go.GetComponentInChildren<SpriteLibrary>(true);
		if (ownLib != null && ownLib.spriteLibraryAsset != null) return; // 전용 그림이 붙었다(라벨은 생성 직후 해석될 수 있어 스프라이트 유무로는 못 가른다)
		foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
			if (sr.sprite != null) return;
		if (go.transform.Find("F1PlaceholderBody") != null) return;
		if (_placeholderSprite == null)
		{
			var tex = new Texture2D(8, 8) { filterMode = FilterMode.Point };
			var px = new Color[64];
			for (int i = 0; i < px.Length; i++) px[i] = Color.white;
			tex.SetPixels(px);
			tex.Apply();
			_placeholderSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
		}
		var body = new GameObject("F1PlaceholderBody");
		body.transform.SetParent(go.transform, false);
		var size = u.FootprintSize;
		body.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f); // 유닛 비주얼 기준점 = 몸체 아래쪽 가운데(UnitGenerate.SyncVisual)
		body.transform.localScale = new Vector3(size.x * 0.9f, size.y * 0.9f, 1f);
		var bsr = body.AddSpriteRenderer();
		bsr.sprite = _placeholderSprite;
		bsr.color = new Color(0.55f, 0.8f, 0.95f, 1f);
		bsr.sortingOrder = UnitVisualSorting.Body;
	}

	// 왕의 일반 소환 — 왕 곁 가장 가까운 빈 칸(같은 방), 정원 제외, 존속 시간 뒤 시체 없이 사라진다.
	public static Unit SpawnSummon(Unit king, string typeName, float lifetime)
	{
		GameSession s = king.Session;
		UnitType type = typeName == FloorOneUnitNames.Matryoshka ? new ToyMatryoshka()
			: typeName == FloorOneUnitNames.Nutcracker ? new ToyNutcracker()
			: typeName == FloorOneUnitNames.Ballerina ? (UnitType)new ToyBallerina() : null;
		if (s == null || type == null) return null;
		Room room = RoomOf(s, king);
		Vector2Int? spot = FindFreeNear(s, king.position, Vector2Int.one, king.currentFloor, room, 4);
		if (!spot.HasValue) return null;
		Monster m = Spawn(s, type, spot.Value, king.currentFloor, CloneFaction(king));
		AttachSummon(king, m, lifetime);
		return m;
	}

	// 누더기 골렘 — 레이아웃이 정한 3×3 자리, 막혔으면 같은 방에서 전장과 이어진 가장 가까운 3×3 빈자리(방별설계 6-표1).
	public static Unit SpawnRagGolem(Unit king)
	{
		GameSession s = king.Session;
		if (s == null) return null;
		Room room = RoomOf(s, king);
		Vector2Int size = new Vector2Int(3, 3);
		Vector2Int preferred = king.position - Vector2Int.one;
		var plan = FixedFloorLayout.Current;
		if (plan != null && king.currentFloor == plan.FloorIndex)
			foreach (var p in plan.OfType("mark_tyranno")) { preferred = p.Rect.position; break; }
		RectInt bounds = room != null ? room.Bounds : new RectInt(king.position.x - 8, king.position.y - 8, 17, 17);
		Vector2Int? spot = FloorOneMath.FindSummonSpot(preferred, size, bounds, p => CanPlaceConnected(s, p, size, king.currentFloor, room));
		if (!spot.HasValue)
		{
			LogHelper.Warning(LogHelper.GAME, "[1층] 누더기 골렘 소환 자리가 없습니다.");
			return null;
		}
		Monster g = Spawn(s, new ToyRagGolem(), spot.Value, king.currentFloor, CloneFaction(king));
		g.populationCost = 0;
		AttachSummon(king, g, 0f);
		return g;
	}

	private static void AttachSummon(Unit king, Unit m, float lifetime)
	{
		if (m == null) return;
		m.populationCost = 0; // 소환수는 정원에서 제외(방별설계 7-표1)
		m.FloorOne.summoner = king;
		m.FloorOne.summonExpireAt = lifetime > 0f ? Time.time + lifetime : 0f;
		m.FloorOne.focusTarget = FloorOneCombat.Is(m, FloorOneUnitNames.RagGolem) ? null : king.FloorOne.focusTarget;
		king.FloorOne.summons.Add(m);
	}

	private static IFactionBehavior CloneFaction(Unit owner)
		=> owner.FactionBehavior is PlayerMonsterBehavior ? new PlayerMonsterBehavior() : (IFactionBehavior)new WildMonsterBehavior();

	public static Room RoomOf(GameSession s, Unit u)
		=> s.roomGrid.TryGetValue(new Vector3Int(u.position.x, u.position.y, u.currentFloor), out Room r) ? r : null;

	// 중심에서 넓혀 가며 같은 방 안 몸 전체가 들어갈 빈자리.
	public static Vector2Int? FindFreeNear(GameSession s, Vector2Int center, Vector2Int size, int floor, Room room, int maxRadius)
	{
		for (int r = 1; r <= maxRadius; r++)
			for (int dx = -r; dx <= r; dx++)
				for (int dy = -r; dy <= r; dy++)
				{
					if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != r) continue;
					var p = center + new Vector2Int(dx, dy);
					if (IsFreeArea(s, p, size, floor, room)) return p;
				}
		return null;
	}

	public static bool IsFreeArea(GameSession s, Vector2Int p, Vector2Int size, int floor, Room room)
	{
		if (!s.unitGenerate.IsAreaClear(p, size, floor)) return false;
		for (int x = 0; x < size.x; x++)
			for (int y = 0; y < size.y; y++)
			{
				var key = new Vector3Int(p.x + x, p.y + y, floor);
				if (room != null && (!s.roomGrid.TryGetValue(key, out Room r) || r != room)) return false;
				if (s.objectGrid.TryGetValue(key, out InteractableObject o) && o != null && !o.IsCollected && !(o.Tags != null && o.Tags.Exists(t => t.Contains("Corpse")))) return false;
				if (BuildingManager.Instance != null && BuildingManager.Instance.GetBuildingAt(key) != null) return false;
			}
		return true;
	}

	// 몸 전체가 비어 있고 둘레에 걸을 수 있는 칸이 하나라도 있어야 전장으로 나갈 수 있다(연결성 근사).
	private static bool CanPlaceConnected(GameSession s, Vector2Int p, Vector2Int size, int floor, Room room)
	{
		if (!IsFreeArea(s, p, size, floor, room)) return false;
		for (int x = -1; x <= size.x; x++)
			for (int y = -1; y <= size.y; y++)
			{
				bool inside = x >= 0 && x < size.x && y >= 0 && y < size.y;
				if (inside) continue;
				if (s.cmap.IsStaticTileWalkable(floor, new Vector2Int(p.x + x, p.y + y))) return true;
			}
		return false;
	}

	// 두 1×1 유닛의 자리를 맞바꾼다(제 뒤로!).
	public static bool TrySwap(Unit a, Unit b)
	{
		GameSession s = a.Session;
		if (s == null || a.FootprintSize != Vector2Int.one || b.FootprintSize != Vector2Int.one || a.currentFloor != b.currentFloor) return false;
		Vector2Int pa = a.position, pb = b.position;
		s.UnregisterUnitPos(a, pa);
		s.UnregisterUnitPos(b, pb);
		a.position = pb;
		b.position = pa;
		bool ok = s.RegisterUnitPos(a, pb) & s.RegisterUnitPos(b, pa);
		if (!ok)
		{
			s.UnregisterUnitPos(a, pb);
			s.UnregisterUnitPos(b, pa);
			a.position = pa;
			b.position = pb;
			s.RegisterUnitPos(a, pa);
			s.RegisterUnitPos(b, pb);
			return false;
		}
		s.unitGenerate?.SyncVisual(a);
		s.unitGenerate?.SyncVisual(b);
		return true;
	}
}

// 왕이 죽어 환각이 풀린 뒤의 장난감 모습(캐릭터 컨셉 1장) — 전용 스프라이트 라이브러리(AssetKeys.F1ToyForm)가 있으면 바꿔 끼우고, 없으면 자리표시자로 색만 바꾼다.
public static class FloorOneIllusion
{
	public static bool Broken { get; private set; }
	private static readonly Color BrokenTint = new Color(0.78f, 0.7f, 0.66f, 1f);
	private static readonly HashSet<Unit> _tinted = new HashSet<Unit>();
	private static float _nextScan;

	public static void Reset() { Broken = false; _tinted.Clear(); _nextScan = 0f; }

	public static void OnKingDied(Unit king)
	{
		if (Broken) return;
		Broken = true;
		LogHelper.Log(LogHelper.GAME, "[1층] 장난감 왕 사망 — 환각이 풀렸다(장난감 도트 교체는 리소스 대기, 지금은 색만 바꾼다).");
		NoticeCenter.Instance?.PushMomentary("장난감 왕이 쓰러졌습니다. 왕국의 환각이 풀립니다.", NoticeCenter.QuestCompleteColor);
	}

	public static bool IsToy(Unit u) => u?.unitType is ToyTumblerGuard || u?.unitType is ToyBlockSignaler || u?.unitType is ToyNutcracker
		|| u?.unitType is ToyBallerina || u?.unitType is ToyMatryoshka || u?.unitType is ToyBandageAmbulance || u?.unitType is ToyKing;

	public static void ApplyIfBroken(Unit u)
	{
		if (!Broken || !IsToy(u) || _tinted.Contains(u)) return;
		var go = u.Generate?.GetVisual(u);
		if (go == null) return;
		var form = FloorOneArt.ToyForm(u.unitType.typeName);
		var lib = form != null ? go.GetComponentInChildren<SpriteLibrary>(true) : null;
		if (lib != null)
		{
			lib.spriteLibraryAsset = form;
			foreach (var r in go.GetComponentsInChildren<SpriteResolver>(true)) r.ResolveSpriteToSpriteRenderer();
		}
		else
			foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>()) sr.color = BrokenTint * sr.color;
		_tinted.Add(u);
	}

	public static void Tick(GameSession s)
	{
		if (!Broken || Time.time < _nextScan) return;
		_nextScan = Time.time + 1f;
		_tinted.RemoveWhere(u => u == null);
		foreach (var u in s.units) if (FloorOneCombat.Alive(u)) ApplyIfBroken(u);
	}
}
