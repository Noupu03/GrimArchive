using System.Collections.Generic;
using UnityEngine;

// 인류 공용 지도 창(지도 설계명세서 v0.1 7·8장) — 인류 화면 안에서 열린다. 층 선택, 휠 확대·축소, 드래그 이동, 방·아이콘 클릭 정보창, 탐사 상태 보기를 제공한다.
// 이 창이 그리는 것은 HumanSharedMap(인류가 밖으로 전달받아 종합한 보고)뿐이다. 지도 클릭을 인류 이동·지시나 야전도감으로 연결하지 않고, 보고자·수치 가중치·관측 시각·웨이브별 변화 목록은 어디에도 표시하지 않는다(7-1장).
// 신규 보고가 들어와도 보고 있던 위치를 강제로 옮기지 않는다(7-표1 지도 드래그).
public sealed class HumanMapWindow
{
	const float MinZoom = 2f, MaxZoom = 28f, ClusterPixels = 30f, ClickSlop = 4f, HitRadius = 11f;
	const float PopupWidth = 236f;

	int _floor = -1;
	bool _viewInitialized;
	Vector2 _centerTile;
	float _zoom = 6f;
	bool _showExploration;           // 탐사 상태 보기 — 기본 꺼짐
	bool _dragging, _moved;
	Vector2 _downPoint;

	Texture2D _tex;
	Color32[] _pixels;
	int _texFloor = -1, _texRev = -1, _texW, _texH;
	bool _texExploration;

	// 선택 — 정보창은 선택 지점 가까이에 열린다. 빈 곳 클릭이나 Esc로 닫는다.
	enum SelectionKind { None, Room, Icon }
	SelectionKind _selKind;
	Vector2 _selPoint;
	int _selRoomId;
	HumanSharedMap.MapIcon _selIcon;

	GUIStyle _small, _smallBold;

	// 안내 문구 — 보고가 하나도 없을 때(연구를 보고보다 먼저 끝낸 경우 — 사례 13).
	public const string EmptyNotice = "아직 보고로 알려진 지도가 없습니다. 인류가 던전 밖으로 돌아와 보고하면 이곳에 기록됩니다.";

	public void ClosePopup() => _selKind = SelectionKind.None;
	public bool HasPopup => _selKind != SelectionKind.None;

