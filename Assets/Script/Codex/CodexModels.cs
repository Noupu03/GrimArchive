using System;
using System.Collections.Generic;

// 도감(도감 설계명세서 v0.1, 2026-12-10)의 데이터와 공개 조건. 저장은 JsonUtility라 Dictionary 대신 List를 쓴다.

// 인류 등급. 지금 게임에는 일반만 있고 엘리트·유니크는 자리만 둔다.
public enum CodexGrade { Normal, Elite, Unique }

// 야전도감 대상 분류. DefenseBuilding·Relic은 게임에 대상이 아직 없어 자리만 둔다.
public enum CodexFieldKind { Monster, Unique, DefenseBuilding, Trap, Core, Facility, Relic }

// 대원이 보고할 수 있는 사실. 원고(codex_manuscripts.json)의 requires가 이 문자열을 쓴다.
public static class CodexFactNames
{
	public const string Seen = "seen";
	public const string Fought = "fought";
	public const string Killed = "killed";
	public const string Activated = "activated";
	public const string Damaged = "damaged";
	public const string Disarmed = "disarmed";
	public const string Destroyed = "destroyed";
	public const string Investigated = "investigated";
	public const string Salvaged = "salvaged";
	public const string SkillPrefix = "skill:";
	public static string Skill(string skillName) => SkillPrefix + skillName;
}

// 대상 하나에 대한 사실 하나. 대원은 이것의 집합을 들고 다니고, 집합이라 같은 사건을 여럿이 보고해도 한 번만 센다.
public readonly struct CodexFact : IEquatable<CodexFact>
{
	public readonly string PageId;
	public readonly string Name;
	public CodexFact(string pageId, string name) { PageId = pageId; Name = name; }
	public bool Equals(CodexFact other) => PageId == other.PageId && Name == other.Name;
	public override bool Equals(object obj) => obj is CodexFact f && Equals(f);
	public override int GetHashCode() => unchecked((PageId?.GetHashCode() ?? 0) * 397 ^ (Name?.GetHashCode() ?? 0));
	public override string ToString() => PageId + ":" + Name;
}

// 야전도감 페이지 ID = "분류|대상|구분". 일반 몬스터는 (종, 진화 단계)마다, 유니크는 개체마다 한 페이지다.
public static class CodexPageId
{
	public static readonly string Trap = $"{CodexFieldKind.Trap}|trap|";
	public static readonly string Core = $"{CodexFieldKind.Core}|core|";
	public static string Monster(string typeName, int evolutionTier) => $"{CodexFieldKind.Monster}|{typeName}|{evolutionTier}";
	public static string Unique(string typeName, string individualName) => $"{CodexFieldKind.Unique}|{typeName}|{individualName}";
	public static string Facility(string facilityKind) => $"{CodexFieldKind.Facility}|{facilityKind}|";

	public static bool TryParse(string pageId, out CodexFieldKind kind, out string key, out string variant)
	{
		kind = default; key = null; variant = null;
		if (string.IsNullOrEmpty(pageId)) return false;
		string[] parts = pageId.Split('|');
		if (parts.Length != 3 || !Enum.TryParse(parts[0], out kind)) return false;
		key = parts[1];
		variant = parts[2];
		return true;
	}
}

// 플레이어 도감에 오르는 인류 시설(완공돼야 오브젝트가 생긴다).
public static class CodexHumanFacility
{
	public const string Door = "HumanDoor";
	public const string Fence = "HumanFence";
	public const string Watchtower = "HumanWatchtower";
	public const int Count = 3;
}

// ───────────────────────────── 저장 데이터 ─────────────────────────────

[Serializable]
public class CodexHumanEntry
{
	public string typeName;
	public CodexGrade grade;
	public bool registered;     // 조우한 전투가 끝났거나 처치를 확인해 그림이 올라왔다
	public int battles;
	public int kills;
	public bool statsRevealed;
}

