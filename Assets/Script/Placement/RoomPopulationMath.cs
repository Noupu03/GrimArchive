using System;
using System.Collections.Generic;
using UnityEngine;

// 방 인원수 = 방 내부 + 이동 중 + 진화로 늘어날 인원(배치모드 v0.2 1-5·부록 A, 코어 점령 v0.2 15장).
// 타 방 이동을 승인하면 아직 출발 방 안에 있어도 출발 방에서 즉시 빼고 목적 방의 '이동 중'에 더한다 — 실제 위치·충돌은 그대로이고 소속은 도착 때 바뀐다.
// 정원을 보는 곳(배치모드 이동 적용·일반 이동 명령·유닛 생산·진화 시작·방 라벨)은 전부 이 모듈 한 곳을 쓴다.
public readonly struct RoomPopulationBreakdown
{
	public readonly int Inside;         // 방 안에 머무는 인구 — 타 방 이동을 승인한 유닛은 제외
	public readonly int Incoming;       // 이 방으로 이동을 승인받아 오는 인구
	public readonly int EvolutionExtra; // 진화 연출 중인 유닛이 확보한 추가 인구(줄어드는 진화는 0)

	public RoomPopulationBreakdown(int inside, int incoming, int evolutionExtra)
	{
		Inside = inside;
		Incoming = incoming;
		EvolutionExtra = evolutionExtra;
	}

	public int Total => Inside + Incoming + EvolutionExtra;
}

// 순수 계산 — 세션·유닛 상태를 읽는 부분은 RoomPopulation이 한다.
public static class RoomPopulationMath
{
	// 한 유닛이 한 번의 명령으로 집계 방을 옮기는 변화. From/To가 default(null·0)이면 그쪽에는 집계되지 않는다.
	public readonly struct Shift<T>
	{
		public readonly int Population;
		public readonly T From;
		public readonly T To;

		public Shift(int population, T from, T to)
		{
			Population = Math.Max(0, population);
			From = from;
			To = to;
		}
	}

	// 승인한 이동이 다른 방을 향하면 목적 방('이동 중'), 아니면 현재 방('방 내부')에 집계된다. -1은 집계되는 방이 없음.
	public static int CountedRoomId(int currentRoomId, int approvedDestRoomId)
		=> IsIncoming(currentRoomId, approvedDestRoomId) ? approvedDestRoomId : currentRoomId;

	// 경유·같은 방 안 이동·위치 저장만으로는 이동 중이 아니다.
	public static bool IsIncoming(int currentRoomId, int approvedDestRoomId)
		=> approvedDestRoomId >= 0 && approvedDestRoomId != currentRoomId;

	// 이번 명령 묶음을 한꺼번에 반영한 결과를 방별로 검사한다 — 인원이 늘어나는 방이 최대를 넘으면 그 방을 돌려준다(하나라도 부족하면 새 명령 전체 거절).
	// 줄기만 하거나 그대로인 방은 이미 최대를 넘어 있어도 검사하지 않는다(양쪽 5/5 맞교환은 통과, 한쪽만 늘어 6/5가 되면 거절).
	public static bool TryFindOverflow<T>(IReadOnlyDictionary<T, int> totalsBefore, IReadOnlyList<Shift<T>> shifts, Func<T, int> maxOf, out T overflowRoom)
	{
		var delta = new Dictionary<T, int>();
		var comparer = EqualityComparer<T>.Default;
		for (int i = 0; i < shifts.Count; i++)
		{
			Shift<T> s = shifts[i];
			bool hasFrom = !comparer.Equals(s.From, default);
			bool hasTo = !comparer.Equals(s.To, default);
			if (hasFrom && hasTo && comparer.Equals(s.From, s.To)) continue; // 같은 방에 계속 집계 — 변화 없음
			if (hasFrom) delta[s.From] = (delta.TryGetValue(s.From, out int f) ? f : 0) - s.Population;
			if (hasTo) delta[s.To] = (delta.TryGetValue(s.To, out int t) ? t : 0) + s.Population;
		}

		foreach (var kv in delta)
		{
			if (kv.Value <= 0) continue;
			int before = totalsBefore != null && totalsBefore.TryGetValue(kv.Key, out int b) ? b : 0;
			if (before + kv.Value > maxOf(kv.Key))
			{
				overflowRoom = kv.Key;
				return true;
			}
		}
		overflowRoom = default;
		return false;
	}

	// 진화 시작 검사용 — 이 유닛이 지금 다른 방에 집계 중이면(타 방 이동 승인) 현재 방에 다시 포함돼야 하므로 그 인구를 더해 '이 유닛이 머무는 경우'의 방 인원수를 돌려준다.
	public static int TotalIfUnitStays(int roomTotal, int unitPopulation, bool unitCountedElsewhere)
		=> roomTotal + (unitCountedElsewhere ? Math.Max(0, unitPopulation) : 0);
}
