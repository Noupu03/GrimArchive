using System;
using System.Collections.Generic;

// 인류 야전도감의 기록(§4~§7). 생환 보고로 들어온 사실을 쌓고 조건을 채운 글을 연다. 한 번 연 글은 다시 닫지 않는다.
public sealed class CodexFieldBook
{
	public readonly CodexFieldData Data;

	public CodexFieldBook(CodexFieldData data = null) => Data = data ?? new CodexFieldData();

	public CodexFieldPage Find(string pageId) => Data.pages.Find(p => p.pageId == pageId);

	public bool ApplyReport(IEnumerable<CodexFact> facts)
	{
		bool changed = false;
		foreach (CodexFact f in facts)
		{
			if (!CodexPageId.TryParse(f.PageId, out CodexFieldKind kind, out _, out _)) continue;
			CodexFieldPage page = GetOrAdd(f.PageId);
			if (page.facts.Contains(f.Name)) continue;
			page.facts.Add(f.Name);
			page.registered = CodexRules.IsRegistered(kind, page.facts);
			page.nameRevealed = page.registered && CodexRules.IsNameRevealed(kind, page.facts);
			changed = true;
		}
		return changed;
	}

	// 등록된 페이지에서 조건을 채운 특징·글을 연다. understandingOf: 그 대상에 적용되는 인류 이해도(이해도가 없는 대상은 0).
	public bool Evaluate(CodexCatalog catalog, Func<string, float> understandingOf)
	{
		bool changed = false;
		foreach (CodexFieldPage page in Data.pages)
		{
			if (!page.registered) continue;
			CodexFieldSpec spec = catalog.SpecFor(page.pageId);
			foreach (CodexLineSpec line in spec.features)
				if (!page.openFeatures.Contains(line.id) && HasAll(page, line.requires))
				{
					page.openFeatures.Add(line.id);
					changed = true;
				}
			foreach (CodexLineSpec line in spec.texts)
			{
				if (page.openTexts.Contains(line.id) || !HasAll(page, line.requires)) continue;
				float need = CodexRules.RequiredUnderstanding(line.stage);
				if (need > 0f && understandingOf(page.pageId) < need) continue;
				page.openTexts.Add(line.id);
				changed = true;
			}
		}
		return changed;
	}

	// 열람 연구를 마친 회차의 기록을 누적 도감에 더한다.
	public bool MergeInto(CodexFieldBook archive)
	{
		bool changed = false;
		foreach (CodexFieldPage page in Data.pages)
		{
			if (!page.registered) continue;
			CodexFieldPage target = archive.GetOrAdd(page.pageId);
			if (!target.registered) { target.registered = true; changed = true; }
			if (page.nameRevealed && !target.nameRevealed) { target.nameRevealed = true; changed = true; }
			changed |= AddMissing(target.facts, page.facts);
			changed |= AddMissing(target.openFeatures, page.openFeatures);
			changed |= AddMissing(target.openTexts, page.openTexts);
		}
		return changed;
	}

	private CodexFieldPage GetOrAdd(string pageId)
	{
		CodexFieldPage page = Find(pageId);
		if (page == null) Data.pages.Add(page = new CodexFieldPage { pageId = pageId });
		return page;
	}

	private static bool HasAll(CodexFieldPage page, List<string> requires)
	{
		if (requires == null) return true;
		foreach (string r in requires)
			if (!page.facts.Contains(r)) return false;
		return true;
	}

	private static bool AddMissing(List<string> target, List<string> source)
	{
		bool changed = false;
		foreach (string s in source)
			if (!target.Contains(s)) { target.Add(s); changed = true; }
		return changed;
	}
}
