using System;
using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

public abstract class SkillAction
{
	private const float AdditionalWindupMs = 120f;
	private const float MinimumExecutionMotionSeconds = 0.22f;
	private const float ExecutionRecoveryHoldSeconds = 0.22f;

	private static void ReserveExecutionRecovery(Unit unit, string skillName, bool instant)
	{
		float motion = unit.GetActionClipLength(AnimSlot.Skill, skillName, execution: true);
		if (instant && motion <= 0f) motion = unit.GetActionClipLength(AnimSlot.Skill, skillName);
		unit.ReserveActionRecovery(Mathf.Max(MinimumExecutionMotionSeconds, motion) + ExecutionRecoveryHoldSeconds);
	}

	public string SkillName { get; protected set; }

	public virtual float DefaultBaseCooldown => 3f;

	// 사정거리 정보 (Actions.cs의 canHit 사전 검사에 사용)
	public virtual ThreatShape HitShape => ThreatShape.LINE;
	public virtual int HitRange => 1;
	public virtual int HitWidth => 1;
	public virtual int HitDepth => 1;

	// ─── 타겟팅 두 축 (자세한 설명은 SkillTargeting.cs) ──────
	// 기본값은 가장 흔한 조합인 "시전자 앞 히트박스로 적을 때린다".

	/// <summary>판정을 어디에 만드는가.</summary>
	public virtual SkillOrigin Origin => SkillOrigin.SelfArea;

	/// <summary>누구를 대상으로 하는가.</summary>
	public virtual SkillAffinity Affinity => SkillAffinity.Enemy;

	/// <summary>
	/// 이 스킬이 실제로 겨눌 대상을 결정한다. AI는 "가장 가까운 적"만 알아서, 아군 대상 스킬은 여기서
	/// 직접 찾아 돌려준다. 반환값이 그대로 CanExecuteAgainst/Execute로 전달된다.
	/// </summary>
	public virtual Unit ResolveTarget(Unit unit, Unit nearestEnemy) => nearestEnemy;

	/// <summary>
	/// 지금 이 스킬을 실제로 쓸 수 있는 위치인가 — 세 FSM 상태가 스킬 실행 직전에 부르는 공통
	/// 관문이다(개별 게이트 로직 금지). target은 ResolveTarget이 돌려준 "이미 해결된 대상"이다.
	/// </summary>
	public virtual bool CanExecuteAgainst(Unit unit, Unit target, float dist)
	{
		if (unit == null || target == null) return false;

		// 아군 대상 스킬(치료·보호막·버프)은 사거리뿐 아니라 차폐 조건도 만족해야 한다 — 벽 너머 아군은 사거리 안이어도 대상이 아니다.
		if (Affinity == SkillAffinity.Ally && !HasClearLineTo(unit, target)) return false;

		// 적을 시전자 기준 히트박스로 때리는 방식만 히트박스 검사를 거친다. 그 외는 대상까지의 거리로 판단한다.
		if (Affinity == SkillAffinity.Enemy && Origin != SkillOrigin.TargetArea)
			return GetEnemiesInHitboxContains(unit, BuildSkillHitbox(unit), target);

		int range = HitRange > 0 ? HitRange : 1;
		return AIMovementHelper.ChebyshevDistance(unit.position, target.position) <= range;
	}

	/// <summary>
	/// 시전자에서 대상까지 직선이 차폐물(벽·구조물·닫힌 문)에 막히지 않는가 — 아군 대상 스킬의 "지원 범위·차폐" 조건(04번 0장). 차폐 기준은 시야 불투명 규칙
	/// (UnitFunction.IsOpaqueAt)과 같다. 대상이 여러 타일을 차지하면 그중 한 타일로라도 직선이 열려 있으면 통과이고, 자기 자신이거나 판정 재료가 없으면 막지 않는다.
	/// </summary>
	public static bool HasClearLineTo(Unit unit, Unit target) => HasClearLineFrom(unit, unit?.position ?? default, target);