	public void Draw(Rect area, GameSession s, HumanSharedMap shared)
	{
		EnsureStyles();
		List<int> floors = shared.GetReportedFloors();
		if (floors.Count == 0)
		{
			GUI.Label(new Rect(area.x + 16f, area.y + 16f, area.width - 32f, 60f), EmptyNotice, _small);
			return;
		}
		if (_floor < 0 || !floors.Contains(_floor)) { _floor = floors[0]; _viewInitialized = false; _selKind = SelectionKind.None; }

		// ── 상단 줄: 층 선택(보고된 층만 — 미도달 층의 번호·구조는 미리 노출하지 않는다) + 탐사 상태 보기 ──
		float x = area.x + 8f, y = area.y + 6f;
		foreach (int f in floors)
		{
			var r = new Rect(x, y, 72f, 26f);
			if (GUIMenuStyleUtil.DrawFlatButton(r, f == 0 ? "던전입구" : $"{f}층", f == _floor))
			{
				_floor = f; _viewInitialized = false; _selKind = SelectionKind.None;
			}
			x += 78f;
		}
		var toggle = new Rect(area.xMax - 160f, y, 152f, 26f);
		if (GUIMenuStyleUtil.DrawFlatButton(toggle, _showExploration ? "탐사 상태 보기 ON" : "탐사 상태 보기 OFF", _showExploration)) _showExploration = !_showExploration;

		var view = new Rect(area.x + 8f, area.y + 38f, area.width - 16f, area.height - 46f);
		Floor fl = s.cmap.map.floors[_floor];
		int fw = fl.config.width * fl.config.chunkSize, fh = fl.config.height * fl.config.chunkSize;

		if (!_viewInitialized) InitializeView(shared, _floor, fw, fh);
		RebuildTextureIfNeeded(s, shared, fw, fh);
		HandleInput(view, s, shared, fw, fh);

		if (Event.current.type == EventType.Repaint)
		{
			GUI.color = new Color(0.03f, 0.03f, 0.05f, 1f); // 보고되지 않은 곳은 안개
			GUI.DrawTexture(view, Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUI.BeginClip(view);
			DrawCanvas(new Rect(0f, 0f, view.width, view.height), s, shared, fw, fh);
			GUI.EndClip();
			if (_showExploration) DrawLegend(view);
		}
		DrawPopup(view, s, shared);
	}

	// ─────────────────────────── 좌표 환산 ───────────────────────────

	Vector2 TileToView(Vector2 tile, Rect canvas)
		=> new Vector2(canvas.center.x + (tile.x - _centerTile.x) * _zoom, canvas.center.y - (tile.y - _centerTile.y) * _zoom);

	Vector2 ViewToTile(Vector2 point, Rect canvas)
		=> new Vector2(_centerTile.x + (point.x - canvas.center.x) / _zoom, _centerTile.y - (point.y - canvas.center.y) / _zoom);

	// 층을 처음 열 때만 보고된 범위의 중심으로 맞춘다 — 이후 신규 보고가 와도 시점을 옮기지 않는다.
	void InitializeView(HumanSharedMap shared, int floor, int fw, int fh)
	{
		float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
		foreach (var kv in shared.Facts.Tiles)
		{
			if (kv.Key.z != floor || kv.Value.Terrain == 0) continue;
			minX = Mathf.Min(minX, kv.Key.x); maxX = Mathf.Max(maxX, kv.Key.x);
			minY = Mathf.Min(minY, kv.Key.y); maxY = Mathf.Max(maxY, kv.Key.y);
		}
		_centerTile = minX > maxX ? new Vector2(fw * 0.5f, fh * 0.5f) : new Vector2((minX + maxX + 1f) * 0.5f, (minY + maxY + 1f) * 0.5f);
		_viewInitialized = true;
	}

	// ─────────────────────────── 지도 이미지 ───────────────────────────

	void RebuildTextureIfNeeded(GameSession s, HumanSharedMap shared, int fw, int fh)
	{
		if (_tex != null && _texFloor == _floor && _texRev == shared.Revision && _texW == fw && _texH == fh && _texExploration == _showExploration) return;
		if (_tex == null || _texW != fw || _texH != fh)
		{
			if (_tex != null) Object.Destroy(_tex);
			_tex = new Texture2D(fw, fh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
			_pixels = new Color32[fw * fh];
		}
		int floor = _floor;
		HumanMapRender.BuildFloorPixels(shared, floor, fw, fh, t => s.cmap.GetRoomIdAt(floor, new Vector2Int(t.x, t.y)), _showExploration, _pixels);
		_tex.SetPixels32(_pixels);
		_tex.Apply(false);
		_texFloor = _floor; _texRev = shared.Revision; _texW = fw; _texH = fh; _texExploration = _showExploration;
	}

	// ─────────────────────────── 입력 ───────────────────────────

	void HandleInput(Rect view, GameSession s, HumanSharedMap shared, int fw, int fh)
	{
		Event e = Event.current;
		bool inside = view.Contains(e.mousePosition);
		var canvas = new Rect(0f, 0f, view.width, view.height);
		Vector2 local = e.mousePosition - new Vector2(view.x, view.y);

		if (e.type == EventType.ScrollWheel && inside)
		{
			Vector2 before = ViewToTile(local, canvas);
			_zoom = Mathf.Clamp(_zoom * (e.delta.y > 0f ? 0.88f : 1.14f), MinZoom, MaxZoom);
			Vector2 after = ViewToTile(local, canvas);
			_centerTile += before - after; // 커서 아래 타일이 움직이지 않게 한다
			e.Use();
		}
		else if (e.type == EventType.MouseDown && e.button == 0 && inside && !PopupContains(e.mousePosition))
		{
			_dragging = true; _moved = false; _downPoint = e.mousePosition;
			e.Use();
		}
		else if (e.type == EventType.MouseDrag && _dragging)
		{
			Vector2 d = e.mousePosition - _downPoint;
			if (d.magnitude > ClickSlop) _moved = true;
			if (_moved) { _centerTile += new Vector2(-e.delta.x / _zoom, e.delta.y / _zoom); }
			e.Use();
		}
		else if (e.type == EventType.MouseUp && e.button == 0 && _dragging)
		{
			_dragging = false;
			if (!_moved) SelectAt(local, canvas, s, shared);
			e.Use();
		}
		else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && HasPopup)
		{
			ClosePopup(); // 열린 정보창을 닫는다
			e.Use();
		}
	}

	bool PopupContains(Vector2 guiPoint) => HasPopup && _lastPopupRect.Contains(guiPoint);
	Rect _lastPopupRect;

	void SelectAt(Vector2 local, Rect canvas, GameSession s, HumanSharedMap shared)
	{
		// 아이콘 우선 — 가장 가까운 기록 하나(묶음은 한 건씩 보기 위해 확대가 필요하다).
		float best = HitRadius;
		bool found = false;
		HumanSharedMap.MapIcon bestIcon = default;
		foreach (var icon in shared.GetIcons(_floor))
		{
			float dist = Vector2.Distance(TileToView(new Vector2(icon.Tile.x + 0.5f, icon.Tile.y + 0.5f), canvas), local);
			if (dist < best) { best = dist; bestIcon = icon; found = true; }
		}
		if (found)
		{
			_selKind = SelectionKind.Icon; _selIcon = bestIcon; _selPoint = local + new Vector2(0f, 0f);
			return;
		}

		// 방 — 보고된 타일을 눌렀을 때만 그 방의 허용된 정보를 연다.
		Vector2 tile = ViewToTile(local, canvas);
		var tp = new Vector3Int(Mathf.FloorToInt(tile.x), Mathf.FloorToInt(tile.y), _floor);
		if (shared.Facts.TryGetTile(tp, out TileFactRecord rec) && rec.Terrain != 0)
		{
			int room = s.cmap.GetRoomIdAt(_floor, new Vector2Int(tp.x, tp.y));
			if (room >= 0) { _selKind = SelectionKind.Room; _selRoomId = room; _selPoint = local; return; }
		}
		ClosePopup(); // 빈 곳을 누르면 닫는다
	}

	// ─────────────────────────── 그리기 ───────────────────────────

	void DrawCanvas(Rect canvas, GameSession s, HumanSharedMap shared, int fw, int fh)
	{
		// 지도 이미지
		Vector2 topLeft = TileToView(new Vector2(0f, fh), canvas);
		GUI.color = Color.white;
		GUI.DrawTexture(new Rect(topLeft.x, topLeft.y, fw * _zoom, fh * _zoom), _tex, ScaleMode.StretchToFill);

		// 문 — 위치와 확인된 연결. 문 너머가 미확인이면 짧은 선 끝에 물음표.
		foreach (var door in shared.GetDoors(_floor, t => s.cmap.GetRoomIdAt(_floor, new Vector2Int(t.x, t.y))))
			DrawDoor(door, canvas);

		// 후퇴·휴식 가능한 인류 거점 깃발(앞방·뒷방 모두)
		foreach (int roomId in shared.GetBaseRooms(_floor))
			DrawBaseFlag(roomId, s, canvas);

		// 확인된 계단 연결
		foreach (var stair in shared.GetStairs(_floor))
			DrawShape(MapIconTextures.Diamond, new Color(0.4f, 0.9f, 1f, 1f), TileToView(new Vector2(stair.Tile.x + 0.5f, stair.Tile.y + 0.5f), canvas), 12f);

		// 던전 측 대상 아이콘 — 작은 배율은 공통 분류, 확대하면 식별된 종류까지. 묶음의 수는 기록 건수.
		bool specific = HumanMapRender.ShowsSpecificKinds(_zoom);
		float cellTiles = specific ? 0f : ClusterPixels / _zoom;
		foreach (var cluster in HumanMapRender.Cluster(shared.GetIcons(_floor), cellTiles))
		{
			Vector2 p = TileToView(cluster.Center, canvas);
			if (!canvas.Contains(p)) continue;
			DrawShape(MapIconTextures.ShapeOf(cluster.Category), MapIconTextures.ColorOf(cluster.Category), p, cluster.Count > 1 ? 15f : 12f);
			if (cluster.Count > 1) GUI.Label(new Rect(p.x + 7f, p.y - 9f, 36f, 18f), cluster.Count.ToString(), _smallBold);
			else if (specific && !string.IsNullOrEmpty(cluster.TypeName) && _zoom >= 10f) GUI.Label(new Rect(p.x - 40f, p.y + 7f, 80f, 16f), cluster.TypeName, _small);
		}
		GUI.color = Color.white;
	}

	void DrawShape(Texture2D shape, Color color, Vector2 center, float size)
	{
		GUI.color = color;
		GUI.DrawTexture(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), shape);
		GUI.color = Color.white;
	}

