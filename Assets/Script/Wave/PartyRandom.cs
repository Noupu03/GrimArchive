using System;
using System.Collections.Generic;

namespace GrimArchive.Wave
{
	// 편성 추첨 공용 — 난수는 [0,1)을 돌려주는 함수로 주입한다(테스트가 고정 시퀀스를 넣는다).
	public static class PartyRandom
	{
		// 가중치가 전부 0 이하면 균등 추첨. 후보가 없으면 default.
		public static T PickWeighted<T>(IReadOnlyList<T> items, Func<T, float> weightOf, Func<float> rand)
		{
			if (items == null || items.Count == 0) return default;
			float total = 0f;
			foreach (var it in items) total += Math.Max(0f, weightOf(it));
			if (total <= 0f) return items[Math.Min(items.Count - 1, (int)(rand() * items.Count))];

			float r = rand() * total;
			foreach (var it in items)
			{
				r -= Math.Max(0f, weightOf(it));
				if (r < 0f) return it;
			}
			return items[items.Count - 1];
		}
	}
}
