using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 도감 창(§1·§1-1). 게임 중에는 하단 바 [도감]으로, 타이틀에서는 [누적 도감] 버튼으로 연다.
// 새 프리팹 없이 OnGUI로 그리고 게임 시간·일시정지는 건드리지 않는다.
[DefaultExecutionOrder(500)]
public class CodexWindow : MonoBehaviour
{
	private enum Tab { Human, Field }

	private const float ListWidth = 220f;
	private const float PictureSize = 160f;
	private const float RowHeight = 28f;
	private const float CategoryHeight = 22f;

	public static CodexWindow Instance { get; private set; }
	public static bool IsOpen => Instance != null && Instance._open;
	public static bool IsMouseOverWindow() => IsOpen && GUIMouseUtil.IsMouseOverRect(Instance._panel);

	private bool _open;
	private Rect _panel;
	private Tab _tab;
	private string _selectedHuman;
	private string _selectedField;
	private CodexPage _page; // 연 순간의 내용 — 다른 항목을 고르거나 다시 열기 전까지 그대로다
	private Vector2 _listScroll;
	private Vector2 _detailScroll;

	private bool _titleMode;
	private GameTitlePanel _titlePanel;
	private CodexSaveData _titleSave;

	private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
	private readonly Dictionary<string, UnitVisualDefinition> _units = new Dictionary<string, UnitVisualDefinition>();
	private readonly HashSet<string> _requested = new HashSet<string>();

	private string Selected => _tab == Tab.Human ? _selectedHuman : _selectedField;
	private CodexPlayerData PlayerData => _titleMode ? _titleSave?.player : CodexSystem.PlayerData;
	private CodexFieldData FieldData => _titleMode ? _titleSave?.archive : CodexSystem.RunFieldData;
	private bool FieldUnlocked => _titleMode || CodexSystem.FieldTabUnlocked;

	private void Awake() { Instance = this; }
	private void OnDestroy() { if (Instance == this) Instance = null; }

	public static void Toggle()
	{
		if (Instance == null) return;
		if (Instance._open) Instance.CloseWindow();
		else Instance.Open();
	}

	public static void AttachToTitle(GameTitlePanel panel)
	{
		CodexWindow window = new GameObject("CodexTitle").AddComponent<CodexWindow>();
		window._titleMode = true;
		window._titlePanel = panel;
	}

	// 타이틀에서 게임을 시작할 때 — IMGUI 버튼이 전환 가림막 위에 남지 않게 치운다.
	public static void DetachFromTitle()
	{
		if (Instance != null && Instance._titleMode) Destroy(Instance.gameObject);
	}

	public void Open()
	{
		_open = true;
		if (_titleMode)
		{
			_titleSave = CodexStorage.Load();
			_titlePanel.ClosePanel();
			LoadCatalogAsync().Forget();
		}
		else if (ResearchWindow.Instance != null)
		{
			ResearchWindow.Instance.CloseWindow();
		}
		Reselect();
	}

	public void CloseWindow()
	{
		if (!_open) return;
		_open = false;
		_page = null;
		if (_titleMode && _titlePanel != null) _titlePanel.OpenPanel();
	}

	private async UniTaskVoid LoadCatalogAsync()
	{
		await CodexCatalog.LoadAsync();
		if (this != null && _open) Reselect();
	}

	private void Reselect() => Select(Selected);

	private void Select(string id, CodexGrade? grade = null)
	{
		if (_tab == Tab.Human)
		{
			_selectedHuman = id;
			_page = CodexViews.HumanPage(PlayerData, CodexCatalog.Current, id, grade);
		}
		else
		{
			_selectedField = id;
			_page = FieldUnlocked ? CodexViews.FieldPage(FieldData, CodexCatalog.Current, id) : null;
		}
		_detailScroll = Vector2.zero;
		if (_page != null) RequestAssets(_page);
	}

	// ───────────────────────────── 그리기 ─────────────────────────────

