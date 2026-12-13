using System.Collections.Generic;
using UnityEngine;

// 도감의 게임 연결부 — 사건 훅을 받아 플레이어 도감(CodexPlayerBook)과 대원별 사실(야전도감)로 나눠 넘긴다.
// 기록만 한다. 게임 상태나 AI 판단은 바꾸지 않는다. BeginRun 전에는 모든 훅이 아무것도 하지 않는다.
public static class CodexSystem
{
	private const float TickInterval = 0.5f;
	private const float SaveInterval = 3f;
	private static readonly Dictionary<FacilityKind, string> FacilityPages = new Dictionary<FacilityKind, string>();

	private static GameSession _session;
	private static CodexSaveData _save;
	private static CodexPlayerBook _player;
	private static CodexFieldBook _run;       // 이번 회차의 야전도감(파일에 남지 않는다)
	private static CodexFieldBook _archive;   // 타이틀 누적 도감의 야전기록
	private static HumanKnowledgeBase _knowledge;
	private static bool _archiveDirty;
	private static float _tickTimer;
	private static float _saveTimer;

	public static bool Enabled => AIConfigLoader.Behavior?.codexSystemEnabled ?? true;
	private static bool Active => _session != null && Enabled;
	private static float Now => _session.ElapsedGameSeconds;

	public static CodexPlayerData PlayerData => _player?.Data;
	public static CodexFieldData RunFieldData => _run?.Data;

