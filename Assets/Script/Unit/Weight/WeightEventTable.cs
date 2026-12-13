using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Haare.Util.Logger;

// 연산공식 문서 3장 이벤트 변화량 표를 담는 정적 테이블.
// Data/weight_events.json — GameSession.Initialize가 미리 적재한다(LoadAsync).
public static class WeightEventTable
{
	public readonly struct Delta
	{
		public readonly float Understanding;
		public readonly float Danger;
		public Delta(float understanding, float danger) { Understanding = understanding; Danger = danger; }
	}

	[Serializable]
	private class JsonEvent
	{
		public string id;
		public float understanding;
		public float danger;
	}

	[Serializable]
	private class JsonEventDatabase { public JsonEvent[] events; }

	private static Dictionary<EventId, Delta> _table;

	private static Dictionary<EventId, Delta> Table
	{
		get
		{
			if (_table == null) Apply(DataTableSource.ReadInEditMode(AssetKeys.WeightEvents));
			return _table;
		}
	}

	public static async UniTask LoadAsync() => Apply(await DataTableSource.LoadTextAsync(AssetKeys.WeightEvents));

	private static void Apply(string json)
	{
		_table = new Dictionary<EventId, Delta>();

		if (json == null)
		{
			LogHelper.Error(LogHelper.GAME, $"[WeightEventTable] '{AssetKeys.WeightEvents}'를 읽지 못했습니다 — 이해도·위험도가 쌓이지 않습니다.");
			return;
		}

		var db = JsonUtility.FromJson<JsonEventDatabase>(json);
		if (db?.events == null) return;

		foreach (var e in db.events)
		{
			if (!Enum.TryParse(e.id, out EventId parsed))
			{
				LogHelper.Warning(LogHelper.GAME, $"[WeightEventTable] 알 수 없는 EventId '{e.id}' — WeightEnums.EventId에 없음.");
				continue;
			}
			_table[parsed] = new Delta(e.understanding, e.danger);
		}
	}

	// E_PARTY_WIPEOUT / E_WIPEOUT_TRACE는 테이블에 없다(동적 계산 필요, HumanKnowledgeBase 전용 메서드 사용).
	public static bool TryGet(EventId id, out Delta delta) => Table.TryGetValue(id, out delta);

	public static Delta Get(EventId id)
	{
		if (Table.TryGetValue(id, out var d)) return d;
		LogHelper.Warning(LogHelper.GAME, $"[WeightEventTable] '{id}'는 테이블에 없음 (동적 이벤트이거나 3-2 흥미도 이벤트). 0/0 반환.");
		return default;
	}
}