	/// <summary>
	/// HasClearLineTo의 출발 좌표 일반화(2026-11-04) — unit이 from에 서 있다면 target까지 직선이 열려 있는가. 원거리 유닛이 후퇴할 칸이 적을 계속 볼 수 있는 곳인지 판정하는 데 쓴다(AIMovementHelper.MoveAwayFromTarget).
	/// </summary>
	public static bool HasClearLineFrom(Unit unit, Vector2Int from, Unit target)
	{
		if (unit == null || target == null || unit == target) return true;
		var session = unit.Session;
		if (session == null || session.cmap == null || unit.currentFloor != target.currentFloor) return true;

		int floor = unit.currentFloor;
		Func<Vector2Int, bool> isBlocking = p => IsLineBlockingTile(session, floor, p);
		Vector2Int size = target.FootprintSize;
		for (int dx = 0; dx < size.x; dx++)
			for (int dy = 0; dy < size.y; dy++)
				if (MovementMath.IsLineClear(from, target.position + new Vector2Int(dx, dy), isBlocking)) return true;
		return false;
	}

	// 벽·구조물·방 밖(IsStaticTileWalkable이 못 걷는 타일)이거나 "완전 차폐" 오브젝트(닫힌 문 — InteractableObject.IsFullyBlocking)가 있는 타일.
	internal static bool IsLineBlockingTile(GameSession session, int floor, Vector2Int p)
	{
		if (!session.cmap.IsStaticTileWalkable(floor, p)) return true;
		return session.objectGrid.TryGetValue(new Vector3Int(p.x, p.y, floor), out InteractableObject obj)
			&& obj != null && !obj.IsCollected && obj.IsFullyBlocking;
	}

	public virtual Hitbox BuildSkillHitbox(Unit unit)
	{
		if (HitShape == ThreatShape.RECT)
			return BuildRectHitboxWithAngle(unit, HitWidth, HitDepth, unit.CombatState.State.currentAttackAngle);
		return BuildLineHitboxWithAngle(unit, HitRange, unit.CombatState.State.currentAttackAngle);
	}

	public abstract bool  IsAvailable(Unit unit);

	// 스킬 선택 루프의 공통 관문 — 1층 효과(잠금·구속·마나)가 막지 않고 스킬 자체도 쓸 수 있는가.
	public bool IsUsableNow(Unit unit) => FloorOneCombat.CanUseSkill(unit, this) && IsAvailable(unit);
	public abstract float GetPriority(Unit unit, Unit target, float minDist);
	public abstract void  Execute(Unit unit, Unit target, float minDist);

	// 대부분의 IsAvailable override가 앞머리에 반복하던 쿨다운 게이트 — 각 서브클래스가 SkillData(_d)를 개별 소유해 cooldownSlot을 파라미터로 받는다.
	protected static bool IsCooldownReady(Unit unit, int cooldownSlot)
	{
		if (unit == null || unit.CombatState.State.skillCooldowns == null) return false;
		if (cooldownSlot < 0 || cooldownSlot >= unit.CombatState.State.skillCooldowns.Length) return false;
		return unit.CombatState.State.skillCooldowns[cooldownSlot] <= 0f;
	}

	// ─── 공격 시작 ────────────────────────────────────────────────────

