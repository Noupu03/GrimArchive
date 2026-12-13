using UnityEngine;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

public enum DefenseType { None, Block, Dodge, Blink, Parry }

public class DefenseCandidate
{
	public DefenseType type;
	public float score;
	public float weight;

	public DefenseCandidate(DefenseType type, float score, float weight)
	{
		this.type   = type;
		this.score  = score;
		this.weight = weight;
	}
}

public static class DefenseSystem
{
	private const float DefenseMotionMinimumSeconds = 0.22f;
	private const float DefenseRecoveryHoldSeconds = 0.28f;
	private const float EvasionRecoveryHoldSeconds = 0.3f;

	private static void ReserveDefenseRecovery(Unit defender)
	{
		float motion = Mathf.Max(DefenseMotionMinimumSeconds, defender.GetActionClipLength(AnimSlot.DefenseReady));
		defender.ReserveActionRecovery(motion + DefenseRecoveryHoldSeconds);
	}

	private static void ReserveEvasionRecovery(Unit defender, AnimSlot slot)
	{
		float speed = defender.AppliedWalkSpeed;
		float moveSeconds = speed > 0f ? 1f / speed : DefenseMotionMinimumSeconds;
		float motion = Mathf.Max(Mathf.Max(DefenseMotionMinimumSeconds, moveSeconds), defender.GetActionClipLength(slot));
		defender.ReserveActionRecovery(motion + EvasionRecoveryHoldSeconds);
	}

	// 방어 계열 발동 확률에 곱하는 배율 — 회피는 DEFENSE_PROC_MULTIPLIER, 패링·막기는 따로 더 낮은 배율(CombatConstants 참고).
	internal static float ScaleProcChance(float chance, float multiplier) => Mathf.Clamp01(chance * multiplier);
	internal static float ScaleProcChance(float chance) => ScaleProcChance(chance, CombatConstants.DEFENSE_PROC_MULTIPLIER);

	internal static bool IsOutsideThreat(Unit defender, Vector2Int position, ThreatTileData threat)
	{
		if (threat == null) return true;
		Vector2 size = defender.unitType.footprint;
		Hitbox atPosition = new Hitbox { center = (Vector2)position + size * 0.5f, size = size };
		return !threat.hitbox.Overlaps(atPosition);
	}

	// =========================================================
	// 메인
	// =========================================================

	public static void EvaluateEarlyReaction(Unit defender, Unit attacker, ThreatTileData threat)
	{
		if (defender == null || attacker == null || threat == null) return;

		List<DefenseCandidate> candidates = BuildDefenseCandidates(defender, attacker, threat, true); // true = early reaction only

		if (candidates.Count == 0) return;

		DefenseCandidate selected = SelectDefense(candidates);
		if (selected == null) return;

		ExecuteEarlyReaction(defender, attacker, selected, threat);
	}

	public static float EvaluateImpactDefense(Unit defender, Unit attacker, float rawDamage, out bool blocked)
	{
		blocked = false;
		if (defender == null || attacker == null) return rawDamage;

		// Parry or Block only
		List<DefenseCandidate> candidates = BuildDefenseCandidates(defender, attacker, null, false); // false = impact defense only

		if (candidates.Count == 0) return rawDamage;

		DefenseCandidate selected = SelectDefense(candidates);
		if (selected == null) return rawDamage;

		return ExecuteImpactDefense(defender, attacker, selected, rawDamage, out blocked);
	}

	// =========================================================
	// 후보 생성
	// =========================================================

	static List<DefenseCandidate> BuildDefenseCandidates(Unit defender, Unit attacker, ThreatTileData threat, bool isEarlyReaction)
	{
		List<DefenseCandidate> result = new List<DefenseCandidate>();

		float durability = defender.BaseStat.Durability;
		float resistance = defender.resistance;
		float agility    = defender.BaseStat.agility;
		float sense      = defender.BaseStat.sense;
		float focus      = defender.concentration;
		float magic      = defender.MagicPower;

		if (isEarlyReaction)
		{
			// Dodge
			float dodgeScore = agility * 0.75f + sense * 0.25f;
			result.Add(new DefenseCandidate(DefenseType.Dodge, dodgeScore, dodgeScore));

			// Blink — CombatConstants.ENABLE_BLINK로 켜고 끈다(2026-08-24 사용자 요청으로 현재 꺼짐).
			if (CombatConstants.ENABLE_BLINK && magic >= 80f)
			{
				float blinkScore = magic * 0.80f + agility * 0.20f;
				result.Add(new DefenseCandidate(DefenseType.Blink, blinkScore, blinkScore));
			}
		}
		else
		{
			// Block
			float blockScore = durability * 0.65f + resistance * 0.35f;
			result.Add(new DefenseCandidate(DefenseType.Block, blockScore, blockScore));

			// Parry
			float parryScore = focus * 0.60f + sense * 0.30f + agility * 0.10f;
			result.Add(new DefenseCandidate(DefenseType.Parry, parryScore, parryScore));
		}

		// 최고 점수 가중치 x2
		if (result.Count > 0)
		{
			float maxScore = 0f;
			for (int i = 0; i < result.Count; i++)
				maxScore = Mathf.Max(maxScore, result[i].score);
			for (int i = 0; i < result.Count; i++)
				if (Mathf.Approximately(result[i].score, maxScore))
					result[i].weight *= 2f;
		}

		return result;
	}

