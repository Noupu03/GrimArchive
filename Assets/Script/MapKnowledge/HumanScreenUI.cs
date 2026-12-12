using UnityEngine;

// 인류 화면(지도 설계명세서 v0.1 1-1·7장, 연구 명세 §10) — 연구 창의 [인류 화면] 탭 안에 그려지는 내용이다.
// 예전의 독립 전체 화면과 좌측 층 패널의 "인류 화면" 항목은 없앴다(2026-12-03 사용자 요청: 연구 창에 같이 넣기) — 창 영역·불투명 배경·입력 차단은 ResearchWindow가 맡는다.
// 하위 탭 [지도]·[출정 정보]·[방해]는 각각 별도 연구로 열린다. 잠긴 탭도 보이되 누르면 어떤 연구를 마쳐야 하는지 안내한다.
// 열람 중에도 출정·이동·던전 시간은 계속 흐른다(Time.timeScale을 건드리지 않는다). 공용 기록의 생성은 열람 여부와 무관하게 진행되며, 연구 완료 시점에 이미 누적된 기록을 곧바로 볼 수 있다.
public sealed class HumanScreenUI
{
	enum Tab { Map, Dispatch, Disruption }
	static readonly Tab[] AllTabs = { Tab.Map, Tab.Dispatch, Tab.Disruption };
	static readonly string[] TabNames = { "지도", "출정 정보", "방해" };

	Tab _tab = Tab.Map;
	readonly HumanMapWindow _map = new HumanMapWindow();
	readonly HumanDispatchPanel _dispatch = new HumanDispatchPanel(); // 출정 정보·방해(연구 명세 §10)
	GUIStyle _head, _body;

	// 인류 화면 자체의 해금 — 기존 정찰 연구(침공군 정찰 해석)를 마쳐야 연구 창에 [인류 화면] 탭이 나타난다.
	public static bool IsAvailable
		=> ResourceManager.Instance != null && ResourceManager.Instance.ResearchLedger.IsHumanIntelUnlocked;

	public static bool IsMapUnlocked
		=> ResourceManager.Instance != null && ResourceManager.Instance.ResearchLedger.IsHumanMapViewUnlocked;

	// 지도 정보창이 열려 있으면 Esc는 창 전체가 아니라 정보창을 먼저 닫는다(HumanMapWindow가 그 키를 받는다).
	public bool HasPopup => _tab == Tab.Map && _map.HasPopup;

	public void Reset() { _map.ClosePopup(); _dispatch.ClearSelection(); }

	static bool IsUnlocked(Tab tab, GlobalResearchLedger ledger)
	{
		switch (tab)
		{
			case Tab.Map: return ledger.IsHumanMapViewUnlocked;
			case Tab.Dispatch: return ledger.Effects.Has(HumanFeature.DispatchInfo);
			default: return ledger.Effects.Has(HumanFeature.Disruption);
		}
	}

	// 화면을 열 때 잠기지 않은 첫 탭으로 맞춘다 — 전부 잠겼으면 [지도]의 안내를 보여 준다.
	public void EnsureValidTab()
	{
		ResourceManager rm = ResourceManager.Instance;
		if (rm == null || IsUnlocked(_tab, rm.ResearchLedger)) return;
		_tab = Tab.Map;
		foreach (Tab t in AllTabs)
			if (IsUnlocked(t, rm.ResearchLedger)) { _tab = t; return; }
	}

	// 연구 창 2행에 그리는 하위 탭 — 연구 분류 탭과 같은 크기·간격이다.
	public void DrawTabs(float x, float y)
	{
		ResourceManager rm = ResourceManager.Instance;
		if (rm == null) return;
		for (int i = 0; i < AllTabs.Length; i++)
		{
			Tab t = AllTabs[i];
			string label = IsUnlocked(t, rm.ResearchLedger) ? TabNames[i] : TabNames[i] + " · 잠김";
			if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y, 120f, 28f), label, _tab == t) && _tab != t)
			{
				Reset();
				_tab = t;
			}
			x += 124f;
		}
	}

	public void DrawBody(Rect content)
	{
		ResourceManager rm = ResourceManager.Instance;
		if (rm == null) return;
		EnsureStyles();
		GlobalResearchLedger ledger = rm.ResearchLedger;

		GUI.color = new Color(0f, 0f, 0f, 0.35f);
		GUI.DrawTexture(content, Texture2D.whiteTexture);
		GUI.color = Color.white;

		if (!IsUnlocked(_tab, ledger)) { DrawLocked(content, ledger); return; }

		GameSession s = GameSession.Instance;
		switch (_tab)
		{
			case Tab.Map:
				if (s != null && s.MapSettlement != null && s.cmap?.map.floors != null) _map.Draw(content, s, s.MapSettlement.Shared);
				break;
			case Tab.Dispatch:
				_dispatch.DrawDispatchInfo(content, s);
				break;
			default:
				_dispatch.DrawDisruption(content, ledger.Effects);
				break;
		}
	}

	// 잠긴 탭 — 마쳐야 할 연구 이름과 열리는 내용을 알려 준다(연구 이름은 카탈로그에서 읽어 이름을 바꿔도 어긋나지 않는다).
	void DrawLocked(Rect content, GlobalResearchLedger ledger)
	{
		string need, what;
		switch (_tab)
		{
			case Tab.Map:
				need = ledger.NameOf("res_human_map_view");
				what = "인류가 던전 밖으로 전달한 공용 지도를 볼 수 있습니다.\n연구 전에도 인류는 탐사·보고·지도 활용을 계속하고, 연구를 마치면 이미 쌓인 공용 기록을 바로 볼 수 있습니다.";
				break;
			case Tab.Dispatch:
				need = ledger.NameOf("res_human_dispatch_info");
				what = "이번 출정 파티의 임무 종류와, 성문 앞 대원의 병종을 볼 수 있습니다.";
				break;
			default:
				need = ledger.NameOf("res_human_disruption");
				what = "다음 웨이브가 출정하기 전에 도착 지연·체력 약화·정신력 교란 중 한 종류를 쓸 수 있습니다.";
				break;
		}
		GUI.Label(new Rect(content.x + 16f, content.y + 16f, content.width - 32f, 26f), "아직 잠겨 있습니다", _head);
		GUI.Label(new Rect(content.x + 16f, content.y + 48f, content.width - 32f, 120f), $"연구 탭에서 「{need}」 연구를 마치면 열립니다.\n{what}", _body);
	}

	void EnsureStyles()
	{
		if (_body != null) return;
		_head = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
		LevelUpFontTheme.Apply(_head, true);
		_head.normal.textColor = Color.white;
		GUIMenuStyleUtil.LockStateColors(_head);
		_body = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperLeft, wordWrap = true };
		_body.normal.textColor = Color.white;
		GUIMenuStyleUtil.LockStateColors(_body);
	}
}
