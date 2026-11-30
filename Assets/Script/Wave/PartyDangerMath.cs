using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 위험도 기준점 사이 보간과 소수 정수화(파티 구성 v0.9 2-6-4·2-7). 순수 계산 — 난수는 [0,1)을 돌려주는 함수로 주입한다.
	public static class PartyDangerMath
	{
		// 현재 위험도는 소수점을 버린 정수이며 999를 넘어도 계속 계산한다.
		public static int WholeDanger(float danger) => Mathf.Max(0, Mathf.FloorToInt(danger));

		// 사이 비율 = 앞 비율 + (뒤 비율 − 앞 비율) × (현재 위험도 − 앞 위험도) ÷ (뒤 위험도 − 앞 위험도).
		public static float Between(float prev, float next, float prevDanger, float nextDanger, float danger)
		{
			if (nextDanger <= prevDanger) return next;
			return prev + (next - prev) * (danger - prevDanger) / (nextDanger - prevDanger);
		}

		// 기준점(위험도 오름차순)에서 현재 위험도의 값. 첫 기준점 이전은 첫 값, 마지막 기준점 이후는 마지막 값을 유지한다. 기준점이 없으면 fallback.
		public static float Evaluate(IReadOnlyList<DangerValue> anchors, float danger, float fallback = 0f)
		{
			if (anchors == null || anchors.Count == 0) return fallback;
			if (danger <= anchors[0].Danger) return anchors[0].Value;
			for (int i = 1; i < anchors.Count; i++)
			{
				if (danger > anchors[i].Danger) continue;
				return Between(anchors[i - 1].Value, anchors[i].Value, anchors[i - 1].Danger, anchors[i].Danger, danger);
			}
			return anchors[anchors.Count - 1].Value;
		}

		// 클래스 비율표 보간 — 각 클래스에 변화량 비례를 반영한다(위험도 100→200, 115는 15% 지점). 한쪽 기준점에 없는 클래스는 0으로 본다. 반환 값은 그대로(합 100 보정은 호출부).
		public static Dictionary<string, float> EvaluateRatios(IReadOnlyList<DangerRatios> anchors, float danger)
		{
			var result = new Dictionary<string, float>();
			if (anchors == null || anchors.Count == 0) return result;

			if (danger <= anchors[0].Danger) return new Dictionary<string, float>(anchors[0].Values);
			for (int i = 1; i < anchors.Count; i++)
			{
				if (danger > anchors[i].Danger) continue;
				DangerRatios a = anchors[i - 1], b = anchors[i];
				foreach (var key in Union(a.Values.Keys, b.Values.Keys))
				{
					a.Values.TryGetValue(key, out float av);
					b.Values.TryGetValue(key, out float bv);
					result[key] = Between(av, bv, a.Danger, b.Danger, danger);
				}
				return result;
			}
			return new Dictionary<string, float>(anchors[anchors.Count - 1].Values);
		}

		static IEnumerable<string> Union(IEnumerable<string> a, IEnumerable<string> b)
		{
			var seen = new HashSet<string>();
			foreach (var k in a) if (seen.Add(k)) yield return k;
			foreach (var k in b) if (seen.Add(k)) yield return k;
		}

		// 소수 목표를 정수로 — 소수 부분을 올림 확률로 쓴다(2.4명은 2명 60%·3명 40%, 8.2명은 8명 80%·9명 20%).
		public static int RollRounded(float value, Func<float> rand)
		{
			if (value <= 0f) return 0;
			int floor = Mathf.FloorToInt(value);
			float fraction = value - floor;
			return floor + (fraction > 0f && rand() < fraction ? 1 : 0);
		}
	}
}
