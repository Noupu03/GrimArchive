using System.Collections.Generic;
using UnityEngine;

// 운반 규칙(파티 임무 달성 결과 명세 6장) — 시체의 몫, 시체에 남는 물품, 통행을 막는 바닥의 시설 회수물, 교전 시 내려놓기와 40% 감소, 도주 시 전부 놓기.
// 플레이어 몬스터의 회수 명령과 시체 부수기는 BuildingManager.Salvage.cs.
public static class CarrySystem
{
	public static bool Enabled => AIConfigLoader.Behavior?.missionCarryRulesEnabled ?? true;

	// 자리표시자 — 문서에 값이 없다.
	public const float CorpseHpPerPortion = 40f;
	public const float CorpseBreakDamagePerSecond = 20f;
	// 문서 값
	public const double SalvageRefundRate = 0.2;
	public const float BurdenFraction = -0.4f;
	public const string BurdenSource = "carry_burden";
	// 길을 막는 시설 회수물의 스프라이트 색조 — 일반 전리품과 같은 그림이라 색으로 구분한다. 전용 아트가 생기면 교체.
	public static readonly Color SalvageTint = new Color(1f, 0.4f, 0.4f, 1f);

	static int _dropSerial;

	// 방어 건물(문서 9-1: 반출 이해도 +1, 비전투 시설 총량 한도에서 제외)인가. 지금은 전투 건물 종류가 없어 모두 아니다 — 방어 건물 종류를 추가할 때 여기서 true로 돌려준다.
	public static bool IsDefenseFacility(FacilityKind kind) => false;

	public static bool IsCorpse(InteractableObject obj)
		=> obj?.Tags != null && obj.Tags.Exists(t => t.Contains("Corpse"));

	public static bool IsSalvage(InteractableObject obj) => obj != null && !obj.IsCollected && !string.IsNullOrEmpty(obj.FacilityLootKey);

	// 같은 칸에 겹쳐 놓인 시설 회수물 — 대표 오브젝트가 시체면 우클릭이 시체로만 가므로, 시체를 회수할 수 없을 때 이쪽을 집는다.
	public static InteractableObject FindBuriedSalvage(InteractableObject head)
	{
		if (!Enabled || head?.CoexistingObjects == null) return null;
		foreach (var o in head.CoexistingObjects)
			if (IsSalvage(o)) return o;
		return null;
	}

	// 인류가 회수 대상으로 보는 바닥의 전리품·시체.
	public static bool IsLootOrCorpse(InteractableObject obj)
		=> obj?.Tags != null && obj.Tags.Exists(t => t.Contains("Loot") || t.Contains("Corpse"));

	// 인류가 들 때 차지하는 개분 — 시체(몫)는 손이 꽉 찬다.
	public static int UnitsOf(InteractableObject obj)
		=> Enabled && IsCorpse(obj) ? CarryMath.CorpseUnits : Mathf.Max(1, obj.CarryUnits);

	public static float CorpseMaxHp(CorpseRecord c) => CorpseHpPerPortion * c.Portions;
	public static float CorpseHp(CorpseRecord c) => c.Hp >= 0f ? c.Hp : CorpseMaxHp(c);

	// ── 바닥 ──

	// 시설 회수물이 놓인 칸은 지나갈 수 없다.
	public static bool BlocksTile(GameSession session, Vector3Int pos)
	{
		if (!session.objectGrid.TryGetValue(pos, out var obj) || obj == null || !Enabled) return false;
		if (IsSalvage(obj)) return true;
		if (obj.CoexistingObjects != null)
			foreach (var o in obj.CoexistingObjects)
				if (IsSalvage(o)) return true;
		return false;
	}

	public static string NextDropId(InteractableObject obj) => (obj.ItemId ?? obj.Id) + "~" + (++_dropSerial);

	// 바닥에서 집었던 실물과 같은 것(ItemId 유지)을 새 Id로 tile에 다시 놓는다.
	public static InteractableObject PlaceCopy(GameSession session, InteractableObject source, Vector3Int tile)
	{
		InteractableObject copy = source.CloneForDrop(NextDropId(source), tile);
		Place(session, copy);
		return copy;
	}

	// 점유 영역에 붙은 빈 바닥(상하좌우 먼저, 그다음 대각선). 없으면 false이고 tile은 선 자리다.
	public static bool TryFindDropTile(GameSession session, Vector2Int origin, Vector2Int footprint, int floor, out Vector3Int tile)
	{
		for (int pass = 0; pass < 2; pass++)
			for (int dx = -1; dx <= footprint.x; dx++)
				for (int dy = -1; dy <= footprint.y; dy++)
				{
					bool outX = dx < 0 || dx >= footprint.x, outY = dy < 0 || dy >= footprint.y;
					if ((!outX && !outY) || (outX && outY) != (pass == 1)) continue;
					var p = new Vector3Int(origin.x + dx, origin.y + dy, floor);
					if (!IsEmptyFloor(session, p)) continue;
					tile = p;
					return true;
				}
		tile = new Vector3Int(origin.x, origin.y, floor);
		return false;
	}

