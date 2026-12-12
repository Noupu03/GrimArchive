using GrimArchive.Wave;
using Haare.Util.Logger;
using UnityEngine;

// 파티 임무의 런타임 연결(임무 결과 명세 v0.1) — 게임 사건(발급·출정·타일 발견·처치·줍기·사망·퇴장)을 파티 수량, 대원이 아는 기록, 인류 장부(MissionLedger)로 넘긴다.
public static class MissionSystem
{
	public static bool Enabled => AIConfigLoader.Behavior?.missionResultSystemEnabled ?? true;

	static int _killOrder;

	// ── 발급·출정 ──

	// 파티를 만들 때 일반 임무(탐색·소탕·회수)면 임무표를 붙인다.
	public static void Issue(Party party, PartyPlan plan, MissionLedger ledger)
	{
		if (!Enabled || party == null || plan == null || plan.IsIndependent) return;
		if (!MissionRules.TryGetTrack(plan.Kind, out MissionTrack track)) return;
		party.Quota.Ticket = new MissionTicket
		{
			Id = "Mission_" + party.Id,
			Kind = plan.Kind,
			Stage = ledger?.Stage(track) ?? 0,
			Target = party.Quota.MainTarget,
			TargetSpecies = plan.Kind == MissionKind.MopUpSpecific ? plan.TargetSpecies : null,
			PartyName = party.Name,
			FixedTarget = plan.HasFixedQuota,
		};
	}

	// 출정 순간에 발급값을 고정한다(편성을 짠 뒤 접수된 보고까지 반영). 지금까지 얻은 탐색 보상도 이때 대원에게 준다 — 나가 있는 파티에는 소급하지 않는다.
	public static void OnPartyDeparted(Party party, MissionLedger ledger)
	{
		if (!Enabled || party == null || ledger == null) return;

		float vision = ledger.ExploreBonus(ExploreRewardKind.Vision);
		int propagation = Mathf.RoundToInt(ledger.ExploreBonus(ExploreRewardKind.Propagation));
		foreach (var m in party.Members)
		{
			if (m == null) continue;
			m.missionVisionBonus = vision;
			m.missionPropagationBonus = propagation;
		}

		var ticket = party.Quota.Ticket;
		if (ticket == null || !MissionRules.TryGetTrack(ticket.Kind, out MissionTrack track)) return;
		if (!ticket.FixedTarget)
		{
			ticket.Stage = ledger.Stage(track);
			ticket.Target = MissionRules.TargetFor(ticket.Kind, ticket.Stage);
			party.Quota.SetMainTarget(ticket.Target);
		}
		LogHelper.Log(LogHelper.GAME, $"[임무] {party.Name} 출정 — {Describe(ticket)}");
	}

	// ── 현장 ──

	// 대원이 직접 시야로 처음 본 바닥 타일. knewBefore: 보기 전에 이미 알던 칸(출정 때 받은 지도·전달받은 정보)은 탐색 수량이 아니다(3-1항).
	public static void OnTileSeen(Human observer, Vector3Int tile, bool knewBefore)
	{
		var quota = observer.party?.Quota;
		if (quota == null) return;
		var ticket = quota.Ticket;
		if (!Enabled || ticket == null) { quota.CountTile(tile); return; }
		if (ticket.Kind != MissionKind.Explore || knewBefore || tile.z < 1) return;
		quota.CountTile(tile);
		observer.missionRecords.NoteTile(ticket, tile);
	}

	// 숨통을 끊은 대원 — 마지막으로 피해를 준 쪽(lastDamageDealer)이 인류일 때만이다. lastAttacker는 인류↔몬스터 교차 피격에서만 갱신돼서, 그 뒤에 아군 몬스터가 끝냈어도 앞서 때린 인류를 가리킨다.
	public static Human FinalBlowHuman(Unit victim) => victim?.lastDamageDealer as Human;

	// 인류가 몬스터를 죽였다 — 마지막 타격을 가한 대원의 파티에만 센다(4-1항). 그 순간 대상을 보고 있던 파티원도 처치 기록을 갖는다.
	public static void OnMonsterKilled(Unit victim, Human killer, string deathEventId, string species)
	{
		var quota = killer?.party?.Quota;
		var ticket = quota?.Ticket;
		if (!Enabled || ticket == null || !ticket.IsSweep || string.IsNullOrEmpty(deathEventId)) return;
		if (!quota.AddKill(deathEventId, MissionRules.KillCount(ticket.TargetSpecies, species))) return;

		var fact = new KillFact(deathEventId, species, ++_killOrder);
		killer.missionRecords.NoteKill(ticket, fact);
		foreach (var m in killer.party.Members)
			if (m != null && m != killer && m.hp > 0f && m.personalSpottedEnemies.Contains(victim)) m.missionRecords.NoteKill(ticket, fact);
	}

