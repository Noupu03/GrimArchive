using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 1층 장난감 왕국 고유 스킬(skills.json의 skillArchetype "F1*"). 모두 AI가 자동으로 고른다(사용자 확정 2026-12-13 — 플레이어가 직접 쓰는 스킬 없음).
// SkillAction 인스턴스는 유닛 종류 전체가 공유하므로 상태는 유닛(FloorOneUnitState)에 둔다. 문서에 없는 수치는 skills.json의 자리표시자다.
public abstract class FloorOneSkill : SkillAction
{
	protected readonly SkillData D;
	protected const float Never = -10000f;

	protected FloorOneSkill(SkillData data) { D = data; SkillName = data.skillName; }

	public static SkillAction Create(SkillData d)
	{
		switch (d.skillArchetype)
		{
			case "F1Spin": return new F1SpinSkill(d);
			case "F1Repair": return new F1RepairSkill(d);
			case "F1Root": return new F1RootSkill(d);
			case "F1Kick": return new F1KickSkill(d);
			case "F1BehindStrike": return new F1BehindStrikeSkill(d);
			case "F1LeapBack": return new F1LeapBackSkill(d);
			case "F1Taunt": return new F1TauntSkill(d);
			case "F1Lock": return new F1LockSkill(d);
			case "F1Bumper": return new F1BumperSkill(d);
			case "F1Barrier": return new F1BarrierSkill(d);
			case "F1Summon": return new F1SummonSkill(d);
			case "F1FocusOrder": return new F1FocusOrderSkill(d);
			case "F1Ultimate": return new F1UltimateSkill(d);
			case "F1FrontSweep": return new F1FrontSweepSkill(d);
			case "F1Cover": return new F1CoverSkill(d);
			case "F1SlashGuard": return new F1SlashGuardSkill(d);
			case "F1Rally": return new F1RallySkill(d);
			case "F1SwapGuard": return new F1SwapGuardSkill(d);
			case "F1FlankDash": return new F1FlankDashSkill(d);
			default: return null;
		}
	}

	public override float DefaultBaseCooldown => D.baseCooldown;
	public override int HitRange => Mathf.Max(1, D.hitRange);
	public override bool IsAvailable(Unit unit) => FloorOneCombat.Enabled && IsCooldownReady(unit, D.cooldownSlot);

	protected void StartCooldown(Unit u) => u.CombatState.State.skillCooldowns[D.cooldownSlot] = ApplyCooldown(u, D.baseCooldown);
	protected static bool Alive(Unit u) => FloorOneCombat.Alive(u);
	protected static int Dist(Unit a, Unit b) => AIMovementHelper.ChebyshevDistance(a.position, b.position);
	protected static bool Adjacent(Unit a, Unit b) => a != null && b != null && a.currentFloor == b.currentFloor && TouchDistance(a, b) <= 1;

	// 두 몸체(footprint) 사이 체비쇼프 간격 — 0이면 겹침, 1이면 맞닿음.
	protected static int TouchDistance(Unit a, Unit b)
	{
		Vector2Int sa = a.FootprintSize, sb = b.FootprintSize;
		int dx = Mathf.Max(0, Mathf.Max(a.position.x - (b.position.x + sb.x - 1), b.position.x - (a.position.x + sa.x - 1)));
		int dy = Mathf.Max(0, Mathf.Max(a.position.y - (b.position.y + sb.y - 1), b.position.y - (a.position.y + sa.y - 1)));
		return Mathf.Max(dx, dy);
	}

	protected float Priority(Unit unit, Unit target, float minDist)
	{
		float p = D.priorityBase;
		if (target != null && target.Health != null && unit.CombatStat.physicalAttack * D.damageMultiplier * Mathf.Max(1f, D.priorityKillMultiplier) >= target.Health.hp && D.damageMultiplier > 0f) p += D.priorityKillBonus;
		if (minDist <= D.priorityRangeThreshold) p += D.priorityRangeBonus;
		return p;
	}

	// 피해 없는 즉발 기술 — 위협 범위를 만들지 않고 바로 적용한다(시전 기록·마나·모션 후딜은 일반 공격과 같다).
	protected void Instant(Unit u, Action effect)
	{
		u.CombatState.State.lastSkillName = SkillName;
		FloorOneCombat.OnSkillCast(u, SkillName);
		CodexSystem.OnSkillActivated(u, SkillName);
		u.Generate?.PlaySkillExecuteAnim(u, SkillName, true);
		try { effect?.Invoke(); }
		finally
		{
			StartCooldown(u);
			u.ReserveActionRecovery(0.3f);
		}
	}

