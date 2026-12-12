using System.Collections.Generic;
using UnityEngine;

// 던전 미니맵(지도 설계명세서 v0.1 9장) — 기본 던전 화면 우하단에 현재 층을 표시한다. 시작부터 쓴다(연구 불필요).
//  · 지형·안개: 지금 보이는 방(소유 방 + 아군이 있는 방과 그 인접 방)은 현재 지형, 기존에 알았으나 지금 안 보이는 곳은 어둡게, 한 번도 알지 못한 방은 안개.
//  · 유닛·구조: 현재 보이는 유닛은 진영색 점(겹친 유닛 수로 환산하지 않음), 입구·계단·코어·알려진 문은 기호. 함정·일반 시설은 그리지 않는다.
//  · 조작: 클릭·드래그로 같은 층의 지정 지점으로 카메라만 옮긴다 — 선택·명령·부대 이동·시야 개방을 일으키지 않는다(GUIMouseUtil이 월드 클릭으로 새지 않게 막는다).
// 미니맵을 열거나 카메라를 옮겨도 어느 진영의 탐사 기록도 추가되지 않는다(이 클래스는 PlayerKnownTerrain·GameSession만 읽는다).
public sealed class MinimapPresenter : MonoBehaviour
{
	public static MinimapPresenter Instance { get; private set; }

	const float MaxMapSize = 220f;
	const float Margin = 10f;
	const float TitleHeight = 20f;
	const float TerrainCheckSeconds = 0.5f;
	const float DotRefreshSeconds = 0.2f;

	static readonly Color32 FogColor = new Color32(10, 10, 16, 255);
	static readonly Color32 FloorVisible = new Color32(150, 150, 160, 255);
	static readonly Color32 FloorDim = new Color32(62, 62, 72, 255);
	static readonly Color32 WallVisible = new Color32(40, 40, 50, 255);
	static readonly Color32 WallDim = new Color32(24, 24, 30, 255);

	struct Marker { public Vector2 Tile; public Color Color; public float Size; public Texture2D Shape; }

	readonly List<Marker> _structures = new List<Marker>();
	readonly List<Marker> _dots = new List<Marker>();
	readonly Dictionary<int, List<Vector2>> _stairCache = new Dictionary<int, List<Vector2>>();
	readonly HashSet<Unit> _spotted = new HashSet<Unit>();
	readonly HashSet<string> _seenObjectIds = new HashSet<string>();

	Texture2D _tex;
	Color32[] _pixels;
	int _texFloor = -1, _texKnownRev = -1, _texVisibleRev = -1, _floorW, _floorH;
	float _nextTerrainCheck, _nextDots;
	Rect _panelRect, _mapRect;
	bool _visible, _dragging;
	GUIStyle _title;

	void Awake() { Instance = this; }

	void OnDestroy()
	{
		if (Instance == this) Instance = null;
		if (_tex != null) Destroy(_tex);
	}

	// 우하단 다른 UI(배치모드 열)가 미니맵 위로 쌓이도록 미니맵이 차지한 높이를 알려 준다(표시 중이 아니면 0).
	public static float ReservedHeight => Instance != null && Instance._visible ? Instance._panelRect.height + Margin : 0f;

	// 미니맵 위 클릭·드래그가 월드 클릭(선택·이동 명령)으로 새지 않게 한다 — BottomMenuBar.IsMouseOverUI가 합쳐 부른다.
	public static bool IsMouseOverMinimap()
		=> Instance != null && Instance._visible && (Instance._dragging || GUIMouseUtil.IsMouseOverRect(Instance._panelRect));

