using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 파티 인원·유형·클래스별 인원·유닛 종류 구성(파티 구성 v0.9 2-6-2~2-6-5). 순수 계산 — 난수는 [0,1)을 돌려주는 함수로 주입한다.
	public static class PartyShapeMath
	{
		// 힐러 상한 = 리더 포함 총인원 ÷ 3(소수점 버림), 2인 파티는 최대 1명(2-6-5 표1).
		public static int HealerCap(int size) => size <= 1 ? 0 : size == 2 ? 1 : size / 3;

		// 편중의 주력 인원 범위 = 과반 최솟값 ~ 총인원−1 (6인 편중은 4명·5명).
		public static int SkewedMinMain(int size) => size / 2 + 1;

		// 혼합에서 한 클래스가 가질 수 있는 최대 인원 — 전체의 절반 이하.
		public static int MixedClassCap(int size) => size / 2;

		// 이 클래스에서 힐러 상한 때문에 뽑을 수 있는 최대 인원. 상한을 받지 않는 비힐러 후보가 있으면 제한이 없고(size), 힐러만 있으면 상한까지다.
		static int ClassCapacity(ClassDef cls, int size)
		{
			if (cls == null || !cls.HasAnyCandidate) return 0;
			return cls.HasNonHealerCandidate ? size : Math.Min(size, HealerCap(size));
		}

		// 한 컨셉이 이 위험도에서 쓸 수 있는 클래스와 비율(0 이하·정의 없는 클래스·후보 없는 클래스는 제외).
		public static List<(ClassDef cls, float weight)> UsableClasses(ConceptDef concept, IReadOnlyDictionary<string, ClassDef> classes, float danger)
		{
			var result = new List<(ClassDef, float)>();
			var ratios = PartyDangerMath.EvaluateRatios(concept.ClassRatios, danger);
			foreach (var kv in ratios)
			{
				if (kv.Value <= 0f || !classes.TryGetValue(kv.Key, out ClassDef cls) || !cls.HasAnyCandidate) continue;
				result.Add((cls, kv.Value));
			}
			return result;
		}

		// 이 인원으로 성립하는 유형. 구성이 불가능한 유형은 후보가 아니다.
		public static List<PartyShapeType> FeasibleTypes(ConceptDef concept, IReadOnlyList<(ClassDef cls, float weight)> usable, int size)
		{
			var types = new List<PartyShapeType>();
			if (size <= 0) return types;

			if (concept.SingleWeight > 0f && FeasibleSingle(usable, size)) types.Add(PartyShapeType.Single);
			if (concept.SkewedWeight > 0f && FeasibleSkewed(usable, size)) types.Add(PartyShapeType.Skewed);
			if (concept.MixedWeight > 0f && FeasibleMixed(usable, size)) types.Add(PartyShapeType.Mixed);
			return types;
		}

		static bool FeasibleSingle(IReadOnlyList<(ClassDef cls, float weight)> usable, int size)
		{
			foreach (var (cls, _) in usable) if (ClassCapacity(cls, size) >= size) return true;
			return false;
		}

		static bool FeasibleSkewed(IReadOnlyList<(ClassDef cls, float weight)> usable, int size)
		{
			for (int main = SkewedMinMain(size); main <= size - 1; main++)
				foreach (var (cls, _) in usable)
					if (ClassCapacity(cls, size) >= main && OthersCanAbsorb(usable, cls, size - main, size)) return true;
			return false;
		}

		static bool OthersCanAbsorb(IReadOnlyList<(ClassDef cls, float weight)> usable, ClassDef main, int rest, int size)
		{
			int capacity = 0;
			foreach (var (cls, _) in usable) if (cls != main) capacity += ClassCapacity(cls, size);
			return capacity >= rest;
		}

		static bool FeasibleMixed(IReadOnlyList<(ClassDef cls, float weight)> usable, int size)
		{
			if (size < 2) return false;
			int cap = MixedClassCap(size), total = 0;
			foreach (var (cls, _) in usable) total += Math.Min(ClassCapacity(cls, size), cap);
			return total >= size;
		}

		// 인원 → 유형 → 클래스별 인원 순으로 구성한다. 구성이 가능한 인원만 추첨하고(사례 24: 2·3·4명 20·30·50%에서 2명이 불가능하면 3명 37.5%·4명 62.5%),
		// 허용된 모든 인원으로도 구성이 불가능할 때만 false(그 컨셉은 이번 후보에서 제외).
		public static bool TryBuildShape(ConceptDef concept, IReadOnlyDictionary<string, ClassDef> classes, float danger, Func<float> rand, out PartyShape shape)
		{
			shape = null;
			if (concept == null || classes == null) return false;

			var usable = UsableClasses(concept, classes, danger);
			if (usable.Count == 0) return false;

			int minSize = concept.AllowSingleMember ? 1 : Math.Max(2, concept.MinSize);
			var feasibleSizes = new List<(int size, float weight)>();
			foreach (var option in concept.Sizes)
			{
				if (option.Weight <= 0f || option.Size < minSize) continue;
				if (FeasibleTypes(concept, usable, option.Size).Count == 0) continue;
				feasibleSizes.Add((option.Size, option.Weight));
			}
			if (feasibleSizes.Count == 0) return false;

			int size = PartyRandom.PickWeighted(feasibleSizes, s => s.weight, rand).size;
			var types = FeasibleTypes(concept, usable, size);
			var typeWeights = new List<(PartyShapeType type, float weight)>();
			foreach (var t in types)
				typeWeights.Add((t, t == PartyShapeType.Single ? concept.SingleWeight : t == PartyShapeType.Skewed ? concept.SkewedWeight : concept.MixedWeight));
			PartyShapeType type = PartyRandom.PickWeighted(typeWeights, t => t.weight, rand).type;

			shape = new PartyShape { Size = size, Type = type };
			bool built = type == PartyShapeType.Single ? BuildSingle(shape, usable, rand)
				: type == PartyShapeType.Skewed ? BuildSkewed(shape, usable, rand)
				: BuildMixed(shape, concept, usable, rand);
			if (!built) shape = null;
			return built;
		}

		static bool BuildSingle(PartyShape shape, IReadOnlyList<(ClassDef cls, float weight)> usable, Func<float> rand)
		{
			var candidates = new List<(ClassDef cls, float weight)>();
			foreach (var u in usable) if (ClassCapacity(u.cls, shape.Size) >= shape.Size) candidates.Add(u);
			if (candidates.Count == 0) return false;

			ClassDef main = PartyRandom.PickWeighted(candidates, c => c.weight, rand).cls;
			shape.ClassCounts[main.Name] = shape.Size;
			shape.MainClass = main.Name;
			return true;
		}

		static bool BuildSkewed(PartyShape shape, IReadOnlyList<(ClassDef cls, float weight)> usable, Func<float> rand)
		{
			int size = shape.Size;
			// 주력 후보 — 어떤 주력 인원으로든 성립하는 클래스만. 클래스는 컨셉 기본 비율로 고른다.
			var mains = new List<(ClassDef cls, float weight)>();
			foreach (var u in usable)
			{
				for (int m = SkewedMinMain(size); m <= size - 1; m++)
					if (ClassCapacity(u.cls, size) >= m && OthersCanAbsorb(usable, u.cls, size - m, size)) { mains.Add(u); break; }
			}
			if (mains.Count == 0) return false;
			ClassDef main = PartyRandom.PickWeighted(mains, c => c.weight, rand).cls;

			// 주력 인원은 가능한 정수 중 동률(6인 편중은 4명·5명이 각각 50%).
			var counts = new List<int>();
			for (int m = SkewedMinMain(size); m <= size - 1; m++)
				if (ClassCapacity(main, size) >= m && OthersCanAbsorb(usable, main, size - m, size)) counts.Add(m);
			int mainCount = counts[Math.Min(counts.Count - 1, (int)(rand() * counts.Count))];

			shape.MainClass = main.Name;
			shape.ClassCounts[main.Name] = mainCount;
			var others = new List<(ClassDef cls, float weight, int cap)>();
			foreach (var u in usable) if (u.cls != main) others.Add((u.cls, u.weight, ClassCapacity(u.cls, size)));
			return Distribute(shape, others, size - mainCount, rand);
		}

		static bool BuildMixed(PartyShape shape, ConceptDef concept, IReadOnlyList<(ClassDef cls, float weight)> usable, Func<float> rand)
		{
			int size = shape.Size;
			int cap = MixedClassCap(size);
			var open = new List<(ClassDef cls, float weight, int cap)>();
			foreach (var u in usable)
			{
				int c = Math.Min(ClassCapacity(u.cls, size), cap);
				if (c > 0) open.Add((u.cls, u.weight, c));
			}

			// 지정 공동 주력 조합이 있으면 그 조합부터 채운다 — 클래스마다 1명 이상, 합계는 과반(각 클래스는 절반 이하).
			if (concept.CoMainChance > 0f && concept.CoMainCombos.Count > 0 && rand() < concept.CoMainChance)
			{
				var combos = new List<CoMainCombo>();
				foreach (var combo in concept.CoMainCombos) if (ComboFits(combo, open, size)) combos.Add(combo);
				if (combos.Count > 0)
				{
					CoMainCombo combo = PartyRandom.PickWeighted(combos, c => c.Weight, rand);
					if (SeedCombo(shape, combo, open, rand)) return FinishMixed(shape, open, rand);
					shape.ClassCounts.Clear();
					shape.CoMainClasses.Clear();
				}
			}
			return Distribute(shape, open, size, rand);
		}

		static bool ComboFits(CoMainCombo combo, List<(ClassDef cls, float weight, int cap)> open, int size)
		{
			if (combo.Classes.Count < 2) return false;
			int capacity = 0;
			foreach (string name in combo.Classes)
			{
				var found = open.Find(o => o.cls.Name == name);
				if (found.cls == null) return false;
				capacity += found.cap;
			}
			return capacity >= SkewedMinMain(size); // 합계가 과반이 될 수 있어야 한다
		}

		// 조합의 각 클래스에 1명씩 먼저 놓고, 합계가 과반이 될 때까지 조합 안에서 비율대로 더한다.
		static bool SeedCombo(PartyShape shape, CoMainCombo combo, List<(ClassDef cls, float weight, int cap)> open, Func<float> rand)
		{
			int size = shape.Size, need = SkewedMinMain(size);
			var members = new List<(ClassDef cls, float weight, int cap)>();
			foreach (string name in combo.Classes) members.Add(open.Find(o => o.cls.Name == name));
			foreach (var m in members) { shape.ClassCounts[m.cls.Name] = 1; shape.CoMainClasses.Add(m.cls.Name); }

			int total = members.Count;
			while (total < need)
			{
				var room = members.FindAll(m => shape.CountOf(m.cls.Name) < m.cap);
				if (room.Count == 0) return false;
				var pick = PartyRandom.PickWeighted(room, m => m.weight, rand);
				shape.ClassCounts[pick.cls.Name] = shape.CountOf(pick.cls.Name) + 1;
				total++;
			}
			return total <= size;
		}

		static bool FinishMixed(PartyShape shape, List<(ClassDef cls, float weight, int cap)> open, Func<float> rand)
		{
			int placed = 0;
			foreach (var kv in shape.ClassCounts) placed += kv.Value;
			return Distribute(shape, open, shape.Size - placed, rand);
		}

		// 남은 인원을 클래스 비율대로 한 명씩 나눠 준다(클래스마다 상한 안에서).
		static bool Distribute(PartyShape shape, IReadOnlyList<(ClassDef cls, float weight, int cap)> classes, int remaining, Func<float> rand)
		{
			while (remaining > 0)
			{
				var room = new List<(ClassDef cls, float weight, int cap)>();
				foreach (var c in classes) if (shape.CountOf(c.cls.Name) < c.cap) room.Add(c);
				if (room.Count == 0) return false;
				var pick = PartyRandom.PickWeighted(room, c => c.weight, rand);
				shape.ClassCounts[pick.cls.Name] = shape.CountOf(pick.cls.Name) + 1;
				remaining--;
			}
			return true;
		}

		// 클래스별 인원에 유닛 종류를 채운다. 힐러 상한(전체 인원 ÷ 3)을 지키며 힐러만 있는 클래스를 먼저 채워 상한을 소진할 자리를 확보한다.
		// 결과는 파티원 한 명씩(클래스 이름 포함)이고 후보가 모자라 못 채우면 false.
		public static bool TryPickUnits(PartyShape shape, IReadOnlyDictionary<string, ClassDef> classes, Func<float> rand, out List<PlannedMember> units)
		{
			units = new List<PlannedMember>();
			int healerLeft = HealerCap(shape.Size);

			var order = new List<string>(shape.ClassCounts.Keys);
			order.Sort((a, b) => classes[a].HasNonHealerCandidate.CompareTo(classes[b].HasNonHealerCandidate)); // 힐러만 있는 클래스(false)가 먼저
			foreach (string name in order)
			{
				ClassDef cls = classes[name];
				for (int i = 0; i < shape.ClassCounts[name]; i++)
				{
					var pool = new List<ClassUnit>();
					foreach (var u in cls.Units) if (u.Weight > 0f && (!u.HealerPrimary || healerLeft > 0)) pool.Add(u);
					if (pool.Count == 0) return false;

					ClassUnit pick = PartyRandom.PickWeighted(pool, u => u.Weight, rand);
					if (pick.HealerPrimary) healerLeft--;
					units.Add(new PlannedMember { UnitType = pick.UnitType, ClassName = name });
				}
			}
			return true;
		}
	}
}
