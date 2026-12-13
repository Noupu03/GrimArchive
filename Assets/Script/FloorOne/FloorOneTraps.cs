using System.Collections.Generic;
using UnityEngine;
using Haare.Util.Logger;

// 1층 함정 3종(오브젝트 컨셉 3-표1, 데이터테이블 3-표1) — 기존 함정 오브젝트("Trap" 태그)에 소유 진영·종류를 붙여 밟힘을 가로챈다.
// 덮이는 그림책 1×2: 겹친 적을 붙잡는다(이동·공격 불가, 외부 피격 허용). 깜짝 상자 1×1: 피해 + 뒤가 비면 1칸 밀기. 폭발 레고 블록당 1×1:
// 상하좌우로 맞닿은 블록이 한 무리로 연쇄 폭발, 각 블록 칸과 상하좌우 인접 칸을 치되 같은 무리에서 적 한 기는 한 번만.
// 구속 시간·피해량·재사용 시간은 문서 미정이라 자리표시자다.
public static class FloorOneTraps
{
	public const string BookTag = "Object/Trap/F1Book", BoxTag = "Object/Trap/F1Box", LegoTag = "Object/Trap/F1Lego";
	public const float BookBindSeconds = 4f;   // 자리표시자
	public const float BookRearmSeconds = 12f; // 자리표시자
	public const float BoxDamage = 25f;        // 자리표시자
	public const float BoxRearmSeconds = 8f;   // 자리표시자
	public const float LegoDamage = 30f;       // 자리표시자 — 폭발 레고는 한 번 터지면 사라진다(재설치 여부 미정)
	public const float TrapHp = 60f;           // 인류가 부술 때의 내구(자리표시자)

	public static bool Enabled => AIConfigLoader.Behavior?.floorOneTrapsEnabled ?? true;

	private sealed class Info { public string Kind; public FactionType Owner; public Vector2Int Dir; public float ReadyAt; }
	private static readonly Dictionary<InteractableObject, Info> _traps = new Dictionary<InteractableObject, Info>();

	public static void Reset() => _traps.Clear();

	public static InteractableObject Create(GameSession s, string kind, RectInt rect, int floor, FactionType owner, Vector2Int dir)
	{
		string tag = kind == "trap_book" ? BookTag : kind == "trap_box" ? BoxTag : LegoTag;
		float dmg = kind == "trap_box" ? BoxDamage : kind == "trap_brick" ? LegoDamage : 0f;
		var pos = new Vector3Int(rect.x, rect.y, floor);
		var obj = new InteractableObject($"F1Trap_{kind}_{rect.x}_{rect.y}", pos, 20f, 30f, new List<string> { tag }, trapHp: TrapHp, trapDamageMin: dmg, trapDamageMax: dmg);
		if (rect.width * rect.height > 1)
		{
			obj.OccupiedTiles = new List<Vector3Int>();
			for (int x = 0; x < rect.width; x++)
				for (int y = 0; y < rect.height; y++) obj.OccupiedTiles.Add(new Vector3Int(rect.x + x, rect.y + y, floor));
		}
		Color tint = kind == "trap_book" ? new Color(0.55f, 0.75f, 1f) : kind == "trap_box" ? new Color(1f, 0.8f, 0.3f) : new Color(1f, 0.35f, 0.3f);
		s.SpawnObject(obj, tint);
		if (!s.objectGrid.TryGetValue(pos, out var placed) || placed != obj) return null;
		var vis = s.GetObjectVisual(pos);
		if (!FloorOneArt.TryApply(vis, kind, rect.size) && vis != null && vis.TryGetComponent(out SpriteRenderer vsr)) vsr.color = tint; // 전용 그림이 없으면 공용 함정 그림을 종류별 색으로 구분(자리표시자)
		_traps[obj] = new Info { Kind = kind, Owner = owner, Dir = dir };
		return obj;
	}

	public static bool IsFloorOneTrap(InteractableObject obj) => obj != null && _traps.ContainsKey(obj);

	// 방을 클리어하면 남은 던전 함정의 통제권이 아군에게 넘어간다(방별설계 1-2-표1).
	public static void TransferRoom(GameSession s, Room room)
	{
		foreach (var kv in _traps)
			if (!kv.Key.IsCollected && s.roomGrid.TryGetValue(kv.Key.Position, out Room r) && r == room) kv.Value.Owner = FactionType.Player;
	}