	void Update()
	{
		GameSession s = GameSession.Instance;
		var cam = CameraController.Instance;
		_visible = s != null && s.cmap?.map.floors != null && s.PlayerTerrain != null && cam != null && cam.CurrentFloor >= 0
			&& cam.CurrentFloor < s.cmap.map.floors.Length;
		if (!_visible) { _dragging = false; return; }

		int floor = cam.CurrentFloor;
		Floor fl = s.cmap.map.floors[floor];
		_floorW = fl.config.width * fl.config.chunkSize;
		_floorH = fl.config.height * fl.config.chunkSize;
		ComputeLayout();

		PlayerKnownTerrain terrain = s.PlayerTerrain;
		if (floor != _texFloor || terrain.KnownRevision != _texKnownRev || terrain.VisibleRevision != _texVisibleRev || _tex == null)
		{
			if (Time.unscaledTime >= _nextTerrainCheck || floor != _texFloor || _tex == null)
			{
				_nextTerrainCheck = Time.unscaledTime + TerrainCheckSeconds;
				RebuildTerrain(s, floor, terrain);
				RebuildStructures(s, floor, terrain);
			}
		}

		if (Time.unscaledTime >= _nextDots)
		{
			_nextDots = Time.unscaledTime + DotRefreshSeconds;
			RebuildDots(s, floor, terrain);
		}
	}

	void ComputeLayout()
	{
		Vector2 size = MinimapMath.FitSize(_floorW, _floorH, MaxMapSize);
		// 석재 프레임(두께 12) 안에 제목 줄 + 지도를 앉힌다 — 패널이 화면 오른쪽·아래 여백(Margin)에 붙는다.
		const float Frame = 12f;
		var panelSize = new Vector2(size.x + Frame * 2f, size.y + TitleHeight + Frame * 2f);
		_panelRect = new Rect(UIScale.W - Margin - panelSize.x, UIScale.H - Margin - panelSize.y, panelSize.x, panelSize.y);
		_mapRect = new Rect(_panelRect.x + Frame, _panelRect.y + Frame + TitleHeight, size.x, size.y);
	}

	// ─────────────────────────── 캐시 재구성 ───────────────────────────