[Serializable]
public class CodexSkillEntry
{
	public string typeName;
	public string skillName;
	public int uses;
	public int kills;
	public bool revealed;
	public List<CodexGrade> seenGrades = new List<CodexGrade>(); // 이 스킬을 실제로 쓰는 모습이 확인된 등급
}

// 피해·상태 유형별 저항·면역(5회 판정). 게임에 유형별 판정이 없어 아직 기록하는 곳이 없다(자리만).
[Serializable]
public class CodexResistanceEntry
{
	public string typeName;
	public CodexGrade grade;
	public string resistanceType;
	public int judgements;
	public bool revealed;
}

[Serializable]
public class CodexPlayerData
{
	public List<CodexHumanEntry> humans = new List<CodexHumanEntry>();
	public List<CodexSkillEntry> skills = new List<CodexSkillEntry>();
	public List<CodexResistanceEntry> resistances = new List<CodexResistanceEntry>();
	public List<string> facilities = new List<string>(); // 완공 모습을 확인해 등록한 인류 시설
}

[Serializable]
public class CodexFieldPage
{
	public string pageId;
	public List<string> facts = new List<string>();
	public bool registered;
	public bool nameRevealed;
	public List<string> openFeatures = new List<string>();
	public List<string> openTexts = new List<string>();
}

[Serializable]
public class CodexFieldData
{
	public List<CodexFieldPage> pages = new List<CodexFieldPage>();
}

[Serializable]
public class CodexSaveData
{
	public int version = 1;
	public CodexPlayerData player = new CodexPlayerData();
	public CodexFieldData archive = new CodexFieldData(); // 열람 연구를 마친 회차의 야전기록(타이틀 누적 도감)
}

// ───────────────────────────── 공개 조건 ─────────────────────────────

public static class CodexRules
{
	public const int StatBattlesRequired = 2;
	public const int StatKillsRequired = 1;
	public const int SkillUsesRequired = 5;
	public const int SkillKillsRequired = 2;
	// 전투 종료로 보는 무교전 시간. 문서가 행동 전환 문서에 맡긴 값의 자리표시자다.
	public const float BattleEndSeconds = 5f;

	public static bool StatsRevealed(int battles, int kills) => battles >= StatBattlesRequired || kills >= StatKillsRequired;
	public static bool SkillRevealed(int uses, int kills) => uses >= SkillUsesRequired || kills >= SkillKillsRequired;

	// 글 단계(0=관찰만 있으면, 1=기본 설명, 2·3=후속)가 요구하는 이해도.
	public static float RequiredUnderstanding(int stage) => stage <= 0 ? 0f : stage == 1 ? 20f : stage == 2 ? 40f : 60f;

	// 발견·파괴·반출만으로는 등록되지 않고 조사해야 하는 분류.
	public static bool NeedsInvestigation(CodexFieldKind kind)
		=> kind == CodexFieldKind.Core || kind == CodexFieldKind.Facility || kind == CodexFieldKind.Relic;

	public static bool IsRegistered(CodexFieldKind kind, ICollection<string> facts)
		=> NeedsInvestigation(kind)
			? facts.Contains(CodexFactNames.Investigated)
			: facts.Count > 0; // 나머지 분류의 사실은 모두 대상을 알아본 뒤에만 생긴다

	public static bool IsNameRevealed(CodexFieldKind kind, ICollection<string> facts)
	{
		switch (kind)
		{
			case CodexFieldKind.Monster:
			case CodexFieldKind.Unique:
				return facts.Contains(CodexFactNames.Killed);
			case CodexFieldKind.DefenseBuilding:
				return facts.Contains(CodexFactNames.Destroyed);
			case CodexFieldKind.Trap:
				return facts.Contains(CodexFactNames.Activated) || facts.Contains(CodexFactNames.Damaged) || facts.Contains(CodexFactNames.Disarmed);
			default:
				return IsRegistered(kind, facts);
		}
	}
}
