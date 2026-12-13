using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

// 1층 장난감 왕국 전투 규칙의 세션 연결부 — 스킬·패시브·함정이 남긴 FloorOneUnitState를 피해·회복·이동·대상 선정 지점에서 읽는다.
// 훅을 부르는 곳: UnitFunction(피해·이동), SkillAction(사용 가능·시전·쿨다운), Projectile/광역 피해(적중), SkillAction_Heal(회복),
// CombatFSMState(대상), GameSession(틱·사망). 1층 종류가 아닌 유닛은 상태가 기본값이라 모든 훅이 그대로 통과한다.
public static class FloorOneCombat
{
	public static bool Enabled => AIConfigLoader.Behavior?.floorOneCombatRulesEnabled ?? true;

	private const string SrcLightStep = "F1:가벼운 발끝";
	private const string SrcRush = "F1:긴급 출동";
	private const string SrcBound = "F1:구속됨";
	private const string SrcSlow = "F1:발목 쏘기";
	private const string SrcRally = "F1:뭘 꾸물거려!";

	// 시한 능력치 효과(출처 키 → 만료 시각) — StatModifierLedger에 걸고 만료되면 되돌린다.
	private static readonly Dictionary<Unit, Dictionary<string, float>> _timedStats = new Dictionary<Unit, Dictionary<string, float>>();
	private static readonly Dictionary<string, float> _manaCost = new Dictionary<string, float> { { "치유의 기도", 15f }, { "빛의 화살", 10f } }; // 자리표시자
	private static readonly HashSet<Unit> _recentlyHealed = new HashSet<Unit>();
	private static readonly Dictionary<Unit, float> _healedAt = new Dictionary<Unit, float>();

	public static void ResetSession()
	{
		_timedStats.Clear();
		_recentlyHealed.Clear();
		_healedAt.Clear();
	}

	// ── 판정 도우미 ──
	public static string TypeOf(Unit u) => u?.unitType?.typeName;
	public static bool Is(Unit u, string typeName) => u != null && u.unitType != null && u.unitType.typeName == typeName;
	public static bool Alive(Unit u) => u != null && u.Health != null && u.Health.hp > 0f;

	public static bool IsInCombat(Unit u)
	{
		if (!Alive(u)) return false;
		if (Time.time - u.CombatState.State.lastHitTime < 5f && u.CombatState.State.lastHitTime > 0f) return true;
		foreach (var e in u.personalSpottedEnemies)
			if (Alive(e) && e.currentFloor == u.currentFloor) return true;
		return false;
	}

	public static bool IsMoveLocked(Unit u)
	{
		if (!Enabled || u == null) return false;
		var s = u.FloorOne;
		float now = Time.time;
		return s.rootedUntil > now || s.lockedUntil > now || s.feignUntil > now || s.boundByTrapUntil > now;
	}

	public static bool IsAttackLocked(Unit u)
	{
		if (!Enabled || u == null) return false;
		var s = u.FloorOne;
		float now = Time.time;
		return s.lockedUntil > now || s.feignUntil > now || s.boundByTrapUntil > now;
	}

	// 1층 효과가 이 스킬 사용을 막는가 — 잠금·구속·마나 부족(SkillAction.IsUsableNow가 부른다).
	public static bool CanUseSkill(Unit u, SkillAction s)
	{
		if (!Enabled || u == null || s == null) return true;
		if (IsAttackLocked(u)) return false;
		if (_manaCost.TryGetValue(s.SkillName ?? string.Empty, out float mp) && u.Health.mp < mp) return false;
		return true;
	}

	// 시전 시작(BeginAttackCast) — 마나를 쓰고, 같은 칸 연속 사격 횟수를 센다.
	public static void OnSkillCast(Unit u, string skillName)
	{
		if (!Enabled || u == null || string.IsNullOrEmpty(skillName)) return;
		if (_manaCost.TryGetValue(skillName, out float mp)) u.Health.mp = Mathf.Max(0f, u.Health.mp - mp);
		if (HasStationaryShooting(u) && IsBasicAttack(u, skillName))
		{
			var s = u.FloorOne;
			if (s.stationaryAt == u.position) s.stationaryShots++;
			else { s.stationaryAt = u.position; s.stationaryShots = 0; }
		}
		u.FloorOne.lastCombatTime = Time.time;
	}

	private static bool HasStationaryShooting(Unit u) => Is(u, FloorOneUnitNames.Nutcracker) || Is(u, FloorOneUnitNames.NoviceArcher);