	// =========================================================
	// 가중치 선택
	// =========================================================

	static DefenseCandidate SelectDefense(List<DefenseCandidate> list)
	{
		if (list == null || list.Count == 0) return null;

		float total = 0f;
		for (int i = 0; i < list.Count; i++) total += list[i].weight;

		float roll  = Random.Range(0f, total);
		float accum = 0f;

		for (int i = 0; i < list.Count; i++)
		{
			accum += list[i].weight;
			if (roll <= accum) return list[i];
		}

		return list[list.Count - 1];
	}

	// =========================================================
	// 실행
	// =========================================================

	static bool HasPathWithoutWalls(Unit defender, Vector2Int start, Vector2Int target, int maxRange)
	{
		Queue<Vector2Int> queue = new Queue<Vector2Int>();
		Dictionary<Vector2Int, int> dists = new Dictionary<Vector2Int, int>();

		queue.Enqueue(start);
		dists[start] = 0;

		while (queue.Count > 0)
		{
			Vector2Int current = queue.Dequeue();
			int d = dists[current];

			if (current == target) return true;
			if (d >= maxRange) continue;

			for (int x = -1; x <= 1; x++)
			{
				for (int y = -1; y <= 1; y++)
				{
					if (x == 0 && y == 0) continue;
					Vector2Int nextPos = current + new Vector2Int(x, y);

					if (dists.ContainsKey(nextPos)) continue;

					if (!defender.CanMove(nextPos, true)) continue;

					// 대각선 이동 시 코너 커팅(벽 뚫기) 방지
					if (Mathf.Abs(x) == 1 && Mathf.Abs(y) == 1)
					{
						if (!defender.CanMove(current + new Vector2Int(x, 0), true) ||
							!defender.CanMove(current + new Vector2Int(0, y), true))
						{
							continue;
						}
					}

					dists[nextPos] = d + 1;
					queue.Enqueue(nextPos);
				}
			}
		}

		return false;
	}

	static void ExecuteEarlyReaction(Unit defender, Unit attacker, DefenseCandidate selected, ThreatTileData threat)
	{
		switch (selected.type)
		{
			case DefenseType.Dodge:
			{
				if (defender.CombatState.State.evadeCooldown > 0f) break;
				// 계수가 크면 상한에 쉽게 붙어 스탯 차이가 무의미해지므로 낮게 유지한다.
				float success = ScaleProcChance(Mathf.Clamp(
					defender.BaseStat.agility * 0.003f + defender.BaseStat.sense * 0.001f + RetreatSystem.DefenseSuccessDelta(defender), // 정신력 단계의 방어 성공률 증감(후퇴도주 3-2장)
					CombatConstants.MIN_DEFENSE_SUCCESS_RATE,
					CombatConstants.MAX_DEFENSE_SUCCESS_RATE
				));

				if (Random.value <= success)
				{
					bool moved = TryDodgeMove(defender, threat);
					if (moved)
					{
						defender.CombatState.State.evadeCooldown = 1.2f;
						CombatDecisionTrace.Record(defender, "회피");
						FaceAttacker(defender, attacker);
						defender.Generate?.TriggerAnim(defender, AnimSlot.Dodge);
						defender.UI?.ShowUnitCombatText(defender, "Evade", UIManager.DodgeTextColor, true);
						ReserveEvasionRecovery(defender, AnimSlot.Dodge);
					}
				}
				break;
			}
			case DefenseType.Blink:
			{
				float cost = defender.Health.maxMp * CombatConstants.BLINK_MP_COST_RATIO;
				if (defender.Health.mp < cost) return;

				List<Vector2Int> safeTiles = FindSafeTiles(defender, threat, 4, true);

				// 벽 관통 방지 필터링: 출발지부터 목적지까지 벽을 뚫지 않는 경로가 존재하는 타일만 선별
				List<Vector2Int> validTiles = new List<Vector2Int>();
				foreach (var tile in safeTiles)
				{
					// FindSafeTiles(ignoreUnits:true)는 점멸 경로 중간의 유닛은 무시하지만, 착지
					// 지점 자체는 유닛이 겹치면 안 되므로 CanMove(ignoreUnits:false)로 점유 여부만
					// 별도 재검증한다(벽/문 판정은 이미 통과했으므로 여기선 점유만 확인).
					if (!defender.CanMove(tile, ignoreUnits: false)) continue;

					if (HasPathWithoutWalls(defender, defender.position, tile, 4))
					{
						validTiles.Add(tile);
					}
				}

				if (validTiles.Count == 0) return;

				Vector2Int oldPos = defender.position;
				defender.ForceMove(validTiles[Random.Range(0, validTiles.Count)]);
				if (defender.position != oldPos)
				{
					defender.Health.mp -= cost;
					defender.Generate?.TriggerAnim(defender, AnimSlot.Blink);
					CombatDecisionTrace.Record(defender, "점멸");
					defender.UI?.ShowUnitCombatText(defender, "Blink", UIManager.BlinkTextColor, true);
					ReserveEvasionRecovery(defender, AnimSlot.Blink);
				}
				break;
			}
		}
	}

