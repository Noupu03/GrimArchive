using System.Collections.Generic;
using System.Text;
using UnityEngine;

// 연구 창(연구 명세 v0.2 §3) — 하단 바의 [연구] 버튼 또는 연구시설 정보 패널의 [연구 열기]로 연다(후자는 그 시설을 선택한 채로 열린다). 네 분류 탭 + 공통/현재 층 문명 구분 + 가로 트리 + 시설 대기열.
// 정찰 연구(침공군 정찰 해석)를 마치면 1행에 [인류 화면] 탭이 생긴다 — 인류 화면(지도·출정 정보·방해)은 독립 화면이 아니라 이 창 안에서 보인다(HumanScreenUI가 내용을 그린다).
// 다른 UI와 겹치지 않게 좌측 층 패널·우상단 자원 패널·상단 웨이브 게이지·하단 바를 비운 가운데 구역에 앉고, 배경은 불투명하며, 다른 OnGUI 패널보다 위에서 마우스 입력을 먼저 받는다.
// 창을 열어도 게임 시간·배속·일시정지는 그대로고(Time.timeScale을 건드리지 않는다), 완료 팝업·강제 화면 전환은 없다. 새 프리팹 없이 OnGUI로 그린다.
// 미공개 연구는 카드를 그리지 않는다 — 이름·효과·선행 연결로도 미발견 연구가 드러나지 않는다(§2-1·§3-1-표1).
[DefaultExecutionOrder(500)]
public sealed class ResearchWindow : MonoBehaviour
{
	public static ResearchWindow Instance { get; private set; }
	public static bool IsOpen => Instance != null && Instance._open;

	const float CardW = 196f, CardH = 70f, GapX = 54f, GapY = 14f, Pad = 12f;

	enum View { Research, Human }

	bool _open;
	View _view = View.Research;
	readonly HumanScreenUI _human = new HumanScreenUI();
	BuildingData _facility;
	ResearchCategory _category = ResearchCategory.Unit;
	bool _civView;
	Vector2 _treeScroll, _queueScroll;
	string _moveSourceId;
	Rect _panel;
	readonly HashSet<string> _visibleIds = new HashSet<string>(); // 실제 화면에 보인 항목 — 창을 닫을 때 새 점을 지운다(스크롤 밖 항목의 점은 유지)
	readonly Dictionary<int, int> _numberById = new Dictionary<int, int>(); // 시설 ID → 표시 번호 — OnGUI마다 한 번만 만든다(카드마다 목록을 새로 만들어 정렬하지 않게)
	GUIStyle _title, _cardName, _cardSub, _body;

	int FacilityNumberOf(int facilityId) => _numberById.TryGetValue(facilityId, out int n) ? n : facilityId;

	void Awake() { Instance = this; }
	void OnDestroy() { if (Instance == this) Instance = null; }

	// 하단 바 [연구] 버튼 — 열려 있으면 닫고, 닫혀 있으면 연다. 연구시설도 없고 인류 화면도 아직 못 쓰면 안내만 띄운다.
	// 연구시설이 없어도 인류 화면이 해금돼 있으면 그쪽으로 열린다(연구시설이 부서져도 지도를 볼 수 있게).
	public static void Toggle()
	{
		if (Instance == null) return;
		if (Instance._open) { Instance.CloseWindow(); return; }

		List<BuildingData> facilities = BuildingManager.Instance != null ? BuildingManager.Instance.GetResearchFacilities() : null;
		bool hasFacility = facilities != null && facilities.Count > 0;
		bool humanOk = HumanScreenUI.IsAvailable;
		if (!hasFacility && !humanOk)
		{
			NoticeCenter.Instance?.PushMomentary("연구시설이 없습니다. 연구시설을 먼저 건설해야 연구 창을 열 수 있습니다.", NoticeCenter.WarningColor);
			return;
		}
		if (hasFacility && (Instance._facility == null || !facilities.Contains(Instance._facility))) Instance._facility = facilities[0]; // 처음 열 때는 카메라를 옮기지 않는다
		Instance._moveSourceId = null;
		// 보던 화면을 이어 연다 — 쓸 수 없는 쪽이면 다른 쪽으로 열린다.
		if (Instance._view == View.Human && !humanOk) Instance._view = View.Research;
		if (Instance._view == View.Research && !hasFacility) Instance._view = View.Human;
		if (Instance._view == View.Human) Instance._human.EnsureValidTab();
		ResourceManager rm = ResourceManager.Instance;
		rm?.ResearchLedger.RefreshReveals(rm.ResearchWorld);
		Instance._open = true;
	}

