using System.Collections.Generic;

// 유닛 애니메이션 "자리"(슬롯) 목록. 값은 프리팹에 직렬화되므로 순서를 바꿔도 번호를 유지한다.
public enum AnimSlot
{
	Idle        = 0,
	Walk        = 1,
	Skill       = 2,   // 스킬명별로 하나씩 — SlotEntry.skillName이 키
	Hit         = 3,
	Stunned     = 4,
	Death       = 5,
	Dodge       = 6,
	Blink       = 7,
	Channel     = 8,   // 코어/문/함정 부수기
	Investigate = 9,
	DisarmTrap  = 10,
	Spawn       = 11,
	UseStairs   = 12,
	PickUp      = 13,
	Rest        = 14,  // 후퇴 거점에서의 휴식 모션(후퇴도주 2-1장)
	Flee        = 15,  // 개인 도주 달리기(후퇴도주 5-1장)
	DefenseReady = 16, // 막기·패링 성공 시 Ready 클립
}

public enum AnimSlotKind
{
	Loop,     // 조건이 유지되는 동안 반복 (폴링으로 선택)
	OneShot,  // 이벤트로 시작해 끝까지 재생 후 복귀
	Hold,     // 끝까지 재생 후 마지막 프레임 유지 (사망)
}

public readonly struct AnimSlotInfo
{
	public readonly string       Label;
	public readonly string       Description;
	public readonly AnimSlotKind Kind;
	public readonly int          Priority;   // 클수록 우선. 낮은 원샷은 높은 원샷을 못 끊는다.
	public readonly bool         HumanOnly;

	public AnimSlotInfo(string label, string description, AnimSlotKind kind, int priority, bool humanOnly = false)
	{
		Label = label; Description = description; Kind = kind; Priority = priority; HumanOnly = humanOnly;
	}
}

public static class AnimSlotCatalog
{
	private static readonly Dictionary<AnimSlot, AnimSlotInfo> Table = new Dictionary<AnimSlot, AnimSlotInfo>
	{
		[AnimSlot.Death]       = new AnimSlotInfo("사망",       "유닛이 죽는 순간 1회 재생 후 마지막 프레임 유지. 이 슬롯에 클립이 있으면 클립 길이만큼 비주얼이 남고 시체는 연출 뒤에 나타난다.", AnimSlotKind.Hold,    100),
		[AnimSlot.Stunned]     = new AnimSlotInfo("기절",       "기절 상태(stunDuration > 0) 동안 반복. 사망을 뺀 모든 연출보다 우선한다.",                                 AnimSlotKind.Loop,    90),
		[AnimSlot.Dodge]       = new AnimSlotInfo("회피",       "위협을 피해 옆 칸으로 한 칸 이동할 때 1회.",                                                              AnimSlotKind.OneShot, 80),
		[AnimSlot.Blink]       = new AnimSlotInfo("점멸",       "위협을 피해 최대 4칸 순간이동할 때 1회.",                                                                  AnimSlotKind.OneShot, 80),
		[AnimSlot.DefenseReady] = new AnimSlotInfo("방어 준비", "막기·패링이 발동한 순간 Ready 클립을 1회 재생한다. 회피·점멸에는 사용하지 않는다.",                             AnimSlotKind.OneShot, 80),
		[AnimSlot.Skill]       = new AnimSlotInfo("스킬",       "공격 범위가 나타날 때 준비 클립을 재생하고, 실제 공격 순간에 실행 클립을 1배속으로 재생한다. 즉발 스킬은 실행 클립만 재생한다. 실행 클립이 비어 있으면 시전 공격은 준비 클립만, 즉발 공격은 기존 클립을 재생한다.", AnimSlotKind.OneShot, 70),
		[AnimSlot.Hit]         = new AnimSlotInfo("피격",       "피해를 받는 순간 1회(짧게). 스킬·회피·점멸 연출은 끊지 못하고 걷기·대기·상호작용만 끊는다.",                  AnimSlotKind.OneShot, 60),
		[AnimSlot.Spawn]       = new AnimSlotInfo("등장",       "유닛이 생성되는 순간 1회.",                                                                                AnimSlotKind.OneShot, 50),
		[AnimSlot.UseStairs]   = new AnimSlotInfo("계단 이동",  "계단으로 층을 건너는 순간 1회.",                                                                            AnimSlotKind.OneShot, 50, true),
		[AnimSlot.PickUp]      = new AnimSlotInfo("전리품 회수", "조사를 마치고 전리품을 줍는 순간 1회.",                                                                     AnimSlotKind.OneShot, 50, true),
		[AnimSlot.Channel]     = new AnimSlotInfo("부수기",     "코어·문·함정을 부수는 동안 반복(대상을 바라본 채).",                                                       AnimSlotKind.Loop,    40),
		[AnimSlot.DisarmTrap]  = new AnimSlotInfo("함정 해제",  "함정을 해제하는 동안 반복.",                                                                                AnimSlotKind.Loop,    40, true),
		[AnimSlot.Investigate] = new AnimSlotInfo("조사",       "오브젝트를 조사하는 동안(약 8초) 반복. 피격·소리로 중단될 수 있다.",                                       AnimSlotKind.Loop,    40, true),
		[AnimSlot.Flee]        = new AnimSlotInfo("도주",       "개인 도주가 확정돼 출구로 달리는 동안 반복(이동 중일 때). 클립이 비어 있으면 걷기로 대신한다.",                  AnimSlotKind.Loop,    30, true),
		[AnimSlot.Rest]        = new AnimSlotInfo("휴식",       "후퇴 목적 거점에서 휴식하며 회복하는 동안 반복(전투가 나면 중단되고 다시 쉴 수 있을 때 재개).",                  AnimSlotKind.Loop,    25, true),
		[AnimSlot.Walk]        = new AnimSlotInfo("걷기",       "이동 중 반복(비주얼이 실제로 움직이는 동안).",                                                              AnimSlotKind.Loop,    20),
		[AnimSlot.Idle]        = new AnimSlotInfo("대기",       "아무 조건도 없을 때의 기본 반복.",                                                                          AnimSlotKind.Loop,    10),
	};