	private static void FaceAttacker(Unit defender, Unit attacker)
	{
		if (attacker == null) return;
		Vector2 defenderCenter = (Vector2)defender.position + defender.unitType.footprint * 0.5f;
		Vector2 attackerCenter = (Vector2)attacker.position + attacker.unitType.footprint * 0.5f;
		Vector2 toward = attackerCenter - defenderCenter;
		if (toward.sqrMagnitude < 0.0001f) return;
		defender.currentDir = SkillAction.GetDirection8(new Vector2Int(
			toward.x > 0f ? 1 : toward.x < 0f ? -1 : 0,
			toward.y > 0f ? 1 : toward.y < 0f ? -1 : 0));
		defender.Generate?.UpdateUnitSpriteForDirection(defender);
	}

	static float ExecuteImpactDefense(Unit defender, Unit attacker, DefenseCandidate selected, float rawDamage, out bool blocked)
	{
		blocked = false;
		switch (selected.type)
		{
			case DefenseType.Block:
			{
				// 막기는 예전엔 후보로 뽑히면 항상 발동했다 — 게임이 루즈해서 발동 확률에 배율을 건다(실패하면 방어 없이 그대로 맞는다).
				if (Random.value > ScaleProcChance(1f, CombatConstants.BLOCK_PROC_MULTIPLIER)) break;

				// 계수가 크면 평범한 스탯값도 상한에 붙어 방어력 차이가 무의미해진다 — 상한
				// (0.50) 아래에서 스탯에 따라 실제로 갈리도록 낮은 계수를 사용한다.
				float reduction = Mathf.Clamp(
					defender.BaseStat.Durability * 0.0025f + defender.resistance * 0.001f,
					CombatConstants.MIN_BLOCK_DAMAGE_REDUCTION,
					CombatConstants.MAX_BLOCK_DAMAGE_REDUCTION
				) * CombatConstants.BLOCK_REDUCTION_MULTIPLIER;

				defender.CombatState.State.suppressHitVFX = true;
				FaceAttacker(defender, attacker);
				defender.Generate?.TriggerAnim(defender, AnimSlot.DefenseReady);
				defender.Generate?.SpawnGuardVFX(defender, attacker);
				ReserveDefenseRecovery(defender);
				blocked = true;
				
				return rawDamage * (1f - reduction);
			}

			case DefenseType.Parry:
			{
				// 패링은 성공 시 피해 0 + 반격이라 가장 강한 방어이므로 상한을 낮게(0.35) 잡아
				// 남발되지 않게 한다.
				float success = ScaleProcChance(Mathf.Clamp(
					defender.concentration * 0.002f + defender.BaseStat.sense * 0.001f + defender.BaseStat.agility * 0.001f + RetreatSystem.DefenseSuccessDelta(defender), // 정신력 단계의 방어 성공률 증감(후퇴도주 3-2장)
					0.05f,
					0.35f
				), CombatConstants.PARRY_PROC_MULTIPLIER);

				if (Random.value <= success)
				{
					FaceAttacker(defender, attacker);
					// 반격 데미지: 패링 성공 시 공격자는 자세가 무너진 무방비 상태이므로 방어/패링 재연산 없이 직접 피해를 입힌다.
					float counterRaw = defender.CombatStat.physicalAttack * 0.5f;
					float counterDamage = Mathf.Max(1f, counterRaw - attacker.CombatStat.physicalDefense);
					attacker.lastDamageDealer = defender;
					attacker.TakeDamage(counterDamage);
					(attacker as UnitFunction)?.RecordHitWeightEvent(counterDamage, defender, counterRaw);

					defender.Generate?.SpawnParryVFX(defender, attacker);
					defender.Generate?.TriggerAnim(defender, AnimSlot.DefenseReady);
					defender.UI?.ShowUnitCombatText(defender, "Parry", UIManager.ParryTextColor, true);
					ReserveDefenseRecovery(defender);
					
					return 0f;
				}
				break;
			}
		}
		
		return rawDamage;
	}

