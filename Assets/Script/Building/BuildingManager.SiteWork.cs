using System.Collections.Generic;
using Haare.Util.Logger;
using UnityEngine;

// 문 재설치·함정 설치 — 시설 건설과 같은 현장 작업이다(건설 명세 2-1·1-2). 자리를 정하면 비용을 선점하고 계획 홀로그램이 서며,
// 아군 몬스터를 우클릭하거나 계획을 눌러 작업자(최대 4기)를 배정하고, 작업자가 도착해 자리가 비면 착공(비용 차감)·진행하다가 완공되면 실제 문·함정이 선다.
// 계획 객체는 시설과 같은 BuildingData(Kind = DoorSite/TrapSite)라서 작업자 목록·작업 현황·진행 바·취소(환급)·전투 뒤 복귀가 건설과 같은 코드를 탄다.
// 시설이 아니므로 가동·도감·지도 관측·시설 공격 대상이 아니고 위치 변경·이동·강화·철거도 없다. 작업 시간은 문서에 없어 자리표시자다.
public partial class BuildingManager
{
	public const double DoorSiteWorkSeconds = DefaultReinstallSeconds; // 문 재설치 — 보정 없는 1명 기준 자리표시자 5초
	public const double TrapSiteWorkSeconds = 3.0;                     // 함정 설치 — 자리표시자

	private Sprite _doorSiteSprite;
	private Sprite _trapSiteSprite;

	// ── 등록 ──

	// 문 재설치를 지정할 수 있으면 null — pos가 속한 문 묶음(방 쪽 줄) 전체가 비어 있어야 한다. origin·footprint는 묶음이 차지하는 직사각형이다.
	public string GetDoorSiteBlockReason(Vector3Int pos, out Vector3Int origin, out Vector2Int footprint)
	{
		origin = pos;
		footprint = Vector2Int.one;
		GameSession session = GameSession.Instance;
		if (session == null || resourceManager == null) return "자원 관리자가 초기화되지 않았습니다.";
		if (!AreCoreFunctionsActive(pos.z)) return DescribeBlock(BuildBlock.CoreDestroyed);
		if (!session.TryGetDoorSiteRect(pos, out origin, out footprint, out _)) return "문을 다시 설치할 수 있는 통로가 아닙니다.";
		return GetSiteTilesBlockReason(session, origin, footprint, "문");
	}

	// 함정을 지정할 수 있으면 null — 한 칸이 비어 있고 다른 건설 계획이 없어야 한다.
	public string GetTrapSiteBlockReason(Vector3Int pos)
	{
		GameSession session = GameSession.Instance;
		if (session == null || resourceManager == null) return "자원 관리자가 초기화되지 않았습니다.";
		if (!AreCoreFunctionsActive(pos.z)) return DescribeBlock(BuildBlock.CoreDestroyed);
		return GetSiteTilesBlockReason(session, pos, Vector2Int.one, "함정");
	}

	private string GetSiteTilesBlockReason(GameSession session, Vector3Int origin, Vector2Int footprint, string what)
	{
		foreach (Vector3Int tile in FootprintTiles(origin, footprint))
		{
			if (buildingGrid.ContainsKey(tile)) return $"이미 다른 건설 계획이 있어 {what}을(를) 지정할 수 없습니다.";
			if (session.objectGrid.ContainsKey(tile)) return $"오브젝트나 시체가 있어 {what}을(를) 지정할 수 없습니다. 먼저 치운 뒤 다시 지정하세요.";
		}
		return null;
	}

	public bool TryOrderDoorSite(Vector3Int pos, out string failureMessage)
	{
		failureMessage = GetDoorSiteBlockReason(pos, out Vector3Int origin, out Vector2Int footprint);
		if (failureMessage != null) return false;
		return TryOrderSiteWork(FacilityKind.DoorSite, origin, footprint, DoorSiteWorkSeconds, out failureMessage);
	}

	public bool TryOrderTrapSite(Vector3Int pos, out string failureMessage)
	{
		failureMessage = GetTrapSiteBlockReason(pos);
		if (failureMessage != null) return false;
		return TryOrderSiteWork(FacilityKind.TrapSite, pos, Vector2Int.one, TrapSiteWorkSeconds, out failureMessage);
	}