	public static void BeginAttackCast(
		Unit         unit,
		float        castMs,
		ThreatTileData threat,
		System.Action attackAction,
		System.Action cooldownAction = null,
		System.Action effectAction   = null,
		System.Action castUpdateAction = null,
		AttackShape  shape = AttackShape.Melee,
		string       skillName = null)
	{
		castMs *= RetreatSystem.GetStageEffects(unit).PreDelayMultiplier; // 정신력 단계의 선딜 배율(흥분 ×0.95, 후퇴도주 3-2장)
		if (castMs > 0f) castMs += AdditionalWindupMs; // 기존 즉발 스킬(0ms)은 유지
		unit.CombatState.State.lastAttackShape = shape; // 방향 간접입력 판정용
		unit.CombatState.State.lastSkillName   = skillName; // 02번 9번 항목: 예상 피해량 직접경험 확정용
		FloorOneCombat.OnSkillCast(unit, skillName); // 1층: 마나 소모·제자리 연속 사격 횟수

		// hitbox 생성 - 공격 시 자유로운 각도를 사용하여 생성
		if (threat.hitbox.size == Vector2.zero)
		{
			if (threat.shape == ThreatShape.LINE)
				threat.hitbox = BuildLineHitboxWithAngle(unit, threat.range, unit.CombatState.State.currentAttackAngle);
			else if (threat.shape == ThreatShape.RECT)
				threat.hitbox = BuildRectHitboxWithAngle(unit, threat.width, threat.depth, unit.CombatState.State.currentAttackAngle);
		}

		unit.AIState.currentThreat = threat;
		unit.Generate?.PlaySkillPrepareAnim(unit, skillName, castMs); // 위협 범위가 나타날 때 준비 클립 시작

		// 시전 상태를 통지보다 먼저 세팅해야 한다 — 위협 타일 표시 시간이 공격자의 castTimer를 읽어 결정되므로, 순서가 반대면 항상 0.5초 폴백이 쓰인다.
		if (castMs > 0f)
		{
			unit.CombatState.State.isCastingAttack = true;
			unit.CombatState.State.castTimer       = castMs / 1000f;
			unit.Session?.castingUnits.Add(unit);
			unit.AIState.pendingCastUpdate = castUpdateAction;
		}

		unit.Session?.OnThreatCreated.OnNext((unit, threat));

		if (castMs <= 0f)
		{
			// 즉시 공격 실행: 시전 대기 없이 바로 공격 및 방어/피해 연산
			try
			{
				CodexSystem.OnSkillActivated(unit, skillName);
				unit.Generate?.PlaySkillExecuteAnim(unit, skillName, true);
				ReserveExecutionRecovery(unit, skillName, true);
				effectAction?.Invoke();
				attackAction?.Invoke();
				unit.TriggerAttackVisibilityBoost(); // 공격 후 가시성 상승, 재공격 시 지속시간 초기화
				PropagationSystem.EmitSound(unit.Session, SoundType.AttackExecution, unit.position, unit.currentFloor, unit);
			}
			finally
			{
				cooldownAction?.Invoke();
				unit.AIState.currentThreat             = null;
				unit.CombatState.State.isCastingAttack = false;
				unit.CombatState.State.castTimer       = 0f;
				unit.AIState.pendingAttack             = null;
				unit.AIState.pendingCastUpdate         = null;
				unit.Session?.castingUnits.Remove(unit);
			}
		}
		else
		{
			// 시전 상태(isCastingAttack/castTimer/castingUnits/pendingCastUpdate)는 위 통지 직전에 이미 세팅했다.
			unit.AIState.pendingAttack = () =>
			{
				try
				{
					CodexSystem.OnSkillActivated(unit, skillName); // 취소된 시전은 pendingAttack이 불리지 않아 세지 않는다
					unit.Generate?.PlaySkillExecuteAnim(unit, skillName, false);
					ReserveExecutionRecovery(unit, skillName, false);
					effectAction?.Invoke();
					attackAction?.Invoke();
					unit.TriggerAttackVisibilityBoost();
					PropagationSystem.EmitSound(unit.Session, SoundType.AttackExecution, unit.position, unit.currentFloor, unit);
				}
				finally
				{
					cooldownAction?.Invoke();

					unit.AIState.currentThreat             = null;
					unit.CombatState.State.isCastingAttack = false;
					unit.AIState.pendingAttack             = null;
					unit.AIState.pendingCastUpdate         = null;
					unit.CombatState.State.castTimer       = 0f;
				}
			};
		}
	}

	// ─── 히트박스 검색 / 데미지 ──────────────────────────────────────

	// 공격마다 new List<Unit>()를 할당하던 것을 static 캐시로 교체 — 호출자는 반환값을 즉시 소비해야 함.
	// Unit이 ScriptableObject라서 List<Unit>.Contains()는 네이티브 유효성 검사가 딸린 Equals를 호출한다
	// — Footprint 중복 셀 제거용 Contains를 HashSet 병행 관리로 O(1) 조회로 대체한다.
	private static readonly List<Unit> _hitboxQueryResult = new List<Unit>();
	private static readonly HashSet<Unit> _hitboxQueryResultSet = new HashSet<Unit>();

