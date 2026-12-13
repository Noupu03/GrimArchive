using System.Collections.Generic;
using UnityEngine;

// 고정 레이아웃 층(1층)의 방 안개 범위 — 방 실내 + 벽 한 겹. 실내가 청크(8칸)에 안 맞아 청크 단위로 덮으면 방보다 커지고,
// 청크 경계에 걸친 이웃 방 벽이 반대쪽 방 안개에 딸려 가므로, 방마다 실내에서 범위를 직접 구한다. 순수 계산이라 하니스에서 돈다.
public static class FogFootprintMath
{
	// 실내 사각형을 사방으로 한 칸 넓힌 범위(벽 한 겹, 모서리 포함)를 층 크기 안으로 잘라 돌려준다.
	public static RectInt Footprint(RectInt interior, int worldW, int worldH)
	{
		int x0 = Mathf.Max(0, interior.xMin - 1), y0 = Mathf.Max(0, interior.yMin - 1);
		int x1 = Mathf.Min(worldW, interior.xMax + 1), y1 = Mathf.Min(worldH, interior.yMax + 1);
		return new RectInt(x0, y0, Mathf.Max(0, x1 - x0), Mathf.Max(0, y1 - y0));
	}

	// 칸 → 그 칸을 범위에 넣는 방 번호(오름차순). 방 사이 벽처럼 둘 이상이면 맞닿은 방이 모두 걷혀야 걷히는 칸이다.
	public static Dictionary<Vector2Int, List<int>> BuildCover(IReadOnlyDictionary<int, RectInt> interiors, int worldW, int worldH)
	{
		var cover = new Dictionary<Vector2Int, List<int>>();
		var ids = new List<int>(interiors.Keys);
		ids.Sort();
		foreach (int id in ids)
		{
			RectInt fp = Footprint(interiors[id], worldW, worldH);
			for (int x = fp.xMin; x < fp.xMax; x++)
				for (int y = fp.yMin; y < fp.yMax; y++)
				{
					var p = new Vector2Int(x, y);
					if (!cover.TryGetValue(p, out List<int> list)) cover[p] = list = new List<int>(2);
					list.Add(id);
				}
		}
		return cover;
	}

	// 같은 방 집합이 덮는 칸끼리 묶는다(키 = "1,2"). 방 하나짜리 묶음은 그 방 안개 블록, 둘 이상은 공유 벽 블록이 된다.
	// skip에 든 칸(문 타일 — 게이트 안개가 따로 처리)은 뺀다.
	public static Dictionary<string, List<Vector2Int>> GroupBySet(Dictionary<Vector2Int, List<int>> cover, HashSet<Vector2Int> skip)
	{
		var groups = new Dictionary<string, List<Vector2Int>>();
		foreach (var kv in cover)
		{
			if (skip != null && skip.Contains(kv.Key)) continue;
			string key = SetKey(kv.Value);
			if (!groups.TryGetValue(key, out List<Vector2Int> tiles)) groups[key] = tiles = new List<Vector2Int>();
			tiles.Add(kv.Key);
		}
		return groups;
	}

	public static string SetKey(List<int> ids) => string.Join(",", ids);

	public static List<int> ParseSetKey(string key)
	{
		var ids = new List<int>();
		foreach (string part in key.Split(',')) if (int.TryParse(part, out int id)) ids.Add(id);
		return ids;
	}
}
