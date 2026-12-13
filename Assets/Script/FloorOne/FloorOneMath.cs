using System;
using System.Collections.Generic;
using UnityEngine;

// 1층 장난감 왕국 규칙의 순수 계산(테스트 대상). 문서가 수치를 준 것은 문서 값, 나머지는 FloorOneTuning의 자리표시자다.
public static class FloorOneMath
{
	// ── 마트료시카 겹 구조(캐릭터 컨셉 2-2-표2): 바깥 겹부터 피해를 받고 한 번의 피격으로 최대 한 겹이 깨진다 ──
	// 이번 피해가 현재 겹을 다 깎으면 겹 하나가 깨지고 다음 겹이 가득 찬 HP로 이어진다(넘친 피해는 버린다). 마지막 겹이면 그대로 죽는다.
	public static (float hp, int layersLeft, bool layerBroken) ApplyLayerHit(float hp, float layerMaxHp, int layersLeft, float damage)
	{
		if (damage <= 0f) return (hp, layersLeft, false);
		if (damage < hp || layersLeft <= 1) return (hp - damage, layersLeft, false);
		return (layerMaxHp, layersLeft - 1, true);
	}

	// ── 대역 인형(왕 패시브): 가장 가까운 소환 인형이 피해 일부를 대신 받는다 ──
	public static (float toKing, float toDecoy) SplitDecoy(float damage, float fraction)
	{
		fraction = Mathf.Clamp01(fraction);
		float decoy = damage * fraction;
		return (damage - decoy, decoy);
	}

	// ── 보호 반창고: 추가 HP가 먼저 소모된다 ──
	public static (float barrierLeft, float remaining) AbsorbBarrier(float barrier, float damage)
	{
		if (barrier <= 0f || damage <= 0f) return (Mathf.Max(0f, barrier), damage);
		float absorbed = Mathf.Min(barrier, damage);
		return (barrier - absorbed, damage - absorbed);
	}

	// ── 호두까기 발차기(캐릭터 컨셉 2-1-표3): 시전자 반대쪽으로 distance칸 민다. 첫 막힘 칸에서 멈추고, 둘째 칸이 막혔다면 그 칸을 돌려준다 ──
	// 반환: 최종 위치, 막힌 칸(없으면 null), 막힌 칸이 몇 번째 칸이었는지(1부터).
	public static (Vector2Int final, Vector2Int? blockedTile, int blockedStep) KnockbackPath(Vector2Int from, Vector2Int target, int distance, Func<Vector2Int, bool> isFree)
	{
		Vector2Int dir = StepAway(from, target);
		Vector2Int cur = target;
		for (int i = 1; i <= distance; i++)
		{
			Vector2Int next = cur + dir;
			if (!isFree(next)) return (cur, next, i);
			cur = next;
		}
		return (cur, null, 0);
	}

	// from에서 to로 향하는 8방향 단위 벡터(같은 칸이면 아래).
	public static Vector2Int StepAway(Vector2Int from, Vector2Int to)
	{
		Vector2Int d = to - from;
		if (d == Vector2Int.zero) return Vector2Int.down;
		return new Vector2Int(Math.Sign(d.x), Math.Sign(d.y));
	}

