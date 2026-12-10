using System.Collections.Generic;

// 도감 화면에 보여 줄 내용 — 공개 조건을 채운 것만 담는다. 페이지는 만든 순간의 사본이라 읽는 동안 바뀌지 않는다(§7).

public sealed class CodexListItem
{
	public string Id;
	public string Category;
	public string Label;
	public int CategoryRank;
	public int Order;
	public string Tie;
}

public sealed class CodexSection
{
	public string Header;
	public string Body;
}

public sealed class CodexPage
{
	public string Id;
	public string Title;
	public string UnitType;          // 유닛 프리팹에서 그림(인류면 능력치·스킬 설명도)을 읽는다
	public string SpriteKey;         // 오브젝트 그림 주소
	public string HumanFacilityKey;  // 인류 시설(코드로 그리는 그림이 있다)
	public bool IsHumanUnit;
	public bool StatsRevealed;
	public CodexGrade Grade;
	public readonly List<CodexGrade> Grades = new List<CodexGrade>();
	public readonly List<string> Skills = new List<string>();  // 공개된 스킬만
	public readonly List<string> Info = new List<string>();    // 오른쪽 위
	public readonly List<CodexSection> Sections = new List<CodexSection>(); // 아래 스크롤
}

public static class CodexViews
{
	private const string UnitPrefix = "unit|";
	private const string FacilityPrefix = "facility|";
	private const string HumanUnitCategory = "인류 유닛";

	public static string HumanUnitId(string typeName) => UnitPrefix + typeName;
	public static string HumanFacilityId(string key) => FacilityPrefix + key;

	// ───────────────────────────── 플레이어 인류 도감 ─────────────────────────────

	public static List<CodexListItem> HumanList(CodexPlayerData data, CodexCatalog catalog)
	{
		var items = new List<CodexListItem>();
		if (data == null) return items;
		var listed = new HashSet<string>();
		foreach (CodexHumanEntry h in data.humans)
		{
			if (!h.registered || !listed.Add(h.typeName)) continue; // 등급은 한 페이지에서 고른다
			items.Add(new CodexListItem { Id = HumanUnitId(h.typeName), Category = HumanUnitCategory, Label = h.typeName, CategoryRank = 0, Order = catalog.HumanOrder(h.typeName), Tie = h.typeName });
		}
		foreach (string key in data.facilities)
		{
			CodexFacilitySpec spec = catalog.HumanFacility(key);
			items.Add(new CodexListItem { Id = HumanFacilityId(key), Category = spec.category, Label = spec.name, CategoryRank = 1, Order = spec.order, Tie = key });
		}
		Sort(items);
		return items;
	}

	public static CodexPage HumanPage(CodexPlayerData data, CodexCatalog catalog, string id, CodexGrade? grade = null)
	{
		if (data == null || id == null) return null;
		if (id.StartsWith(FacilityPrefix)) return FacilityPage(data, catalog, id.Substring(FacilityPrefix.Length));
		if (!id.StartsWith(UnitPrefix)) return null;

		string type = id.Substring(UnitPrefix.Length);
		List<CodexHumanEntry> entries = data.humans.FindAll(h => h.typeName == type && h.registered);
		if (entries.Count == 0) return null;
		entries.Sort((a, b) => a.grade.CompareTo(b.grade));
		CodexHumanEntry entry = entries.Find(e => grade.HasValue && e.grade == grade.Value) ?? entries[0];

		var page = new CodexPage { Id = id, Title = type, UnitType = type, IsHumanUnit = true, StatsRevealed = entry.statsRevealed, Grade = entry.grade };
		foreach (CodexHumanEntry e in entries) page.Grades.Add(e.grade);
		foreach (CodexSkillEntry s in data.skills)
			if (s.typeName == type && s.revealed && s.seenGrades.Contains(entry.grade)) page.Skills.Add(s.skillName);
		return page;
	}

	// 그림·명칭·분류와 설계된 성능만 적는다(§2-2). 망루는 체력도 공격도 없다.
	private static CodexPage FacilityPage(CodexPlayerData data, CodexCatalog catalog, string key)
	{
		if (!data.facilities.Contains(key)) return null;
		CodexFacilitySpec spec = catalog.HumanFacility(key);
		var page = new CodexPage { Id = HumanFacilityId(key), Title = spec.name, HumanFacilityKey = key };
		page.Info.Add($"분류: {spec.category}");
		if (key == CodexHumanFacility.Door)
		{
			page.SpriteKey = AssetKeys.DoorClosedSprite;
			page.Info.Add($"최대 체력: {DoorSystem.DoorMaxHp:0}");
		}
		else if (key == CodexHumanFacility.Fence)
		{
			page.Info.Add($"최대 체력: {DoorSystem.FenceMaxHp:0}");
		}
		return page;
	}

	// ───────────────────────────── 인류 야전도감 ─────────────────────────────

	public static List<CodexListItem> FieldList(CodexFieldData data, CodexCatalog catalog)
	{
		var items = new List<CodexListItem>();
		if (data == null) return items;
		foreach (CodexFieldPage record in data.pages)
		{
			if (!record.registered || !CodexPageId.TryParse(record.pageId, out CodexFieldKind kind, out string key, out string variant)) continue;
			CodexFieldSpec spec = catalog.SpecFor(record.pageId);
			items.Add(new CodexListItem
			{
				Id = record.pageId,
				Category = CategoryName(kind),
				Label = record.nameRevealed ? spec.name : "???",
				CategoryRank = CategoryRank(kind),
				Order = spec.order,
				Tie = key + "|" + variant, // 같은 순서면 기본형(0) 다음에 진화형
			});
		}
		Sort(items);
		return items;
	}