	// 방 제한 유닛(RoomConfinedMovement)의 "현재 방" 스냅샷 — FindSafeTiles/TryDodgeMove가 각자 동일한
	// 3줄을 중복 구현하고 있던 것을 통합했다(2026-08-20).
	static void ResolveRoomConfinement(Unit defender, out bool roomConfined, out Room myRoom)
	{
		roomConfined = AIMovementHelper.IsRoomConfined(defender);
		myRoom = null;
		if (roomConfined && defender.Session?.roomGrid != null)
			defender.Session.roomGrid.TryGetValue(new Vector3Int(defender.position.x, defender.position.y, defender.currentFloor), out myRoom);
	}

	// 방 제한 유닛 기준으로 pos가 "방 밖(또는 문 타일)이라 갈 수 없는 후보"인지 — FindSafeTiles/
	// TryDodgeMove가 각자 거의 동일한 검사 블록을 변수명만 다르게 중복 구현하고 있던 것을 통합했다.
	static bool IsBlockedByRoomConfinement(Unit defender, bool roomConfined, Room myRoom, Vector2Int pos)
	{
		// 인류는 몬스터의 RoomConfinedMovement 대신 방 이탈 금지(Human.IsRoomLeaveBlocked)를 쓴다 — 회피·점멸(ForceMove라 Move의 하드 스톱을 안 거친다)도 방을 떠나지 못한다.
		if (defender.IsRoomLeaveBlocked(pos)) return true;
		if (!roomConfined || defender.Session == null) return false;
		if (defender.Session.IsDoorTile(new Vector3Int(pos.x, pos.y, defender.currentFloor))) return true;
		if (myRoom != null && (!defender.Session.roomGrid.TryGetValue(new Vector3Int(pos.x, pos.y, defender.currentFloor), out Room posRoom) || posRoom != myRoom)) return true;
		return false;
	}

	// =========================================================
	// 안전 타일 탐색 (HITBOX 기반)
	// =========================================================

	static List<Vector2Int> FindSafeTiles(Unit defender, ThreatTileData threat, int radius, bool ignoreUnits)
	{
		ResolveRoomConfinement(defender, out bool roomConfined, out Room myRoom);

		List<Vector2Int> result = new List<Vector2Int>();

		for (int x = -radius; x <= radius; x++)
		{
			for (int y = -radius; y <= radius; y++)
			{
				Vector2Int pos = defender.position + new Vector2Int(x, y);
				if (pos == defender.position) continue;
				if (Vector2Int.Distance(defender.position, pos) > radius) continue;

				if (!IsOutsideThreat(defender, pos, threat)) continue;
				if (!defender.CanMove(pos, ignoreUnits)) continue;

				// RoomConfinedMovement 방 경계 확인 — Blink 후보도 방 밖은 제외
				if (IsBlockedByRoomConfinement(defender, roomConfined, myRoom, pos)) continue;

				result.Add(pos);
			}
		}

		return result;
	}

	// =========================================================
	// Dodge 이동 — 착지 후 유닛 전체 히트박스가 위협 범위 밖인 칸만 성공으로 인정
	// =========================================================

	static bool TryDodgeMove(Unit defender, ThreatTileData threat)
	{
		ResolveRoomConfinement(defender, out bool roomConfined, out Room myRoom);

		List<Vector2Int> safe = new List<Vector2Int>();

		for (int x = -1; x <= 1; x++)
		{
			for (int y = -1; y <= 1; y++)
			{
				if (x == 0 && y == 0) continue;
				Vector2Int candidate = defender.position + new Vector2Int(x, y);

				// 벽/ 유닛 대상 제외
				if (!defender.CanMove(candidate)) continue;

				// RoomConfinedMovement 방 경계 확인 — CanMove는 roomGrid를 검사하지 않으므로 별도 게이팅
				if (IsBlockedByRoomConfinement(defender, roomConfined, myRoom, candidate)) continue;

				// 코너 커팅(벽 뚫기) 방지: 대각선 회피 시 양옆 직교 타일 중 하나라도 이동 불가면 회피 불가
				if (Mathf.Abs(x) == 1 && Mathf.Abs(y) == 1)
				{
					if (!defender.CanMove(defender.position + new Vector2Int(x, 0)) ||
						!defender.CanMove(defender.position + new Vector2Int(0, y)))
					{
						continue;
					}
				}

				if (IsOutsideThreat(defender, candidate, threat)) safe.Add(candidate);
			}
		}

		if (safe.Count == 0) return false;

		Vector2Int oldPos = defender.position;
		defender.ForceMove(safe[Random.Range(0, safe.Count)]);
		return defender.position != oldPos;
	}
}