	// ── 오뚜기 한 바퀴 휘두르기: 직전 표적 방향부터 시계방향으로 인접 8칸 ──
	private static readonly Vector2Int[] ClockwiseRing =
	{
		new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1),
		new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1),
	};

	public static List<Vector2Int> SpinOrder(Vector2Int startDir)
	{
		int start = 0;
		Vector2Int s = new Vector2Int(Math.Sign(startDir.x), Math.Sign(startDir.y));
		for (int i = 0; i < ClockwiseRing.Length; i++) if (ClockwiseRing[i] == s) { start = i; break; }
		var list = new List<Vector2Int>(8);
		for (int i = 0; i < 8; i++) list.Add(ClockwiseRing[(start + i) % 8]);
		return list;
	}

	// 1×1 시전자 주변 8칸이 아니라 몸체(footprint) 둘레의 인접 칸 — 시계방향 순서는 몸체 중심 기준 각도로 정한다.
	public static List<Vector2Int> RingAround(Vector2Int origin, Vector2Int size, Vector2Int startDir)
	{
		var cells = new List<Vector2Int>();
		for (int x = origin.x - 1; x <= origin.x + size.x; x++)
			for (int y = origin.y - 1; y <= origin.y + size.y; y++)
			{
				bool inside = x >= origin.x && x < origin.x + size.x && y >= origin.y && y < origin.y + size.y;
				if (!inside) cells.Add(new Vector2Int(x, y));
			}
		Vector2 c = new Vector2(origin.x + size.x / 2f - 0.5f, origin.y + size.y / 2f - 0.5f);
		float startAngle = ClockwiseAngle(startDir == Vector2Int.zero ? Vector2.up : (Vector2)startDir);
		cells.Sort((a, b) =>
		{
			float da = Mathf.Repeat(ClockwiseAngle(a - c) - startAngle, 360f);
			float db = Mathf.Repeat(ClockwiseAngle(b - c) - startAngle, 360f);
			return da.CompareTo(db);
		});
		return cells;
	}

	// 위(북)=0°에서 시계방향으로 잰 각도.
	private static float ClockwiseAngle(Vector2 v) => Mathf.Repeat(Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg, 360f);

	// ── 제자리 사격: 같은 칸에서 연속으로 쏘면 평타 간격이 짧아진다(이동하면 초기화) ──
	public static float StationaryIntervalMultiplier(int shots, float stepPerShot, float minMultiplier)
		=> Mathf.Max(minMultiplier, 1f - stepPerShot * Mathf.Max(0, shots));

	// ── 몽둥이 경직(인류 컨셉 3-1-표1): 기본 0.2초, 저항력이 높으면 짧아진다 ──
	public static float StaggerSeconds(float baseSeconds, float statusResistance)
		=> baseSeconds * 100f / (100f + Mathf.Max(0f, statusResistance));

	// ── 마무리는 내가!: 저체력 적에게 추가 피해 ──
	public static float FinisherMultiplier(float targetHpRatio, float threshold, float bonusMultiplier)
		=> targetHpRatio <= threshold ? bonusMultiplier : 1f;

	// ── 후방 기습(발레리나): 시전자 쪽에서 본 대상의 바로 뒤 칸 ──
	public static Vector2Int BehindTile(Vector2Int attacker, Vector2Int target) => target + StepAway(attacker, target);

	// ── 뒤로 도약: 적에게서 멀어지는 방향으로 최대 maxTiles칸(막히면 그 앞까지) ──
	public static Vector2Int LeapBack(Vector2Int self, Vector2Int enemy, int maxTiles, Func<Vector2Int, bool> isFree)
	{
		Vector2Int dir = StepAway(enemy, self);
		Vector2Int cur = self;
		for (int i = 0; i < maxTiles; i++)
		{
			Vector2Int next = cur + dir;
			if (!isFree(next)) break;
			cur = next;
		}
		return cur;
	}

	// ── 점령 파티 출정(방별설계 5장): 코어 잔해 반출 뒤 정규 침공 2회를 기다리고 3번째 정규 침공에 출정 ──
	public static bool IsOccupyInvasion(int regularInvasionsSinceExport) => regularInvasionsSinceExport == 3;

	// ── 왕 필살기: HP 비율이 경계값 이하이고 이번 전투에 아직 쓰지 않았다 ──
	public static bool CanUseUltimate(float hpRatio, float threshold, bool usedThisBattle) => !usedThisBattle && hpRatio <= threshold;

	// ── 종류별 동시 소환 상한(각 2기) ──
	public static bool CanSummonMore(int aliveOfKind, int maxPerKind) => aliveOfKind < maxPerKind;

	// ── 6번 방 궁극기 자리가 막히면 같은 방에서 전장과 이어진 가장 가까운 3×3 빈자리(방별설계 6-표1) ──
	// 후보는 preferred 중심으로 가까운 순서. canPlace가 몸 전체가 설 수 있는지와 전장 연결을 함께 판단한다.
	public static Vector2Int? FindSummonSpot(Vector2Int preferred, Vector2Int size, RectInt room, Func<Vector2Int, bool> canPlace)
	{
		if (canPlace(preferred)) return preferred;
		Vector2Int? best = null;
		int bestD = int.MaxValue;
		for (int x = room.xMin; x <= room.xMax - size.x; x++)
			for (int y = room.yMin; y <= room.yMax - size.y; y++)
			{
				var p = new Vector2Int(x, y);
				int d = Mathf.Max(Mathf.Abs(p.x - preferred.x), Mathf.Abs(p.y - preferred.y));
				if (d >= bestD || !canPlace(p)) continue;
				bestD = d;
				best = p;
			}
		return best;
	}
}

