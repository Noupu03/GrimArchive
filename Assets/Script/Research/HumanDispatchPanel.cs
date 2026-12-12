using System.Collections.Generic;
using GrimArchive.Wave;
using UnityEngine;

// 인류 화면의 [출정 정보]·[방해] 내용(연구 명세 §10) — HumanScreenUI가 해당 탭이 열렸을 때 그린다.
// 출정 정보는 이번 출정 파티의 임무 종류와, 성문 앞(0층 입구 시퀀스 중)에 보이는 대원을 눌러 열린 항목만 보여 준다. 이번 출정에 없는 전력이나 인류 전체 장비·병종 목록은 제공하지 않는다.
// 인류 장비 데이터가 코드에 없어 장비는 '미정'으로 표시한다.
public sealed class HumanDispatchPanel
{
	const float Pad = 12f, BtnW = 124f, BtnH = 26f, BtnGap = 4f;
	const float EmptyCardH = 64f, DetailCardH = 100f, KindCardH = 124f;

	Human _selected;
	Vector2 _scroll;
	GUIStyle _body, _head, _sub;

	public void ClearSelection() { _selected = null; }

	static List<Human> VisibleAtGate(Party party)
	{
		var list = new List<Human>();
		if (party?.Members == null) return list;
		foreach (Human m in party.Members)
			if (m != null && m.hp > 0f && m.currentFloor == 0 && m.isInDungeonEntranceSequence) list.Add(m);
		return list;
	}

	static float GroupCardHeight(int count, int perRow) => 36f + Mathf.CeilToInt((float)count / perRow) * (BtnH + BtnGap) + 8f;

	// ── 출정 정보 — 파티마다 카드 하나, 대원 버튼을 누르면 아래 상세 카드에 열린 항목만 보인다 ──

	public void DrawDispatchInfo(Rect content, GameSession s)
	{
		EnsureStyles();
		if (s?.parties == null) return;

		var groups = new List<KeyValuePair<Party, List<Human>>>();
		foreach (Party party in s.parties)
		{
			List<Human> visible = VisibleAtGate(party);
			if (visible.Count > 0) groups.Add(new KeyValuePair<Party, List<Human>>(party, visible));
		}
		bool hasSelection = _selected != null && _selected.hp > 0f && _selected.isInDungeonEntranceSequence;
		if (!hasSelection) _selected = null;

		float innerW = content.width - 20f; // 세로 스크롤바 자리
		float cardW = innerW - Pad * 2f;
		int perRow = Mathf.Max(1, Mathf.FloorToInt((cardW - Pad * 2f + BtnGap) / (BtnW + BtnGap)));

		float total = Pad + (groups.Count == 0 ? EmptyCardH + Pad : 0f);
		foreach (var g in groups) total += GroupCardHeight(g.Value.Count, perRow) + Pad;
		if (hasSelection) total += DetailCardH + Pad;

		_scroll = GUI.BeginScrollView(content, _scroll, new Rect(0f, 0f, innerW, Mathf.Max(total, content.height)));
		float y = Pad;

		if (groups.Count == 0)
		{
			var card = new Rect(Pad, y, cardW, EmptyCardH);
			GUIMenuStyleUtil.DrawPanelBox(card, GUIMenuStyleUtil.PanelKind.Inset);
			GUI.Label(new Rect(card.x + Pad, card.y + 10f, card.width - Pad * 2f, card.height - 14f), "성문 앞에 보이는 출정 대원이 없습니다. 다음 출정부터 확인할 수 있습니다.", _body);
			y += EmptyCardH + Pad;
		}

		foreach (var g in groups)
		{
			Party party = g.Key;
			List<Human> visible = g.Value;
			float h = GroupCardHeight(visible.Count, perRow);
			var card = new Rect(Pad, y, cardW, h);
			GUIMenuStyleUtil.DrawPanelBox(card, GUIMenuStyleUtil.PanelKind.Inset);
			GUIMenuStyleUtil.DrawClippedLabel(new Rect(card.x + Pad, card.y + 6f, card.width - Pad * 2f, 24f), $"{party.Name} · 임무: {party.Type.ToKorean()} · 성문 앞 {visible.Count}명", _head);

			float bx = card.x + Pad, by = card.y + 36f;
			int col = 0;
			foreach (Human m in visible)
			{
				string label = m.unitType != null ? m.unitType.typeName : m.name;
				if (GUIMenuStyleUtil.DrawFlatButton(new Rect(bx, by, BtnW, BtnH), label, _selected == m)) _selected = _selected == m ? null : m;
				bx += BtnW + BtnGap;
				if (++col >= perRow) { col = 0; bx = card.x + Pad; by += BtnH + BtnGap; }
			}
			y += h + Pad;
		}

		if (hasSelection)
		{
			string cls = _selected.unitType != null ? _selected.unitType.typeName : _selected.name;
			var card = new Rect(Pad, y, cardW, DetailCardH);
			GUIMenuStyleUtil.DrawPanelBox(card, GUIMenuStyleUtil.PanelKind.Inset);
			GUI.Label(new Rect(card.x + Pad, card.y + 8f, card.width - Pad * 2f, 24f), $"선택한 대원 — 병종: {cls}", _head);
			GUI.Label(new Rect(card.x + Pad, card.y + 38f, card.width - Pad * 2f, card.height - 44f), "장비: 미정(인류 장비 데이터가 아직 없습니다)\n이번 출정에 없는 전력과 전체 장비·병종 목록은 제공하지 않습니다.", _body);
		}
		GUI.EndScrollView();
	}

