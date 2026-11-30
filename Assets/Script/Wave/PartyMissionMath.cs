using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 정규 침공의 파티 수·우선 임무(보스 재공략·새 점령)·일반 임무 확률(파티 구성 v0.9 2-5, 3장). 순수 계산 — 난수는 [0,1)을 돌려주는 함수로 주입한다.

	// 위험도 기준점의 출발 파티 수 비중 — Weights[i]는 (i+1)개 파티가 출발할 비중이다(1·2·3파티 가능 구간이 겹칠 수 있다).
	public sealed class DangerCountWeights
	{
		public float Danger;
		public readonly List<float> Weights = new List<float>();
	}

	public static class PartyCountMath
	{
		// 현재 위험도에서 출발 파티 수를 정한다. 기준점 사이는 비중을 선형 보간하고, 1파티 비중이 0이면 최소 2파티가 출발한다(비중 0인 개수는 뽑히지 않는다).
		// 어떤 비중도 없으면 1파티.
		public static int Pick(IReadOnlyList<DangerCountWeights> anchors, float danger, Func<float> rand, int maxParties = 8)
		{
			List<float> weights = Evaluate(anchors, danger);
			var options = new List<(int count, float weight)>();
			for (int i = 0; i < weights.Count && i + 1 <= maxParties; i++)
				if (weights[i] > 0f) options.Add((i + 1, weights[i]));
			if (options.Count == 0) return 1;
			return PartyRandom.PickWeighted(options, o => o.weight, rand).count;
		}

		public static List<float> Evaluate(IReadOnlyList<DangerCountWeights> anchors, float danger)
		{
			var result = new List<float>();
			if (anchors == null || anchors.Count == 0) return result;

			DangerCountWeights a = anchors[0], b = anchors[0];
			if (danger >= anchors[anchors.Count - 1].Danger) a = b = anchors[anchors.Count - 1];
			else if (danger > anchors[0].Danger)
			{
				for (int i = 1; i < anchors.Count; i++)
				{
					if (danger > anchors[i].Danger) continue;
					a = anchors[i - 1];
					b = anchors[i];
					break;
				}
			}

			int n = Math.Max(a.Weights.Count, b.Weights.Count);
			for (int i = 0; i < n; i++)
			{
				float av = i < a.Weights.Count ? a.Weights[i] : 0f, bv = i < b.Weights.Count ? b.Weights[i] : 0f;
				result.Add(PartyDangerMath.Between(av, bv, a.Danger, b.Danger, danger));
			}
			return result;
		}
	}

	public struct PriorityMissionContext
	{
		public int TotalParties;
		public bool BossNeeded;                  // 보스 재공략이 필요하다
		public int OccupyDestinations;           // 새 점령 파티가 필요한 신규 목적지 수
		public bool OccupyProgressReported;      // 복귀자가 확인한 점령 진척이 외부에 보고됨 — 목적지 수가 같아도 점령 확률을 낮춘다
		public float BossBaseWeight;             // 한 자리 경쟁 시 보스 한 건의 기본 비중(점령지 한 곳보다 높게 둔다)
		public float OccupyBaseWeight;
		public float OccupyExtraDestinationBonus; // 목적지가 하나 늘 때마다 점령 비중에 더하는 비율
		public float ReportedProgressFactor;     // 보고된 진척이 있을 때 점령 비중에 곱하는 값(0~1)
		public IReadOnlyList<float> BossPartyCountWeights; // 점령 배정이 없을 때 같은 보스를 공략할 파티 수 비중(0번 = 1파티)
	}

	public struct PriorityMissionResult
	{
		public int Boss, Occupy, General;
	}

	public static class PriorityMissionMath
	{
		// 보스 재공략·새 점령을 우선 배정하고 남은 파티 수를 일반 파티로 돌린다(3-1·3-2).
		// 둘 다 필요하면 자리가 둘 이상일 때 한 파티씩, 한 자리면 비중으로 고른다(점령 확률이 보스보다 높아지는 역전도 허용). 보스·점령이 자리를 모두 쓰면 일반 임무 판정은 생략된다.
		public static PriorityMissionResult Assign(in PriorityMissionContext c, Func<float> rand)
		{
			var r = new PriorityMissionResult();
			int total = Math.Max(0, c.TotalParties);
			bool occupyNeeded = c.OccupyDestinations > 0;
			if (total == 0) return r;

			if (c.BossNeeded && occupyNeeded)
			{
				if (total >= 2) { r.Boss = 1; r.Occupy = 1; }
				else
				{
					float boss = Math.Max(0f, c.BossBaseWeight);
					float occupy = OccupyWeight(c);
					if (boss + occupy <= 0f) boss = 1f;
					if (rand() * (boss + occupy) < boss) r.Boss = 1; else r.Occupy = 1;
				}
			}
			else if (c.BossNeeded)
			{
				r.Boss = PickBossParties(c.BossPartyCountWeights, total, rand);
			}
			else if (occupyNeeded)
			{
				r.Occupy = Math.Min(total, c.OccupyDestinations); // 새 거점마다 별도 점령 파티
			}

			r.General = total - r.Boss - r.Occupy;
			return r;
		}

		static float OccupyWeight(in PriorityMissionContext c)
		{
			float w = Math.Max(0f, c.OccupyBaseWeight) * (1f + Math.Max(0f, c.OccupyExtraDestinationBonus) * Math.Max(0, c.OccupyDestinations - 1));
			return c.OccupyProgressReported ? w * Mathf.Clamp01(c.ReportedProgressFactor) : w;
		}

		// 점령 배정이 없을 때 같은 보스를 공략하는 파티 수 — 위험도 상한이 허용하는 만큼(비중이 없으면 1파티).
		static int PickBossParties(IReadOnlyList<float> weights, int total, Func<float> rand)
		{
			if (weights == null || weights.Count == 0) return 1;
			var options = new List<(int count, float weight)>();
			for (int i = 0; i < weights.Count && i + 1 <= total; i++)
				if (weights[i] > 0f) options.Add((i + 1, weights[i]));
			return options.Count == 0 ? 1 : PartyRandom.PickWeighted(options, o => o.weight, rand).count;
		}
	}

	// 일반 임무 확률 입력 — 편성 시점에 외부에 기록된 값만 쓴다(3-3).
	public struct GeneralMissionContext
	{
		public float Danger, Interest;           // 던전 전체 위험도·전체 흥미도
		public int KnownNormalRooms;             // 기록된 일반 방 수(새 일반 방의 문이 보고되면 호출부가 분자·분모에 한 번씩 더해 넘긴다)
		public int UnfinishedNormalRooms;        // 미완료 일반 방 수(미확인 타일이 남은 방도 1개, 확인된 보스방 제외)
		public float RecoverableInterest;        // 회수 가능한 미회수 대상의 기록 흥미도 합
		public float TotalInterest;              // 전체 흥미도
		public float MopUpDangerSum;             // T = 일반 소탕 가능 몬스터의 기록 위험도 합
		public float MopUpSpeciesMax;            // M = 특정 소탕 가능 종류 중 종류별 기록 위험도 합의 최댓값
		public bool HasSpeciesRecords;           // 몬스터 종류 기록이 있다 — 없으면 위험도 기록만으로 소탕을 발급하지 않는다
		public bool AllWipedException;           // 종류 기록 없이 전멸이 확인된 경우 — 일정 수량 소탕만 후보로 허용(종류가 보고될 때까지 유지)
	}

	public static class GeneralMissionMath
	{
		// 4개 일반 임무의 선택 비중(합 1, 발급 가능한 임무가 없으면 빈 사전).
		// 임무군: 소탕 몫 = 위험도/(위험도+흥미도), 탐색·회수 몫 = 흥미도/(위험도+흥미도). 탐색 비교값 = 미완료 방/기록 방, 회수 비교값 = 회수 가능 흥미도/전체 흥미도로 두 몫을 나눈다.
		// 소탕: 특정 몬스터 M/T, 일정 수량 1−M/T. 후보가 하나면 그 몫 전부, 비교값이 모두 0이면 균등.
		public static Dictionary<MissionKind, float> Shares(in GeneralMissionContext c)
		{
			bool explore = c.UnfinishedNormalRooms > 0;
			bool recover = c.RecoverableInterest > 0f;
			bool specific = c.HasSpeciesRecords && c.MopUpSpeciesMax > 0f;
			bool fixedKills = c.HasSpeciesRecords || c.AllWipedException;

			float danger = Math.Max(0f, c.Danger), interest = Math.Max(0f, c.Interest);
			float killGroup = danger + interest > 0f ? danger / (danger + interest) : 0.5f;
			float findGroup = 1f - killGroup;

			var shares = new Dictionary<MissionKind, float>();

			// 탐색·회수 안의 배분
			float e = c.KnownNormalRooms > 0 ? c.UnfinishedNormalRooms / (float)c.KnownNormalRooms : 0f;
			float r = c.TotalInterest > 0f ? c.RecoverableInterest / c.TotalInterest : 0f;
			if (explore && recover)
			{
				float sum = e + r;
				float exploreShare = sum > 0f ? e / sum : 0.5f;
				shares[MissionKind.Explore] = findGroup * exploreShare;
				shares[MissionKind.Recover] = findGroup * (1f - exploreShare);
			}
			else if (explore) shares[MissionKind.Explore] = findGroup;
			else if (recover) shares[MissionKind.Recover] = findGroup;

			// 소탕 안의 배분
			if (specific && fixedKills)
			{
				float ratio = c.MopUpDangerSum > 0f ? Mathf.Clamp01(c.MopUpSpeciesMax / c.MopUpDangerSum) : 0.5f;
				shares[MissionKind.MopUpSpecific] = killGroup * ratio;
				shares[MissionKind.MopUpFixed] = killGroup * (1f - ratio);
			}
			else if (fixedKills) shares[MissionKind.MopUpFixed] = killGroup;

			float total = 0f;
			foreach (var kv in shares) total += kv.Value;
			var normalized = new Dictionary<MissionKind, float>();
			if (total <= 0f) return normalized;
			foreach (var kv in shares) if (kv.Value > 0f) normalized[kv.Key] = kv.Value / total;
			return normalized;
		}
	}
}
