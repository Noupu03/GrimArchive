using System.Collections.Generic;
using GrimArchive.Wave;
using UnityEngine;

// 인류 화면의 [출정 정보]·[방해] 내용(연구 명세 §10) — HumanScreenUI가 해당 버튼이 열렸을 때 그린다.
// 출정 정보는 이번 출정 파티의 임무 종류와, 성문 앞(0층 입구 시퀀스 중)에 보이는 대원을 눌러 열린 항목만 보여 준다. 이번 출정에 없는 전력이나 인류 전체 장비·병종 목록은 제공하지 않는다.
// 인류 장비 데이터가 코드에 없어 장비는 '미정'으로 표시한다.
public sealed class HumanDispatchPanel
{
	Human _selected;
	Vector2 _scroll;
	GUIStyle _body, _head;

	public void ClearSelection() { _selected = null; }

	static List<Human> VisibleAtGate(Party party)
	{
		var list = new List<Human>();
		if (party?.Members == null) return list;
		foreach (Human m in party.Members)
			if (m != null && m.hp > 0f && m.currentFloor == 0 && m.isInDungeonEntranceSequence) list.Add(m);
		return list;
	}

	public void DrawDispatchInfo(Rect content, GameSession s)
	{
		EnsureStyles();
		if (s?.parties == null) return;
		float y = 8f;
		var inner = new Rect(0f, 0f, content.width - 20f, 400f + s.parties.Count * 140f);
		_scroll = GUI.BeginScrollView(content, _scroll, inner);

		bool any = false;
		foreach (Party party in s.parties)
		{
			List<Human> visible = VisibleAtGate(party);
			if (visible.Count == 0) continue;
			any = true;
			GUI.Label(new Rect(12f, y, inner.width - 24f, 24f), $"{party.Name} · 임무: {party.Type.ToKorean()} · 성문 앞 {visible.Count}명", _head);
			y += 28f;
			float x = 12f;
			foreach (Human m in visible)
			{
				string label = m.unitType != null ? m.unitType.typeName : m.name;
				if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y, 120f, 26f), label, _selected == m)) _selected = _selected == m ? null : m;
				x += 124f;
				if (x + 124f > inner.width) { x = 12f; y += 30f; }
			}
			y += 36f;
		}

		if (!any)
		{
			GUI.Label(new Rect(12f, y, inner.width - 24f, 60f), "성문 앞에 보이는 출정 대원이 없습니다. 다음 출정부터 확인할 수 있습니다.", _body);
			y += 60f;
		}

		if (_selected != null && _selected.hp > 0f && _selected.isInDungeonEntranceSequence)
		{
			string cls = _selected.unitType != null ? _selected.unitType.typeName : _selected.name;
			GUI.Label(new Rect(12f, y, inner.width - 24f, 90f), $"선택한 대원 — 병종: {cls}\n장비: 미정(인류 장비 데이터가 아직 없습니다)\n이번 출정에 없는 전력과 전체 장비·병종 목록은 제공하지 않습니다.", _body);
		}
		else _selected = null;
		GUI.EndScrollView();
	}

	public void DrawDisruption(Rect content, ResearchEffectBook fx)
	{
		EnsureStyles();
		HumanWaveManager wm = HumanWaveManager.Instance;
		if (wm == null) { GUI.Label(new Rect(content.x + 16f, content.y + 16f, content.width - 32f, 40f), "웨이브 정보를 불러올 수 없습니다.", _body); return; }
		int wave = wm.DepartingWaveNumber;
		HumanDisruptionKind planned = HumanDisruptionSystem.PlannedKindFor(wave);
		bool unlocked = fx.Has(HumanFeature.Disruption);

		float x = content.x + 16f, y = content.y + 16f;
		GUI.Label(new Rect(x, y, content.width - 32f, 24f), $"다음 출정(웨이브 {wave}) 방해 — 웨이브당 한 종류만 쓸 수 있습니다", _head);
		y += 34f;
		DrawKind(ref x, y, "도착 지연", HumanDisruptionKind.ArrivalDelay, planned, unlocked, wave);
		DrawKind(ref x, y, "체력 약화", HumanDisruptionKind.WeakenHp, planned, unlocked, wave);
		DrawKind(ref x, y, "정신력 교란", HumanDisruptionKind.DisruptMental, planned, unlocked, wave);
		y += 40f;
		string status = planned == HumanDisruptionKind.None
			? "아직 사용하지 않았습니다. 출정 전에 한 종류를 고르면 그 웨이브에만 적용됩니다."
			: $"이번 웨이브에는 '{Label(planned)}'을(를) 사용했습니다. 출전 대원의 인원은 그대로입니다.";
		GUI.Label(new Rect(content.x + 16f, y, content.width - 32f, 60f), status, _body);
	}

	void DrawKind(ref float x, float y, string label, HumanDisruptionKind kind, HumanDisruptionKind planned, bool unlocked, int wave)
	{
		if (GUIMenuStyleUtil.DrawFlatButton(new Rect(x, y, 140f, 30f), label, planned == kind, unlocked))
		{
			if (!HumanDisruptionSystem.TryPlan(kind, wave, unlocked, out string msg)) NoticeCenter.Instance?.PushMomentary(msg, NoticeCenter.WarningColor);
		}
		x += 146f;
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
		_body.normal.textColor = Color.white; GUIMenuStyleUtil.LockStateColors(_body);
		_head = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
		_head.normal.textColor = Color.white; GUIMenuStyleUtil.LockStateColors(_head);
	}
}