	// 시전 시간이 있는 피해 없는 기술 — 위협 범위는 시전자 칸에만 둬 아무도 회피 반응을 하지 않는다.
	protected void Delayed(Unit u, Action effect)
	{
		var threat = ThreatTileData.Create();
		threat.shape = ThreatShape.LINE;
		threat.hitbox = new Hitbox { center = GetUnitHitbox(u).center, size = new Vector2(0.01f, 0.01f) };
		BeginAttackCast(u, D.baseDelayMs, threat, effect, () => StartCooldown(u), skillName: SkillName);
	}

	protected static void Float(Unit at, string text, Color color)
		=> at?.UI?.ShowFloatingTextAt(new Vector3(at.position.x + 0.5f, at.position.y + 1.3f, 0f), text, color, 0.8f);

	protected static Unit UnitAt(Unit asker, Vector2Int p)
		=> asker.Session != null && asker.Session.unitGrid.TryGetValue(new Vector3Int(p.x, p.y, asker.currentFloor), out Unit u) ? u : null;

	protected static IEnumerable<Unit> AdjacentEnemies(Unit u)
	{
		if (u.Session == null) yield break;
		foreach (var e in u.Session.units)
			if (Alive(e) && e.currentFloor == u.currentFloor && u.IsEnemy(e) && Adjacent(u, e) && !FloorOneCombat.IsUntargetable(u, e)) yield return e;
	}

	protected static int CountAdjacentEnemies(Unit u) { int n = 0; foreach (var _ in AdjacentEnemies(u)) n++; return n; }

	// 일반 피격 스파크는 피해 처리에서 이미 재생한다.
	protected void PlaySkillEffect(Unit caster, Unit target)
	{
		if (D.hitEffectPrefab != null && D.hitEffectPrefab != caster.Generate?.GetVisualDefinition(caster)?.hitSparkPrefab)
			caster.VFX?.Spawn(D.hitEffectPrefab, target);
	}

	protected void Hit(Unit attacker, Unit target, float multiplier, string skillName, bool playImpact = true)
	{
		if (!Alive(target)) return;
		float before = target.Health.hp;
		target.TakePhysicalDamage(Mathf.Max(1f, attacker.CombatStat.physicalAttack * multiplier), attacker);
		float damage = before - target.Health.hp;
		FloorOneCombat.OnSkillHit(attacker, target, skillName, damage);
		if (playImpact && damage > 0f) PlaySkillEffect(attacker, target);
	}

	// 한 칸씩 밀거나 옮긴다 — 지형·닫힌 문·다른 유닛에 막히면 그 앞에서 멈춘다.
	protected static bool StepTo(Unit u, Vector2Int to)
	{
		if (!u.CanMove(to)) return false;
		Vector2Int before = u.position;
		u.ForceMove(to);
		return u.position != before;
	}

	protected static void Face(Unit u, Unit target)
	{
		if (target == null) return;
		u.currentDir = GetDirection8(target.position - u.position);
		u.Generate?.UpdateUnitSpriteForDirection(u);
	}
}

// ── 오뚜기 근위병 〈한 바퀴 휘두르기〉: 직전 표적 방향부터 시계방향으로 인접 8칸을 차례로 친다(칸마다 평타의 60%, 여러 칸의 적은 여러 번) ──
public sealed class F1SpinSkill : FloorOneSkill
{
	public F1SpinSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist)
	{
		int n = CountAdjacentEnemies(unit);
		return n == 0 ? Never : Priority(unit, target, minDist) + 15f * (n - 1);
	}
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => CountAdjacentEnemies(unit) > 0;
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		var threat = ThreatTileData.Create();
		threat.shape = ThreatShape.RECT;
		Vector2Int fp = unit.FootprintSize;
		threat.hitbox = new Hitbox { center = GetUnitHitbox(unit).center, size = new Vector2(fp.x + 2, fp.y + 2) };
		Unit last = unit.CombatTargeting.AttackTarget ?? target;
		Vector2Int startDir = last != null ? FloorOneMath.StepAway(unit.position, last.position) : Vector2Int.up;
		BeginAttackCast(unit, D.baseDelayMs, threat, () => SpinAsync(unit, startDir).Forget(), () => StartCooldown(unit), skillName: SkillName);
	}

	private async UniTaskVoid SpinAsync(Unit unit, Vector2Int startDir)
	{
		if (!Alive(unit)) return;
		// 회전 궤적은 시전자 중심으로 한 번만 재생한다. 대상별 기본 피격은 그대로 둔다.
		PlaySkillEffect(unit, unit);
		var ring = FloorOneMath.RingAround(unit.position, unit.FootprintSize, startDir);
		foreach (var cell in ring)
		{
			if (!Alive(unit)) return;
			Unit e = UnitAt(unit, cell);
			if (Alive(e) && unit.IsEnemy(e)) Hit(unit, e, D.damageMultiplier, SkillName, playImpact: false);
			await UniTask.Delay(50);
		}
	}
}

