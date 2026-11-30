using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 실제 출발한 정규 파티의 컨셉 출발 기록(2-6-1 표2) — 같은 컨셉이 연속으로 출발한 횟수만 든다.
	// 같은 컨셉이 두 번 연속 출발하면 바로 다음 편성부터 감소 1회, 추가 반복마다 1회씩 늘고(상한 없음) 다른 컨셉이 나오면 해제한다.
	public sealed class ConceptHistory
	{
		public PartyConcept? Last { get; private set; }
		public int Streak { get; private set; }

		// 감소 횟수 = 연속 출발 − 1. 마지막 컨셉에만 걸린다.
		public int ReductionsFor(PartyConcept concept) => Last.HasValue && Last.Value == concept ? Math.Max(0, Streak - 1) : 0;

		// 정규 파티가 실제 출발한 순서대로 한 번씩 부른다. 한 컨셉만 가능해 100%로 나간 출발(forcedSingle)은 기존 감소 횟수를 보존하고 새로 늘리지 않는다.
		// 정규 주기 밖의 특수 습격은 호출하지 않는다(정규 이력을 늘리거나 초기화하지 않음).
		public void RecordDeparture(PartyConcept concept, bool forcedSingle)
		{
			if (Last.HasValue && Last.Value == concept)
			{
				if (!forcedSingle) Streak++;
				return;
			}
			Last = concept; // 다른 컨셉이 나옴 — 이전 컨셉의 감소를 풀고 새 컨셉을 첫 출현으로 기록한다
			Streak = 1;
		}

		public void Reset() { Last = null; Streak = 0; }

		// 같은 침공의 앞 파티 결과를 바로 반영하려고 계획을 세우는 동안만 쓰는 복사본 — 실제 출발 기록은 따로 남는다.
		public ConceptHistory Clone() => new ConceptHistory { Last = Last, Streak = Streak };
	}

	public static class PartyConceptSelector
	{
		public const float ReductionPerStep = 0.10f; // 연속 출발 한 번마다 기본 비중의 10%

		// 후보 컨셉의 실제 선택 비중. 연속 출발한 컨셉은 기본 비중 × 10% × 감소 횟수를 줄이고, 감소분은 다른 후보에 기존 비중대로 나눈다(예: 모험가 60·용병 40, 모험가 2연속 → 54·46).
		// 비중 0 이하인 후보(등장 불가·기본 비중 0%)는 제외하고, 한 후보만 남으면 100%다.
		public static List<(PartyConcept concept, float weight)> EffectiveWeights(IReadOnlyList<(PartyConcept concept, float baseWeight)> candidates, ConceptHistory history)
		{
			var live = new List<(PartyConcept concept, float baseWeight)>();
			foreach (var c in candidates) if (c.baseWeight > 0f) live.Add(c);

			var result = new List<(PartyConcept, float)>(live.Count);
			if (live.Count == 0) return result;
			if (live.Count == 1) { result.Add((live[0].concept, live[0].baseWeight)); return result; }

			float cut = 0f, otherTotal = 0f;
			int reducedIndex = -1;
			for (int i = 0; i < live.Count; i++)
			{
				int reductions = history != null ? history.ReductionsFor(live[i].concept) : 0;
				if (reductions <= 0) { otherTotal += live[i].baseWeight; continue; }
				reducedIndex = i;
				cut = Math.Min(live[i].baseWeight, live[i].baseWeight * ReductionPerStep * reductions);
			}

			for (int i = 0; i < live.Count; i++)
			{
				float w = live[i].baseWeight;
				if (i == reducedIndex) w -= cut;
				else if (reducedIndex >= 0 && otherTotal > 0f) w += cut * live[i].baseWeight / otherTotal;
				result.Add((live[i].concept, w));
			}
			return result;
		}

		// 컨셉을 고른다. forcedSingle = 후보가 한 컨셉뿐이라 100%로 나간 경우(기록에서 감소 횟수를 늘리지 않는다).
		public static bool TryPick(IReadOnlyList<(PartyConcept concept, float baseWeight)> candidates, ConceptHistory history, Func<float> rand, out PartyConcept picked, out bool forcedSingle)
		{
			picked = default;
			forcedSingle = false;
			var weights = EffectiveWeights(candidates, history);
			if (weights.Count == 0) return false;

			forcedSingle = weights.Count == 1;
			picked = PartyRandom.PickWeighted(weights, w => w.weight, rand).concept;
			return true;
		}
	}
}