	private static bool IsBasicAttack(Unit u, string skillName)
	{
		var skills = u.Generate?.GetSkills(u.unitType.typeName);
		return skills != null && skills.Count > 0 && skills[0] != null && skills[0].SkillName == skillName;
	}

	// 쿨다운 배율(SkillAction.ApplyCooldown) — 제자리 사격·발붙이고 쏘기는 같은 칸 연속 평타 간격을 줄인다(이동하면 초기화).
	public static float CooldownMultiplier(Unit u)
	{
		if (!Enabled || u == null || !HasStationaryShooting(u)) return 1f;
		string last = u.CombatState.State.lastSkillName;
		if (!IsBasicAttack(u, last) || u.FloorOne.stationaryAt != u.position) return 1f;
		return FloorOneMath.StationaryIntervalMultiplier(u.FloorOne.stationaryShots, FloorOneTuning.StationaryStepPerShot, FloorOneTuning.StationaryMinMultiplier);
	}

	// ── 받는 피해 배율(방어력 적용 전, TakePhysical/TakeMagical) ──
	public static float IncomingMultiplier(Unit defender, Unit attacker)
	{
		if (!Enabled || defender == null) return 1f;
		var s = defender.FloorOne;
		float now = Time.time;
		float m = 1f;
		if (s.guardUntil > now) m *= s.guardMultiplier;
		if (s.coveredUntil > now && Alive(s.coveredBy) && AIMovementHelper.IsAdjacent(defender.position, s.coveredBy.position)) m *= s.coverMultiplier;
		if (attacker != null)
		{
			bool melee = AIMovementHelper.IsAdjacent(defender.position, attacker.position);
			// 둘이 한 조(호송병): 아군과 붙어 있으면 근접 피해 감소
			if (melee && Is(defender, FloorOneUnitNames.Convoy) && HasAdjacentAlly(defender)) m *= FloorOneTuning.PairGuardMultiplier;
			// 나무 방패(방패잡이): 정면 피해 감소
			if (Is(defender, FloorOneUnitNames.WoodShield) && IsInFront(defender, attacker.position)) m *= FloorOneTuning.WoodShieldFrontMultiplier;
			// 마무리는 내가!(영주): 저체력 적에게 추가 피해
			if (Is(attacker, FloorOneUnitNames.LittleLord) && attacker.CombatState.State.lastSkillName == "마무리는 내가!")
				m *= FloorOneMath.FinisherMultiplier(defender.Health.hp / Mathf.Max(1f, defender.Health.maxHp), FloorOneTuning.FinisherThreshold, FloorOneTuning.FinisherBonus);
		}
		return m;
	}

	private static bool HasAdjacentAlly(Unit u)
	{
		if (u.Session == null) return false;
		foreach (var o in u.Session.units)
			if (o != u && Alive(o) && o.currentFloor == u.currentFloor && !u.IsEnemy(o) && AIMovementHelper.IsAdjacent(u.position, o.position)) return true;
		return false;
	}

	private static bool IsInFront(Unit u, Vector2Int from)
	{
		Vector2 fwd = u.GetDirVector(u.currentDir);
		Vector2 to = from - u.position;
		return to != Vector2.zero && Vector2.Dot(fwd.normalized, to.normalized) > 0.3f;
	}

	// 오뚜기 〈기습 방어 허용〉: 기습(등 뒤 공격)을 받아도 피해 배율 1배(SkillAction_Backstab가 묻는다).
	public static bool IgnoresAmbushBonus(Unit target) => Enabled && Is(target, FloorOneUnitNames.Tumbler);

	// ── HP 감소 직전(UnitFunction.TakeDamage) — 보호 반창고가 먼저 흡수하고, 왕은 가까운 소환 인형이 일부를 대신 받는다 ──
	public static float BeforeHpLoss(Unit u, float damage)
	{
		if (!Enabled || u == null || damage <= 0f) return damage;
		var s = u.FloorOne;
		if (s.barrierHp > 0f && s.barrierUntil > Time.time)
		{
			var (left, remaining) = FloorOneMath.AbsorbBarrier(s.barrierHp, damage);
			if (left < s.barrierHp) u.UI?.ShowFloatingTextAt(new Vector3(u.position.x + 0.5f, u.position.y + 1.2f, 0f), $"보호 {s.barrierHp - left:0}", new Color(0.6f, 0.9f, 1f), 0.6f);
			s.barrierHp = left;
			damage = remaining;
		}
		if (damage > 0f && Is(u, FloorOneUnitNames.King))
		{
			Unit decoy = NearestSummon(u);
			if (decoy != null)
			{
				var (toKing, toDecoy) = FloorOneMath.SplitDecoy(damage, FloorOneTuning.DecoyFraction);
				decoy.TakeDamage(toDecoy);
				damage = toKing;
			}
		}
		return damage;
	}