// ── 블록 신호수 〈전투 수리〉: 전투 중 시야 안 HP가 줄어든 아군 방어건물 한 채를 일정 시간 나눠 회복 ──
public sealed class F1RepairSkill : FloorOneSkill
{
	public F1RepairSkill(SkillData d) : base(d) { }
	public override SkillAffinity Affinity => SkillAffinity.Ally;
	public override Unit ResolveTarget(Unit unit, Unit nearestEnemy) => FindDamagedStructure(unit);
	public override bool IsAvailable(Unit unit)
		=> base.IsAvailable(unit) && unit.FloorOne.repairTarget == null && FloorOneCombat.IsInCombat(unit) && FindDamagedStructure(unit) != null;
	public override float GetPriority(Unit unit, Unit target, float minDist) => D.priorityBase;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist)
		=> target != null && target.IsStructureUnit() && Dist(unit, target) <= HitRange && HasClearLineTo(unit, target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			var s = unit.FloorOne;
			s.repairTarget = target;
			s.repairUntil = Time.time + D.effectDuration;
			s.repairPerTick = D.effectAmount;
			s.nextRepairTick = Time.time;
			PlaySkillEffect(unit, target);
			Float(target, "수리", new Color(1f, 0.85f, 0.3f));
		});
	}

	private Unit FindDamagedStructure(Unit unit)
	{
		if (unit.Session == null) return null;
		Unit best = null;
		float bestRatio = 1f;
		foreach (var u in unit.Session.units)
		{
			if (!Alive(u) || !u.IsStructureUnit() || u.currentFloor != unit.currentFloor || unit.IsEnemy(u)) continue;
			float ratio = u.Health.hp / Mathf.Max(1f, u.Health.maxHp);
			if (ratio >= 1f || ratio >= bestRatio || Dist(unit, u) > HitRange || !HasClearLineTo(unit, u)) continue;
			bestRatio = ratio;
			best = u;
		}
		return best;
	}
}

// ── 블록 신호수 〈정지 명령〉: 적 한 기를 5초 동안 현재 칸에 묶는다(공격은 허용) ──
public sealed class F1RootSkill : FloorOneSkill
{
	public F1RootSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist)
		=> target == null || target.FloorOne.rootedUntil > Time.time || target.isImmobile ? Never : Priority(unit, target, minDist);
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist)
		=> Alive(target) && Dist(unit, target) <= HitRange && HasClearLineTo(unit, target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			target.FloorOne.rootedUntil = Time.time + D.effectDuration;
			PlaySkillEffect(unit, target);
			Float(target, "정지!", new Color(1f, 0.6f, 0.2f));
		});
	}
}

// ── 호두까기 인형 〈발차기〉: 붙은 적에게 평타의 50%, 뒤로 2칸. 둘째 칸을 다른 적이 막으면 그 적도 25% ──
public sealed class F1KickSkill : FloorOneSkill
{
	public F1KickSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist) => Adjacent(unit, target) ? Priority(unit, target, minDist) : Never;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => Adjacent(unit, target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		var threat = ThreatTileData.Create();
		threat.shape = ThreatShape.LINE;
		threat.range = 1;
		BeginAttackCast(unit, D.baseDelayMs, threat, () =>
		{
			if (!Alive(target) || !Adjacent(unit, target)) return;
			Hit(unit, target, D.damageMultiplier, SkillName);
			if (!Alive(target) || target.isImmobile) return;
			int distance = Mathf.Max(1, D.multiHitCount);
			var (final, blocked, step) = FloorOneMath.KnockbackPath(unit.position, target.position, distance, p => target.CanMove(p));
			if (final != target.position) target.ForceMove(final);
			if (blocked.HasValue && step == 2)
			{
				Unit other = UnitAt(unit, blocked.Value);
				if (Alive(other) && other != target && unit.IsEnemy(other)) Hit(unit, other, D.effectAmount > 0f ? D.effectAmount : 0.25f, SkillName); // 평타(공격력×1) 기준 25%
			}
		}, () => StartCooldown(unit), skillName: SkillName);
	}
}