	private bool TryOrderSiteWork(FacilityKind kind, Vector3Int origin, Vector2Int footprint, double workSeconds, out string failureMessage)
	{
		failureMessage = string.Empty;
		if (resourceManager == null)
		{
			failureMessage = "자원 관리자가 초기화되지 않았습니다.";
			return false;
		}

		int cost = GetBuildLifeEnergyCostForKind(kind);
		var rawCosts = new List<(ResourceType, double)> { (ResourceType.LifeEnergy, cost) };
		if (!ConstructionOrUpgradeSession.TryCreateOrder(
			isUpgrade: false,
			rawCosts: rawCosts,
			requiredWorkSeconds: workSeconds,
			targetCompletedMaxHp: DefaultFacilityMaxHp,
			accounts: resourceManager.Accounts,
			isSoulShardSpendUnlocked: resourceManager.IsSoulShardSpendUnlocked,
			isCoreActive: true, // 문·함정 설치도 코어 파괴 중 시작은 지정 단계에서 막고, 일단 등록된 작업은 건설과 같이 계속된다(건설 명세 1-7)
			out ConstructionOrUpgradeSession session,
			out failureMessage))
		{
			return false;
		}

		string label = GetDisplayNameForKind(kind);
		Sprite sprite = (kind == FacilityKind.DoorSite ? _doorSiteSprite : _trapSiteSprite) ?? _cachedResourceBuildingSprite;
		GameObject visual = CreateBuildingVisual(origin, footprint, sprite, label + "_설치예정", GetTintForKind(kind, isBlueprint: true));

		BuildingData b = CreateBuildingInstance(kind, origin, footprint, null, sprite, label, FacilityOriginKind.PlayerBuilt, visual);
		b.IsFormallyInstalled = false;
		b.ActiveFieldTask = FacilityFieldTaskKind.Construction;
		b.ActiveConstructionOrUpgrade = session;

		// 착공 전까지 다른 건설 계획과는 겹치지 않으나 유닛 통과는 가능하다(건설 16-표2) — 착공하면 건설과 같이 자리를 점유한다.
		RegisterBuildingToGrid(b, updateObstacle: false);

		LogHelper.Log(LogHelper.GAME, $"[현장 설치 예약] '{label}' 등록: {origin} ({footprint}) (선점 생명 에너지 {cost}) — 아군 몬스터를 우클릭해 작업 진행");
		NoticeCenter.Instance?.PushMomentary($"{label}이(가) 등록되었습니다. 몬스터를 우클릭해 작업자를 배정하세요.", NoticeCenter.QuestCompleteColor);
		return true;
	}

	// ── 완공 ──

	// 작업이 끝났다: 작업자 배정을 풀고(순서에 남은 건설이 있으면 다음 현장으로) 계획 객체를 걷은 뒤 실제 문·함정을 세운다.
	// 계획 객체 제거는 착공으로 잡아 둔 점유를 풀어야 하므로 session이 아직 붙어 있을 때 한다.
	private void CompleteSiteWork(BuildingData b, ConstructionOrUpgradeSession session)
	{
		GameSession game = GameSession.Instance;
		Vector3Int pos = b.Position;
		FacilityKind kind = b.Kind;
		string label = b.DisplayName;

		foreach (Unit worker in CollectAssignedWorkers(b)) AdvanceWorkQueue(worker, b, notifyEnd: true);
		RemoveBuildingCompletely(b);
		b.ActiveConstructionOrUpgrade = null;
		b.ActiveFieldTask = FacilityFieldTaskKind.None;

		bool built = game != null && (kind == FacilityKind.DoorSite ? game.RebuildDoorAt(pos) : game.SpawnTrapAt(pos));
		if (built)
		{
			NoticeCenter.Instance?.PushMomentary($"{label}이(가) 완료되었습니다.", NoticeCenter.QuestCompleteColor);
			return;
		}

		// 작업 중 자리가 막혔다(시체·오브젝트가 떨어짐 등) — 지불한 비용은 돌려준다.
		RefundPaidCosts(session);
		LogHelper.Warning(LogHelper.GAME, $"[현장 설치] {label} {pos}: 완공 시점에 자리가 막혀 설치하지 못하고 비용을 환급했습니다.");
		NoticeCenter.Instance?.PushMomentary($"{label}을(를) 설치할 자리가 막혀 작업을 취소하고 비용을 환급했습니다.", NoticeCenter.WarningColor);
	}

	private void RefundPaidCosts(ConstructionOrUpgradeSession session)
	{
		if (session == null || resourceManager == null) return;
		foreach (KeyValuePair<ResourceType, int> paid in session.PaidCosts)
		{
			if (paid.Value > 0 && resourceManager.Accounts.TryGetValue(paid.Key, out ResourceAccount account)) account.RefundPaid(paid.Value);
		}
	}
}
