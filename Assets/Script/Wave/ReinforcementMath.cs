using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 점령 거점의 충원·전출 계산(파티 구성 v0.9 4장, 부록 A-3·C). 순수 계산 — 난수는 [0,1)을 돌려주는 함수로 주입한다.
	// 거점 부족분은 인구수, 클래스 배분은 유닛 개체 수로 센다(부록 C) — 큰 유닛 하나가 2인구여도 유닛 수는 1이다.

	// 주둔 거점 하나의 충원 상태. HaveByClass·TargetByClass는 유닛 개체 수다.
	public sealed class GarrisonSlot
	{
		public int Id;
		public bool IsFront;
		public int Capacity;               // 주둔 정원(인구수)
		public int Belonging;              // 소속 생존 인구(복귀 예정 외출자 포함, 시체·방문자 제외)
		public int AssignedIncoming;       // 이미 이 거점으로 배정돼 이동 중인 충원 인구
		public readonly Dictionary<string, int> HaveByClass = new Dictionary<string, int>();   // 확보 개체 수(생존·복귀 예정·도착 예정)
		public readonly Dictionary<string, int> TargetByClass = new Dictionary<string, int>(); // 컨셉별 목표 개체 수

		// 부족분 = 주둔 정원 − 소속 생존 인구 − 이미 배정된 인구. 각 인원은 한 번만 포함한다.
		public int Shortfall => Math.Max(0, Capacity - Belonging - AssignedIncoming);

		// 정원 대비 확보 인구 비율 — 충족률이 낮은 거점부터 채운다.
		public float FillRatio => Capacity <= 0 ? 1f : (Belonging + AssignedIncoming) / (float)Capacity;

		public int Have(string cls) => HaveByClass.TryGetValue(cls, out int n) ? n : 0;
		public int Target(string cls) => TargetByClass.TryGetValue(cls, out int n) ? n : 0;
	}

	public readonly struct ReinforcementOrder
	{
		public readonly GarrisonSlot Garrison;
		public readonly string ClassName;
		public readonly string UnitType;
		public readonly int Population;
		public readonly bool FromRear; // 후방 파티에서 전출(true) 또는 던전 밖 외부 충원(false)

		public ReinforcementOrder(GarrisonSlot garrison, string className, string unitType, int population, bool fromRear)
		{
			Garrison = garrison;
			ClassName = className;
			UnitType = unitType;
			Population = population;
			FromRear = fromRear;
		}
	}

	public static class ReinforcementMath
	{
		public const float ExternalLimitRatio = 0.20f; // 같은 컨셉 거점 주둔 정원 합계의 20%
		public const float RearTransferRatio = 0.60f;  // 후방에서 전출해 받는 전방 거점 정원의 60%까지
		public const int ExternalCyclePeriod = 2;      // 같은 컨셉의 첫 주둔 거점 건설 시작 뒤 정규 침공 2회마다

		// 외부 충원 주기 — 건설 시작 뒤 센 정규 침공 횟수(한 침공에 여러 파티가 와도 1회, 특수 습격 제외)가 2의 배수일 때만 이번 회차에 보낼 수 있다.
		// 사례 19: 3번째 침공 뒤 건설 시작 → 5번째(2회째)·7번째(4회째)에 계산한다.
		public static bool IsExternalCycle(int regularInvasionsSinceFirstConstruction)
			=> regularInvasionsSinceFirstConstruction > 0 && regularInvasionsSinceFirstConstruction % ExternalCyclePeriod == 0;

		// 컨셉별 한도 = 같은 컨셉 거점들의 주둔 정원 합계 × 20%(소수점 버림). 부족분이 있고 계산 결과가 0이면 최소 1인구. 건너뛴 한도는 이월하지 않는다.
		public static int ExternalLimit(int totalCapacityOfConcept, int totalShortfall)
		{
			int limit = Mathf.FloorToInt(Math.Max(0, totalCapacityOfConcept) * ExternalLimitRatio + 1e-4f);
			return totalShortfall > 0 ? Math.Max(1, limit) : limit;
		}

		// 후방 전출 목표 = 전방 정원의 60%(소수점 버림). 이미 확보한 인구(소속 + 배정)를 빼고 더 보낼 인구를 돌려준다(부록 A-3: 정원 10·기존 4·이동 중 2 → 목표 6, 확보 6, 추가 0).
		public static int RearTransferNeed(GarrisonSlot front)
		{
			int target = Mathf.FloorToInt(Math.Max(0, front.Capacity) * RearTransferRatio + 1e-4f);
			return Math.Max(0, target - front.Belonging - front.AssignedIncoming);
		}

		// 갈림길 전방 후보 중 충족률(확보 인구 ÷ 정원)이 낮은 거점부터. 비율이 같으면 이번 배정 순서를 무작위로 정한다. 부족분이 없는 거점은 제외한다.
		public static GarrisonSlot PickFront(IReadOnlyList<GarrisonSlot> fronts, Func<float> rand)
		{
			var open = new List<GarrisonSlot>();
			float best = float.MaxValue;
			foreach (var f in fronts)
			{
				if (f == null || f.Shortfall <= 0) continue;
				float ratio = f.FillRatio;
				if (ratio < best - 1e-6f) { best = ratio; open.Clear(); open.Add(f); }
				else if (Math.Abs(ratio - best) <= 1e-6f) open.Add(f);
			}
			return open.Count == 0 ? null : open[Math.Min(open.Count - 1, (int)(rand() * open.Count))];
		}

		// 거점 안에서 확보 개체 수 ÷ 목표 개체 수가 낮은 클래스부터(8/10과 1/4이면 1/4). 목표를 채운 클래스는 제외하고, 같은 비율이면 목록 앞쪽.
		public static string PickClass(GarrisonSlot garrison, IReadOnlyCollection<string> allowedClasses)
		{
			string best = null;
			float bestRatio = float.MaxValue;
			foreach (var kv in garrison.TargetByClass)
			{
				if (kv.Value <= 0 || (allowedClasses != null && !Contains(allowedClasses, kv.Key))) continue;
				if (garrison.Have(kv.Key) >= kv.Value) continue;
				float ratio = garrison.Have(kv.Key) / (float)kv.Value;
				if (ratio < bestRatio - 1e-6f) { bestRatio = ratio; best = kv.Key; }
			}
			return best;
		}

		static bool Contains(IReadOnlyCollection<string> list, string value)
		{
			foreach (var s in list) if (s == value) return true;
			return false;
		}

		// 합류 후 점령 파티 전체의 예상 개체 수로 힐러 상한을 본다 — 손실로 기존 힐러 비율이 이미 상한을 넘었으면 기존 힐러는 남고 추가 힐러만 막는다(사례 20: 총 6명이 될 파티에 힐러가 이미 2명이면 상한 2).
		public static bool CanAddHealer(int expectedTotalUnitsAfterJoin, int currentPrimaryHealers) => currentPrimaryHealers < PartyShapeMath.HealerCap(expectedTotalUnitsAfterJoin);

		// 외부 충원 계획 — 이번 회차 한도 안에서 전방 거점을 먼저 채우고 남은 한도로 후방을 채운다. 한 명씩 배정할 때마다 거점·클래스 비율을 다시 비교한다.
		// pickUnit(거점, 클래스, 남은 인구)은 그 클래스에서 남은 인구에 맞는 유닛 한 명(종류·인구수)을 돌려준다(큰 유닛이 못 들어가면 같은 클래스의 작은 유닛, 없으면 null → 그 클래스는 이번에 건너뜀).
		public static List<ReinforcementOrder> PlanExternal(IReadOnlyList<GarrisonSlot> fronts, IReadOnlyList<GarrisonSlot> rears, int limit,
			Func<GarrisonSlot, string, int, (string unitType, int pop)?> pickUnit, Func<float> rand)
		{
			var orders = new List<ReinforcementOrder>();
			int remaining = Math.Max(0, limit);

			PlanGroup(fronts, false, ref remaining, orders, pickUnit, rand);
			PlanGroup(rears, true, ref remaining, orders, pickUnit, rand);
			return orders;
		}

		static void PlanGroup(IReadOnlyList<GarrisonSlot> group, bool rearGroup, ref int remaining, List<ReinforcementOrder> orders, Func<GarrisonSlot, string, int, (string unitType, int pop)?> pickUnit, Func<float> rand)
		{
			var skipped = new HashSet<GarrisonSlot>();
			while (remaining > 0)
			{
				var candidates = new List<GarrisonSlot>();
				foreach (var g in group) if (g != null && !skipped.Contains(g) && g.Shortfall > 0) candidates.Add(g);
				GarrisonSlot garrison = PickFront(candidates, rand);
				if (garrison == null) return;

				int room = Math.Min(remaining, garrison.Shortfall);
				bool placed = false;
				var triedClasses = new HashSet<string>();
				while (!placed)
				{
					string cls = PickClassExcluding(garrison, triedClasses);
					if (cls == null) break;
					triedClasses.Add(cls);

					var pick = pickUnit(garrison, cls, room);
					if (!pick.HasValue || pick.Value.pop <= 0 || pick.Value.pop > room) continue;

					orders.Add(new ReinforcementOrder(garrison, cls, pick.Value.unitType, pick.Value.pop, false));
					garrison.AssignedIncoming += pick.Value.pop;
					garrison.HaveByClass[cls] = garrison.Have(cls) + 1;
					remaining -= pick.Value.pop;
					placed = true;
				}
				if (!placed) skipped.Add(garrison); // 맞는 후보가 없으면 남은 한도는 쓰지 않고 다음 거점을 본다
			}
		}

		static string PickClassExcluding(GarrisonSlot garrison, HashSet<string> excluded)
		{
			string best = null;
			float bestRatio = float.MaxValue;
			foreach (var kv in garrison.TargetByClass)
			{
				if (kv.Value <= 0 || excluded.Contains(kv.Key) || garrison.Have(kv.Key) >= kv.Value) continue;
				float ratio = garrison.Have(kv.Key) / (float)kv.Value;
				if (ratio < bestRatio - 1e-6f) { bestRatio = ratio; best = kv.Key; }
			}
			return best;
		}
	}
}