// ── 발레리나 인형 〈후방 기습〉: 적 바로 뒤 칸이 비어 있으면 옆을 돌아 그 칸으로 가서 즉시 기습 ──
public sealed class F1BehindStrikeSkill : FloorOneSkill
{
	public F1BehindStrikeSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist)
		=> target != null && TryGetBehind(unit, target, out _) ? Priority(unit, target, minDist) : Never;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist)
		=> Alive(target) && Dist(unit, target) <= HitRange && HasClearLineTo(unit, target) && TryGetBehind(unit, target, out _);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		if (!TryGetBehind(unit, target, out Vector2Int behind)) return;
		unit.ForceMove(behind);
		Face(unit, target);
		unit.CombatState.State.currentAttackAngle = ((UnitFunction)unit).CalculateAttackAngleToEnemy(target, 1);
		var threat = ThreatTileData.Create();
		threat.shape = ThreatShape.LINE;
		threat.range = 1;
		BeginAttackCast(unit, D.baseDelayMs, threat, () =>
		{
			if (!Alive(target) || !Adjacent(unit, target)) return;
			bool back = SkillAction_Backstab.IsBackstab(unit, target) && !FloorOneCombat.IgnoresAmbushBonus(target);
			Hit(unit, target, D.damageMultiplier * (back ? Mathf.Max(1f, D.effectAmount) : 1f), SkillName);
			if (back) Float(target, "기습!", Color.red);
		}, () => StartCooldown(unit), skillName: SkillName);
	}

	// 대상의 등 뒤 칸(대상이 바라보는 방향의 반대) — 1×1 대상만, 비어 있고 시전자가 설 수 있어야 한다.
	private static bool TryGetBehind(Unit unit, Unit target, out Vector2Int behind)
	{
		behind = default;
		if (target.FootprintSize != Vector2Int.one || unit.FootprintSize != Vector2Int.one) return false;
		behind = target.position - target.GetDirVector(target.currentDir);
		if (behind == unit.position) return false; // 이미 뒤에 있다
		return unit.CanMove(behind) && !FloorOneCombat.IsMoveLocked(unit);
	}
}

// ── 발레리나 인형 〈뒤로 도약〉: 적에게서 멀어지는 방향으로 최대 2칸 ──
public sealed class F1LeapBackSkill : FloorOneSkill
{
	public F1LeapBackSkill(SkillData d) : base(d) { }
	private const float UseBelowHpRatio = 0.6f; // 자리표시자: 체력이 이 비율 이하이고 적이 붙어 있으면 거리를 벌린다
	public override float GetPriority(Unit unit, Unit target, float minDist)
		=> Adjacent(unit, target) && unit.Health.hp / Mathf.Max(1f, unit.Health.maxHp) <= UseBelowHpRatio ? Priority(unit, target, minDist) : Never;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => Adjacent(unit, target) && !FloorOneCombat.IsMoveLocked(unit);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			Vector2Int dest = FloorOneMath.LeapBack(unit.position, target.position, Mathf.Max(1, D.multiHitCount), p => unit.CanMove(p));
			if (dest != unit.position)
			{
				Vector2Int start = unit.position;
				unit.ForceMove(dest);
				if (unit.position != start) PlaySkillEffect(unit, unit);
			}
			Face(unit, target);
		});
	}
}

// ── 마트료시카 〈달그락 도발〉: 인접한 적들이 마트료시카를 공격 대상으로 삼는다 ──
public sealed class F1TauntSkill : FloorOneSkill
{
	public F1TauntSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist)
	{
		int n = 0;
		foreach (var e in AdjacentEnemies(unit)) if (e.FloorOne.tauntedBy != unit || e.FloorOne.tauntUntil <= Time.time) n++;
		return n == 0 ? Never : Priority(unit, target, minDist) + 5f * n;
	}
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => CountAdjacentEnemies(unit) > 0;
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			foreach (var e in new List<Unit>(AdjacentEnemies(unit)))
			{
				e.FloorOne.tauntedBy = unit;
				e.FloorOne.tauntUntil = Time.time + D.effectDuration;
				e.CombatTargeting.AttackTarget = unit;
			}
			PlaySkillEffect(unit, unit);
			Float(unit, "달그락!", new Color(1f, 0.9f, 0.4f));
		});
	}
}

// ── 마트료시카 〈몸통 잠그기〉: 이동·공격을 멈추고 받는 피해를 줄인다 ──
public sealed class F1LockSkill : FloorOneSkill
{
	public F1LockSkill(SkillData d) : base(d) { }
	private const float UseBelowHpRatio = 0.5f; // 자리표시자
	public override float GetPriority(Unit unit, Unit target, float minDist)
		=> CountAdjacentEnemies(unit) > 0 && unit.Health.hp / Mathf.Max(1f, unit.Health.maxHp) <= UseBelowHpRatio ? Priority(unit, target, minDist) : Never;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => true;
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			var s = unit.FloorOne;
			float until = Time.time + D.effectDuration;
			s.lockedUntil = until;
			s.guardUntil = until;
			s.guardMultiplier = D.effectAmount > 0f ? D.effectAmount : FloorOneTuning.LockGuardMultiplier;
			PlaySkillEffect(unit, unit);
			Float(unit, "몸통 잠금", new Color(0.7f, 0.8f, 1f));
		});
	}
}