	public static List<Unit> GetEnemiesInHitbox(Unit attacker, Hitbox box)
	{
		_hitboxQueryResult.Clear();
		_hitboxQueryResultSet.Clear();

		var unitGrid = attacker.Session?.unitGrid;
		if (unitGrid != null)
		{
			float rad      = box.rotation * Mathf.Deg2Rad;
			float cosA     = Mathf.Abs(Mathf.Cos(rad));
			float sinA     = Mathf.Abs(Mathf.Sin(rad));
			float halfW    = box.size.x * 0.5f;
			float halfH    = box.size.y * 0.5f;
			int minX = Mathf.FloorToInt(box.center.x - (halfW * cosA + halfH * sinA));
			int maxX = Mathf.FloorToInt(box.center.x + (halfW * cosA + halfH * sinA));
			int minY = Mathf.FloorToInt(box.center.y - (halfW * sinA + halfH * cosA));
			int maxY = Mathf.FloorToInt(box.center.y + (halfW * sinA + halfH * cosA));

			int floor = attacker.currentFloor;
			for (int cx = minX; cx <= maxX; cx++)
			{
				for (int cy = minY; cy <= maxY; cy++)
				{
					if (!unitGrid.TryGetValue(new Vector3Int(cx, cy, floor), out Unit u)) continue;
					if (u == null || u == attacker || u.Health.hp <= 0) continue;
					if (!attacker.IsEnemy(u)) continue;
					if (_hitboxQueryResultSet.Contains(u)) continue; // Footprint 중복 셀 무시

					if (box.Overlaps(GetUnitHitbox(u)))
					{
						_hitboxQueryResult.Add(u);
						_hitboxQueryResultSet.Add(u);
					}
				}
			}
		}
		else if (attacker.Session != null)
		{
			foreach (var u in attacker.Session.units)
			{
				if (u == null || u == attacker || u.Health.hp <= 0) continue;
				if (u.currentFloor != attacker.currentFloor) continue;
				if (!attacker.IsEnemy(u)) continue;

				if (box.Overlaps(GetUnitHitbox(u)))
				{
					_hitboxQueryResult.Add(u);
					_hitboxQueryResultSet.Add(u);
				}
			}
		}

		return _hitboxQueryResult;
	}

	// 특정 대상 포함 여부만 확인하던 자리를 위한 전용 진입점 — _hitboxQueryResultSet을 재사용해
	// List.Contains()의 선형 Equals 호출을 피한다. GetEnemiesInHitbox와 동일하게 호출 직후 즉시 소비할 것.
	public static bool GetEnemiesInHitboxContains(Unit attacker, Hitbox box, Unit target)
	{
		GetEnemiesInHitbox(attacker, box);
		return _hitboxQueryResultSet.Contains(target);
	}

	// 예상 피해량 계산용 물리/마법 분류 — HumanKnowledgeBase._magicalSkillArchetypes(GroundAoE/Curse만 마법)와 같은 기준이며, 스킬에 damageType 필드가 생기면 이 한 곳만 바꾼다.
	public static bool IsMagicalDamage(SkillAction skill) => skill is SkillAction_GroundAoE || skill is SkillAction_Curse;

	public static Hitbox GetUnitHitbox(Unit u)
	{
		Vector2 size = u.unitType != null ? new Vector2(u.unitType.footprint.x, u.unitType.footprint.y) : new Vector2(1, 1);
		return new Hitbox
		{
			center = (Vector2)u.position + size * 0.5f,
			size   = size
		};
	}

	/// <summary>
	/// 히트박스와의 교차 면적 비율에 따라 데미지를 적용합니다.
	/// 면적이 많이 겹칠수록 더 많은 데미지를 입습니다.
	/// </summary>
	// onHit — 대상별 피해 적용 직후(스턴 포함) 호출되는 선택적 콜백. GetEnemiesInHitbox를 밖에서 따로
	// 다시 호출하면 그 사이 죽은 대상이 두 번째 조회에서 걸러져 킬 데미지 히트에 이펙트가 안 뜬다.
	public static void DamageEnemiesInHitboxWithAreaRatio(Unit attacker, Hitbox attackBox, float multiplier, bool stun = false, float stunDuration = 0f, Action<Unit> onHit = null)
	{
		foreach (var t in GetEnemiesInHitbox(attacker, attackBox))
		{
			Hitbox targetBox    = GetUnitHitbox(t);
			float  overlapRatio = attackBox.CalculateOverlapRatio(targetBox);

			// 교차 비율에 따라 데미지 조정 (최소 0.1배)
			float finalDamage = Mathf.Max(1f, attacker.CombatStat.physicalAttack * Mathf.Max(0.1f, multiplier * overlapRatio));
			float hpBefore = t.Health.hp;
			t.TakePhysicalDamage(finalDamage, attacker);
			if (t.Health.hp < hpBefore)
			{
				if (stun) t.ApplyStun(stunDuration);
				onHit?.Invoke(t);
				FloorOneCombat.OnSkillHit(attacker, t, attacker.CombatState.State.lastSkillName, hpBefore - t.Health.hp);
			}

			// 로깅: 개발용 (필요시 제거)
			// LogHelper.Log(LogHelper.GAME, $"{attacker.unitType.typeName} → {t.unitType.typeName}: 교차비율={overlapRatio:P0}, 데미지={finalDamage:F1}");
		}
	}

