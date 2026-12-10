using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 도감 원고와 목록 순서(Data/codex_manuscripts.json). 원고가 없는 대상은 '(원고 미작성)' 틀을 쓴다 — 글을 코드가 지어내지 않는다.

[Serializable]
public class CodexLineSpec
{
	public string id;
	public int stage;          // 0=관찰만, 1=기본 설명(이해도 20), 2=40, 3=60
	public bool testimony;     // 생존자 증언으로 표시
	public List<string> requires = new List<string>(); // CodexFactNames
	public string text;
}

[Serializable]
public class CodexFieldSpec
{
	public string kind;        // CodexFieldKind 이름
	public string key;         // 몬스터=유닛 타입 이름, 시설=FacilityKind 이름
	public string variant;     // 일반 몬스터의 진화 단계("1","2"). 비우면 기본형
	public string name;
	public int order;
	public List<CodexLineSpec> features = new List<CodexLineSpec>();
	public List<CodexLineSpec> texts = new List<CodexLineSpec>();
}

[Serializable]
public class CodexHumanSpec
{
	public string typeName;
	public int order;
}

[Serializable]
public class CodexFacilitySpec
{
	public string key;
	public string name;
	public string category;
	public int order;
}

[Serializable]
public class CodexCatalogData
{
	public List<CodexHumanSpec> humanUnits = new List<CodexHumanSpec>();
	public List<CodexFacilitySpec> humanFacilities = new List<CodexFacilitySpec>();
	public List<CodexFieldSpec> fieldPages = new List<CodexFieldSpec>();
}

public sealed class CodexCatalog
{
	private const int UnorderedRank = 10000;

	public static CodexCatalog Current { get; private set; } = new CodexCatalog(new CodexCatalogData());

	public readonly CodexCatalogData Data;
	private readonly Dictionary<string, CodexFieldSpec> _cache = new Dictionary<string, CodexFieldSpec>();

	public CodexCatalog(CodexCatalogData data) => Data = data ?? new CodexCatalogData();

	public static CodexCatalog Parse(string json) => new CodexCatalog(JsonUtility.FromJson<CodexCatalogData>(json));

	public static async UniTask<CodexCatalog> LoadAsync()
	{
		TextAsset asset = await GameAssets.LoadAsync<TextAsset>(AssetKeys.CodexManuscripts);
		if (asset != null) Current = Parse(asset.text);
		return Current;
	}

	public CodexFieldSpec SpecFor(string pageId)
	{
		if (_cache.TryGetValue(pageId, out CodexFieldSpec cached)) return cached;
		if (!CodexPageId.TryParse(pageId, out CodexFieldKind kind, out string key, out string variant))
			return new CodexFieldSpec { name = pageId, order = UnorderedRank };

		CodexFieldSpec spec = Find(kind, key, variant) ?? Placeholder(kind, key, variant);
		_cache[pageId] = spec;
		return spec;
	}

	public int HumanOrder(string typeName) => Data.humanUnits.Find(h => h.typeName == typeName)?.order ?? UnorderedRank;

	public CodexFacilitySpec HumanFacility(string key)
		=> Data.humanFacilities.Find(f => f.key == key) ?? new CodexFacilitySpec { key = key, name = key, category = "시설", order = UnorderedRank };

	private CodexFieldSpec Find(CodexFieldKind kind, string key, string variant)
	{
		string kindName = kind.ToString();
		foreach (CodexFieldSpec s in Data.fieldPages)
		{
			if (s.kind != kindName || s.key != key) continue;
			// 유니크는 개체 이름이 구분값이라 원고는 종류로만 찾는다. 일반 몬스터는 진화 단계까지 맞아야 한다.
			if (kind == CodexFieldKind.Monster && NormalizeTier(s.variant) != NormalizeTier(variant)) continue;
			return s;
		}
		return null;
	}

	private static string NormalizeTier(string variant) => string.IsNullOrEmpty(variant) ? "0" : variant;

	private CodexFieldSpec Placeholder(CodexFieldKind kind, string key, string variant)
	{
		var spec = new CodexFieldSpec { kind = kind.ToString(), key = key, name = key, order = UnorderedRank };
		if (kind == CodexFieldKind.Monster && NormalizeTier(variant) != "0")
		{
			CodexFieldSpec baseSpec = Find(kind, key, "0");
			spec.name = $"{baseSpec?.name ?? key} {variant}차 진화";
			spec.order = baseSpec?.order ?? UnorderedRank;
		}

		bool needsInvestigation = CodexRules.NeedsInvestigation(kind);
		string firstFact = needsInvestigation ? CodexFactNames.Investigated : CodexFactNames.Seen;
		spec.features.Add(Line("feature", 0, firstFact, "(원고 미작성) 확인된 특징"));
		spec.texts.Add(Line("basic", needsInvestigation ? 0 : 1, firstFact, "(원고 미작성) 기본 설명"));
		return spec;
	}

	private static CodexLineSpec Line(string id, int stage, string fact, string text)
		=> new CodexLineSpec { id = id, stage = stage, requires = new List<string> { fact }, text = text };
}