	// 연구시설 정보 패널의 [연구 열기] — 그 시설을 선택한 채 연구 화면을 연다(카메라는 이미 그 시설을 보고 있어 옮기지 않는다).
	// 이 시설을 이미 보여 주는 중이면 닫는다. 다른 시설을 보던 중이거나 인류 화면이면 그 시설의 연구 화면으로 바꿔 보여 준다.
	public static void ToggleFor(BuildingData facility)
	{
		if (Instance == null || facility == null) return;
		if (Instance._open && Instance._view == View.Research && Instance._facility == facility) { Instance.CloseWindow(); return; }
		Instance._facility = facility;
		Instance._moveSourceId = null;
		Instance._view = View.Research;
		if (Instance._open) return;
		ResourceManager rm = ResourceManager.Instance;
		rm?.ResearchLedger.RefreshReveals(rm.ResearchWorld);
		Instance._open = true;
	}

	// 현재 이 시설의 연구 화면이 열려 있는가 — 패널 버튼의 선택 표시용.
	public static bool IsShowing(BuildingData facility)
		=> Instance != null && Instance._open && Instance._view == View.Research && Instance._facility == facility;

	// 다른 UI와 겹치지 않는 가운데 구역 —좌측 층 패널·우상단 자원 패널·상단 웨이브 게이지·하단 바 사이. 화면이 아주 작으면 최소 크기를 지키는 대신 일부 겹친다.
	public static Rect ComputePanelRect()
	{
		float left = BottomMenuBar.FloorPanelRightEdge + 8f;
		float right = Screen.width - StatusInfoPanel.RightReservedWidth;
		float top = (WaveGaugePanel.Instance != null ? WaveGaugePanel.Instance.GetReservedTopHeight() : 60f) + 6f;
		float bottom = Screen.height - BottomMenuBar.BottomBarReservedHeight - 8f;
		return new Rect(left, top, Mathf.Max(640f, right - left), Mathf.Max(300f, bottom - top));
	}

	public static bool IsMouseOverWindow() => IsOpen && GUIMouseUtil.IsMouseOverRect(Instance._panel);

	public void CloseWindow()
	{
		if (!_open) return;
		ResourceManager.Instance?.ResearchLedger.MarkSeen(_visibleIds);
		_visibleIds.Clear();
		_moveSourceId = null;
		_human.Reset();
		_open = false;
	}

	void OnGUI()
	{
		LevelUpFontTheme.ApplyImGuiSkin();
		if (!_open) return;
		GUI.depth = -500; // 다른 OnGUI 패널보다 위에 그리고 마우스 입력도 먼저 받는다(알림 -600·자원 조절 창 -1000은 이 창 위에 뜬다)
		ResourceManager rm = ResourceManager.Instance;
		BuildingManager bm = BuildingManager.Instance;
		if (rm == null || bm == null) { CloseWindow(); return; }

		Event e = Event.current;
		// 인류 화면의 지도 정보창이 열려 있으면 Esc는 그 정보창만 닫는다(지도가 이 키를 받는다).
		if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && !(_view == View.Human && _human.HasPopup)) { CloseWindow(); e.Use(); return; }
		EnsureStyles();