	// ── 방해 — 종류마다 카드 하나(이름 버튼 + 효과 설명), 웨이브당 한 종류만 ──

	public void DrawDisruption(Rect content, ResearchEffectBook fx)
	{
		EnsureStyles();
		HumanWaveManager wm = HumanWaveManager.Instance;
		if (wm == null) { GUI.Label(new Rect(content.x + Pad, content.y + Pad, content.width - Pad * 2f, 40f), "웨이브 정보를 불러올 수 없습니다.", _body); return; }
		int wave = wm.DepartingWaveNumber;
		HumanDisruptionKind planned = HumanDisruptionSystem.PlannedKindFor(wave);
		bool unlocked = fx.Has(HumanFeature.Disruption);

		bool open = wm.CanUseDisruption;

		float x0 = content.x + Pad, y = content.y + Pad, w = content.width - Pad * 2f;
		GUI.Label(new Rect(x0, y, w, 26f), open ? $"다음 출정(웨이브 {wave}) 방해" : $"웨이브 {wave} 방해", _head);
		y += 28f;
		GUI.Label(new Rect(x0, y, w, 22f), "웨이브당 한 종류만 쓸 수 있고, 출정 대원의 인원은 줄지 않습니다.", _sub);
		y += 32f;

		const float gap = 10f;
		float cardW = Mathf.Min(320f, (w - gap * 2f) / 3f);
		float x = x0;
		DrawKind(ref x, y, cardW, gap, "도착 지연", $"출정 파티의 이동시간이 늘어 웨이브 게이지가 뒤로 밀리고 던전 도착이 {HumanDisruptionSystem.ArrivalDelaySeconds:0}초 늦어집니다.", HumanDisruptionKind.ArrivalDelay, planned, unlocked, wm);
		DrawKind(ref x, y, cardW, gap, "체력 약화", $"성문을 떠난 뒤 체력이 가득 찬 대원의 체력이 최대 체력의 {HumanDisruptionSystem.HpReductionRate * 100f:0}%만큼 줄어듭니다.", HumanDisruptionKind.WeakenHp, planned, unlocked, wm);
		DrawKind(ref x, y, cardW, gap, "정신력 교란", $"정신력이 가득 찬 대원의 정신력이 정신력 범위의 {HumanDisruptionSystem.MentalReductionRate * 100f:0}%만큼 줄어듭니다.", HumanDisruptionKind.DisruptMental, planned, unlocked, wm);
		y += KindCardH + 14f;

		string status = planned != HumanDisruptionKind.None
			? $"이번 웨이브에는 '{Label(planned)}'을(를) 사용했습니다. 출전 대원의 인원은 그대로입니다."
			: open
				? "아직 사용하지 않았습니다. 출정 전에 한 종류를 고르면 그 웨이브에만 적용됩니다."
				: "이번 출정은 이미 시작됐습니다. 웨이브가 끝난 뒤 다음 출정에 쓸 수 있습니다.";
		GUI.Label(new Rect(x0, y, w, 60f), status, _body);
	}

	void DrawKind(ref float x, float y, float cardW, float gap, string label, string description, HumanDisruptionKind kind, HumanDisruptionKind planned, bool unlocked, HumanWaveManager wm)
	{
		var card = new Rect(x, y, cardW, KindCardH);
		GUIMenuStyleUtil.DrawPanelBox(card, GUIMenuStyleUtil.PanelKind.Inset);
		// 출정이 시작됐거나 이미 한 종류를 골랐으면 눌러도 소용없으니 비활성으로 보여 준다(고른 종류는 선택 표시).
		bool canPress = unlocked && wm.CanUseDisruption && (planned == HumanDisruptionKind.None || planned == kind);
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 30f), label, planned == kind, canPress))
		{
			if (!wm.TryUseDisruption(kind, unlocked, out string msg)) NoticeCenter.Instance?.PushMomentary(msg, NoticeCenter.WarningColor);
		}
		GUI.Label(new Rect(card.x + 10f, card.y + 46f, card.width - 20f, card.height - 52f), description, _body);
		x += cardW + gap;
	}

	static string Label(HumanDisruptionKind k)
	{
		switch (k)
		{
			case HumanDisruptionKind.ArrivalDelay: return "도착 지연";
			case HumanDisruptionKind.WeakenHp: return "체력 약화";
			case HumanDisruptionKind.DisruptMental: return "정신력 교란";
			default: return "없음";
		}
	}

	void EnsureStyles()
	{
		if (_body != null) return;
		_body = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperLeft, wordWrap = true };
		_body.normal.textColor = UITheme.Text; GUIMenuStyleUtil.LockStateColors(_body);
		_head = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
		LevelUpFontTheme.Apply(_head, true);
		_head.normal.textColor = UITheme.Text; GUIMenuStyleUtil.LockStateColors(_head);
		_sub = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperLeft, wordWrap = true };
		_sub.normal.textColor = UITheme.TextDim; GUIMenuStyleUtil.LockStateColors(_sub);
	}
}