	void DrawDoor(HumanSharedMap.DoorView door, Rect canvas)
	{
		if (door.Tiles == null || door.Tiles.Count == 0) return;
		int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
		foreach (Vector3Int t in door.Tiles) { minX = Mathf.Min(minX, t.x); maxX = Mathf.Max(maxX, t.x); minY = Mathf.Min(minY, t.y); maxY = Mathf.Max(maxY, t.y); }
		Vector2 a = TileToView(new Vector2(minX, maxY + 1f), canvas);
		Vector2 b = TileToView(new Vector2(maxX + 1f, minY), canvas);
		GUI.color = new Color(0.98f, 0.86f, 0.4f, 1f);
		GUI.DrawTexture(new Rect(a.x, a.y, Mathf.Max(3f, b.x - a.x), Mathf.Max(3f, b.y - a.y)), Texture2D.whiteTexture);

		if (!door.ConnectionKnown && door.UnknownDirection != Vector2Int.zero)
		{
			Vector2 c = TileToView(new Vector2((minX + maxX + 1f) * 0.5f, (minY + maxY + 1f) * 0.5f), canvas);
			Vector2 dir = new Vector2(door.UnknownDirection.x, -door.UnknownDirection.y); // 맵 y는 위가 +, 화면 y는 아래가 +
			float len = Mathf.Max(10f, _zoom * 1.8f);
			Vector2 end = c + dir * len;
			var rect = dir.x != 0f
				? new Rect(Mathf.Min(c.x, end.x), c.y - 1f, Mathf.Abs(end.x - c.x), 2f)
				: new Rect(c.x - 1f, Mathf.Min(c.y, end.y), 2f, Mathf.Abs(end.y - c.y));
			GUI.DrawTexture(rect, Texture2D.whiteTexture);
			GUI.color = Color.white;
			GUI.Label(new Rect(end.x - 5f, end.y - 11f + (dir.y > 0f ? 8f : 0f), 14f, 18f), "?", _smallBold);
		}
		GUI.color = Color.white;
	}