	private static bool IsHostile(FactionType owner, Unit u)
	{
		FactionType? f = OffenseProcessor.MapToRoomFaction(u.FactionBehavior);
		if (!f.HasValue) return false;
		return owner == FactionType.Player ? f.Value != FactionType.Player : f.Value != FactionType.Wild;
	}

	// GameSession.TriggerTrapIfStepped가 부른다 — 1층 함정이면 여기서 처리하고 true(아군·같은 진영이 밟으면 아무 일도 없다).
	public static bool TryHandleStep(GameSession s, Unit unit, InteractableObject obj)
	{
		if (!_traps.TryGetValue(obj, out Info info)) return false;
		if (!Enabled || obj.IsCollected || Time.time < info.ReadyAt || !IsHostile(info.Owner, unit)) return true;
		switch (info.Kind)
		{
			case "trap_book":
				info.ReadyAt = Time.time + BookRearmSeconds;
				foreach (var t in obj.AllTiles())
					if (s.unitGrid.TryGetValue(t, out Unit v) && FloorOneCombat.Alive(v) && IsHostile(info.Owner, v))
					{
						Strike(s, v, obj, info.Owner);
						v.FloorOne.boundByTrapUntil = Time.time + BookBindSeconds;
						v.UI?.ShowFloatingTextAt(new Vector3(v.position.x + 0.5f, v.position.y + 1.3f, 0f), "붙잡힘!", new Color(0.55f, 0.75f, 1f), 0.9f);
					}
				break;
			case "trap_box":
				info.ReadyAt = Time.time + BoxRearmSeconds;
				Strike(s, unit, obj, info.Owner);
				Vector2Int push = unit.position + info.Dir;
				if (FloorOneCombat.Alive(unit) && !unit.isImmobile && unit.CanMove(push)) unit.ForceMove(push);
				break;
			default:
				Explode(s, obj, info.Owner);
				break;
		}
		return true;
	}

	private static void Strike(GameSession s, Unit v, InteractableObject trap, FactionType owner)
	{
		v.FloorOne.lastTrapOwner = owner;
		v.FloorOne.lastTrapHitTime = Time.time;
		s.ActivateTrap(v, trap); // 작동음·도감·인류 사망 원인·해제 중단은 기존 함정과 같은 단일 진입점
	}

	private static void Explode(GameSession s, InteractableObject start, FactionType owner)
	{
		var group = new List<InteractableObject>();
		var seen = new HashSet<InteractableObject> { start };
		var queue = new Queue<InteractableObject>();
		queue.Enqueue(start);
		while (queue.Count > 0)
		{
			var cur = queue.Dequeue();
			group.Add(cur);
			foreach (var d in new[] { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right })
				if (s.objectGrid.TryGetValue(cur.Position + d, out var n) && n != null && !n.IsCollected && seen.Add(n)
					&& _traps.TryGetValue(n, out Info ni) && ni.Kind == "trap_brick" && ni.Owner == owner) queue.Enqueue(n);
		}

		var hit = new HashSet<Unit>();
		foreach (var block in group)
			foreach (var d in new[] { Vector3Int.zero, Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right })
				if (s.unitGrid.TryGetValue(block.Position + d, out Unit v) && FloorOneCombat.Alive(v) && IsHostile(owner, v) && hit.Add(v))
					Strike(s, v, block, owner);

		foreach (var block in group)
		{
			_traps.Remove(block);
			s.CollectObject(block.Position);
		}
		LogHelper.Log(LogHelper.GAME, $"[1층] 폭발 레고 {group.Count}개 연쇄 폭발 — 적 {hit.Count}기 적중");
	}

	// 플레이어 측 함정이 처치한 야생 몬스터의 종류 생산을 해금한다(방별설계 1-2-표1 — 시체 정제·다른 진영 처치는 제외).
	public static void CreditTrapKill(Unit dead)
	{
		var st = dead?.FloorOne;
		if (st == null || st.lastTrapOwner != FactionType.Player || !(dead.FactionBehavior is WildMonsterBehavior)) return;
		if (st.lastTrapHitTime + 0.05f < dead.CombatState.State.lastHitTime) return; // 마지막 피해가 함정이 아니었다
		ResourceManager.Instance?.UnlockMonsterSpecies(dead.unitType.GetType().Name);
	}
}