// ── 반창고 구급차 〈범퍼 돌파〉(평타): 인접한 적을 들이받고 앞으로 돌파한다 — 평타에도 재사용 시간이 있다 ──
public sealed class F1BumperSkill : FloorOneSkill
{
	public F1BumperSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist) => Adjacent(unit, target) ? Priority(unit, target, minDist) : Never;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => Adjacent(unit, target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		var threat = ThreatTileData.Create();
		threat.shape = ThreatShape.LINE;
		threat.range = 1;
		BeginAttackCast(unit, D.baseDelayMs, threat, () =>
		{
			if (!Alive(target) || !Adjacent(unit, target)) return;
			Hit(unit, target, D.damageMultiplier, SkillName);
			Vector2Int dir = FloorOneMath.StepAway(unit.position, target.position);
			if (Alive(target) && !target.isImmobile && target.CanMove(target.position + dir)) target.ForceMove(target.position + dir);
			if (!FloorOneCombat.IsMoveLocked(unit)) StepTo(unit, unit.position + dir);
		}, () => StartCooldown(unit), skillName: SkillName);
	}
}

// ── 반창고 구급차 〈보호 반창고〉: 아군 한 기에 최대 HP와 별도로 소모되는 추가 HP — 다시 붙이면 보호량·지속시간 교체 ──
public sealed class F1BarrierSkill : FloorOneSkill
{
	public F1BarrierSkill(SkillData d) : base(d) { }
	private const float UseBelowHpRatio = 0.8f; // 자리표시자: 전투 중이고 이 비율 이하인 아군
	public override SkillAffinity Affinity => SkillAffinity.Ally;
	public override Unit ResolveTarget(Unit unit, Unit nearestEnemy) => FindTarget(unit);
	public override bool IsAvailable(Unit unit) => base.IsAvailable(unit) && FindTarget(unit) != null;
	public override float GetPriority(Unit unit, Unit target, float minDist) => D.priorityBase;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist)
		=> Alive(target) && Dist(unit, target) <= HitRange && HasClearLineTo(unit, target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			target.FloorOne.barrierHp = D.effectAmount;
			target.FloorOne.barrierUntil = Time.time + D.effectDuration;
			PlaySkillEffect(unit, target);
			Float(target, $"보호 +{D.effectAmount:0}", new Color(0.6f, 0.9f, 1f));
		});
	}

	private Unit FindTarget(Unit unit)
	{
		if (unit.Session == null) return null;
		Unit best = null;
		float bestRatio = UseBelowHpRatio;
		foreach (var u in unit.Session.units)
		{
			if (!Alive(u) || u.currentFloor != unit.currentFloor || unit.IsEnemy(u) || u.IsStructureUnit()) continue;
			float ratio = u.Health.hp / Mathf.Max(1f, u.Health.maxHp);
			if (ratio > bestRatio || u.FloorOne.barrierHp > 0f && u.FloorOne.barrierUntil > Time.time) continue;
			if (Dist(unit, u) > HitRange || !FloorOneCombat.IsInCombat(u) || !HasClearLineTo(unit, u)) continue;
			bestRatio = ratio;
			best = u;
		}
		return best;
	}
}

// ── 장난감 왕 〈마트료시카·호두까기 인형·발레리나 인형 소환〉: 종류별 최대 2기, 일정 시간 뒤나 처치되면 시체 없이 사라진다 ──
public sealed class F1SummonSkill : FloorOneSkill
{
	public F1SummonSkill(SkillData d) : base(d) { }
	private string SummonType => SkillName.Replace(" 소환", "");
	public override bool IsAvailable(Unit unit)
		=> base.IsAvailable(unit) && FloorOneCombat.IsInCombat(unit) && FloorOneMath.CanSummonMore(CountAlive(unit), FloorOneTuning.SummonMaxPerKind);
	public override float GetPriority(Unit unit, Unit target, float minDist) => D.priorityBase - 5f * CountAlive(unit);
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => true;
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Delayed(unit, () =>
		{
			if (!Alive(unit)) return;
			Unit m = FloorOneSpawner.SpawnSummon(unit, SummonType, D.effectDuration > 0f ? D.effectDuration : FloorOneTuning.SummonLifetime);
			if (m == null) return;
			PlaySkillEffect(unit, m);
			Float(m, "소환", new Color(0.9f, 0.7f, 1f));
		});
	}

	private int CountAlive(Unit king)
	{
		int n = 0;
		foreach (var m in king.FloorOne.summons) if (Alive(m) && FloorOneCombat.Is(m, SummonType)) n++;
		return n;
	}
}