	public static CodexPage FieldPage(CodexFieldData data, CodexCatalog catalog, string pageId)
	{
		CodexFieldPage record = data?.pages.Find(p => p.pageId == pageId && p.registered);
		if (record == null || !CodexPageId.TryParse(pageId, out CodexFieldKind kind, out string key, out _)) return null;
		CodexFieldSpec spec = catalog.SpecFor(pageId);
		var page = new CodexPage { Id = pageId, Title = record.nameRevealed ? spec.name : "???" };

		switch (kind)
		{
			case CodexFieldKind.Monster:
			case CodexFieldKind.Unique:
				page.UnitType = key;
				break;
			case CodexFieldKind.Trap:
				page.SpriteKey = AssetKeys.TrapSprite;
				break;
			case CodexFieldKind.Core:
				page.SpriteKey = AssetKeys.CoreSprite;
				break;
			case CodexFieldKind.Facility:
				System.Enum.TryParse(key, out FacilityKind facility);
				page.SpriteKey = BuildPlacementController.BuildingSpriteKey(facility);
				break;
		}

		// 스탯·이해도·다음 공개 조건은 싣지 않는다(§6-2).
		foreach (CodexLineSpec line in spec.features)
			if (record.openFeatures.Contains(line.id)) page.Info.Add(line.text);
		foreach (CodexLineSpec line in spec.texts)
			if (record.openTexts.Contains(line.id))
				page.Sections.Add(new CodexSection { Header = line.testimony ? "생존자 증언" : "기록", Body = line.text });
		return page;
	}

	private static string CategoryName(CodexFieldKind kind)
	{
		switch (kind)
		{
			case CodexFieldKind.Monster:
			case CodexFieldKind.Unique: return "몬스터";
			case CodexFieldKind.DefenseBuilding: return "방어 건물";
			case CodexFieldKind.Trap: return "함정";
			case CodexFieldKind.Core: return "코어";
			case CodexFieldKind.Facility: return "건물";
			default: return "유물";
		}
	}

	private static int CategoryRank(CodexFieldKind kind) => kind == CodexFieldKind.Unique ? (int)CodexFieldKind.Monster : (int)kind;

	private static void Sort(List<CodexListItem> items)
	{
		items.Sort((a, b) =>
		{
			int c = a.CategoryRank.CompareTo(b.CategoryRank);
			if (c == 0) c = string.CompareOrdinal(a.Category, b.Category);
			if (c == 0) c = a.Order.CompareTo(b.Order);
			return c != 0 ? c : string.CompareOrdinal(a.Tie, b.Tie);
		});
	}

	// ───────────────────────────── 인류 능력치·스킬 문구 ─────────────────────────────

	// 프리팹의 기본값을 쓴다 — 전투 중 강화·약화는 섞이지 않는다.
	public static List<string> DescribeStats(UnitStatsData s) => new List<string>
	{
		$"최대 HP {s.maxHp:0.##}",
		$"최대 MP {s.maxMp:0.##}",
		$"물리 공격 {s.physicalAttack:0.##}",
		$"마법 공격 {s.magicalAttack:0.##}",
		$"물리 방어 {s.physicalDefense:0.##}",
		$"마법 방어 {s.magicalDefense:0.##}",
		$"HP 재생 {s.HPRegen:0.##}",
		$"공격 속도 {s.attackspeed:0.##}",
		$"이동 속도 {s.walkSpeed:0.##}",
		$"반응 {s.reaction:0.##}",
		$"치명타 {s.criticalChance:0.##}",
		$"상태이상 저항 {s.statusResistance:0.##}",
	};

	public static string DescribeSkill(SkillData s)
	{
		var parts = new List<string>();
		string duration = s.effectDuration > 0f ? $" ({s.effectDuration:0.#}초)" : "";
		// 1 이하의 효과 수치는 비율로 적용된다(저주·전투의 노래).
		string amount = s.effectAmount > 1f ? $"{s.effectAmount:0.##}" : $"{s.effectAmount * 100f:0}%";

		if (s.damageMultiplier > 0f) parts.Add($"공격력의 {s.damageMultiplier:0.##}배 피해");
		if (s.multiHitCount > 1) parts.Add($"{s.multiHitCount}회 연속 타격");
		if (s.hasStun && s.stunDuration > 0f) parts.Add($"기절 {s.stunDuration:0.#}초");
		switch (s.skillArchetype)
		{
			case "Backstab":
				if (s.effectAmount > 0f) parts.Add($"뒤에서 맞히면 피해 {s.effectAmount:0.##}배");
				break;
			case "Heal":
				if (s.effectAmount > 0f) parts.Add($"아군 HP {s.effectAmount:0.##} 회복");
				break;
			case "Shield":
				if (s.effectAmount > 0f) parts.Add($"아군 보호막 +{s.effectAmount:0.##}{duration}");
				break;
			case "Curse":
				if (s.effectAmount > 0f) parts.Add($"적의 물리 공격·방어 -{amount}{duration}");
				break;
			case "PartyBuff":
				if (s.effectAmount > 0f) parts.Add($"아군 공격력 +{amount}{duration}");
				break;
		}
		if (s.hitRange > 0) parts.Add($"사거리 {s.hitRange}칸");
		if (s.baseCooldown > 0f) parts.Add($"재사용 {s.baseCooldown:0.#}초");
		return string.Join(" · ", parts);
	}
}