	static bool IsEmptyFloor(GameSession session, Vector3Int p)
		=> !session.objectGrid.ContainsKey(p) && !session.unitGrid.ContainsKey(p)
			&& BuildingManager.Instance?.GetBuildingAt(p) == null
			&& (session.cmap == null || session.cmap.IsStaticTileWalkable(p.z, new Vector2Int(p.x, p.y)));

	// obj.Position에 놓는다 — 이미 오브젝트가 있으면 겹쳐 보관하고, 대표를 치우면 다음 것이 올라온다.
	public static void Place(GameSession session, InteractableObject obj)
	{
		if (session.objectGrid.TryGetValue(obj.Position, out var head))
		{
			head.CoexistingObjects ??= new List<InteractableObject>();
			head.CoexistingObjects.Add(obj);
			if (IsSalvage(obj)) session.NotifyObstacleChanged();
			return;
		}
		session.SpawnObject(obj, IsCorpse(obj) ? Color.gray : Color.magenta);
	}

	// 바닥의 오브젝트 하나를 치운다 — 같은 칸에 겹쳐 있던 것은 남는다.
	public static void Remove(GameSession session, InteractableObject target)
	{
		if (session == null || target == null) return;
		if (!session.objectGrid.TryGetValue(target.Position, out InteractableObject head)) return;
		if (head != target)
		{
			if (head.CoexistingObjects == null || !head.CoexistingObjects.Remove(target)) return;
			target.IsCollected = true;
			if (head.CoexistingObjects.Count == 0) head.CoexistingObjects = null;
			if (!string.IsNullOrEmpty(target.FacilityLootKey)) session.NotifyObstacleChanged();
			return;
		}

		var rest = target.CoexistingObjects;
		target.CoexistingObjects = null;
		session.CollectObject(target.Position);
		if (rest == null || rest.Count == 0) return;
		InteractableObject next = rest[0];
		rest.RemoveAt(0);
		next.CoexistingObjects = rest.Count > 0 ? rest : null;
		session.SpawnObject(next, IsCorpse(next) ? Color.gray : Color.magenta);
	}

	// 시체를 들거나 부수면 안에 남아 있던 물품은 그 자리에 떨어진다.
	public static void Spill(GameSession session, InteractableObject corpse)
	{
		if (session == null || corpse?.ContainedItems == null) return;
		var items = corpse.ContainedItems;
		corpse.ContainedItems = null;
		foreach (var inner in items) PlaceCopy(session, inner, corpse.Position);
	}

	// ── 인류의 줍기 ──

	// 이 인류가 지금 이 대상에서 무언가를 가져갈 수 있는가(시체에 남은 물품 포함).
	public static bool CanTakeSomething(Human h, InteractableObject obj)
	{
		if (Enabled && obj.ContainedItems != null)
			foreach (var inner in obj.ContainedItems)
				if (h.CanCarryMore(UnitsOf(inner))) return true;
		return h.CanCarryMore(UnitsOf(obj));
	}

	// 집는다(CanTakeSomething 확인 뒤). 대상이 바닥에서 사라졌으면 true — 물품만 꺼냈거나 몫을 떼어 시체가 남으면 false.
	public static bool PickUp(Human h, InteractableObject obj)
	{
		bool rules = Enabled;
		if (rules && (TakeContainedItems(h, obj) || TryTakePortion(h, obj))) return false;

		if (h.Session != null) Remove(h.Session, obj);
		obj.IsCollected = true;
		if (rules) Spill(h.Session, obj);
		MissionSystem.OnItemPicked(h, obj);
		return true;
	}

	// 여러 몫인 몬스터 시체는 한 몫만 떼어 든다 — 남는 시체는 그 자리에 있다. 마지막 1몫이거나 몬스터 시체가 아니면 false(통째로 집는다).
	static bool TryTakePortion(Human h, InteractableObject obj)
	{
		CorpseRecord record = obj.CorpseEconomyData;
		if (record == null || !obj.Tags.Contains("Monster") || record.Portions <= 1) return false;

		CorpseRecord portion = record.SplitOnePortion(CorpseHpPerPortion);
		InteractableObject piece = obj.CloneForDrop(portion.CorpseId, obj.Position);
		piece.ItemId = portion.CorpseId;
		piece.CorpseEconomyData = portion;
		piece.ContainedItems = null;
		MissionSystem.OnItemPicked(h, piece);
		return true;
	}

