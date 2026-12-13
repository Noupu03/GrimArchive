using System.Collections.Generic;
using UnityEngine;

// 1층 장난감 왕국(1층관련12.13) 유닛별 전투 상태 — 스킬·패시브·함정이 남기는 시한 효과를 한곳에 둔다.
// 시각은 모두 Time.time 기준. 값을 읽고 쓰는 규칙은 FloorOneCombat이 맡는다.
public sealed class FloorOneUnitState
{
	// 정지 명령(블록 신호수): 이 시각까지 현재 칸을 벗어나지 못한다. 공격은 허용.
	public float rootedUntil;
	// 몸통 잠그기(마트료시카)·베고 막기 등 자기 방어 자세: 이 시각까지 받는 피해에 guardMultiplier를 곱한다.
	public float guardUntil;
	public float guardMultiplier = 1f;
	// 몸통 잠그기는 이동·공격도 멈춘다.
	public float lockedUntil;
	// 보호 반창고: 최대 HP와 별도로 먼저 소모되는 추가 HP. 다시 붙이면 보호량·지속시간이 교체된다.
	public float barrierHp;
	public float barrierUntil;
	// 도발(달그락 도발): 이 시각까지 taunter를 공격 대상으로 삼는다.
	public Unit tauntedBy;
	public float tauntUntil;
	// 가시촉 사격: 받는 회복량 배율.
	public float healTakenMultiplier = 1f;
	public float healReductionUntil;
	// 마트료시카 겹 구조: 남은 겹 수와 한 겹의 최대 HP.
	public int layersLeft;
	public int layersTotal;
	// 왕 소환: 소환한 왕, 사라질 시각, 왕의 공격 명령 대상.
	public Unit summoner;
	public float summonExpireAt;
	public Unit focusTarget;
	// 왕 본체: 소환한 개체 목록과 필살기 사용 여부(전투당 1회).
	public readonly List<Unit> summons = new List<Unit>();
	public bool ultimateUsedThisBattle;
	public float lastCombatTime;
	// 구조물 유닛(구슬 망루): 이동하지 않고 시체를 남기지 않으며 방 정원·클리어 판정에서 빠진다.
	public bool isStructure;
	// 제자리 사격(호두까기)·발붙이고 쏘기(초보 궁수): 같은 칸에서 연속으로 쏜 횟수.
	public Vector2Int stationaryAt = new Vector2Int(int.MinValue, int.MinValue);
	public int stationaryShots;
	// 죽은 척(곡도 용병): 한 전투에 한 번, 쓰러질 피해를 받으면 1 HP로 버티고 잠시 표적에서 빠진다.
	public bool feignUsed;
	public float feignUntil;
	// 전투 수리(블록 신호수): 수리 중인 아군 방어건물과 다음 회복 시각.
	public Unit repairTarget;
	public float repairUntil;
	public float nextRepairTick;
	public float repairPerTick;
	// 동료 가리기(나무 방패잡이): 가려 주는 방패잡이와 맞붙어 있는 동안 받는 피해 배율.
	public Unit coveredBy;
	public float coveredUntil;
	public float coverMultiplier = 1f;
	// 덮이는 그림책에 붙잡힘: 이동·공격 불가, 외부 피격은 허용.
	public float boundByTrapUntil;
	// 시체 없이 사라지는 퇴장(소환 만료·왕 사망).
	public bool noCorpse;
	// 함정이 마지막으로 이 유닛에게 피해를 준 진영(처치 해금 판정 — 1층 방별설계 1-2-표1).
	public FactionType? lastTrapOwner;
	public float lastTrapHitTime;
	// 긴급 출동(반창고 구급차): 치료하러 가는 아군.
	public Unit rushTarget;
	// 한창 배울 나이(꼬마 영주): 경험치 배율 — 경험치 체계가 없어 값만 기록한다(성장 문서 몫).
	public float experienceMultiplier = 1f;
}

public static class FloorOneUnitStateExt
{
	public static bool IsStructureUnit(this Unit u) => u != null && u.FloorOne != null && u.FloorOne.isStructure;
	public static bool IsKingSummon(this Unit u) => u != null && u.FloorOne != null && u.FloorOne.summoner != null;
}