// ── 장난감 왕 〈공격 명령〉: 일반 소환 인형들이 지목한 적을 계속 공격한다 — 다음 명령이나 대상 사망까지 ──
public sealed class F1FocusOrderSkill : FloorOneSkill
{
	public F1FocusOrderSkill(SkillData d) : base(d) { }
	public override bool IsAvailable(Unit unit) => base.IsAvailable(unit) && HasCommandableSummon(unit);
	public override float GetPriority(Unit unit, Unit target, float minDist)
		=> target == null || unit.FloorOne.focusTarget == target ? Never : D.priorityBase;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => Alive(target) && unit.IsEnemy(target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			unit.FloorOne.focusTarget = target;
			foreach (var m in unit.FloorOne.summons)
				if (Alive(m) && !FloorOneCombat.Is(m, FloorOneUnitNames.RagGolem)) m.FloorOne.focusTarget = target;
			PlaySkillEffect(unit, target);
			Float(target, "표적!", new Color(1f, 0.4f, 0.4f));
		});
	}

	private static bool HasCommandableSummon(Unit king)
	{
		foreach (var m in king.FloorOne.summons) if (Alive(m) && !FloorOneCombat.Is(m, FloorOneUnitNames.RagGolem)) return true;
		return false;
	}
}

// ── 장난감 왕 〈누더기 골렘 소환〉(필살기): HP가 경계값 이하일 때 한 전투에 한 번 ──
public sealed class F1UltimateSkill : FloorOneSkill
{
	public F1UltimateSkill(SkillData d) : base(d) { }
	private float Threshold => D.effectAmount > 0f ? D.effectAmount : FloorOneTuning.UltimateHpThreshold;
	public override bool IsAvailable(Unit unit)
		=> base.IsAvailable(unit) && FloorOneCombat.IsInCombat(unit)
		&& FloorOneMath.CanUseUltimate(unit.Health.hp / Mathf.Max(1f, unit.Health.maxHp), Threshold, unit.FloorOne.ultimateUsedThisBattle);
	public override float GetPriority(Unit unit, Unit target, float minDist) => D.priorityBase;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => true;
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		unit.FloorOne.ultimateUsedThisBattle = true;
		Delayed(unit, () =>
		{
			if (!Alive(unit)) return;
			Unit g = FloorOneSpawner.SpawnRagGolem(unit);
			if (g == null) return;
			PlaySkillEffect(unit, g);
			Float(g, "누더기 골렘!", new Color(1f, 0.5f, 0.2f));
		});
	}
}

// ── 누더기 골렘 평타: 3×3 몸체 앞면에 맞닿은 가로 3칸을 휩쓴다 ──
public sealed class F1FrontSweepSkill : FloorOneSkill
{
	public F1FrontSweepSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist) => Priority(unit, target, minDist);
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist)
	{
		if (!Alive(target)) return false;
		foreach (var c in FrontCells(unit, target)) if (UnitAt(unit, c) == target) return true;
		return false;
	}
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		var cells = FrontCells(unit, target);
		var threat = ThreatTileData.Create();
		threat.shape = ThreatShape.RECT;
		Vector2 min = cells[0], max = cells[0];
		foreach (var c in cells) { min = Vector2.Min(min, c); max = Vector2.Max(max, c); }
		threat.hitbox = new Hitbox { center = (min + max) * 0.5f + new Vector2(0.5f, 0.5f), size = (max - min) + Vector2.one };
		BeginAttackCast(unit, D.baseDelayMs, threat, () =>
		{
			var hit = new HashSet<Unit>();
			foreach (var c in cells)
			{
				Unit e = UnitAt(unit, c);
				if (Alive(e) && unit.IsEnemy(e) && hit.Add(e)) Hit(unit, e, D.damageMultiplier, SkillName);
			}
		}, () => StartCooldown(unit), skillName: SkillName);
	}

	// 대상 쪽 4방향 앞면의 맞닿은 칸(몸체 폭만큼).
	private static List<Vector2Int> FrontCells(Unit unit, Unit target)
	{
		Vector2Int fp = unit.FootprintSize;
		Vector2 center = (Vector2)unit.position + new Vector2(fp.x / 2f, fp.y / 2f);
		Vector2 to = (Vector2)target.position + new Vector2(0.5f, 0.5f) - center;
		var cells = new List<Vector2Int>();
		if (Mathf.Abs(to.x) >= Mathf.Abs(to.y))
		{
			int x = to.x >= 0 ? unit.position.x + fp.x : unit.position.x - 1;
			for (int y = 0; y < fp.y; y++) cells.Add(new Vector2Int(x, unit.position.y + y));
		}
		else
		{
			int y = to.y >= 0 ? unit.position.y + fp.y : unit.position.y - 1;
			for (int x = 0; x < fp.x; x++) cells.Add(new Vector2Int(unit.position.x + x, y));
		}
		return cells;
	}
}

