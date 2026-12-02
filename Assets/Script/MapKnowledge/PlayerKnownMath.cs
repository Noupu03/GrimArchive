using System.Collections.Generic;
using UnityEngine;

// 플레이어가 아는 지형의 순수 판정(지도 설계명세서 v0.1 9장). 방 번호는 층 안에서 유일하므로 층별로 따로 계산한다.
// 규칙: 소유 방 전체 + 아군이 있는 방과 그 방에 문·통로로 직접 연결된 인접 방(닫힌 문도 연결로 본다)이 "지금 보이는" 방이고,
// 한 번 알게 된 방은 지금 보이지 않아도 알려진 채로 남는다(어둡게 표시). 한 번도 알지 못한 방은 안개로 남는다.
public static class PlayerKnownMath
{
	// 게이트 목록(방 A·B)으로 방 인접 그래프를 만든다 — 닫힌 문·파괴된 문 모두 같은 연결 관계다.
	public static Dictionary<int, List<int>> BuildAdjacency(IEnumerable<(int a, int b)> gates)
	{
		var adj = new Dictionary<int, List<int>>();
		if (gates == null) return adj;
		foreach (var (a, b) in gates)
		{
			if (a < 0 || b < 0 || a == b) continue;
			Link(adj, a, b);
			Link(adj, b, a);
		}
		return adj;
	}

	private static void Link(Dictionary<int, List<int>> adj, int from, int to)
	{
		if (!adj.TryGetValue(from, out var list)) adj[from] = list = new List<int>();
		if (!list.Contains(to)) list.Add(to);
	}

	// 지금 보이는 방 = 소유 방 ∪ 아군이 있는 방 ∪ 그 방의 인접 방.
	public static HashSet<int> VisibleRooms(IEnumerable<int> ownedRoomIds, IEnumerable<int> allyRoomIds, IReadOnlyDictionary<int, List<int>> adjacency)
	{
		var visible = new HashSet<int>();
		if (ownedRoomIds != null) foreach (int r in ownedRoomIds) visible.Add(r);
		if (allyRoomIds != null)
		{
			foreach (int r in allyRoomIds)
			{
				visible.Add(r);
				if (adjacency != null && adjacency.TryGetValue(r, out var neighbors)) foreach (int n in neighbors) visible.Add(n);
			}
		}
		return visible;
	}

	// 알려진 방 = 이전에 알던 방 ∪ 지금 보이는 방 ∪ 기존 안개 해제 방(시작방·점령·진입으로 걷힌 방). 반환: 새로 알게 된 방이 있으면 true.
	public static bool AddKnown(HashSet<int> known, IEnumerable<int> visible, IEnumerable<int> fogRevealed)
	{
		bool changed = false;
		if (visible != null) foreach (int r in visible) changed |= known.Add(r);
		if (fogRevealed != null) foreach (int r in fogRevealed) changed |= known.Add(r);
		return changed;
	}
}

// 미니맵 사각형 ↔ 타일 좌표 환산(순수). 맵 좌표는 y가 위로 커지고 OnGUI 좌표는 y가 아래로 커져 세로를 뒤집는다.
public static class MinimapMath
{
	// 층 크기(타일)를 가로·세로 비율을 지키며 maxSize 안에 들어오는 크기로 줄인다.
	public static Vector2 FitSize(int floorW, int floorH, float maxSize)
	{
		if (floorW <= 0 || floorH <= 0) return new Vector2(maxSize, maxSize);
		float scale = maxSize / Mathf.Max(floorW, floorH);
		return new Vector2(Mathf.Max(1f, floorW * scale), Mathf.Max(1f, floorH * scale));
	}

	// 사각형 안의 점(왼쪽 위 기준, 픽셀) → 타일.
	public static Vector2Int PointToTile(Vector2 pointInRect, Vector2 rectSize, int floorW, int floorH)
	{
		float u = rectSize.x <= 0f ? 0f : Mathf.Clamp01(pointInRect.x / rectSize.x);
		float v = rectSize.y <= 0f ? 0f : Mathf.Clamp01(1f - pointInRect.y / rectSize.y);
		int x = Mathf.Min(floorW - 1, Mathf.FloorToInt(u * floorW));
		int y = Mathf.Min(floorH - 1, Mathf.FloorToInt(v * floorH));
		return new Vector2Int(Mathf.Max(0, x), Mathf.Max(0, y));
	}

	// 코어·점령 v0.2 5장: 은신 50 이상 적은 인접 방 자동 표시에서 제외한다(초기 검증값, 실제 인지 공식 별도). 아군이 실제 시야·인지 규칙으로 발견한 적은 표시한다.
	public const float StealthHideThreshold = 50f;

	// 던전 미니맵에 유닛 점을 그릴지(지도 명세 9-표1 "현재 보이는 유닛", 사례 11) — 플레이어 소속 유닛은 항상, 그 밖은 지금 보이는 방 안이고
	// (은신이 기준 미만이거나 아군이 직접 인지했을 때)만 그린다. 점을 겹친 유닛 수로 환산하지 않는다.
	public static bool IsUnitShown(bool isPlayerUnit, bool roomVisibleNow, float stealth, bool spottedByAlly)
	{
		if (isPlayerUnit) return true;
		if (!roomVisibleNow) return false;
		return stealth < StealthHideThreshold || spottedByAlly;
	}

	// 타일 중심 → 사각형 안의 점(왼쪽 위 기준, 픽셀).
	public static Vector2 TileToPoint(Vector2 tileCenter, Vector2 rectSize, int floorW, int floorH)
	{
		float x = floorW <= 0 ? 0f : tileCenter.x / floorW * rectSize.x;
		float y = floorH <= 0 ? 0f : (1f - tileCenter.y / floorH) * rectSize.y;
		return new Vector2(x, y);
	}
}