	// 대원이 실물을 집었다.
	public static void OnItemPicked(Human h, InteractableObject obj) => OnItemPicked(h, CarriedItem.From(obj));

	public static void OnItemPicked(Human h, CarriedItem item)
	{
		h.carriedItems.Add(item);
		h.carriedUnits += item.Units;

		var quota = h.party?.Quota;
		if (quota == null) return;
		if (!Enabled || quota.Ticket == null)
		{
			// 예전 규칙(또는 임무표 없는 파티): 시체는 임무 수량에 세지 않는다
			if (item.Kind == CarriedKind.Loot || item.Kind == CarriedKind.FacilityLoot) quota.OnRecovered(item.Id);
			return;
		}
		if (quota.Ticket.Kind != MissionKind.Recover) return;
		quota.OnRecovered(item.Id); // 현장 소지 수량 — 임무 성공은 던전 밖 반출로만 판정한다
		SpeechSystem.Say(h, SpeechId.MissionHaul);
	}

	// 대원이 짐 하나를 내려놓았다 — 다시 집기 전까지 그 파티의 현장 수량에서 빠진다.
	public static void OnItemDropped(Human h, CarriedItem item)
	{
		if (h == null || item == null || !h.carriedItems.Remove(item)) return;
		h.carriedUnits = Mathf.Max(0, h.carriedUnits - item.Units);
		h.party?.Quota.OnRecoveryLost(item.Id);
	}

	// 운반자가 죽었다 — 들고 있던 것은 그 파티의 현장 수량에서 빠진다.
	public static void OnCarrierDied(Human h)
	{
		if (h == null || h.carriedItems.Count == 0) return;
		foreach (var item in h.carriedItems) h.party?.Quota.OnRecoveryLost(item.Id);
		h.carriedItems.Clear();
		h.carriedUnits = 0;
	}

	// 임무 기록의 지속 전파 — 일반 전파 조건(비전투·같은 공간·범위)을 만족하는 인류에게서 받는다. 원래 소속 파티는 기록에 남는다.
	public static void TickRecordPropagation(Human receiver)
	{
		if (!Enabled || receiver?.Session == null) return;
		var units = receiver.Session.units;
		for (int i = 0; i < units.Count; i++)
		{
			if (!(units[i] is Human carrier) || carrier == receiver || carrier.hp <= 0f || carrier.missionRecords.IsEmpty) continue;
			if (carrier.currentFloor != receiver.currentFloor) continue;
			if (receiver.missionRecordSeen.TryGetValue(carrier, out int seen) && seen == carrier.missionRecords.Revision) continue;
			int range = PropagationSystem.GetPropagationRange(carrier);
			if (Mathf.Abs(carrier.position.x - receiver.position.x) > range || Mathf.Abs(carrier.position.y - receiver.position.y) > range) continue; // 거리 계산 전 값싼 거르기
			if (!PropagationSystem.CanPropagate(carrier, receiver)) continue;
			receiver.missionRecords.MergeFrom(carrier.missionRecords);
			receiver.missionRecordSeen[carrier] = carrier.missionRecords.Revision;
		}
	}

	// ── 외부 ──

	// 0층에서 던전 바깥으로 완전히 퇴장 — 가진 기록을 보고하고 들고 나온 실물을 반출 처리한다. 보고(시설 이해도 한도 증가)가 반출보다 먼저다(3-2항).
	public static void OnOutside(Human h)
	{
		if (h == null) return;
		var ledger = h.Session?.Missions;
		if (Enabled && ledger != null)
		{
			foreach (var success in ledger.Report(h.missionRecords)) ApplySuccess(h, ledger, success);
			ExportCarried(h, ledger);
		}
		h.missionRecords.Clear();
		h.missionRecordSeen.Clear();
		h.carriedItems.Clear();
		h.carriedUnits = 0;
	}

