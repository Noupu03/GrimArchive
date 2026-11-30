using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 침공 전체의 강한 유닛 목표 계산과 파티별 배분(파티 구성 v0.9 2-7). 순수 계산 — 난수는 [0,1)을 돌려주는 함수로 주입한다.
	// 강한 유닛 = 현재 위험도·컨셉에서 높은 전력을 맡도록 지정한 파티원(정예·베테랑 등 이름은 콘텐츠 표). 이미 정한 파티 인원 안에 포함한다.
	public static class StrongUnitMath
	{
		public const float MaxScaleTargetRatio = 0.8f; // 최대 규모의 목표는 기준의 80%

		// 기준 인원 = 최소 규모의 평균 총인원 × 해당 위험도의 강한 유닛 기본 비율(예: 평균 41명 × 25% = 10.25명).
		public static float BaseTarget(float averageTotalAtMinScale, float strongRatio) => Mathf.Max(0f, averageTotalAtMinScale) * Mathf.Max(0f, strongRatio);

		// 최소~최대 파티 수 전체에서 한 번 보정한다 — 최대 규모의 목표는 기준의 80%이고 사이는 선형(4·6·8파티의 목표가 10·9·8명).
		public static float ScaledTarget(float baseTarget, int partyCount, int minParties, int maxParties, float maxScale = MaxScaleTargetRatio)
		{
			if (maxParties <= minParties) return baseTarget;
			float t = Mathf.Clamp01((partyCount - minParties) / (float)(maxParties - minParties));
			return baseTarget * (1f - (1f - maxScale) * t);
		}

		// 컨셉 출현 확률과 인원별 편성 확률로 구한 한 파티의 평균 인원.
		public static float ExpectedPartySize(IReadOnlyList<(float conceptWeight, IReadOnlyList<SizeOption> sizes)> concepts)
		{
			float total = 0f, expected = 0f;
			foreach (var (conceptWeight, sizes) in concepts)
			{
				if (conceptWeight <= 0f || sizes == null) continue;
				float sizeWeight = 0f, sizeSum = 0f;
				foreach (var s in sizes) { if (s.Weight <= 0f) continue; sizeWeight += s.Weight; sizeSum += s.Weight * s.Size; }
				if (sizeWeight <= 0f) continue;
				total += conceptWeight;
				expected += conceptWeight * (sizeSum / sizeWeight);
			}
			return total > 0f ? expected / total : 0f;
		}

		// 파티마다 빈자리(강한 유닛이 될 수 있는 자리)의 후보 비율 목록을 받아 목표 인원을 나눈다 — 파티별로 고른 자리 번호를 돌려준다.
		// 첫 배정: 목표가 가능한 파티 수보다 적으면 서로 다른 가능 파티를 동률로 추첨, 충분하면 가능한 각 파티에 먼저 1명. 추가 배정: 파티별로 남은 빈자리의 후보 비율 합산(5명·2명 파티가 1명씩 받은 뒤 자리별 비율이 같으면 4:1)대로 한 명씩, 찬 자리는 제외.
		public static List<int>[] Allocate(int target, IReadOnlyList<IReadOnlyList<float>> slotRatiosPerParty, Func<float> rand)
		{
			int n = slotRatiosPerParty.Count;
			var picks = new List<int>[n];
			var taken = new HashSet<int>[n];
			for (int i = 0; i < n; i++) { picks[i] = new List<int>(); taken[i] = new HashSet<int>(); }
			if (target <= 0 || n == 0) return picks;

			var able = new List<int>();
			for (int i = 0; i < n; i++) if (RemainingWeight(slotRatiosPerParty[i], taken[i]) > 0f) able.Add(i);
			if (able.Count == 0) return picks;

			int remaining = target;
			var first = new List<int>(able);
			if (target < able.Count)
			{
				// 서로 다른 가능 파티를 동률로 추첨한다(목표 수만큼 비복원 추출).
				var chosen = new List<int>();
				while (chosen.Count < target && first.Count > 0)
				{
					int idx = Math.Min(first.Count - 1, (int)(rand() * first.Count));
					chosen.Add(first[idx]);
					first.RemoveAt(idx);
				}
				first = chosen;
			}
			foreach (int party in first)
			{
				Give(party, slotRatiosPerParty[party], picks[party], taken[party], rand);
				remaining--;
			}

			while (remaining > 0)
			{
				var weights = new List<(int party, float weight)>();
				for (int i = 0; i < n; i++)
				{
					float w = RemainingWeight(slotRatiosPerParty[i], taken[i]);
					if (w > 0f) weights.Add((i, w));
				}
				if (weights.Count == 0) break;
				int party = PartyRandom.PickWeighted(weights, p => p.weight, rand).party;
				Give(party, slotRatiosPerParty[party], picks[party], taken[party], rand);
				remaining--;
			}
			return picks;
		}

		static float RemainingWeight(IReadOnlyList<float> ratios, HashSet<int> taken)
		{
			float sum = 0f;
			for (int i = 0; i < ratios.Count; i++) if (!taken.Contains(i) && ratios[i] > 0f) sum += ratios[i];
			return sum;
		}

		static void Give(int party, IReadOnlyList<float> ratios, List<int> picks, HashSet<int> taken, Func<float> rand)
		{
			var open = new List<(int slot, float weight)>();
			for (int i = 0; i < ratios.Count; i++) if (!taken.Contains(i) && ratios[i] > 0f) open.Add((i, ratios[i]));
			if (open.Count == 0) return;
			int slot = PartyRandom.PickWeighted(open, o => o.weight, rand).slot;
			picks.Add(slot);
			taken.Add(slot);
		}
	}
}