	private static GlobalResearchLedger Ledger => ResourceManager.Instance != null ? ResourceManager.Instance.ResearchLedger : null;
	// 야전도감 열람 = 인류 진영 화면 해금 연구. debug 해금으로도 볼 수 있지만 누적 도감에는 실제 연구만 남긴다.
	public static bool FieldTabUnlocked => Ledger != null && Ledger.IsHumanIntelUnlocked;
	private static bool FieldGuideResearched => Ledger != null && Ledger.Effects.Has(HumanFeature.FieldGuide);

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		_session = null;
		_save = null;
		_player = null;
		_run = null;
		_archive = null;
		_knowledge = null;
	}

	// ───────────────────────────── 회차 ─────────────────────────────

	// 새 회차 — 플레이어 도감과 누적 야전기록은 파일에서 이어받고, 이번 회차의 야전도감은 비운 채 시작한다(§7).
	public static void BeginRun(GameSession session)
	{
		_session = session;
		_save = CodexStorage.Load();
		_player = new CodexPlayerBook(_save.player);
		_archive = new CodexFieldBook(_save.archive);
		_run = new CodexFieldBook();
		_knowledge = null;
		_archiveDirty = false;
		_tickTimer = 0f;
		_saveTimer = 0f;
	}

	public static void Flush()
	{
		if (_save == null || _player == null || (!_player.Dirty && !_archiveDirty)) return;
		if (!CodexStorage.Save(_save)) return;
		_player.Dirty = false;
		_archiveDirty = false;
	}

	public static void Tick(float deltaTime)
	{
		if (!Active) return;
		_saveTimer += deltaTime;
		_tickTimer += deltaTime;
		if (_tickTimer < TickInterval) return;
		_tickTimer = 0f;

		ShareFacts();
		ScanHumanFacilities();
		bool battleEnded = _player.Tick(Now, IsGone);
		SyncArchive();
		if (battleEnded || _saveTimer >= SaveInterval)
		{
			_saveTimer = 0f;
			Flush();
		}
	}

	// ───────────────────────────── 전투 ─────────────────────────────

	// 인류와 다른 진영 유닛 사이의 타격.
	public static void OnHit(Unit defender, Unit attacker)
	{
		if (!Active || defender == null || attacker == null) return;
		if (defender is Human victim && attacker.IsPlayerMonsterFaction)
		{
			Engage(victim);
		}
		else if (attacker is Human striker && defender.IsPlayerMonsterFaction)
		{
			Engage(striker);
			defender.codexLastHumanSkill = striker.CombatState.State.lastSkillName;
		}
	}

	// 스킬이 실제로 발동했다(취소된 시전은 여기 오지 않는다).
	public static void OnSkillActivated(Unit caster, string skillName)
	{
		if (!Active || caster == null || caster.unitType == null || string.IsNullOrEmpty(skillName)) return;
		if (caster is Human h)
		{
			if (!PlayerSees(h)) return;
			_player.Join(GroupOf(h), h, h.unitType.typeName, GradeOf(h));
			_player.RecordSkillUse(h.unitType.typeName, GradeOf(h), skillName);
			return;
		}

		string page = PageOf(caster);
		string fact = CodexFactNames.Skill(skillName);
		foreach (Unit u in _session.units)
			if (u is Human observer && observer.personalSpottedEnemies.Contains(caster))
				Learn(observer, page, fact);
	}

	public static void OnUnitDied(Unit victim)
	{
		if (!Active || victim == null || victim.hp > 0f || victim.unitType == null) return;
		if (victim is Human h)
		{
			bool byPlayer = h.lastTrapAttacker != null || (h.lastDamageDealer != null && h.lastDamageDealer.IsPlayerMonsterFaction);
			if (byPlayer && PlayerSees(h)) _player.RecordKill(GroupOf(h), h.unitType.typeName, GradeOf(h));
			return;
		}

		if (!(victim.lastDamageDealer is Human killer) || killer.unitType == null) return;
		if (victim.IsPlayerMonsterFaction && !string.IsNullOrEmpty(victim.codexLastHumanSkill))
			_player.RecordSkillKill(killer.unitType.typeName, GradeOf(killer), victim.codexLastHumanSkill);

		string page = PageOf(victim);
		foreach (Unit u in _session.units)
			if (u is Human o && (o == killer || o.personalSpottedEnemies.Contains(victim)))
				LearnSeenAnd(o, page, CodexFactNames.Killed);
	}

	private static void Engage(Human h)
	{
		if (h.unitType != null) _player.Engage(GroupOf(h), h, h.unitType.typeName, GradeOf(h), Now);
	}

	// ───────────────────────────── 대원이 알게 되는 사실 ─────────────────────────────

	public static void OnMonsterSpotted(Human observer, Unit enemy)
	{
		if (!Active || enemy == null || enemy is Human || enemy.unitType == null) return;
		Learn(observer, PageOf(enemy), CodexFactNames.Seen);
	}

	// 대원이 정체를 아는 몬스터와 타격을 주고받았다.
	public static void OnFought(Human human, Unit monster)
	{
		if (!Active || human == null || monster == null || monster is Human || monster.unitType == null) return;
		LearnSeenAnd(human, PageOf(monster), CodexFactNames.Fought);
	}

	public static void OnTrapSeen(Human observer)
	{
		if (Active) Learn(observer, CodexPageId.Trap, CodexFactNames.Seen);
	}

	// 발동을 본 일과 직접 피해를 입은 일은 다른 사실이다(§5-1).
	public static void OnTrapActivated(Unit victim, Vector3Int tile)
	{
		if (!Active) return;
		if (victim is Human v)
		{
			LearnSeenAnd(v, CodexPageId.Trap, CodexFactNames.Activated);
			Learn(v, CodexPageId.Trap, CodexFactNames.Damaged);
		}
		foreach (Unit u in _session.units)
			if (u is Human o && o != victim && Witnesses(o, tile))
				LearnSeenAnd(o, CodexPageId.Trap, CodexFactNames.Activated);
	}

	public static void OnTrapDisarmed(Human human) => LearnSeenAnd(human, CodexPageId.Trap, CodexFactNames.Disarmed);

	public static void OnTrapDestroyed(Human human) => LearnSeenAnd(human, CodexPageId.Trap, CodexFactNames.Destroyed);

	// 생산·자원·연구 시설은 본 것을 조사한 것으로 본다(사용자 결정 2026-12-10).
	public static void OnFacilitySeen(Human observer, BuildingData b) => LearnFacility(observer, b, CodexFactNames.Investigated);

	public static void OnFacilityDestroyed(Human human, BuildingData b) => LearnFacility(human, b, CodexFactNames.Destroyed);

	private static void LearnFacility(Human h, BuildingData b, string fact)
	{
		if (b == null || b.IsDummy || b.IsSiteWork) return; // 문·함정 설치 계획은 시설이 아니다
		// 시야에 든 시설 칸마다 불리므로 페이지 ID는 종류마다 한 번만 만든다.
		if (!FacilityPages.TryGetValue(b.Kind, out string page))
			FacilityPages[b.Kind] = page = CodexPageId.Facility(b.Kind.ToString());
		LearnSeenAnd(h, page, fact);
	}

	// 단순 발견은 코어 페이지를 만들지 않는다.
	public static void OnCoreSeen(Human observer)
	{
		if (Active) Learn(observer, CodexPageId.Core, CodexFactNames.Seen);
	}

	public static void OnCoreInvestigated(Human human) => LearnSeenAnd(human, CodexPageId.Core, CodexFactNames.Investigated);

	public static void OnCoreDestroyed(Unit killer)
	{
		if (killer is Human h) LearnSeenAnd(h, CodexPageId.Core, CodexFactNames.Destroyed);
	}

	public static void OnCoreSalvageExported(Human carrier) => LearnSeenAnd(carrier, CodexPageId.Core, CodexFactNames.Salvaged);

	private static void LearnSeenAnd(Human h, string pageId, string fact)
	{
		if (!Active) return;
		Learn(h, pageId, CodexFactNames.Seen);
		Learn(h, pageId, fact);
	}

	private static void Learn(Human h, string pageId, string fact)
	{
		if (h != null && h.hp > 0f) h.codexFacts.Add(new CodexFact(pageId, fact));
	}

	// 아는 사실은 전파 범위 안의 비전투 파티원에게 전해진다 — 목격자가 죽어도 들은 동료가 보고할 수 있다(§4-1).
	private static void ShareFacts()
	{
		if (_session.parties == null) return;
		foreach (Party party in _session.parties)
		{
			if (party == null) continue;
			foreach (Human sender in party.Members)
			{
				if (sender == null || sender.hp <= 0f || sender.codexFacts.Count == 0) continue;
				foreach (Human receiver in party.Members)
				{
					if (receiver == null || receiver == sender || receiver.hp <= 0f) continue;
					if (sender.codexFacts.IsSubsetOf(receiver.codexFacts)) continue;
					if (PropagationSystem.CanPropagate(sender, receiver)) receiver.codexFacts.UnionWith(sender.codexFacts);
				}
			}
		}
	}

	// ───────────────────────────── 생환 보고 ─────────────────────────────

	// 생존자가 던전 바깥으로 나가 보고했다 — 그 대원이 아는 만큼이 인류 공용 기록이 된다(§4).
	public static void OnReport(Human h)
	{
		if (!Active || h == null) return;
		if (h.Knowledge != null) _knowledge = h.Knowledge;
		_run.ApplyReport(h.codexFacts);
		Reevaluate();
	}

	// 웨이브 경계에서 이해도가 바뀌었을 수 있다.
	public static void OnWaveEnd(HumanKnowledgeBase knowledge)
	{
		if (!Active) return;
		if (knowledge != null) _knowledge = knowledge;
		Reevaluate();
	}

	private static void Reevaluate()
	{
		_run.Evaluate(CodexCatalog.Current, UnderstandingOf);
		SyncArchive();
		Flush();
	}

	// 열람 연구를 마친 회차는 그전에 들어온 보고까지 누적 도감에 수록한다.
	private static void SyncArchive()
	{
		if (FieldGuideResearched && _run.MergeInto(_archive)) _archiveDirty = true;
	}

	private static float UnderstandingOf(string pageId)
	{
		if (_knowledge == null || !CodexPageId.TryParse(pageId, out CodexFieldKind kind, out string key, out string variant)) return 0f;
		if (kind == CodexFieldKind.Monster) return _knowledge.PeekUnderstanding(key, null);
		if (kind == CodexFieldKind.Unique) return _knowledge.PeekUnderstanding(key, variant);
		return 0f; // 함정·시설·코어에는 가중치 시스템의 이해도가 없다
	}

	// ───────────────────────────── 인류 시설 확인 ─────────────────────────────

	private static void ScanHumanFacilities()
	{
		if (_player.Data.facilities.Count >= CodexHumanFacility.Count || _session.objectGrid == null) return;
		foreach (InteractableObject obj in _session.objectGrid.Values)
		{
			string key = HumanFacilityKeyOf(obj);
			if (key == null || _player.Data.facilities.Contains(key)) continue;
			if (PlayerSees(obj.Position.z, new Vector2Int(obj.Position.x, obj.Position.y))) _player.SeeFacility(key);
		}
	}

	private static string HumanFacilityKeyOf(InteractableObject obj)
	{
		if (obj?.Tags == null || obj.IsCollected) return null;
		if (obj.Tags.Contains(OccupationSystem.DefenseFacilityTag)) return CodexHumanFacility.Watchtower;
		if (obj.DoorOwnerFaction != FactionType.Human) return null;
		if (obj.Tags.Contains(DoorSystem.DoorTag)) return CodexHumanFacility.Door;
		if (obj.Tags.Contains(DoorSystem.FenceTag)) return CodexHumanFacility.Fence;
		return null;
	}

	// ───────────────────────────── 보조 ─────────────────────────────

	private static object GroupOf(Human h) => (object)h.party ?? h;

	// 엘리트·유니크 인류는 게임에 아직 없다.
	private static CodexGrade GradeOf(Human h) => CodexGrade.Normal;

	private static string PageOf(Unit monster) => monster.isSpecialUnit
		? CodexPageId.Unique(monster.unitType.typeName, monster.name)
		: CodexPageId.Monster(monster.unitType.typeName, monster.currentEvolutionTier);

	private static bool IsGone(object participant)
		=> !(participant is Human h) || h.hp <= 0f || h.PendingOutsideExit || !_session.units.Contains(h);

	private static bool PlayerSees(Unit u) => PlayerSees(u.currentFloor, u.position);

	private static bool PlayerSees(int floor, Vector2Int tile)
		=> _session.PlayerTerrain == null || _session.PlayerTerrain.IsTileVisible(_session.cmap, floor, tile);

	// 그 칸에서 일어난 일을 본 대원 — 같은 방 + 인지 거리 안(근사).
	private static bool Witnesses(Human h, Vector3Int tile)
	{
		if (h.hp <= 0f || h.currentFloor != tile.z || _session.cmap == null) return false;
		var at = new Vector2Int(tile.x, tile.y);
		if (_session.cmap.GetRoomIdAt(tile.z, h.position) != _session.cmap.GetRoomIdAt(tile.z, at)) return false;
		return Vector2Int.Distance(h.position, at) <= VisionMath.AwarenessDistance(h.spotting);
	}
}