	/// <summary>
	/// 마법 데미지 버전 - 히트박스 교차 면적 비율 적용
	/// </summary>
	public static void DamageMagicalEnemiesInHitboxWithAreaRatio(Unit attacker, Hitbox attackBox, float multiplier, bool stun = false, float stunDuration = 0f)
	{
		foreach (var t in GetEnemiesInHitbox(attacker, attackBox))
		{
			Hitbox targetBox    = GetUnitHitbox(t);
			float  overlapRatio = attackBox.CalculateOverlapRatio(targetBox);

			// 교차 비율에 따라 데미지 조정 (최소 0.1배)
			float finalDamage = Mathf.Max(1f, attacker.CombatStat.magicalAttack * Mathf.Max(0.1f, multiplier * overlapRatio));
			float hpBefore = t.Health.hp;
			t.TakeMagicalDamage(finalDamage, attacker);
			if (stun && t.Health.hp < hpBefore) t.ApplyStun(stunDuration);
		}
	}

	// ─── 히트박스 빌더 ─────────────────────────────────────────────────

	/// <summary>
	/// 주어진 각도 기반으로 라인 히트박스를 생성합니다 (공격 시 자유 각도 지원)
	/// </summary>
	public static Hitbox BuildLineHitboxWithAngle(Unit unit, int range, float angleRad)
	{
		Vector2 dir        = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
		Vector2 unitCenter = (Vector2)unit.position + new Vector2(unit.unitType.footprint.x, unit.unitType.footprint.y) * 0.5f;
		Vector2 center     = unitCenter + dir * (range * 0.5f + 0.5f);

		return new Hitbox
		{
			center   = center,
			size     = new Vector2(range, 1),
			rotation = angleRad * Mathf.Rad2Deg
		};
	}

	/// <summary>
	/// 주어진 각도 기반으로 직사각형 히트박스를 생성합니다 (공격 시 자유 각도 지원)
	/// </summary>
	public static Hitbox BuildRectHitboxWithAngle(Unit unit, int width, int depth, float angleRad)
	{
		Vector2 forward    = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
		Vector2 unitCenter = (Vector2)unit.position + new Vector2(unit.unitType.footprint.x, unit.unitType.footprint.y) * 0.5f;
		Vector2 center     = unitCenter + forward * (depth * 0.5f + 0.5f);

		return new Hitbox
		{
			center   = center,
			size     = new Vector2(depth, width),
			rotation = angleRad * Mathf.Rad2Deg
		};
	}

	// ─── 유틸리티 ──────────────────────────────────────────────────────

	public static Dir GetDirection8(Vector2Int diff)
	{
		if (diff == Vector2Int.zero) return Dir.DOWN;

		int x = diff.x;
		int y = diff.y;

		if (x > 0 && y > 0) return Dir.UP_RIGHT;
		if (x > 0 && y < 0) return Dir.DOWN_RIGHT;
		if (x < 0 && y > 0) return Dir.UP_LEFT;
		if (x < 0 && y < 0) return Dir.DOWN_LEFT;
		if (x > 0) return Dir.RIGHT;
		if (x < 0) return Dir.LEFT;
		if (y > 0) return Dir.UP;
		return Dir.DOWN;
	}

	// 쿨감 상한 — units.json의 cooltimeReduction이 거의 모든 유닛에서 90~95라, 상한이 없으면 전원이
	// 항상 최대 감소를 받는다. 조정하려면 이 상한(전역) 또는 skills.json + 프리팹의 baseCooldown(개별)을 바꾼다.
	public const float MaxCooldownReductionPercent = 25f;

	public static float ApplyCooldown(Unit unit, float baseCd)
	{
		float reduction = Mathf.Min(MaxCooldownReductionPercent, unit.BaseStat.cooltimeReduction);
		return baseCd * (1f - reduction / 100f) * FloorOneCombat.CooldownMultiplier(unit); // 1층 제자리 사격·발붙이고 쏘기
	}
}
