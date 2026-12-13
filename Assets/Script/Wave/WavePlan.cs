using System.Collections.Generic;

namespace GrimArchive.Wave
{
	public readonly struct UnitCount
	{
		public readonly string UnitType;
		public readonly int Count;
		public readonly bool Strong; // 강한 유닛(2-7) — 정예·베테랑 등 실제 명칭은 콘텐츠 표, 이미 정한 파티 인원에 포함된다
		public UnitCount(string unitType, int count, bool strong = false) { UnitType = unitType; Count = count; Strong = strong; }
	}

	// 정규 침공 파티가 함께 데려가는 외부 충원병 한 명(파티 구성 4-2·4-5) — 목적 거점의 점령 병력에 도착한 순서대로 편입한다. 충원 때문에 원정 인원·등급을 줄이지 않고, 원정 진형에 묶이지 않는다.
	public sealed class ReinforcementPlan
	{
		public int GarrisonFloor;
		public int GarrisonRoomId;
		public string ClassName;
		public string UnitType;
		public int Population; // 유닛 하나의 인구수 — 거점 부족분은 인구수, 클래스 배분은 개체 수로 센다(부록 C)
	}

	// 파티 한 개의 편성 계획 — 이전 웨이브 생존자가 합류하기 전의 전체 구성이다.
	public sealed class PartyPlan
	{
		public string Name;
		public PartyConcept Concept;
		public PartyType Mission;
		public MissionKind Kind;
		public int Stage;                  // 튜토리얼 편성표는 0
		public bool IsIndependent;         // 리더 없는 초기 인류
		public bool IsTutorial;            // 기획자가 직접 정한 튜토리얼 구간의 파티
		public bool ConceptWasForced;      // 한 컨셉만 가능해 100%로 나간 편성 — 컨셉 출발 기록에서 감소 횟수를 늘리지 않는다(2-6-1)
		public int TargetSize;
		public readonly List<UnitCount> Members = new List<UnitCount>();
		public QuotaTargets Quota;
		public bool HasFixedQuota;         // 편성표가 수량을 직접 정했다 — 출정 때 단계 표로 다시 정하지 않는다
		public string TargetSpecies;       // 특정 몬스터 소탕의 목표 종류(그 종류의 처치만 수량으로 센다)
		public float InitialLeaderMinLeadership; // > 0이면 초기 리더의 기본 통솔력을 이 범위로 정한다(2-2: 10~19)
		public float InitialLeaderMaxLeadership;
		public string LeaderUnitType;       // 튜토리얼 편성표가 정한 리더 병종(typeName) — 없으면 통솔력이 가장 높은 후보
		public bool HasSuperiorCommander;  // 이 파티의 리더가 원정의 상위 지휘관을 겸한다(원정당 최대 1명)
		public readonly List<ReinforcementPlan> Reinforcements = new List<ReinforcementPlan>();

		public int ReinforcementCount
		{
			get { int n = 0; foreach (var r in Reinforcements) n += r.Population; return n; }
		}

		public int MemberTotal
		{
			get { int n = 0; foreach (var m in Members) n += m.Count; return n; }
		}

		public int StrongTotal
		{
			get { int n = 0; foreach (var m in Members) if (m.Strong) n += m.Count; return n; }
		}

		public override string ToString()
		{
			var sb = new System.Text.StringBuilder();
			sb.Append(Name).Append(" — ").Append(IsTutorial ? "튜토리얼" : $"단계 {Stage}").Append(", 규모 ").Append(TargetSize).Append("명: ");
			for (int i = 0; i < Members.Count; i++)
			{
				if (i > 0) sb.Append(", ");
				sb.Append(Members[i].UnitType).Append(Members[i].Strong ? "(강) x" : " x").Append(Members[i].Count);
			}
			return sb.ToString();
		}
	}

	// 정규 침공 한 번(또는 튜토리얼 한 회차)의 출발 계획 — 파티 한 개 이상.
	public sealed class WavePlan
	{
		public int WaveNumber;
		public int Stage;
		public bool IsTutorial;
		public readonly List<PartyPlan> Parties = new List<PartyPlan>();

		public PartyPlan Primary => Parties.Count > 0 ? Parties[0] : null;

		public int MemberTotal
		{
			get { int n = 0; foreach (var p in Parties) n += p.MemberTotal; return n; }
		}
	}
}