	private static Unit NearestSummon(Unit king)
	{
		Unit best = null;
		int bestD = int.MaxValue;
		foreach (var m in king.FloorOne.summons)
		{
			if (!Alive(m) || m.currentFloor != king.currentFloor || Is(m, FloorOneUnitNames.RagGolem)) continue;
			int d = AIMovementHelper.ChebyshevDistance(king.position, m.position);
			if (d < bestD) { bestD = d; best = m; }
		}
		return best;
	}

	// ── HP 감소 직후 — 마트료시카 겹 구조, 곡도 용병 죽은 척 ──
	public static void AfterHpLoss(Unit u, float prevHp, float damage)
	{
		if (!Enabled || u == null) return;
		var s = u.FloorOne;
		if (s.layersTotal > 0 && s.layersLeft > 1 && u.Health.hp <= 0f)
		{
			var (hp, layers, broken) = FloorOneMath.ApplyLayerHit(prevHp, u.Health.maxHp, s.layersLeft, damage);
			if (broken)
			{
				u.Health.hp = hp;
				s.layersLeft = layers;
				u.UI?.ShowFloatingTextAt(new Vector3(u.position.x + 0.5f, u.position.y + 1.3f, 0f), $"겹 깨짐 ({layers}/{s.layersTotal})", new Color(1f, 0.8f, 0.4f), 0.9f);
			}
			return;
		}
		if (Is(u, FloorOneUnitNames.ScimitarMerc) && u.Health.hp <= 0f && !s.feignUsed)
		{
			s.feignUsed = true;
			s.feignUntil = Time.time + FloorOneTuning.FeignSeconds;
			u.Health.hp = 1f;
			u.UI?.ShowFloatingTextAt(new Vector3(u.position.x + 0.5f, u.position.y + 1.3f, 0f), "쓰러진 척!", Color.gray, 0.9f);
		}
	}

	// 대상 선정에서 빼는 적 — 죽은 척 중인 적, 플레이어 몬스터가 자동으로 고르지 않는 구조물(문·목책처럼 우클릭 명령으로만 공격).
	public static bool IsUntargetable(Unit attacker, Unit target)
	{
		if (!Enabled || target == null) return false;
		if (target.FloorOne.feignUntil > Time.time) return true;
		if (target.IsStructureUnit() && attacker != null && attacker.IsPlayerMonsterFaction) return true;
		return false;
	}

	// 대상 강제 — 도발당했거나(달그락 도발) 왕의 공격 명령을 받은 소환 인형.
	public static Unit ForcedTarget(Unit u)
	{
		if (!Enabled || u == null) return null;
		var s = u.FloorOne;
		if (s.tauntUntil > Time.time && Alive(s.tauntedBy) && s.tauntedBy.currentFloor == u.currentFloor) return s.tauntedBy;
		if (s.summoner != null && Alive(s.focusTarget) && s.focusTarget.currentFloor == u.currentFloor && !Is(u, FloorOneUnitNames.RagGolem)) return s.focusTarget;
		return null;
	}

	// ── 회복 ──
	public static float HealTakenMultiplier(Unit target)
	{
		if (!Enabled || target == null) return 1f;
		var s = target.FloorOne;
		return s.healReductionUntil > Time.time ? s.healTakenMultiplier : 1f;
	}

	// 실제 회복 직후 — 〈새어 나온 빛〉 주변 회복, 쇠뇌 용병이 '치료받는 적'을 알아보도록 기록.
	public static void OnHealed(Unit healer, Unit target, float amount)
	{
		if (!Enabled || target == null || amount <= 0f) return;
		_healedAt[target] = Time.time;
		if (Is(healer, FloorOneUnitNames.HealerMerc) && target.Session != null)
		{
			float splash = amount * FloorOneTuning.SplashHealFraction;
			foreach (var o in target.Session.units)
			{
				if (o == target || !Alive(o) || o.currentFloor != target.currentFloor || healer.IsEnemy(o)) continue;
				if (AIMovementHelper.ChebyshevDistance(o.position, target.position) > FloorOneTuning.SplashHealRadius) continue;
				float h = splash * HealTakenMultiplier(o);
				o.Health.hp = Mathf.Min(o.Health.maxHp, o.Health.hp + h);
				o.UI?.ShowFloatingTextAt(new Vector3(o.position.x + 0.5f, o.position.y + 1f, 0f), "+" + h.ToString("F0"), new Color(0.7f, 1f, 0.7f), 0.8f);
			}
		}
	}