// ── 나무 방패잡이 〈동료 가리기〉: 위협받는 인접 아군 앞을 막아 그 아군이 받는 피해를 줄인다 ──
public sealed class F1CoverSkill : FloorOneSkill
{
	public F1CoverSkill(SkillData d) : base(d) { }
	public override SkillAffinity Affinity => SkillAffinity.Ally;
	public override Unit ResolveTarget(Unit unit, Unit nearestEnemy) => FindTarget(unit);
	public override bool IsAvailable(Unit unit) => base.IsAvailable(unit) && FindTarget(unit) != null;
	public override float GetPriority(Unit unit, Unit target, float minDist) => D.priorityBase;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => Alive(target) && Adjacent(unit, target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			target.FloorOne.coveredBy = unit;
			target.FloorOne.coveredUntil = Time.time + D.effectDuration;
			target.FloorOne.coverMultiplier = D.effectAmount > 0f ? D.effectAmount : FloorOneTuning.CoverGuardMultiplier;
			PlaySkillEffect(unit, target);
			Float(target, "엄호", new Color(0.8f, 0.7f, 0.5f));
		});
	}

	private static Unit FindTarget(Unit unit)
	{
		if (unit.Session == null) return null;
		Unit best = null;
		float bestRatio = 2f;
		foreach (var u in unit.Session.units)
		{
			if (u == unit || !Alive(u) || u.currentFloor != unit.currentFloor || unit.IsEnemy(u) || !Adjacent(unit, u)) continue;
			if (u.FloorOne.coveredUntil > Time.time || CountAdjacentEnemies(u) == 0) continue;
			float ratio = u.Health.hp / Mathf.Max(1f, u.Health.maxHp);
			if (ratio < bestRatio) { bestRatio = ratio; best = u; }
		}
		return best;
	}
}

// ── 초보 검사 〈베고 막기〉: 베고 나서 잠깐 받는 피해를 줄인다 ──
public sealed class F1SlashGuardSkill : FloorOneSkill
{
	public F1SlashGuardSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist) => Adjacent(unit, target) ? Priority(unit, target, minDist) : Never;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => GetEnemiesInHitboxContains(unit, BuildSkillHitbox(unit), target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		var threat = ThreatTileData.Create();
		threat.shape = ThreatShape.LINE;
		threat.range = 1;
		BeginAttackCast(unit, D.baseDelayMs, threat, () =>
		{
			DamageEnemiesInHitboxWithAreaRatio(unit, threat.hitbox, D.damageMultiplier);
			unit.FloorOne.guardUntil = Time.time + D.effectDuration;
			unit.FloorOne.guardMultiplier = D.effectAmount > 0f ? D.effectAmount : FloorOneTuning.SlashGuardMultiplier;
			PlaySkillEffect(unit, unit);
		}, () => StartCooldown(unit), skillName: SkillName);
	}
}

// ── 꼬마 영주 〈뭘 꾸물거려!〉: 아군 한 명의 정신력을 낮추고 공격력을 높인다 ──
public sealed class F1RallySkill : FloorOneSkill
{
	public F1RallySkill(SkillData d) : base(d) { }
	public override SkillAffinity Affinity => SkillAffinity.Ally;
	public override Unit ResolveTarget(Unit unit, Unit nearestEnemy) => FindTarget(unit);
	public override bool IsAvailable(Unit unit) => base.IsAvailable(unit) && FindTarget(unit) != null;
	public override float GetPriority(Unit unit, Unit target, float minDist) => D.priorityBase;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => Alive(target) && Dist(unit, target) <= HitRange && HasClearLineTo(unit, target);
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			FloorOneCombat.ApplyRally(target);
			PlaySkillEffect(unit, target);
			Float(target, "뭘 꾸물거려!", new Color(1f, 0.7f, 0.3f));
		});
	}

	private Unit FindTarget(Unit unit)
	{
		if (unit.Session == null) return null;
		Unit best = null;
		float bestAtk = -1f;
		foreach (var u in unit.Session.units)
		{
			if (u == unit || !Alive(u) || u.currentFloor != unit.currentFloor || unit.IsEnemy(u) || !(u is Human)) continue;
			if (u.StatLedger.Has("F1:뭘 꾸물거려!") || Dist(unit, u) > HitRange || !FloorOneCombat.IsInCombat(u)) continue;
			if (u.CombatStat.physicalAttack > bestAtk) { bestAtk = u.CombatStat.physicalAttack; best = u; }
		}
		return best;
	}
}

