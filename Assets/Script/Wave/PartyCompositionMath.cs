using System;
using System.Collections.Generic;

namespace GrimArchive.Wave
{
	// 순수 계산 — 난수는 [0,1)을 돌려주는 함수로 주입한다.
	public static class PartyCompositionMath
	{
		public static T PickWeighted<T>(IReadOnlyList<T> items, Func<T, float> weightOf, Func<float> rand) => PartyRandom.PickWeighted(items, weightOf, rand);

		// 이전 웨이브 생존자가 같은 종류 슬롯부터 채우고, 계획에 없던 종류도 가장 많이 남은 슬롯 하나씩을 줄여 규모를 넘지 않게 한다.
		// 반환값은 새로 스폰할 인원, surplusSurvivors는 규모를 넘겨 합류하는 생존자 수(버리지 않는다).
		public static List<UnitCount> ApplySurvivors(IReadOnlyList<UnitCount> planned, IReadOnlyList<string> survivorTypes, out int surplusSurvivors)
		{
			var plans = new List<PartyPlan>(1);
			var plan = new PartyPlan();
			foreach (var m in planned) plan.Members.Add(m);
			plans.Add(plan);

			var split = DistributeSurvivors(plans, survivorTypes);
			surplusSurvivors = split.Surplus;
			return split.Spawn[0];
		}

		public sealed class SurvivorSplit
		{
			public List<int>[] SurvivorsByParty;  // 파티마다 합류할 생존자의 번호(입력 순서 기준)
			public List<UnitCount>[] Spawn;       // 파티마다 새로 스폰할 인원
			public int Surplus;                   // 어느 파티의 빈자리에도 못 들어가 규모를 넘겨 첫 파티에 합류하는 생존자 수
		}

		// 정규 침공의 파티들이 계획 인원의 빈자리를 생존자로 먼저 채운다 — 같은 종류 슬롯이 남은 첫 파티부터, 종류가 안 맞으면 남은 자리가 가장 많은 슬롯 하나씩을 줄인다.
		// 모든 자리가 차면 남은 생존자는 규모를 넘겨 첫 파티에 합류한다(파티가 웨이브마다 불어나지 않게 하는 상한은 계획 인원이다).
		public static SurvivorSplit DistributeSurvivors(IReadOnlyList<PartyPlan> plans, IReadOnlyList<string> survivorTypes)
		{
			int n = plans.Count;
			var need = new List<(UnitCount unit, int remaining)>[n];
			var split = new SurvivorSplit { SurvivorsByParty = new List<int>[n], Spawn = new List<UnitCount>[n] };
			for (int p = 0; p < n; p++)
			{
				need[p] = new List<(UnitCount, int)>();
				foreach (var m in plans[p].Members) need[p].Add((m, m.Count));
				split.SurvivorsByParty[p] = new List<int>();
			}

			var unmatched = new List<int>();
			if (survivorTypes != null)
			{
				for (int i = 0; i < survivorTypes.Count; i++)
				{
					bool matched = false;
					for (int p = 0; p < n && !matched; p++)
						if (TryConsume(need[p], survivorTypes[i])) { split.SurvivorsByParty[p].Add(i); matched = true; }
					if (!matched) unmatched.Add(i);
				}
			}

			foreach (int i in unmatched)
			{
				int bestParty = -1, bestIndex = -1, bestRemaining = 0;
				for (int p = 0; p < n; p++)
					for (int k = 0; k < need[p].Count; k++)
						if (need[p][k].remaining > bestRemaining) { bestParty = p; bestIndex = k; bestRemaining = need[p][k].remaining; }

				if (bestParty < 0) { split.Surplus++; if (n > 0) split.SurvivorsByParty[0].Add(i); continue; }
				need[bestParty][bestIndex] = (need[bestParty][bestIndex].unit, need[bestParty][bestIndex].remaining - 1);
				split.SurvivorsByParty[bestParty].Add(i);
			}

			for (int p = 0; p < n; p++)
			{
				split.Spawn[p] = new List<UnitCount>();
				foreach (var (unit, remaining) in need[p])
					if (remaining > 0) split.Spawn[p].Add(new UnitCount(unit.UnitType, remaining, unit.Strong));
			}
			return split;
		}

		// 같은 종류 슬롯이 남았으면 하나를 줄인다 — 일반 슬롯을 먼저 쓰고 강한 슬롯은 남겨 새로 스폰하게 한다.
		static bool TryConsume(List<(UnitCount unit, int remaining)> need, string type)
		{
			int strongIndex = -1;
			for (int k = 0; k < need.Count; k++)
			{
				if (need[k].unit.UnitType != type || need[k].remaining <= 0) continue;
				if (need[k].unit.Strong) { if (strongIndex < 0) strongIndex = k; continue; }
				need[k] = (need[k].unit, need[k].remaining - 1);
				return true;
			}
			if (strongIndex < 0) return false;
			need[strongIndex] = (need[strongIndex].unit, need[strongIndex].remaining - 1);
			return true;
		}

		public static int Total(IReadOnlyList<UnitCount> list)
		{
			int n = 0;
			foreach (var m in list) n += m.Count;
			return n;
		}
	}
}
