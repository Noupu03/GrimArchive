using UnityEngine;

// 인류 화면(지도 설계명세서 v0.1 1-1·7장) — 층 전환 목록에서 들어가는 화면이다. 인류 화면의 다른 기능(도감·대응 장비·다음 파티 편성 확인)은 코어·점령 문서 소관이라 이 구현은 지도만 연다.
// 해금: 인류 화면은 첫 코어 완전 활성화 뒤 연구(침공군 정찰 해석 — GlobalResearchLedger.IsHumanIntelUnlocked)로 열리고, 공용 지도는 별도 "인류 지도 열람" 연구(IsHumanMapViewUnlocked)를 마쳐야 연다.
// 열람 중에도 출정·이동·던전 시간은 계속 흐른다(Time.timeScale을 건드리지 않는다). 공용 기록의 생성은 열람 여부와 무관하게 진행되며, 연구 완료 시점에 이미 누적된 기록을 곧바로 볼 수 있다.
[DefaultExecutionOrder(500)] // 다른 OnGUI UI 위에 그린다
public sealed class HumanScreenUI : MonoBehaviour
{
	public static HumanScreenUI Instance { get; private set; }
	public static bool IsOpen => Instance != null && Instance._open;

	bool _open, _mapOpen, _dispatchOpen, _disruptOpen;
	readonly HumanMapWindow _map = new HumanMapWindow();
	readonly HumanDispatchPanel _dispatch = new HumanDispatchPanel(); // 출정 정보·방해(연구 명세 §10)
	GUIStyle _title, _body;

	void Awake() { Instance = this; }
	void OnDestroy() { if (Instance == this) Instance = null; }

	public static bool IsAvailable
		=> ResourceManager.Instance != null && ResourceManager.Instance.ResearchLedger.IsHumanIntelUnlocked;

	public static bool IsMapUnlocked
		=> ResourceManager.Instance != null && ResourceManager.Instance.ResearchLedger.IsHumanMapViewUnlocked;

	public static void Toggle()
	{
		if (Instance == null) return;
		if (Instance._open) Instance.Close();
		else if (IsAvailable) Instance._open = true;
	}

	public void Close() { _open = false; _mapOpen = false; _dispatchOpen = false; _disruptOpen = false; _map.ClosePopup(); _dispatch.ClearSelection(); }

	// 화면 전체를 덮는 동안은 월드 클릭(선택·이동 명령)이 새지 않게 한다 — BottomMenuBar.IsMouseOverUI가 합쳐 부른다.
	public static bool IsMouseOverScreen() => IsOpen;

	void OnGUI()
	{
		if (!_open) return;
		if (!IsAvailable) { Close(); return; }
		EnsureStyles();

		GUI.color = new Color(0f, 0f, 0f, 0.82f);
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
		GUI.color = Color.white;

		var panel = new Rect(30f, 30f, Screen.width - 60f, Screen.height - 60f);
		GUIMenuStyleUtil.DrawPanelBox(panel);
		GUI.Label(new Rect(panel.x + 12f, panel.y + 6f, 300f, 28f), "인류 화면", _title);

		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(panel.xMax - 92f, panel.y + 8f, 80f, 28f), "닫기", false)) { Close(); return; }

		bool mapUnlocked = IsMapUnlocked;
		ResearchEffectBook fx = ResourceManager.Instance.ResearchLedger.Effects;
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(panel.xMax - 184f, panel.y + 8f, 84f, 28f), "지도", _mapOpen, mapUnlocked))
		{
			_mapOpen = !_mapOpen;
			_dispatchOpen = false; _disruptOpen = false;
			if (!_mapOpen) _map.ClosePopup();
		}
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(panel.xMax - 284f, panel.y + 8f, 94f, 28f), "출정 정보", _dispatchOpen, fx.Has(HumanFeature.DispatchInfo)))
		{
			_dispatchOpen = !_dispatchOpen;
			_mapOpen = false; _disruptOpen = false; _map.ClosePopup();
		}
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(panel.xMax - 346f, panel.y + 8f, 58f, 28f), "방해", _disruptOpen, fx.Has(HumanFeature.Disruption)))
		{
			_disruptOpen = !_disruptOpen;
			_mapOpen = false; _dispatchOpen = false; _map.ClosePopup();
		}

		var content = new Rect(panel.x + 6f, panel.y + 42f, panel.width - 12f, panel.height - 48f);
		GameSession s = GameSession.Instance;
		if (_dispatchOpen && fx.Has(HumanFeature.DispatchInfo))
		{
			_dispatch.DrawDispatchInfo(content, s);
		}
		else if (_disruptOpen && fx.Has(HumanFeature.Disruption))
		{
			_dispatch.DrawDisruption(content, fx);
		}
		else if (_mapOpen && mapUnlocked && s != null && s.MapSettlement != null && s.cmap?.map.floors != null)
		{
			_map.Draw(content, s, s.MapSettlement.Shared);
		}
		else
		{
			string text = mapUnlocked
				? "[지도]를 눌러 인류 공용 지도를 엽니다. 인류가 던전 밖으로 전달한 보고만 기록됩니다."
				: "공용 지도를 보려면 '인류 지도 열람' 연구를 마쳐야 합니다. 연구 전에도 인류는 탐사·보고·지도 활용을 계속하고, 연구를 마치면 이미 쌓인 공용 기록을 볼 수 있습니다.";
			GUI.Label(new Rect(content.x + 16f, content.y + 16f, content.width - 32f, 80f), text, _body);
		}
	}

	void EnsureStyles()
	{
		if (_title != null) return;
		_title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
		_title.normal.textColor = Color.white;
		GUIMenuStyleUtil.LockStateColors(_title);
		_body = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperLeft, wordWrap = true };
		_body.normal.textColor = Color.white;
		GUIMenuStyleUtil.LockStateColors(_body);
	}
}