		GlobalResearchLedger ledger = rm.ResearchLedger;
		IResearchWorld world = rm.ResearchWorld;
		List<BuildingData> facilities = bm.GetResearchFacilities();
		bool hasFacility = facilities.Count > 0;
		bool humanOk = HumanScreenUI.IsAvailable;
		if (!hasFacility && !humanOk) { CloseWindow(); return; }
		if (_view == View.Human && !humanOk) _view = View.Research;
		if (_view == View.Research && !hasFacility) { _view = View.Human; _human.EnsureValidTab(); }
		if (hasFacility && (_facility == null || !facilities.Contains(_facility))) SelectFacility(facilities[0]);
		_numberById.Clear();
		for (int i = 0; i < facilities.Count; i++) _numberById[facilities[i].FacilityId] = i + 1; // 목록은 시설 ID 순이라 순번이 곧 표시 번호(BuildingManager.GetResearchFacilityNumber와 같은 값)

		_panel = ComputePanelRect();
		// 불투명 바탕 — 반투명 패널 박스만 쓰면 뒤의 월드·다른 UI가 비쳐 글자와 섞여 보인다.
		GUI.color = new Color(0.05f, 0.05f, 0.07f, 1f);
		GUI.DrawTexture(_panel, Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUIMenuStyleUtil.DrawButtonBorder(_panel);

		// 1행: [연구]·[인류 화면] 탭 · (연구 화면이면) 시설 선택 · 닫기 — 시설을 전환하면 층·카메라와 다음에 예약할 시설이 함께 바뀐다(§3-1).
		float x = _panel.x + 12f, y = _panel.y + 8f;
		if (humanOk)
		{
			if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y, 84f, 28f), "연구", _view == View.Research, hasFacility)) _view = View.Research;
			x += 88f;
			if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y, 108f, 28f), "인류 화면", _view == View.Human) && _view != View.Human) { _view = View.Human; _human.EnsureValidTab(); }
			x += 124f;
		}
		else
		{
			GUI.Label(new Rect(x, y, 70f, 28f), "연구", _title);
			x += 76f;
		}
		if (_view == View.Research)
		{
			// 시설이 많거나 창이 좁으면 버튼 폭을 줄여 닫기 버튼 앞에서 끝낸다(글자는 …로 잘린다).
			float facilityBtnW = Mathf.Clamp((_panel.xMax - 108f - x) / facilities.Count - 4f, 70f, 128f);
			foreach (BuildingData f in facilities)
			{
				string label = $"연구시설 {FacilityNumberOf(f.FacilityId)} · {f.Position.z}층";
				if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y, facilityBtnW, 28f), label, f == _facility)) SelectFacility(f);
				x += facilityBtnW + 4f;
			}
		}
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(_panel.xMax - 92f, y, 80f, 28f), "닫기", false)) { CloseWindow(); return; }

		// 2행: (연구) 네 분류 + 공통/문명 / (인류 화면) 지도·출정 정보·방해
		float y2 = _panel.y + 44f;
		float bodyY = y2 + 38f;
		float bodyH = _panel.yMax - bodyY - 8f;
		if (_view == View.Human)
		{
			_human.DrawTabs(_panel.x + 12f, y2);
			_human.DrawBody(new Rect(_panel.x + 8f, bodyY, _panel.width - 16f, bodyH));
		}
		else
		{
			string civ = world.CivilizationOfFloor(_facility.Position.z);
			if (civ == null) _civView = false;
			x = _panel.x + 12f;
			string[] categoryNames = { "유닛", "건물·함정", "운영·경제", "인류 진영" };
			for (int i = 0; i < categoryNames.Length; i++)
			{
				if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y2, 108f, 28f), categoryNames[i], _category == (ResearchCategory)i)) { _category = (ResearchCategory)i; _treeScroll = Vector2.zero; }
				x += 112f;
			}
			x += 20f;
			if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y2, 90f, 28f), "공통", !_civView)) { _civView = false; _treeScroll = Vector2.zero; }
			x += 94f;
			if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y2, 190f, 28f), $"문명: {FloorCivilizationTable.DisplayName(civ)}", _civView, civ != null)) { _civView = true; _treeScroll = Vector2.zero; }

			var treeRect = new Rect(_panel.x + 8f, bodyY, _panel.width * 0.68f - 12f, bodyH);
			var queueRect = new Rect(treeRect.xMax + 8f, bodyY, _panel.xMax - treeRect.xMax - 16f, bodyH);
			DrawTree(treeRect, rm, bm, ledger, world, civ);
			DrawQueues(queueRect, rm, bm, ledger, world, facilities);
		}

		// 창 위의 마우스 입력은 여기서 끝낸다 — 창 밑에 깔린 패널·층 버튼이 같은 클릭을 받지 않게.
		if ((e.isMouse || e.type == EventType.ScrollWheel) && _panel.Contains(e.mousePosition)) e.Use();
	}

	void SelectFacility(BuildingData f)
	{
		if (f == null) return;
		bool changed = _facility != f;
		_facility = f;
		_moveSourceId = null;
		if (!changed) return;
		CameraController cam = CameraController.Instance;
		GameSession s = GameSession.Instance;
		if (cam == null) return;
		cam.GoToFloor(f.Position.z);
		if (s?.unitGenerate != null)
		{
			Vector3 offset = s.unitGenerate.GetFloorOffset(f.Position.z);
			cam.FocusOn(new Vector2(offset.x + f.Position.x + f.Footprint.x * 0.5f, offset.y + f.Position.y + f.Footprint.y * 0.5f));
		}
	}

	// ── 트리 ──

	void DrawTree(Rect treeRect, ResourceManager rm, BuildingManager bm, GlobalResearchLedger ledger, IResearchWorld world, string civ)
	{
		var visible = new List<ResearchDefinition>();
		var byId = new Dictionary<string, ResearchDefinition>();
		foreach (ResearchDefinition d in ledger.Catalog.Values)
		{
			if (d.Category != _category) continue;
			bool isCiv = d.Scope == ResearchScope.Civilization;
			if (isCiv != _civView) continue;
			if (isCiv && d.CivilizationId != civ) continue;
			if (!ledger.IsRevealed(d, world)) continue; // 미공개는 그리지 않는다
			visible.Add(d);
			byId[d.ResearchId] = d;
		}

		GUI.color = new Color(0f, 0f, 0f, 0.35f);
		GUI.DrawTexture(treeRect, Texture2D.whiteTexture);
		GUI.color = Color.white;

		if (visible.Count == 0)
		{
			GUI.Label(new Rect(treeRect.x + 16f, treeRect.y + 16f, treeRect.width - 32f, 60f), _civView ? "이 문명의 공개된 연구가 아직 없습니다." : "공개된 연구가 아직 없습니다. 몬스터·시설 종류를 획득하면 관련 연구가 나타납니다.", _body);
			return;
		}

		Dictionary<string, (int col, int row)> layout = ResearchTreeLayout.Compute(visible);
		int maxCol = 0, maxRow = 0;
		foreach (var kv in layout) { maxCol = Mathf.Max(maxCol, kv.Value.col); maxRow = Mathf.Max(maxRow, kv.Value.row); }
		var content = new Rect(0f, 0f, Pad * 2f + (maxCol + 1) * (CardW + GapX), Pad * 2f + (maxRow + 1) * (CardH + GapY));

		Event e = Event.current;
		_treeScroll = GUI.BeginScrollView(treeRect, _treeScroll, content);
		var view = new Rect(_treeScroll.x, _treeScroll.y, treeRect.width, treeRect.height);

		// 선행 관계 선 — 공개된 선행끼리만 잇는다.
		foreach (ResearchDefinition d in visible)
		{
			Rect to = CardRect(layout[d.ResearchId]);
			foreach (string pre in ResearchTreeLayout.VisiblePrerequisites(d, byId))
			{
				Rect from = CardRect(layout[pre]);
				Color c = ledger.IsCompleted(pre) ? new Color(0.45f, 0.85f, 0.5f, 0.9f) : new Color(0.7f, 0.7f, 0.7f, 0.7f);
				PlacementGui.Line(new Vector2(from.xMax, from.center.y), new Vector2(to.xMin, to.center.y), c, 2f);
			}
		}

		ResearchCardInfo hoverInfo = null;
		foreach (ResearchDefinition d in visible)
		{
			Rect r = CardRect(layout[d.ResearchId]);
			ResearchCardInfo info = ResearchViewModel.Describe(d, ledger, world, _facility.Position.z, FacilityNumberOf, bm.GetResearchWaitReason);
			DrawCard(r, info);
			if (r.Overlaps(view)) _visibleIds.Add(d.ResearchId);
			if (view.Contains(e.mousePosition) && r.Contains(e.mousePosition)) hoverInfo = info;
			if (info.Kind == ResearchCardKind.Available && GUI.Button(r, GUIContent.none, GUIStyle.none)) TryReserve(d, rm);
		}
		GUI.EndScrollView();

		if (hoverInfo != null && treeRect.Contains(e.mousePosition)) DrawTooltip(hoverInfo, ledger, e.mousePosition);
	}

	static Rect CardRect((int col, int row) cell)
		=> new Rect(Pad + cell.col * (CardW + GapX), Pad + cell.row * (CardH + GapY), CardW, CardH);

	void DrawCard(Rect r, ResearchCardInfo info)
	{
		Color fill, border = Color.white;
		switch (info.Kind)
		{
			case ResearchCardKind.Completed: fill = new Color(0.16f, 0.4f, 0.22f, 0.95f); break;
			case ResearchCardKind.InProgress: fill = new Color(0.08f, 0.32f, 0.6f, 0.95f); border = GUIMenuStyleUtil.ActiveBorderColor; break;
			case ResearchCardKind.Waiting: fill = new Color(0.5f, 0.38f, 0.1f, 0.95f); break;
			case ResearchCardKind.Reserved: fill = new Color(0.14f, 0.26f, 0.45f, 0.95f); break;
			case ResearchCardKind.Available: fill = new Color(0.22f, 0.22f, 0.28f, 0.95f); border = GUIMenuStyleUtil.ActiveBorderColor; break;
			default: fill = new Color(0.12f, 0.12f, 0.14f, 0.9f); border = new Color(0.5f, 0.5f, 0.5f, 1f); break;
		}
		GUI.color = fill;
		GUI.DrawTexture(r, Texture2D.whiteTexture);
		GUI.color = Color.white;
		GUIMenuStyleUtil.DrawButtonBorder(r, border);

		GUIMenuStyleUtil.DrawClippedLabel(new Rect(r.x + 6f, r.y + 4f, r.width - 28f, 22f), info.Def.DisplayName, _cardName);
		GUIMenuStyleUtil.DrawClippedLabel(new Rect(r.x + 6f, r.y + 28f, r.width - 12f, 20f), SubText(info), _cardSub);

		bool showGauge = info.Kind == ResearchCardKind.InProgress || info.Kind == ResearchCardKind.Waiting || info.Kind == ResearchCardKind.Completed
			|| (info.Kind == ResearchCardKind.Reserved && info.Progress01 > 0.0) || info.HasPreservedPayment;
		if (showGauge)
		{
			var bar = new Rect(r.x + 6f, r.yMax - 12f, r.width - 12f, 6f);
			GUI.color = new Color(0f, 0f, 0f, 0.6f);
			GUI.DrawTexture(bar, Texture2D.whiteTexture);
			GUI.color = new Color(0.55f, 0.9f, 1f, 1f);
			GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01((float)info.Progress01), bar.height), Texture2D.whiteTexture);
			GUI.color = Color.white;
		}
		if (info.IsNew)
		{
			GUI.color = new Color(1f, 0.85f, 0.2f, 1f);
			GUI.DrawTexture(new Rect(r.xMax - 16f, r.y + 7f, 9f, 9f), Texture2D.whiteTexture);
			GUI.color = Color.white;
		}
	}

	static string SubText(ResearchCardInfo i)
	{
		switch (i.Kind)
		{
			case ResearchCardKind.Available: return i.HasPreservedPayment ? "재개 가능(지불 보존)" : $"예약 가능 · 생명 {i.Def.BaseLifeEnergyCost:0} 영혼 {i.Def.BaseSoulShardCost:0}";
			case ResearchCardKind.PrerequisiteLocked: return "선행 연구 필요";
			case ResearchCardKind.ExclusiveLocked: return "반대 특화 선택됨";
			case ResearchCardKind.FloorLocked: return "이 층에서는 예약 불가";
			case ResearchCardKind.Undefined: return "미정";
			case ResearchCardKind.Reserved: return $"연구시설 {i.FacilityNumber} · 대기 {i.QueueOrder}";
			case ResearchCardKind.InProgress: return $"연구시설 {i.FacilityNumber} · 연구 진행중 {i.Progress01 * 100.0:0}%";
			case ResearchCardKind.Waiting: return $"연구시설 {i.FacilityNumber} · 대기: {i.WaitReason}";
			case ResearchCardKind.Completed: return "완료 · " + ChangedText(i.Def);
			default: return string.Empty;
		}
	}

	// 완료한 카드의 '바뀐 점' 한 줄.
	static string ChangedText(ResearchDefinition def)
	{
		foreach (ResearchEffect e in ResearchEffectBook.EffectsOf(def))
			if (!string.IsNullOrEmpty(e.Description)) return e.Description;
		return def.Description ?? string.Empty;
	}

	void TryReserve(ResearchDefinition def, ResourceManager rm)
	{
		if (_facility == null || _facility.ResearchQueue == null) return;
		if (!_facility.CanTakeReservations)
		{
			NoticeCenter.Instance?.PushMomentary("이 시설은 지금 연구를 예약할 수 없습니다(실제 수리·강화 작업 중이거나 파괴됨).", NoticeCenter.WarningColor);
			return;
		}
		var ctx = new ResearchEnqueueContext { World = rm.ResearchWorld, FacilityFloor = _facility.Position.z };
		ResearchEnqueueBlock block = _facility.ResearchQueue.TryEnqueue(def, ctx, rm.Accounts, 1.0, out string msg);
		if (block != ResearchEnqueueBlock.None && !string.IsNullOrEmpty(msg)) NoticeCenter.Instance?.PushMomentary(msg, NoticeCenter.WarningColor);
	}

	void DrawTooltip(ResearchCardInfo info, GlobalResearchLedger ledger, Vector2 mouse)
	{
		ResearchDefinition d = info.Def;
		var sb = new StringBuilder();
		sb.Append(d.DisplayName);
		if (d.Scope == ResearchScope.Civilization) sb.Append("  [").Append(FloorCivilizationTable.DisplayName(d.CivilizationId)).Append(']');
		if (!string.IsNullOrEmpty(d.Description)) sb.Append('\n').Append(d.Description);
		foreach (ResearchEffect e in ResearchEffectBook.EffectsOf(d))
			if (!string.IsNullOrEmpty(e.Description)) sb.Append("\n효과: ").Append(e.Description).Append(string.IsNullOrEmpty(e.UsedAt) ? "" : $" ({e.UsedAt})");
		sb.Append(info.HasPreservedPayment ? "\n비용: 재개 무료(지불·진척 보존)" : $"\n비용: 생명 {d.BaseLifeEnergyCost:0} · 영혼 {d.BaseSoulShardCost:0}");
		sb.Append($"\n필요 작업량: {d.RequiredWorkSeconds:0.#}초");
		var pre = ResearchRules.DescribePrerequisites(d, ledger);
		foreach (var (text, met) in pre) sb.Append("\n선행: ").Append(text).Append(met ? " ✓" : " ✗");
		sb.Append("\n실행 층: ").Append(d.AllowedFloors != null && d.AllowedFloors.Count > 0 ? string.Join(", ", d.AllowedFloors) + "층" : (d.Scope == ResearchScope.Civilization ? "해당 문명의 층" : "모든 층"));
		if (d.ExclusiveWithIds != null)
			foreach (string opp in d.ExclusiveWithIds) sb.Append("\n반대 특화: ").Append(ledger.NameOf(opp));
		if (!string.IsNullOrEmpty(info.Message)) sb.Append('\n').Append(info.Message);

		string text2 = sb.ToString();
		float w = 360f;
		float h = _body.CalcHeight(new GUIContent(text2), w - 16f) + 12f;
		var rect = new Rect(Mathf.Min(mouse.x + 16f, Screen.width - w - 8f), Mathf.Min(mouse.y + 16f, Screen.height - h - 8f), w, h);
		GUIMenuStyleUtil.DrawPanelBox(rect);
		GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, rect.height - 8f), text2, _body);
	}

	// ── 시설 대기열 ──

	void DrawQueues(Rect rect, ResourceManager rm, BuildingManager bm, GlobalResearchLedger ledger, IResearchWorld world, List<BuildingData> facilities)
	{
		GUI.color = new Color(0f, 0f, 0f, 0.35f);
		GUI.DrawTexture(rect, Texture2D.whiteTexture);
		GUI.color = Color.white;

		const float RowH = 46f;
		int rows = 3;
		foreach (BuildingData f in facilities) rows += 1 + (f.ResearchQueue?.Entries.Count ?? 0) * 2 + 1;
		var content = new Rect(0f, 0f, rect.width - 18f, rows * RowH);
		_queueScroll = GUI.BeginScrollView(rect, _queueScroll, content);

		float y = 4f;
		float w = content.width;
		BuildingData selected = _facility;
		// 선택한 시설을 맨 위에, 나머지는 아래에 — 예약만 보이는 다른 시설은 점령 구역일 수 있어 상태 줄을 숨긴다(§5-1).
		var order = new List<BuildingData> { selected };
		foreach (BuildingData f in facilities) if (f != selected) order.Add(f);

		foreach (BuildingData f in order)
		{
			bool isSelected = f == selected;
			bool canSee = CanSeeFacilityState(f);
			int number = FacilityNumberOf(f.FacilityId);
			GUI.Label(new Rect(6f, y, w - 12f, 22f), isSelected ? $"▶ 연구시설 {number} · {f.Position.z}층 (선택)" : $"연구시설 {number} · {f.Position.z}층", _cardName);
			y += 22f;
			if (isSelected || canSee)
			{
				string waitReason = canSee ? bm.GetResearchWaitReason(f.ResearchQueue) : null;
				string state = canSee ? (string.IsNullOrEmpty(waitReason) ? "가동 가능" : "대기: " + waitReason) : "현재 상태를 볼 수 없습니다";
				GUI.Label(new Rect(6f, y, w - 12f, 20f), canSee ? $"{state} · 체력 {(f.MaxHp > 0f ? f.CurrentHp / f.MaxHp * 100f : 0f):0}%" : state, _cardSub);
			}
			else GUI.Label(new Rect(6f, y, w - 12f, 20f), "현재 상태를 볼 수 없습니다(점령 구역)", _cardSub);
			y += 22f;

			IReadOnlyList<FacilityResearchEntry> entries = f.ResearchQueue.Entries;
			if (entries.Count == 0) { GUI.Label(new Rect(14f, y, w - 20f, 20f), "예약 없음", _cardSub); y += 24f; }
			for (int i = 0; i < entries.Count; i++)
			{
				FacilityResearchEntry en = entries[i];
				string id = en.Definition.ResearchId;
				bool started = ledger.IsStarted(id);
				string sub = started ? $"진행 {ledger.GetProgress01(id) * 100.0:0}%" : $"대기 {i + 1}";
				GUIMenuStyleUtil.DrawClippedLabel(new Rect(10f, y, w - 20f, 20f), $"{i + 1}. {en.Definition.DisplayName}", _cardName);
				y += 20f;
				GUIMenuStyleUtil.DrawClippedLabel(new Rect(10f, y + 2f, 90f, 22f), sub, _cardSub);
				float bx = w - 6f;
				if (GUIMenuStyleUtil.DrawFlatButton(new Rect(bx -= 48f, y, 48f, 22f), "취소", false)) { CancelEntry(f, id, rm); y += 28f; break; }
				if (isSelected)
				{
					if (GUIMenuStyleUtil.DrawFlatButton(new Rect(bx -= 66f, y, 62f, 22f), "옮기기", _moveSourceId == id, !started)) _moveSourceId = _moveSourceId == id ? null : id;
					if (GUIMenuStyleUtil.DrawFlatButton(new Rect(bx -= 28f, y, 24f, 22f), "▼", false, i + 1 < entries.Count)) MoveWithin(f, id, i + 1);
					if (GUIMenuStyleUtil.DrawFlatButton(new Rect(bx -= 28f, y, 24f, 22f), "▲", false, i > 0)) MoveWithin(f, id, i - 1);
				}
				else if (!started)
				{
					// 다른 시설의 미시작 예약을 지금 선택한 시설로 가져온다.
					if (GUIMenuStyleUtil.DrawFlatButton(new Rect(bx -= 92f, y, 88f, 22f), "여기로 옮기기", false)) MoveBetween(f, selected, id, rm);
				}
				y += 28f;

				if (isSelected && _moveSourceId == id)
				{
					foreach (BuildingData target in facilities)
					{
						if (target == f) continue;
						if (GUIMenuStyleUtil.DrawFlatButton(new Rect(18f, y, w - 30f, 22f), $"→ 연구시설 {FacilityNumberOf(target.FacilityId)} · {target.Position.z}층으로 옮기기", false)) { MoveBetween(f, target, id, rm); _moveSourceId = null; y += 26f; goto nextFacility; }
						y += 26f;
					}
				}
			}
		nextFacility:
			y += 10f;
		}
		GUI.EndScrollView();
	}

	void CancelEntry(BuildingData f, string id, ResourceManager rm)
	{
		// 점령 구역의 숨은 시설이라도 미시작 예약은 취소할 수 있고, 착수한 연구는 보이는 시설에서만 취소한다(§5-1).
		if (ResourceManager.Instance.ResearchLedger.IsStarted(id) && !CanSeeFacilityState(f))
		{
			NoticeCenter.Instance?.PushMomentary("현재 상태를 볼 수 없는 시설의 진행 중 연구는 취소할 수 없습니다.", NoticeCenter.WarningColor);
			return;
		}
		f.ResearchQueue.CancelManually(id, rm.Accounts);
		if (_moveSourceId == id) _moveSourceId = null;
	}

	static void MoveWithin(BuildingData f, string id, int targetIndex)
	{
		if (!f.ResearchQueue.TryMoveEntry(id, targetIndex, out string msg) && !string.IsNullOrEmpty(msg))
			NoticeCenter.Instance?.PushMomentary(msg, NoticeCenter.WarningColor);
	}

	static void MoveBetween(BuildingData from, BuildingData to, string id, ResourceManager rm)
	{
		ReservationMoveBlock block = ResearchReservationService.TryMove(rm.ResearchLedger, from.ResearchQueue, to.ResearchQueue, id, rm.ResearchWorld, out string msg);
		if (block != ReservationMoveBlock.None && !string.IsNullOrEmpty(msg)) NoticeCenter.Instance?.PushMomentary(msg, NoticeCenter.WarningColor);
	}

	// 인류 장치가 결합된 점령 구역의 시설은 아군 몬스터가 있는 방과 인접하지 않으면 현재 상태를 원격으로 볼 수 없다(연구 명세 §5-1).
	public static bool CanSeeFacilityState(BuildingData b)
	{
		GameSession s = GameSession.Instance;
		if (s == null || b == null || !s.roomGrid.TryGetValue(b.Position, out Room room) || room == null) return true;
		if (room.BaseStage == BaseStage.None) return true;
		return PlayerKnownTerrain.Instance != null && PlayerKnownTerrain.Instance.IsRoomVisible(room.Floor, room.RoomId);
	}

	void EnsureStyles()
	{
		if (_title != null) return;
		_title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
		LevelUpFontTheme.Apply(_title, true);
		_title.normal.textColor = Color.white; GUIMenuStyleUtil.LockStateColors(_title);
		_cardName = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft, richText = false };
		LevelUpFontTheme.Apply(_cardName, false);
		_cardName.normal.textColor = Color.white; GUIMenuStyleUtil.LockStateColors(_cardName);
		_cardSub = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperLeft, richText = false };
		_cardSub.normal.textColor = new Color(0.82f, 0.82f, 0.82f, 1f); GUIMenuStyleUtil.LockStateColors(_cardSub);
		_body = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperLeft, wordWrap = true };
		_body.normal.textColor = Color.white; GUIMenuStyleUtil.LockStateColors(_body);
	}
}