	static bool TakeContainedItems(Human h, InteractableObject corpse)
	{
		if (corpse.ContainedItems == null) return false;
		bool took = false;
		for (int i = 0; i < corpse.ContainedItems.Count;)
		{
			InteractableObject inner = corpse.ContainedItems[i];
			if (!h.CanCarryMore(UnitsOf(inner))) { i++; continue; }
			corpse.ContainedItems.RemoveAt(i);
			MissionSystem.OnItemPicked(h, inner);
			took = true;
		}
		if (corpse.ContainedItems.Count == 0) corpse.ContainedItems = null;
		return took;
	}

	// ── 내려놓기 ──

	static InteractableObject ToWorldObject(CarriedItem item, Vector3Int pos)
	{
		InteractableObject obj = item.Object.CloneForDrop(NextDropId(item.Object), pos);
		obj.ItemId = item.Id;
		return obj;
	}

	// 들고 있는 것을 전부 한 칸에 내려놓는다. 내려놓은 사람은 그 위치를 안다.
	static void DropAll(Human h, Vector3Int tile)
	{
		foreach (var item in new List<CarriedItem>(h.carriedItems))
		{
			MissionSystem.OnItemDropped(h, item);
			if (item.Object == null || h.Session == null) continue;
			InteractableObject obj = ToWorldObject(item, tile);
			Place(h.Session, obj);
			h.personalMap.RegisterObject(obj);
			h.personalMap.OnObjectInvestigated(obj.Id);
			if (h.party != null) h.party.KnownInvestigatedObjects[obj.Id] = obj.Position;
		}
	}

	// 개인 도주가 확정되면 짐을 전부 놓는다 — 빈 인접 칸이 없으면 선 자리에 놓는다.
	public static void OnFleeConfirmed(Human h)
	{
		if (!Enabled || h?.Session == null || h.carriedItems.Count == 0) return;
		TryFindDropTile(h.Session, h.position, h.FootprintSize, h.currentFloor, out Vector3Int tile);
		DropAll(h, tile);
		SetBurden(h, false);
	}

	// 운반자 사망 — 물품은 그 시체에 남고, 들고 있던 시체·몫은 곁에 떨어진다.
	public static void OnHumanDied(Human h, InteractableObject corpse)
	{
		if (Enabled) ScatterCarriedItems(h, corpse);
		MissionSystem.OnCarrierDied(h);
	}

	static void ScatterCarriedItems(Human h, InteractableObject corpse)
	{
		foreach (var item in h.carriedItems)
		{
			if (item.Object == null) continue;
			bool isBody = item.Kind == CarriedKind.HumanCorpse || item.Kind == CarriedKind.MonsterCorpse;
			if (!isBody && corpse != null)
			{
				corpse.ContainedItems ??= new List<InteractableObject>();
				corpse.ContainedItems.Add(ToWorldObject(item, corpse.Position));
			}
			else if (h.Session != null)
			{
				TryFindDropTile(h.Session, h.position, h.FootprintSize, h.currentFloor, out Vector3Int tile);
				Place(h.Session, ToWorldObject(item, tile));
			}
		}
	}

	// ── 교전 ──

	// 매 틱: 교전에 들어간 운반자는 짐을 내려놓는다. 놓을 칸이 없으면 든 채 싸우고, 그동안 능력치가 40% 준다.
	public static void Tick(GameSession session)
	{
		bool enabled = Enabled;
		var units = session.units;
		for (int i = 0; i < units.Count; i++)
		{
			Unit u = units[i];
			if (u == null || u.hp <= 0f) continue;
			SetBurden(u, enabled && u.IsFighting && !DropLoadForCombat(session, u));
		}
	}

	// 교전 중인 운반자가 짐을 내려놓는다. 내려놓았거나 내려놓을 짐이 없으면 true, 놓을 칸이 없어 든 채 싸우면 false.
	static bool DropLoadForCombat(GameSession session, Unit u)
	{
		if (u is Human h)
		{
			if (h.carriedItems.Count == 0) return true;
			if (!TryFindDropTile(session, h.position, h.FootprintSize, h.currentFloor, out Vector3Int tile)) return false;
			DropAll(h, tile);
			return true;
		}
		if (u.IsPlayerMonsterFaction && !u.workPriorityActive && (u.carriedCorpse != null || u.carriedSalvage.Count > 0))
			return BuildingManager.Instance == null || BuildingManager.Instance.TryDropLoadForCombat(u);
		return true;
	}

	// 어떤 능력치인지는 사용자 확정 — 공격력·방어력·걷는 속도.
	public static void SetBurden(Unit u, bool on)
	{
		if (u.carryBurdened == on) return;
		u.carryBurdened = on;
		if (!on) { u.StatLedger.Remove(BurdenSource); return; }
		u.StatLedger.Set(BurdenSource, new[]
		{
			(DetailStat.PhysicalAttack, BurdenFraction), (DetailStat.MagicalAttack, BurdenFraction),
			(DetailStat.PhysicalDefense, BurdenFraction), (DetailStat.MagicalDefense, BurdenFraction),
			(DetailStat.WalkSpeed, BurdenFraction),
		});
	}
}
