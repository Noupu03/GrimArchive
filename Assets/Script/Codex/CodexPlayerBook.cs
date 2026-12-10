using System;
using System.Collections.Generic;

// 플레이어 진영 '인류 도감'의 집계(§2·§3). 세션·유닛에 의존하지 않는 순수 로직이다.
// 전투 하나 = 같은 파티(group)와의 교전이 BattleEndSeconds 동안 끊기거나 참가자가 모두 사라질 때까지.
public sealed class CodexPlayerBook
{
	private sealed class Battle
	{
		public float LastEngagedAt;
		public readonly HashSet<object> Participants = new HashSet<object>();
		public readonly HashSet<(string type, CodexGrade grade)> Fought = new HashSet<(string, CodexGrade)>();
		public readonly HashSet<(string type, CodexGrade grade)> Killed = new HashSet<(string, CodexGrade)>();
	}

	public readonly CodexPlayerData Data;
	private readonly Dictionary<object, Battle> _battles = new Dictionary<object, Battle>();
	private readonly HashSet<string> _pendingFacilities = new HashSet<string>();

	// 저장해야 할 변화가 있다(저장한 쪽이 끈다).
	public bool Dirty { get; set; }
	public bool InBattle => _battles.Count > 0;

	public CodexPlayerBook(CodexPlayerData data = null) => Data = data ?? new CodexPlayerData();

	// 플레이어 유닛과 인류의 실제 교전(타격·피격).
	public void Engage(object group, object participant, string typeName, CodexGrade grade, float now)
	{
		if (!_battles.TryGetValue(group, out Battle b)) _battles[group] = b = new Battle();
		b.LastEngagedAt = now;
		b.Participants.Add(participant);
		b.Fought.Add((typeName, grade));
	}

	// 교전 중인 파티의 대원이 스킬을 썼다 — 전투 참가자로 치되 전투를 연장하지는 않는다.
	public void Join(object group, object participant, string typeName, CodexGrade grade)
	{
		if (!_battles.TryGetValue(group, out Battle b)) return;
		b.Participants.Add(participant);
		b.Fought.Add((typeName, grade));
	}

	// 플레이어가 확인한 실제 발동 1회. 대상 수·타격 횟수와 무관하게 1이다.
	public void RecordSkillUse(string typeName, CodexGrade grade, string skillName)
	{
		SkillOf(typeName, grade, skillName).uses++;
		Dirty = true;
		ApplyReveals();
	}

	// 그 스킬이 사망 원인인 플레이어 유닛 처치 1명.
	public void RecordSkillKill(string typeName, CodexGrade grade, string skillName)
	{
		SkillOf(typeName, grade, skillName).kills++;
		Dirty = true;
		ApplyReveals();
	}

	// 플레이어 쪽이 인류 1명을 처치했다. 교전 중이면 전투가 끝날 때, 아니면(함정 등) 바로 반영한다.
	public void RecordKill(object group, string typeName, CodexGrade grade)
	{
		CodexHumanEntry h = HumanOf(typeName, grade);
		h.kills++;
		Dirty = true;
		if (_battles.TryGetValue(group, out Battle b))
		{
			b.Killed.Add((typeName, grade));
			return;
		}
		h.registered = true;
		ApplyReveals();
	}

	// 완공된 인류 시설의 모습을 확인했다. 전투 중이면 전투가 끝난 뒤 등록한다(§2).
	public void SeeFacility(string key)
	{
		if (Data.facilities.Contains(key)) return;
		if (InBattle) { _pendingFacilities.Add(key); return; }
		Data.facilities.Add(key);
		Dirty = true;
	}

	// 끝난 전투를 정리한다. isGone: 죽었거나 던전을 나간 참가자.
	public bool Tick(float now, Func<object, bool> isGone)
	{
		if (_battles.Count == 0) return false;
		List<object> ended = null;
		foreach (var kv in _battles)
		{
			bool allGone = true;
			foreach (object p in kv.Value.Participants)
				if (!isGone(p)) { allGone = false; break; }
			if (allGone || now - kv.Value.LastEngagedAt >= CodexRules.BattleEndSeconds)
				(ended ??= new List<object>()).Add(kv.Key);
		}
		if (ended == null) return false;
		foreach (object group in ended) Finish(group);
		return true;
	}

	private void Finish(object group)
	{
		Battle b = _battles[group];
		_battles.Remove(group);
		foreach (var (type, grade) in b.Fought)
		{
			CodexHumanEntry h = HumanOf(type, grade);
			h.battles++;
			h.registered = true;
		}
		foreach (var (type, grade) in b.Killed) HumanOf(type, grade).registered = true;
		Dirty = true;
		ApplyReveals();

		if (InBattle) return;
		foreach (string key in _pendingFacilities)
			if (!Data.facilities.Contains(key)) Data.facilities.Add(key);
		_pendingFacilities.Clear();
	}

	// 공개는 전투가 끝난 뒤 반영한다 — 그 종류가 아직 싸우고 있으면 미룬다.
	private void ApplyReveals()
	{
		foreach (CodexHumanEntry h in Data.humans)
			if (!h.statsRevealed && CodexRules.StatsRevealed(h.battles, h.kills) && !IsFighting(h.typeName))
				h.statsRevealed = true;
		foreach (CodexSkillEntry s in Data.skills)
			if (!s.revealed && CodexRules.SkillRevealed(s.uses, s.kills) && !IsFighting(s.typeName))
				s.revealed = true;
	}

	private bool IsFighting(string typeName)
	{
		foreach (Battle b in _battles.Values)
			foreach (var f in b.Fought)
				if (f.type == typeName) return true;
		return false;
	}

	public CodexHumanEntry HumanOf(string typeName, CodexGrade grade)
	{
		CodexHumanEntry h = Data.humans.Find(e => e.typeName == typeName && e.grade == grade);
		if (h == null) Data.humans.Add(h = new CodexHumanEntry { typeName = typeName, grade = grade });
		return h;
	}

	// 같은 병종의 같은 스킬은 등급을 합산한다. 쓰는 모습이 확인된 등급은 따로 적어 둔다.
	private CodexSkillEntry SkillOf(string typeName, CodexGrade grade, string skillName)
	{
		CodexSkillEntry s = Data.skills.Find(e => e.typeName == typeName && e.skillName == skillName);
		if (s == null) Data.skills.Add(s = new CodexSkillEntry { typeName = typeName, skillName = skillName });
		if (!s.seenGrades.Contains(grade)) s.seenGrades.Add(grade);
		return s;
	}
}