	public static bool WasHealedRecently(Unit u, float seconds = 6f) => u != null && _healedAt.TryGetValue(u, out float t) && Time.time - t <= seconds;

	// ── 적중 효과(스킬 이름 기준) — 광역 피해·투사체 적중 직후 ──
	public static void OnSkillHit(Unit attacker, Unit target, string skillName, float appliedDamage)
	{
		if (!Enabled || attacker == null || target == null || appliedDamage <= 0f || string.IsNullOrEmpty(skillName)) return;
		switch (skillName)
		{
			case "몽둥이 휘두르기": // 기본 0.2초 경직, 저항력이 높으면 짧아진다(인류 컨셉 3-1-표1)
				target.ApplyStun(FloorOneMath.StaggerSeconds(FloorOneTuning.StaggerBaseSeconds, target.BaseStat.statusResistance - 80f));
				break;
			case "발목 쏘기":
				ApplyTimedStat(target, SrcSlow, DetailStat.WalkSpeed, -0.3f, 3f); // 자리표시자: 이동속도 −30% 3초
				break;
			case "가시촉 사격":
				target.FloorOne.healTakenMultiplier = FloorOneTuning.HealReductionMultiplier;
				target.FloorOne.healReductionUntil = Time.time + FloorOneTuning.HealReductionSeconds;
				break;
			case "독 던지기":
				target.ApplyPoison(FloorOneTuning.PoisonSeconds);
				break;
		}
	}

	// ── 시한 능력치 효과 ──
	public static void ApplyTimedStat(Unit u, string source, DetailStat stat, float fraction, float seconds)
	{
		if (u == null) return;
		u.StatLedger.Set(source, new[] { (stat, fraction) });
		if (!_timedStats.TryGetValue(u, out var map)) _timedStats[u] = map = new Dictionary<string, float>();
		map[source] = Time.time + seconds;
	}

	public static void ApplyRally(Unit ally)
	{
		if (ally == null) return;
		MentalSystem.ApplyChange(ally, FloorOneTuning.RallyMentalDelta);
		ApplyTimedStat(ally, SrcRally, DetailStat.PhysicalAttack, FloorOneTuning.RallyAttackFraction, FloorOneTuning.RallySeconds);
	}

	private static void SetPassiveStat(Unit u, string source, DetailStat stat, float fraction, bool on)
	{
		bool has = u.StatLedger.Has(source);
		if (on && !has) u.StatLedger.Set(source, new[] { (stat, fraction) });
		else if (!on && has) u.StatLedger.Remove(source);
	}