	// 들고 나온 실물을 반출 처리한다 — 같은 실물은 한 번만 받고, 수량은 이 대원의 파티 임무에 더한다.
	static void ExportCarried(Human h, MissionLedger ledger)
	{
		var ticket = h.party?.Quota.Ticket;
		foreach (var item in h.carriedItems)
		{
			var result = ledger.Export(item, ticket);
			if (!result.Accepted) continue;
			if (result.SpeciesUnderstanding > 0f) h.Knowledge?.AddUnderstanding(result.Species, result.SpeciesUnderstanding);
			LogHelper.Log(LogHelper.GAME, $"[임무] {h.name} 반출 — {item.Kind} {item.SourceKey} (인류 누적 반출량 {ledger.CumulativeExports}"
				+ (result.SpeciesUnderstanding > 0f ? $", {result.Species} 이해도 +{result.SpeciesUnderstanding:0.##}" : string.Empty)
				+ (result.FacilityUnderstanding > 0f ? $", {result.FacilityKey} 시설 이해도 +{result.FacilityUnderstanding:0.##}" : string.Empty) + ")");
			if (result.Success != null) ApplySuccess(h, ledger, result.Success);
		}
	}

	static void ApplySuccess(Human reporter, MissionLedger ledger, MissionSuccess success)
	{
		foreach (var kv in success.BonusUnderstanding) reporter.Knowledge?.AddUnderstanding(kv.Key, kv.Value);

		string reward = string.Empty;
		if (success.Reward != null) reward = $", 보상 {success.Reward.kind} +{success.Reward.value:0.##}(다음 출정부터)";
		foreach (var kv in success.BonusUnderstanding) reward += $", {kv.Key} 이해도 +{kv.Value:0.##}";
		if (success.Track == MissionTrack.Explore) reward += $", 시설 이해도 한도 {ledger.FacilityUnderstandingCap:0}";
		LogHelper.Log(LogHelper.GAME, $"[임무] 성공 반영 — {success.Ticket.PartyName} {Describe(success.Ticket)} → {success.Track} 단계 {success.NewStage}{reward} (보고 {reporter.name})");
	}

	// ── 대사(7-2항) — 대상을 발견하거나 공격·회수를 실제로 고른 때만. 수량 달성만으로는 말하지 않는다. 반복은 대사 쿨다운이 막는다. ──

	public static void OnSpottedEnemy(Human h, Unit enemy)
	{
		var t = h?.party?.Quota.Ticket;
		if (!Enabled || t == null || t.Kind != MissionKind.MopUpSpecific || enemy?.unitType == null || enemy.unitType.typeName != t.TargetSpecies) return;
		SpeechSystem.Say(h, SpeechId.MissionTargetFound);
	}

	public static void OnAttackedMonster(Human attacker, Unit target)
	{
		var t = attacker?.party?.Quota.Ticket;
		if (!Enabled || t == null || !t.IsSweep || target?.unitType == null) return;
		if (t.Kind == MissionKind.MopUpSpecific && target.unitType.typeName != t.TargetSpecies) return;
		SpeechSystem.Say(attacker, SpeechId.MissionHunt);
	}

	// 회수 파티원이 가지러 갈 대상(회수물·시체)을 골랐다. 이 대원이 이미 아는 오브젝트이고 고른 그 오브젝트일 때만 말한다.
	public static void OnRecoverTargetChosen(Human h, InvestigationState target)
	{
		var t = h?.party?.Quota.Ticket;
		if (!Enabled || t == null || t.Kind != MissionKind.Recover || h.Session == null) return;
		if (target == null || target.IsTileOnly || string.IsNullOrEmpty(target.TargetObjectId) || !h.personalMap.IsObjectKnown(target.TargetObjectId)) return;
		if (!h.Session.objectGrid.TryGetValue(target.TargetPosition, out var obj) || obj.Id != target.TargetObjectId) return;
		if (!CarrySystem.IsLootOrCorpse(obj) || obj.Tags.Contains("WipeoutTrace")) return;
		SpeechSystem.Say(h, SpeechId.MissionTargetFound);
	}

	// ── 귀환 ──

	// 회수 파티의 현장 생존자 전원이 더 들 수 없으면 목표 미달이어도 정상 귀환할 수 있다(6-2항).
	public static bool ShouldReturnWithFullLoad(Party party)
	{
		if (!Enabled || party == null || party.Type != PartyType.Recover) return false;
		int alive = 0;
		foreach (var m in party.Members)
		{
			if (m == null || m.hp <= 0f) continue;
			alive++;
			if (m.CanCarryMore(CarryMath.GeneralLootUnits)) return false;
		}
		return alive > 0;
	}

	public static string Describe(MissionTicket t)
	{
		string kind = t.Kind switch
		{
			MissionKind.Explore => "탐색",
			MissionKind.MopUpFixed => "일반 소탕",
			MissionKind.MopUpSpecific => $"특정 소탕({t.TargetSpecies})",
			MissionKind.Recover => "회수",
			_ => t.Kind.ToString(),
		};
		return $"{kind} 목표 {t.Target}(발급 단계 {t.Stage + 1})";
	}
}