	void DrawBaseFlag(int roomId, GameSession s, Rect canvas)
	{
		Room room = FindRoom(s, _floor, roomId);
		if (room == null) return;
		Vector2 p = TileToView(room.Bounds.center, canvas);
		GUI.color = new Color(0.85f, 0.85f, 0.9f, 1f);
		GUI.DrawTexture(new Rect(p.x - 1f, p.y - 16f, 2f, 18f), Texture2D.whiteTexture); // 깃대
		GUI.color = HumanMapRender.OwnerHuman;
		GUI.DrawTexture(new Rect(p.x + 1f, p.y - 17f, 12f, 9f), MapIconTextures.Triangle); // 깃발
		GUI.color = Color.white;
	}

	static Room FindRoom(GameSession s, int floor, int roomId)
	{
		foreach (Room r in s.allRooms) if (r != null && r.Floor == floor && r.RoomId == roomId) return r;
		return null;
	}

	void DrawLegend(Rect view)
	{
		var r = new Rect(view.x + 8f, view.yMax - 44f, 300f, 38f);
		GUIMenuStyleUtil.DrawPanelBox(r, GUIMenuStyleUtil.PanelKind.Inset);
		GUI.color = new Color(HumanMapRender.SafeColor.r / 255f, HumanMapRender.SafeColor.g / 255f, HumanMapRender.SafeColor.b / 255f, 1f);
		GUI.DrawTexture(new Rect(r.x + 8f, r.y + 6f, 12f, 12f), Texture2D.whiteTexture);
		GUI.color = new Color(HumanMapRender.TerrainOnlyColor.r / 255f, HumanMapRender.TerrainOnlyColor.g / 255f, HumanMapRender.TerrainOnlyColor.b / 255f, 1f);
		GUI.DrawTexture(new Rect(r.x + 8f, r.y + 22f, 12f, 12f), Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUI.Label(new Rect(r.x + 26f, r.y + 3f, 270f, 18f), "안전까지 확인한 타일", _small);
		GUI.Label(new Rect(r.x + 26f, r.y + 19f, 270f, 18f), "지형만 본 타일", _small);
	}

	// ─────────────────────────── 정보창 ───────────────────────────

	void DrawPopup(Rect view, GameSession s, HumanSharedMap shared)
	{
		_lastPopupRect = default;
		if (_selKind == SelectionKind.None) return;

		var lines = new List<string>();
		if (_selKind == SelectionKind.Room)
		{
			bool ownerKnown = shared.TryGetRoomOwner(_floor, _selRoomId, out FactionType owner);
			bool baseKnown = shared.TryGetBaseStage(_floor, _selRoomId, out BaseStage stage);
			lines.Add("방");
			lines.Add("소속: " + HumanMapRender.OwnerLabel(ownerKnown, owner));
			lines.Add("거점: " + HumanMapRender.BaseLabel(baseKnown, stage));
		}
		else
		{
			string name = string.IsNullOrEmpty(_selIcon.TypeName) ? HumanMapRender.CategoryLabel(_selIcon.Category) : _selIcon.TypeName;
			lines.Add(name);
			lines.Add("분류: " + HumanMapRender.CategoryLabel(_selIcon.Category));
			lines.Add("마지막으로 알려진 상태: " + (_selIcon.State == MapObjectState.Disarmed ? "해제됨" : "있음"));
		}

		float height = 22f + lines.Count * 18f; // Thin 프레임(8×2) + 여백
		var rect = new Rect(view.x + _selPoint.x + 12f, view.y + _selPoint.y + 12f, PopupWidth, height);
		rect.x = Mathf.Clamp(rect.x, view.x + 4f, view.xMax - PopupWidth - 4f);
		rect.y = Mathf.Clamp(rect.y, view.y + 4f, view.yMax - height - 4f);
		_lastPopupRect = rect;

		GUIMenuStyleUtil.DrawPanelBox(rect, GUIMenuStyleUtil.PanelKind.Thin);
		for (int i = 0; i < lines.Count; i++)
			GUI.Label(new Rect(rect.x + 12f, rect.y + 11f + i * 18f, rect.width - 24f, 18f), lines[i], i == 0 ? _smallBold : _small);
	}

	void EnsureStyles()
	{
		if (_small != null) return;
		_small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperLeft, wordWrap = true };
		_small.normal.textColor = Color.white;
		GUIMenuStyleUtil.LockStateColors(_small);
		_smallBold = new GUIStyle(_small) { fontStyle = FontStyle.Bold, wordWrap = false };
		LevelUpFontTheme.Apply(_smallBold, true);
		GUIMenuStyleUtil.LockStateColors(_smallBold);
	}
}
