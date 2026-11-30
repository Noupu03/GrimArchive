using System.Collections.Generic;

namespace GrimArchive.Wave
{
	// 파티 구성 설계명세서 v0.9 — 편성 계산의 입력 모델(순수 데이터). party_composition.json의 모든 수치는 문서가 콘텐츠 표로 미룬 자리표시자다.

	// 클래스 구성에 따른 파티 유형(2-6-2 표1): 단일=전원 한 클래스 / 편중=한 클래스가 전체의 절반 초과(클래스 둘 이상) / 혼합=어느 클래스도 절반을 초과하지 않음.
	public enum PartyShapeType { Single, Skewed, Mixed }

	// 정규 편성이 구분하는 임무 종류 — 일반 임무 4종(탐색·회수·일정 수량 소탕·특정 몬스터 소탕) + 보스 재공략·새 점령(3장). PartyType으로 환산하면 소탕 둘은 MopUp이다.
	public enum MissionKind { Explore, Recover, MopUpFixed, MopUpSpecific, Occupy, Boss, CoreDestroy }

	public static class MissionKindUtil
	{
		public static PartyType ToPartyType(this MissionKind kind) => kind switch
		{
			MissionKind.Explore => PartyType.Explore,
			MissionKind.Recover => PartyType.Recover,
			MissionKind.MopUpFixed => PartyType.MopUp,
			MissionKind.MopUpSpecific => PartyType.MopUp,
			MissionKind.Occupy => PartyType.Occupy,
			MissionKind.Boss => PartyType.Boss,
			_ => PartyType.CoreDestroy,
		};

		public static bool IsGeneral(this MissionKind kind)
			=> kind == MissionKind.Explore || kind == MissionKind.Recover || kind == MissionKind.MopUpFixed || kind == MissionKind.MopUpSpecific;
	}

	// 클래스 안의 유닛 종류 한 개 — 힐러 상한은 유닛 종류별로 판정한다(2-6-5): 아군 회복이 주요 역할이면(공격을 겸해도) HealerPrimary, 제한적 보조 회복·자가 회복·흡혈만이면 아니다.
	public sealed class ClassUnit
	{
		public string UnitType;
		public float Weight = 1f;
		public bool HealerPrimary;
		public float StrongWeight; // > 0이면 강한 유닛 후보(2-7) — 클래스 안에서 이 비율로 고른다
	}

	public sealed class ClassDef
	{
		public string Name;
		public readonly List<ClassUnit> Units = new List<ClassUnit>();

		// 힐러 상한 때문에 이 클래스에서 뽑을 수 있는 최대 인원 — 상한을 받지 않는 유닛(비힐러)이 하나라도 있으면 제한이 없다.
		public bool HasNonHealerCandidate
		{
			get { foreach (var u in Units) if (u.Weight > 0f && !u.HealerPrimary) return true; return false; }
		}

		public bool HasAnyCandidate
		{
			get { foreach (var u in Units) if (u.Weight > 0f) return true; return false; }
		}
	}

	public sealed class SizeOption
	{
		public int Size;
		public float Weight = 1f;
	}

	// 위험도 기준점 하나의 클래스 비율(2-6-4) — 값 키는 클래스 이름이다. 비율 합은 100으로 맞춘다.
	public sealed class DangerRatios
	{
		public float Danger;
		public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
	}

	public readonly struct DangerValue
	{
		public readonly float Danger;
		public readonly float Value;
		public DangerValue(float danger, float value) { Danger = danger; Value = value; }
	}

	// 혼합 파티의 지정 공동 주력 조합(2-6-3) — 지정한 클래스마다 1명 이상, 합계는 과반, 각 클래스는 절반 이하.
	public sealed class CoMainCombo
	{
		public readonly List<string> Classes = new List<string>();
		public float Weight = 1f;
	}

	public sealed class ConceptDef
	{
		public PartyConcept Concept;
		public bool Enabled = true;
		public float UnlockDanger;                 // 이 위험도 이상에서만 등장(컨셉별 기준점, 2-4)
		public int MinSize = 2;                    // 일반 원정은 리더 포함 최소 2명, 컨셉의 최솟값이 더 크면 그 값(2-6-2)
		public bool AllowSingleMember;             // 특수 편성은 1명도 가능
		public readonly List<SizeOption> Sizes = new List<SizeOption>();
		public float SingleWeight = 1f, SkewedWeight = 1f, MixedWeight = 1f;
		public readonly Dictionary<MissionKind, float> MissionWeights = new Dictionary<MissionKind, float>(); // 0·없음 = 이 임무에서 등장하지 않음(2-6-1 표1)
		public readonly List<DangerRatios> ClassRatios = new List<DangerRatios>();
		public readonly List<CoMainCombo> CoMainCombos = new List<CoMainCombo>();
		public float CoMainChance;                 // 혼합이 나왔을 때 지정 공동 주력 조합을 쓸 확률(0이면 일반 혼합만)
		public readonly List<DangerValue> StrongRatio = new List<DangerValue>(); // 위험도별 강한 유닛 기본 비율(0~1)
		public float Weight = 1f;                  // 임무 방향표가 없을 때의 기본 비중

		public float MissionWeight(MissionKind kind) => MissionWeights.TryGetValue(kind, out float w) ? w : 0f;
	}

	// 파티원 한 명의 계획 — 클래스 안에서 뽑은 유닛 종류. 강한 유닛 배정(2-7)이 이 자리를 골라 종류를 바꾸고 Strong을 켠다.
	public struct PlannedMember
	{
		public string UnitType;
		public string ClassName;
		public bool Strong;
	}

	// 구성이 완성된 파티 형태 — 클래스별 인원과 선택된 주력.
	public sealed class PartyShape
	{
		public int Size;
		public PartyShapeType Type;
		public string MainClass;                                   // 편중의 주력
		public readonly List<string> CoMainClasses = new List<string>(); // 혼합의 지정 공동 주력
		public readonly Dictionary<string, int> ClassCounts = new Dictionary<string, int>();

		public int CountOf(string cls) => ClassCounts.TryGetValue(cls, out int n) ? n : 0;
	}
}