	private void OnGUI()
	{
		UIScale.Begin();
		if (_titleMode)
		{
			if (_titlePanel == null) { Destroy(gameObject); return; }
			if (!_open) { DrawTitleButton(); return; }
		}
		if (!_open) return;
		if (!_titleMode && ResearchWindow.IsOpen) { CloseWindow(); return; }
		GUI.depth = -510; // 다른 OnGUI 패널보다 위에 그리고 입력도 먼저 받는다

		Event e = Event.current;
		if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { CloseWindow(); e.Use(); return; }

		_panel = ComputePanelRect();
		GUIMenuStyleUtil.DrawPanelBox(_panel, GUIMenuStyleUtil.PanelKind.Main);
		// 석재 프레임(두께 12)을 피한 안쪽 영역 — 창 안의 배치는 이 기준이고, 마우스 차단·히트 판정은 바깥 _panel 그대로.
		var inner = new Rect(_panel.x + 8f, _panel.y + 8f, _panel.width - 16f, _panel.height - 16f);

		float x = inner.x + 12f, y = inner.y + 8f;
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y, 108f, 28f), "인류 도감", _tab == Tab.Human)) SwitchTab(Tab.Human);
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x + 112f, y, 108f, 28f), "야전도감", _tab == Tab.Field)) SwitchTab(Tab.Field);
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(inner.xMax - 92f, y, 80f, 28f), "닫기", false)) { CloseWindow(); return; }

		var body = new Rect(x, y + 38f, inner.width - 24f, inner.yMax - y - 48f);
		if (_tab == Tab.Field && !FieldUnlocked)
		{
			GUI.Label(body, "야전도감은 인류 진영 화면 해금 연구를 마치면 열립니다.", GUIMenuStyleUtil.CompactBodyLabelStyle);
		}
		else
		{
			DrawList(new Rect(body.x, body.y, ListWidth, body.height));
			DrawPage(new Rect(body.x + ListWidth + 12f, body.y, body.width - ListWidth - 12f, body.height));
		}

		// 창의 빈 곳을 누른 입력이 뒤의 UI로 새지 않게
		if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && _panel.Contains(e.mousePosition)) e.Use();
	}

	private void DrawTitleButton()
	{
		if (!_titlePanel.gameObject.activeInHierarchy) return;
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(UIScale.W - 200f, UIScale.H - 68f, 180f, 44f), "누적 도감", false)) Open();
	}

	// 게임 중에는 연구 창과 같은 가운데 구역을 쓴다.
	private Rect ComputePanelRect() => _titleMode
		? new Rect(UIScale.W * 0.08f, UIScale.H * 0.08f, UIScale.W * 0.84f, UIScale.H * 0.84f)
		: ResearchWindow.ComputePanelRect();

	private void SwitchTab(Tab tab)
	{
		if (_tab == tab) return;
		_tab = tab;
		_listScroll = Vector2.zero;
		Reselect();
	}

	private void DrawList(Rect area)
	{
		List<CodexListItem> items = _tab == Tab.Human
			? CodexViews.HumanList(PlayerData, CodexCatalog.Current)
			: CodexViews.FieldList(FieldData, CodexCatalog.Current);
		if (items.Count == 0)
		{
			GUI.Label(area, "아직 등록된 항목이 없습니다.", GUIMenuStyleUtil.CaptionLabelStyle);
			return;
		}

		GUIMenuStyleUtil.DrawPanelBox(area, GUIMenuStyleUtil.PanelKind.Inset); // 목록 줄(투명 바탕)이 얹힐 파인 바탕
		int categories = 0;
		string last = null;
		foreach (CodexListItem item in items)
			if (item.Category != last) { categories++; last = item.Category; }

		var content = new Rect(0f, 0f, area.width - 18f, items.Count * RowHeight + categories * CategoryHeight);
		string selected = Selected;
		string clicked = null;
		_listScroll = GUI.BeginScrollView(area, _listScroll, content);
		float y = 0f;
		last = null;
		foreach (CodexListItem item in items)
		{
			if (item.Category != last)
			{
				GUI.Label(new Rect(2f, y + 3f, content.width, CategoryHeight), item.Category, GUIMenuStyleUtil.CaptionLabelStyle);
				y += CategoryHeight;
				last = item.Category;
			}
			if (GUIMenuStyleUtil.DrawFlatButton(new Rect(0f, y, content.width, RowHeight - 3f), item.Label, item.Id == selected)) clicked = item.Id;
			y += RowHeight;
		}
		GUI.EndScrollView();
		// 지금 읽는 항목을 다시 눌러도 내용·스크롤을 유지한다.
		if (clicked != null && (clicked != selected || _page == null)) Select(clicked);
	}

	private void DrawPage(Rect area)
	{
		if (_page == null)
		{
			GUI.Label(area, "왼쪽에서 항목을 고르세요.", GUIMenuStyleUtil.CaptionLabelStyle);
			return;
		}

		GUIMenuStyleUtil.DrawClippedLabel(new Rect(area.x, area.y, area.width, 24f), _page.Title, GUIMenuStyleUtil.HeaderLabelStyle);
		float top = area.y + 28f;

		if (_page.Grades.Count > 1)
		{
			float gx = area.x;
			foreach (CodexGrade grade in _page.Grades)
			{
				if (GUIMenuStyleUtil.DrawFlatButton(new Rect(gx, top, 80f, 24f), GradeName(grade), grade == _page.Grade) && grade != _page.Grade)
				{
					Select(_page.Id, grade);
					return;
				}
				gx += 84f;
			}
			top += 30f;
		}

		var picture = new Rect(area.x, top, PictureSize, PictureSize);
		GUIMenuStyleUtil.DrawPanelBox(picture, GUIMenuStyleUtil.PanelKind.Inset);
		Sprite sprite = SpriteOf(_page);
		if (sprite != null) DrawSprite(new Rect(picture.x + 10f, picture.y + 10f, picture.width - 20f, picture.height - 20f), sprite);

		float infoHeight = DrawInfo(new Rect(picture.xMax + 12f, top, area.xMax - picture.xMax - 12f, PictureSize));
		float bodyTop = top + Mathf.Max(PictureSize, infoHeight) + 10f;
		DrawSections(new Rect(area.x, bodyTop, area.width, Mathf.Max(0f, area.yMax - bodyTop)));
	}

	// 오른쪽 위 — 플레이어 도감은 기본 능력치, 야전도감은 보고된 특징. 쓴 높이를 돌려준다.
	private float DrawInfo(Rect area)
	{
		GUIStyle style = GUIMenuStyleUtil.CompactBodyLabelStyle;
		if (_page.IsHumanUnit)
		{
			if (!_page.StatsRevealed)
			{
				GUI.Label(area, "기본 능력치: 미확인", style);
				return 20f;
			}
			if (!_units.TryGetValue(_page.UnitType, out UnitVisualDefinition def) || def == null)
			{
				GUI.Label(area, "불러오는 중…", GUIMenuStyleUtil.CaptionLabelStyle);
				return 20f;
			}
			List<string> lines = CodexViews.DescribeStats(def.stats);
			int rows = (lines.Count + 1) / 2;
			float columnWidth = area.width / 2f;
			for (int i = 0; i < lines.Count; i++)
				GUIMenuStyleUtil.DrawClippedLabel(new Rect(area.x + (i / rows) * columnWidth, area.y + (i % rows) * 22f, columnWidth - 6f, 22f), lines[i], GUIMenuStyleUtil.LineLabelStyle);
			return rows * 22f;
		}

		float y = area.y;
		foreach (string line in _page.Info)
		{
			float h = style.CalcHeight(new GUIContent(line), area.width);
			GUI.Label(new Rect(area.x, y, area.width, h), line, style);
			y += h + 4f;
		}
		return y - area.y;
	}

	private void DrawSections(Rect area)
	{
		List<CodexSection> sections = _page.IsHumanUnit ? SkillSections(_page) : _page.Sections;
		if (_page.IsHumanUnit && sections.Count == 0)
		{
			GUI.Label(area, "확인된 스킬이 없습니다.", GUIMenuStyleUtil.CaptionLabelStyle);
			return;
		}

		GUIStyle style = GUIMenuStyleUtil.CompactBodyLabelStyle;
		float width = area.width - 18f;
		float total = 0f;
		foreach (CodexSection s in sections) total += 22f + style.CalcHeight(new GUIContent(s.Body), width) + 12f;

		_detailScroll = GUI.BeginScrollView(area, _detailScroll, new Rect(0f, 0f, width, total));
		float y = 0f;
		foreach (CodexSection s in sections)
		{
			GUIMenuStyleUtil.DrawClippedLabel(new Rect(0f, y, width, 22f), s.Header, GUIMenuStyleUtil.HeaderLabelStyle);
			y += 22f;
			float h = style.CalcHeight(new GUIContent(s.Body), width);
			GUI.Label(new Rect(0f, y, width, h), s.Body, style);
			y += h + 12f;
		}
		GUI.EndScrollView();
	}

	private List<CodexSection> SkillSections(CodexPage page)
	{
		var list = new List<CodexSection>();
		_units.TryGetValue(page.UnitType, out UnitVisualDefinition def);
		foreach (string name in page.Skills)
		{
			SkillData data = def != null && def.skills != null ? def.skills.Find(s => s.skillName == name) : null;
			list.Add(new CodexSection { Header = name, Body = data != null ? CodexViews.DescribeSkill(data) : "" });
		}
		return list;
	}

	private static string GradeName(CodexGrade grade)
		=> grade == CodexGrade.Elite ? "엘리트" : grade == CodexGrade.Unique ? "유니크" : "일반";

	// ───────────────────────────── 그림 ─────────────────────────────

	private void RequestAssets(CodexPage page)
	{
		if (page.UnitType != null && _requested.Add("unit:" + page.UnitType)) LoadUnitAsync(page.UnitType).Forget();
		if (page.SpriteKey != null && _requested.Add(page.SpriteKey)) LoadSpriteAsync(page.SpriteKey).Forget();
	}

	private async UniTaskVoid LoadUnitAsync(string typeName)
	{
		GameObject prefab = await GameAssets.LoadAsync<GameObject>(AssetKeys.Unit(typeName));
		if (prefab == null) return;
		_units[typeName] = prefab.GetComponentInChildren<UnitVisualDefinition>(true);
		_sprites["unit:" + typeName] = UnitSpriteManager.IconOf(prefab);
	}

	private async UniTaskVoid LoadSpriteAsync(string key)
	{
		Sprite sprite = await GameAssets.LoadSpriteAsync(key);
		if (sprite != null) _sprites[key] = sprite;
	}

	private Sprite SpriteOf(CodexPage page)
	{
		if (page.HumanFacilityKey == CodexHumanFacility.Fence) return FenceVisual.GetSprite();
		if (page.HumanFacilityKey == CodexHumanFacility.Watchtower) return BaseSiteVisual.GetDefenseEmblemSprite();
		string key = page.UnitType != null ? "unit:" + page.UnitType : page.SpriteKey;
		return key != null && _sprites.TryGetValue(key, out Sprite sprite) ? sprite : null;
	}

	private static void DrawSprite(Rect box, Sprite sprite)
	{
		float w = sprite.rect.width, h = sprite.rect.height;
		if (w <= 0f || h <= 0f) return;
		float scale = Mathf.Min(box.width / w, box.height / h);
		GUISpriteUtil.Draw(sprite, new Rect(box.center.x - w * scale / 2f, box.center.y - h * scale / 2f, w * scale, h * scale));
	}
}