	// ── 매 프레임(일시정지 중 제외) ──
	public static void Tick(GameSession session)
	{
		if (!Enabled || session?.units == null) return;
		float now = Time.time;

		// 시한 능력치 만료
		List<(Unit, string)> expired = null;
		foreach (var kv in _timedStats)
			foreach (var e in kv.Value)
				if (e.Value <= now || !Alive(kv.Key)) (expired ??= new List<(Unit, string)>()).Add((kv.Key, e.Key));
		if (expired != null)
			foreach (var (u, src) in expired)
			{
				if (u != null) u.StatLedger.Remove(src);
				if (_timedStats.TryGetValue(u, out var m)) { m.Remove(src); if (m.Count == 0) _timedStats.Remove(u); }
			}

		for (int i = 0; i < session.units.Count; i++)
		{
			Unit u = session.units[i];
			if (!Alive(u) || u.unitType == null) continue;
			var s = u.FloorOne;
			if (s.barrierUntil <= now && s.barrierHp > 0f) s.barrierHp = 0f;
			if (s.stationaryAt != u.position && s.stationaryShots > 0) s.stationaryShots = 0; // 이동하면 초기화

			string type = u.unitType.typeName;
			bool combat = IsInCombat(u);
			if (combat) s.lastCombatTime = now;
			if (type == FloorOneUnitNames.Ballerina)
				SetPassiveStat(u, SrcLightStep, DetailStat.WalkSpeed, FloorOneTuning.LightStepSpeedBonus, combat && !HasAdjacentEnemy(u));
			else if (type == FloorOneUnitNames.Ambulance)
				SetPassiveStat(u, SrcRush, DetailStat.WalkSpeed, FloorOneTuning.RushSpeedBonus, Alive(u.CombatTargeting.HealTarget) && u.CombatTargeting.HealTarget != u
					&& !AIMovementHelper.IsAdjacent(u.position, u.CombatTargeting.HealTarget.position));
			else if (type == FloorOneUnitNames.Fugitive)
				SetPassiveStat(u, SrcBound, DetailStat.WalkSpeed, FloorOneTuning.FugitiveSpeedFraction, true);
			else if (type == FloorOneUnitNames.LittleLord)
				s.experienceMultiplier = FloorOneTuning.LordExperienceMultiplier;
			else if (type == FloorOneUnitNames.King && now - s.lastCombatTime > FloorOneTuning.BattleResetSeconds)
				s.ultimateUsedThisBattle = false; // 교전이 끝나면 '한 전투'가 끝난다 — 다음 전투에서 다시 쓸 수 있다

			TickRepair(u, s, now);
			if (s.summoner != null && (s.summonExpireAt > 0f && now >= s.summonExpireAt || !Alive(s.summoner)))
				Vanish(u, s.summoner == null || !Alive(s.summoner) ? "왕 사망" : "소환 시간 만료");
			if (s.focusTarget != null && !Alive(s.focusTarget)) s.focusTarget = null; // 대상이 죽으면 명령 종료
		}
		FloorOneIllusion.Tick(session);
	}

	private static bool HasAdjacentEnemy(Unit u)
	{
		foreach (var e in u.personalSpottedEnemies)
			if (Alive(e) && e.currentFloor == u.currentFloor && AIMovementHelper.IsAdjacent(u.position, e.position)) return true;
		return false;
	}

	// 전투 수리(블록 신호수): 지속시간 동안 일정 간격으로 대상 방어건물 HP를 회복한다. 비전투가 되면 멈춘다.
	private static void TickRepair(Unit u, FloorOneUnitState s, float now)
	{
		if (s.repairTarget == null) return;
		if (now > s.repairUntil || !Alive(s.repairTarget) || !IsInCombat(u) || s.repairTarget.Health.hp >= s.repairTarget.Health.maxHp)
		{
			s.repairTarget = null;
			return;
		}
		if (now < s.nextRepairTick) return;
		s.nextRepairTick = now + FloorOneTuning.RepairInterval;
		Unit t = s.repairTarget;
		t.Health.hp = Mathf.Min(t.Health.maxHp, t.Health.hp + s.repairPerTick);
		t.UI?.ShowFloatingTextAt(new Vector3(t.position.x + 0.5f, t.position.y + 1.2f, 0f), "+" + s.repairPerTick.ToString("F0"), new Color(1f, 0.85f, 0.3f), 0.7f);
	}

	// 소환 인형·골렘 퇴장 — 시체 없이 사라진다(GameSession.RemoveDeadUnit이 noCorpse를 본다).
	public static void Vanish(Unit u, string reason)
	{
		if (!Alive(u)) return;
		u.FloorOne.noCorpse = true;
		u.lastDamageDealer = null; // 퇴장은 처치가 아니다(해금·처치 집계 제외)
		u.Health.hp = 0f;
		LogHelper.Log(LogHelper.GAME, $"[1층] {TypeOf(u)} 사라짐({reason})");
	}

	// 사망 처리(시체 생성 전) — 시체를 남기면 true. 왕이 죽으면 그 왕의 소환 개체가 함께 사라진다.
	public static bool OnUnitDied(Unit u)
	{
		if (u == null) return true;
		var s = u.FloorOne;
		if (Is(u, FloorOneUnitNames.King))
		{
			foreach (var m in s.summons) Vanish(m, "왕 사망");
			s.summons.Clear();
			FloorOneIllusion.OnKingDied(u);
		}
		if (s.summoner != null) s.summoner.FloorOne.summons.Remove(u);
		FloorOneTraps.CreditTrapKill(u);
		_timedStats.Remove(u);
		_healedAt.Remove(u);
		return !(s.noCorpse || s.isStructure);
	}
}