// 문서에 없는 수치 — 전부 자리표시자(구현현황 문서의 '미정' 목록과 같다).
public static class FloorOneTuning
{
	public const float StationaryStepPerShot = 0.1f;   // 제자리 사격: 연속 1발마다 평타 간격 −10%
	public const float StationaryMinMultiplier = 0.6f; // 최대 −40%
	public const float LightStepSpeedBonus = 0.3f;     // 가벼운 발끝: 이동속도 +30%
	public const float RushSpeedBonus = 0.4f;          // 긴급 출동: +40%
	public const float DecoyFraction = 0.3f;           // 대역 인형: 30%
	public const float LockGuardMultiplier = 0.5f;     // 몸통 잠그기: 받는 피해 ×0.5
	public const float LockSeconds = 3f;
	public const float PairGuardMultiplier = 0.8f;     // 둘이 한 조: 근접 피해 ×0.8
	public const float WoodShieldFrontMultiplier = 0.75f; // 나무 방패: 정면 피해 ×0.75
	public const float CoverGuardMultiplier = 0.7f;    // 동료 가리기: 인접 아군 ×0.7
	public const float SlashGuardMultiplier = 0.8f;    // 베고 막기 뒤 잠깐 ×0.8
	public const float SlashGuardSeconds = 1.5f;
	public const float TauntSeconds = 4f;
	public const float RootSeconds = 5f;               // 정지 명령 5초(문서 값)
	public const float BarrierAmount = 40f;
	public const float BarrierSeconds = 8f;
	public const float RepairSeconds = 6f;             // 전투 수리: 지속·간격·회당 회복량 미정
	public const float RepairInterval = 1f;
	public const float RepairPerTick = 15f;
	public const float SummonLifetime = 30f;           // 소환 인형 존속 시간 미정
	public const int SummonMaxPerKind = 2;             // 종류별 최대 2기(문서 값)
	public const float UltimateHpThreshold = 0.5f;     // 필살기 HP 경계값 미정
	public const float BattleResetSeconds = 15f;       // 이만큼 교전이 없으면 '한 전투'가 끝난 것으로 본다(필살기 1회 제한 재설정)
	public const float HealReductionMultiplier = 0.5f; // 가시촉: 받는 회복 ×0.5
	public const float HealReductionSeconds = 6f;
	public const float PoisonSeconds = 4f;
	public const float StaggerBaseSeconds = 0.2f;      // 몽둥이 경직 기본 0.2초(문서 값)
	public const float FinisherThreshold = 0.3f;       // 마무리는 내가!: HP 30% 이하
	public const float FinisherBonus = 1.5f;
	public const float RallyMentalDelta = -10f;        // 뭘 꾸물거려!: 정신력 −10(원수치)
	public const float RallyAttackFraction = 0.2f;     // 공격력 +20%
	public const float RallySeconds = 8f;
	public const float FeignSeconds = 3f;
	public const float SplashHealFraction = 0.3f;      // 새어 나온 빛: 치유량의 30%
	public const int SplashHealRadius = 1;
	public const float BuildContributionBonus = 0.5f;  // 조립 숙련: 건설 기여 +50%
	public const float LordExperienceMultiplier = 1.5f;
	public const float FugitiveSpeedFraction = -0.5f;  // 구속됨: 이동속도 −50%(문서 값)
}