	// 슬롯 생성·인스펙터 표시 순서(스킬 슬롯은 SlotsFor가 유닛별로 뒤에 붙인다).
	private static readonly AnimSlot[] CommonOrder =
	{
		AnimSlot.Idle, AnimSlot.Walk, AnimSlot.Hit, AnimSlot.Stunned, AnimSlot.Death,
		AnimSlot.Dodge, AnimSlot.Blink, AnimSlot.DefenseReady, AnimSlot.Channel, AnimSlot.Spawn,
		AnimSlot.Investigate, AnimSlot.DisarmTrap, AnimSlot.UseStairs, AnimSlot.PickUp,
		AnimSlot.Rest, AnimSlot.Flee,
	};

	public static AnimSlotInfo Get(AnimSlot slot) => Table[slot];

	// 프리팹에 만들어 둘 (슬롯, 스킬명) 목록 — 인류 전용 슬롯은 인류만, 스킬 슬롯은 유닛이 가진 스킬 순서대로.
	public static List<(AnimSlot slot, string skillName)> SlotsFor(bool isHuman, IEnumerable<string> skillNames)
	{
		var list = new List<(AnimSlot, string)>();
		foreach (AnimSlot s in CommonOrder)
		{
			if (Table[s].HumanOnly && !isHuman) continue;
			list.Add((s, null));
		}
		if (skillNames != null)
		{
			var seen = new HashSet<string>();
			foreach (string name in skillNames)
				if (!string.IsNullOrEmpty(name) && seen.Add(name)) list.Add((AnimSlot.Skill, name));
		}
		return list;
	}

	// 직렬화 항목·런타임 조회 공용 키. 스킬 슬롯만 이름이 키에 들어간다.
	public static string KeyOf(AnimSlot slot, string skillName)
		=> slot == AnimSlot.Skill ? "Skill:" + (skillName ?? "") : slot.ToString();
}