// ── 수습 기사 〈제 뒤로!〉: 위협받는 꼬마 영주와 자리를 바꾼다(1순위) ──
public sealed class F1SwapGuardSkill : FloorOneSkill
{
	public F1SwapGuardSkill(SkillData d) : base(d) { }
	private const float LordDangerHpRatio = 0.5f; // 자리표시자
	public override SkillAffinity Affinity => SkillAffinity.Ally;
	public override Unit ResolveTarget(Unit unit, Unit nearestEnemy) => FindLord(unit);
	public override bool IsAvailable(Unit unit) => base.IsAvailable(unit) && !FloorOneCombat.IsMoveLocked(unit) && FindLord(unit) != null;
	public override float GetPriority(Unit unit, Unit target, float minDist) => D.priorityBase;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist) => Alive(target) && Dist(unit, target) <= HitRange;
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Instant(unit, () =>
		{
			if (!FloorOneSpawner.TrySwap(unit, target)) return;
			PlaySkillEffect(unit, unit);
			Float(unit, "제 뒤로!", new Color(0.8f, 0.9f, 1f));
		});
	}

	private Unit FindLord(Unit unit)
	{
		if (!(unit is Human h) || h.party == null) return null;
		foreach (var m in h.party.Members)
		{
			if (m == unit || !Alive(m) || !FloorOneCombat.Is(m, FloorOneUnitNames.LittleLord) || m.currentFloor != unit.currentFloor) continue;
			if (Dist(unit, m) > HitRange || Adjacent(unit, m) && CountAdjacentEnemies(unit) > 0 && CountAdjacentEnemies(m) == 0) continue;
			bool threatened = CountAdjacentEnemies(m) > 0 || m.Health.hp / Mathf.Max(1f, m.Health.maxHp) <= LordDangerHpRatio && FloorOneCombat.IsInCombat(m);
			if (threatened && !FloorOneCombat.IsMoveLocked(m)) return m;
		}
		return null;
	}
}

// ── 곡도 용병 〈측면 돌파〉: 자기 이동속도의 2배로 옆으로 지나가며 곁의 적을 벤다 ──
public sealed class F1FlankDashSkill : FloorOneSkill
{
	public F1FlankDashSkill(SkillData d) : base(d) { }
	public override float GetPriority(Unit unit, Unit target, float minDist)
		=> target != null && Dist(unit, target) <= 2 && PickDirection(unit, target).HasValue ? Priority(unit, target, minDist) : Never;
	public override bool CanExecuteAgainst(Unit unit, Unit target, float dist)
		=> Alive(target) && Dist(unit, target) <= 2 && !FloorOneCombat.IsMoveLocked(unit) && PickDirection(unit, target).HasValue;
	public override void Execute(Unit unit, Unit target, float minDist)
	{
		Vector2Int? dir = PickDirection(unit, target);
		if (!dir.HasValue) return;
		Instant(unit, () => DashAsync(unit, dir.Value).Forget());
	}

	private async UniTaskVoid DashAsync(Unit unit, Vector2Int dir)
	{
		var hit = new HashSet<Unit>();
		int steps = Mathf.Max(1, D.multiHitCount);
		int stepMs = Mathf.RoundToInt(1000f / Mathf.Max(0.5f, unit.BaseStat.walkSpeed * 2f)); // 이동속도의 2배(문서)
		for (int i = 0; i < steps; i++)
		{
			if (!Alive(unit) || !StepTo(unit, unit.position + dir)) break;
			foreach (var e in new List<Unit>(AdjacentEnemies(unit)))
				if (hit.Add(e)) Hit(unit, e, D.damageMultiplier, SkillName);
			await UniTask.Delay(stepMs);
		}
	}

	// 대상 방향에 수직인 두 방향 중 끝까지 걸을 수 있는 쪽.
	private Vector2Int? PickDirection(Unit unit, Unit target)
	{
		Vector2Int to = FloorOneMath.StepAway(unit.position, target.position);
		Vector2Int a = new Vector2Int(-to.y, to.x), b = new Vector2Int(to.y, -to.x);
		if (a == Vector2Int.zero) return null;
		int steps = Mathf.Max(1, D.multiHitCount);
		foreach (var d in new[] { a, b })
		{
			bool ok = true;
			for (int i = 1; i <= steps && ok; i++) ok = unit.CanMove(unit.position + d * i);
			if (ok) return d;
		}
		return null;
	}
}
