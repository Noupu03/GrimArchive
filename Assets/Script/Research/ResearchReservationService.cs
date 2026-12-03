using System.Collections.Generic;

public enum ReservationMoveBlock
{
	None,
	NotFound,
	AlreadyStarted,
	SameFacility,
	FloorNotAllowed,
	ExclusiveBlocked,
}

// 미시작 연구 예약을 다른 연구시설로 옮기거나 다른 시설에서 취소한다(명세 §5, 사례 3·4).
public static class ResearchReservationService
{
	// [예약 옮기기] — 출발 대기열에서 제거하고 대상 대기열 맨 뒤에 한 번만 추가한다. 선점은 한 번만 유지하고 최초 예약 순서는 보존한다.
	// 공통 연구는 다른 층까지 옮길 수 있고 문명별 연구는 해당 문명의 층 안에 있는 시설로만 옮긴다.
	public static ReservationMoveBlock TryMove(
		GlobalResearchLedger ledger,
		FacilityResearchQueue from,
		FacilityResearchQueue to,
		string researchId,
		IResearchWorld world,
		out string message)
	{
		message = string.Empty;
		if (ledger == null || from == null || to == null) { message = "옮길 수 없는 연구 예약입니다."; return ReservationMoveBlock.NotFound; }
		if (ReferenceEquals(from, to)) { message = "같은 연구시설입니다."; return ReservationMoveBlock.SameFacility; }

		int idx = from.FindIndex(researchId);
		if (idx < 0) { message = "옮길 연구 예약을 찾을 수 없습니다."; return ReservationMoveBlock.NotFound; }

		ResearchDefinition def = from.Entries[idx].Definition;
		if (ledger.HasPreservedPayment(researchId)) { message = "이미 시작한 연구의 예약은 옮길 수 없습니다."; return ReservationMoveBlock.AlreadyStarted; }

		if (!ResearchRules.IsAvailableOnFloor(def, to.FacilityFloor, world))
		{
			message = def.Scope == ResearchScope.Civilization
				? "문명별 연구는 해당 문명의 층에 있는 연구시설로만 옮길 수 있습니다."
				: "이 층의 연구시설로는 옮길 수 없는 연구입니다.";
			return ReservationMoveBlock.FloorNotAllowed;
		}

		if (ResearchRules.GetExclusiveState(def, ledger) != ExclusiveState.None)
		{
			message = "반대 특화가 연구 중이거나 완료돼 옮길 수 없습니다.";
			return ReservationMoveBlock.ExclusiveBlocked;
		}

		FacilityResearchEntry entry = from.DetachEntry(researchId);
		to.AttachEntry(entry);
		return ReservationMoveBlock.None;
	}

	// 점령 구역(인류 장치가 결합된 방)의 시설은 현재 상태를 원격으로 볼 수 없지만, 점령 전에 등록한 미시작 예약은 다른 시설에서 취소할 수 있다(§5-1).
	// 착수한 연구는 이 경로로 건드리지 않는다.
	public static bool TryCancelUnstartedReservation(GlobalResearchLedger ledger, string researchId, IReadOnlyDictionary<ResourceType, ResourceAccount> accounts)
	{
		if (ledger == null || ledger.HasPreservedPayment(researchId)) return false;
		FacilityResearchQueue holder = ledger.FindQueueHolding(researchId);
		return holder != null && holder.CancelManually(researchId, accounts);
	}
}