	void RebuildTerrain(GameSession s, int floor, PlayerKnownTerrain terrain)
	{
		Floor fl = s.cmap.map.floors[floor];
		int cs = fl.config.chunkSize, cw = fl.config.width, ch = fl.config.height;
		if (_tex == null || _tex.width != _floorW || _tex.height != _floorH)
		{
			if (_tex != null) Destroy(_tex);
			_tex = new Texture2D(_floorW, _floorH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
			_pixels = new Color32[_floorW * _floorH];
		}

		for (int i = 0; i < _pixels.Length; i++) _pixels[i] = FogColor;
		for (int cx = 0; cx < cw; cx++)
		{
			for (int cy = 0; cy < ch; cy++)
			{
				Chunks chunk = fl.chunks[cx, cy];
				if (chunk.roomId < 0 || chunk.chunk == null || !terrain.IsRoomKnown(floor, chunk.roomId)) continue; // 한 번도 알지 못한 방은 안개로 남는다
				bool visible = terrain.IsRoomVisible(floor, chunk.roomId);
				for (int tx = 0; tx < cs; tx++)
				{
					for (int ty = 0; ty < cs; ty++)
					{
						bool wall = chunk.chunk[tx, ty].name == "Wall";
						_pixels[(cy * cs + ty) * _floorW + (cx * cs + tx)] = wall ? (visible ? WallVisible : WallDim) : (visible ? FloorVisible : FloorDim);
					}
				}
			}
		}
		_tex.SetPixels32(_pixels);
		_tex.Apply(false);
		_texFloor = floor;
		_texKnownRev = terrain.KnownRevision;
		_texVisibleRev = terrain.VisibleRevision;
	}

	void RebuildStructures(GameSession s, int floor, PlayerKnownTerrain terrain)
	{
		_structures.Clear();
		_seenObjectIds.Clear();

		// 알려진 방의 문·코어 — 함정과 일반 시설은 그리지 않는다.
		foreach (InteractableObject obj in s.objectGrid.Values)
		{
			if (obj == null || obj.IsCollected || obj.Position.z != floor || obj.Tags == null) continue;
			bool isDoor = obj.Tags.Contains(DoorSystem.DoorTag);
			bool isCore = obj.Tags.Contains(GameSession.CoreTag);
			if (!isDoor && !isCore) continue;
			if (!_seenObjectIds.Add(obj.Id)) continue; // 멀티 타일 오브젝트는 별칭으로 여러 번 나온다
			if (!terrain.IsTileKnown(s.cmap, floor, new Vector2Int(obj.Position.x, obj.Position.y))) continue;

			Vector2 center = obj.OccupiedTiles != null ? DoorGeometry.CenterOf(obj.OccupiedTiles) : new Vector2(obj.Position.x + 0.5f, obj.Position.y + 0.5f);
			_structures.Add(isCore
				? new Marker { Tile = center, Color = MapIconTextures.ColorOf(MapObjectCategory.Core), Size = 7f, Shape = MapIconTextures.Star }
				: new Marker { Tile = center, Color = new Color(0.95f, 0.85f, 0.45f, 1f), Size = 3f, Shape = MapIconTextures.Square });
		}

		// 입구·계단 — 층마다 한 번만 계산한다(맵 구조는 바뀌지 않는다).
		if (!_stairCache.TryGetValue(floor, out var stairs))
		{
			stairs = new List<Vector2>();
			Floor fl = s.cmap.map.floors[floor];
			for (int cx = 0; cx < fl.config.width; cx++)
				for (int cy = 0; cy < fl.config.height; cy++)
					if (fl.chunks[cx, cy].stairTargetFloor >= 0 && s.cmap.TryGetStairPosition(floor, fl.chunks[cx, cy].stairTargetFloor, out Vector2Int pos))
						stairs.Add(new Vector2(pos.x + 0.5f, pos.y + 0.5f));
			_stairCache[floor] = stairs;
		}
		foreach (Vector2 p in stairs)
		{
			if (!terrain.IsTileKnown(s.cmap, floor, new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)))) continue;
			_structures.Add(new Marker { Tile = p, Color = new Color(0.4f, 0.9f, 1f, 1f), Size = 6f, Shape = MapIconTextures.Diamond });
		}
	}

	void RebuildDots(GameSession s, int floor, PlayerKnownTerrain terrain)
	{
		_dots.Clear();
		_spotted.Clear();
		foreach (Unit u in s.units)
			if (u != null && u.hp > 0f && u.IsPlayerMonsterFaction)
				foreach (Unit enemy in u.personalSpottedEnemies) _spotted.Add(enemy); // 아군이 실제 인지 규칙으로 발견한 적

		foreach (Unit u in s.units)
		{
			if (u == null || u.hp <= 0f || u.currentFloor != floor || u.IsInsideFacility) continue;
			var tile = new Vector2Int(u.position.x, u.position.y);
			int roomId = s.cmap.GetRoomIdAt(floor, tile);
			bool isPlayer = u.IsPlayerMonsterFaction;
			bool roomVisible = roomId >= 0 && terrain.IsRoomVisible(floor, roomId);
			if (!MinimapMath.IsUnitShown(isPlayer, roomVisible, u.VisionStat.stealth, _spotted.Contains(u))) continue;

			Color c = isPlayer ? new Color(1f, 0.3f, 0.3f, 1f) : u is Human ? new Color(0.35f, 0.62f, 1f, 1f) : new Color(0.82f, 0.82f, 0.82f, 1f);
			_dots.Add(new Marker { Tile = new Vector2(tile.x + 0.5f, tile.y + 0.5f), Color = c, Size = 3f, Shape = Texture2D.whiteTexture });
		}
	}

	// ─────────────────────────── 그리기·입력 ───────────────────────────

	void OnGUI()
	{
		UIScale.Begin();
		if (!_visible || _tex == null) return;
		Event e = Event.current;

		// 입력 — 같은 층의 지정 지점으로 카메라만 옮긴다.
		if (e.type == EventType.MouseDown && e.button == 0 && _mapRect.Contains(e.mousePosition))
		{
			_dragging = true;
			FocusAt(e.mousePosition);
			e.Use();
		}
		else if (e.type == EventType.MouseDrag && _dragging)
		{
			FocusAt(e.mousePosition);
			e.Use();
		}
		else if (e.type == EventType.MouseUp && _dragging)
		{
			_dragging = false;
			e.Use();
		}

		if (e.type != EventType.Repaint) return;

		GUIMenuStyleUtil.DrawPanelBox(_panelRect, GUIMenuStyleUtil.PanelKind.Main);
		if (_title == null) { _title = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft }; LevelUpFontTheme.Apply(_title, true); GUIMenuStyleUtil.LockStateColors(_title); }
		int floor = CameraController.Instance.CurrentFloor;
		GUI.Label(new Rect(_panelRect.x + 14f, _panelRect.y + 12f, _panelRect.width - 28f, TitleHeight), floor == 0 ? "미니맵 · 던전입구" : $"미니맵 · {floor}층", _title);

		GUI.DrawTexture(_mapRect, _tex, ScaleMode.StretchToFill);

		Color old = GUI.color;
		GUI.BeginClip(_mapRect);
		var size = new Vector2(_mapRect.width, _mapRect.height);
		foreach (Marker m in _structures) DrawMarker(m, size);
		foreach (Marker m in _dots) DrawMarker(m, size);
		DrawCameraOutline(size);
		GUI.EndClip();
		GUI.color = old;
	}

	void DrawMarker(Marker m, Vector2 size)
	{
		Vector2 p = MinimapMath.TileToPoint(m.Tile, size, _floorW, _floorH);
		GUI.color = m.Color;
		GUI.DrawTexture(new Rect(p.x - m.Size * 0.5f, p.y - m.Size * 0.5f, m.Size, m.Size), m.Shape != null ? m.Shape : Texture2D.whiteTexture);
	}

	// 지금 던전 카메라가 보는 범위 — 어디를 보고 있는지 읽히게 얇은 윤곽선으로 표시한다.
	void DrawCameraOutline(Vector2 size)
	{
		Camera cam = Camera.main;
		GameSession s = GameSession.Instance;
		if (cam == null || s?.unitGenerate == null) return;
		int floor = CameraController.Instance.CurrentFloor;
		Vector3 offset = s.unitGenerate.GetFloorOffset(floor);
		float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
		Vector3 c = cam.transform.position;
		Vector2 min = MinimapMath.TileToPoint(new Vector2(c.x - halfW - offset.x, c.y + halfH - offset.y), size, _floorW, _floorH);
		Vector2 max = MinimapMath.TileToPoint(new Vector2(c.x + halfW - offset.x, c.y - halfH - offset.y), size, _floorW, _floorH);
		var r = new Rect(min.x, min.y, max.x - min.x, max.y - min.y);

		GUI.color = new Color(1f, 1f, 1f, 0.85f);
		const float t = 1f;
		GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
		GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
	}

	void FocusAt(Vector2 guiPoint)
	{
		GameSession s = GameSession.Instance;
		var cam = CameraController.Instance;
		if (s?.unitGenerate == null || cam == null) return;

		Vector2Int tile = MinimapMath.PointToTile(guiPoint - new Vector2(_mapRect.x, _mapRect.y), new Vector2(_mapRect.width, _mapRect.height), _floorW, _floorH);
		Vector3 offset = s.unitGenerate.GetFloorOffset(cam.CurrentFloor);
		cam.FocusOn(new Vector2(offset.x + tile.x + 0.5f, offset.y + tile.y + 0.5f)); // 안개 속 지점도 지정할 수 있다(카메라만 이동, 지도 기록은 늘지 않는다)
	}
}
