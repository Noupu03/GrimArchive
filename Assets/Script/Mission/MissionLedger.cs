using System.Collections.Generic;
using GrimArchive.Wave;
using UnityEngine;

// 이번에 새로 성공 처리한 임무 한 건.
public sealed class MissionSuccess
{
	public MissionTicket Ticket;
	public MissionTrack Track;
	public int NewStage;                                                                    // 이 성공 뒤의 해당 종류 성공 건수
	public Dictionary<string, float> BonusUnderstanding = new Dictionary<string, float>(); // 소탕: 종별 추가 이해도
	public ExploreRewardDef Reward;                                                         // 탐색: 이번 단계의 보상(없으면 null)
}

// 실물 하나를 던전 밖으로 가져나간 결과.
public sealed class ExportResult
{
	public bool Accepted;             // 같은 실물의 두 번째 반출이면 false
	public MissionSuccess Success;    // 이 반출로 회수 임무가 성공했으면
	public string Species;
	public float SpeciesUnderstanding;
	public string FacilityKey;
	public float FacilityUnderstanding;
}

// 인류 전체의 임무 기록 — 종류별 달성 단계, 반영한 임무, 누적 반출량, 시설 이해도. 순수 계산(세션·유닛을 모른다).
public sealed class MissionLedger
{
	readonly int[] _stages = new int[3];
	readonly HashSet<string> _succeeded = new HashSet<string>();
	readonly Dictionary<string, MissionRecord> _reported = new Dictionary<string, MissionRecord>();
	readonly Dictionary<string, int> _exportCountByMission = new Dictionary<string, int>();
	readonly HashSet<string> _exportedItems = new HashSet<string>();
	readonly Dictionary<string, int> _corpsePortionsOut = new Dictionary<string, int>();
	readonly Dictionary<string, float> _corpseReflected = new Dictionary<string, float>();
	readonly Dictionary<string, float> _facilityUnderstanding = new Dictionary<string, float>();
	readonly HashSet<string> _defenseKeys = new HashSet<string>();

	public int Stage(MissionTrack track) => _stages[(int)track];
	public int[] StageSnapshot() => (int[])_stages.Clone();
	public bool HasSucceeded(string missionId) => _succeeded.Contains(missionId);

	// 시설 회수물 개수 + 몬스터 시체 몫 수(5-2항). 인류 시체는 세지 않는다.
	public int CumulativeExports { get; private set; }

	public float FacilityUnderstandingCap => MissionRules.Data.facilityCapBase + MissionRules.Data.facilityCapPerExplore * Stage(MissionTrack.Explore);
	public float FacilityUnderstanding(string facilityKey) => facilityKey != null && _facilityUnderstanding.TryGetValue(facilityKey, out float v) ? v : 0f;

	// 방어 건물을 뺀 시설 이해도 합 — 총량 한도의 대상.
	public float NonCombatFacilityUnderstandingTotal()
	{
		float sum = 0f;
		foreach (var kv in _facilityUnderstanding) if (!_defenseKeys.Contains(kv.Key)) sum += kv.Value;
		return sum;
	}

	// 지금까지 얻은 탐색 보상의 누적치 — 다음 출정 대원에게 준다.
	public float ExploreBonus(ExploreRewardKind kind)
	{
		var rewards = MissionRules.Data.exploreRewards;
		float sum = 0f;
		for (int i = 0; i < Stage(MissionTrack.Explore) && i < rewards.Length; i++)
			if (rewards[i] != null && rewards[i].Is(kind)) sum += rewards[i].value;
		return sum;
	}

	public bool IsUpperUnitUnlocked(UpperUnitDef def)
		=> def != null && CumulativeExports >= (def.requiredExports > 0 ? def.requiredExports : MissionRules.Data.firstUpperUnitExports);

	// 생환 보고 접수 — 탐색·소탕은 보고된 사건을 임무별로 합쳐, 목표를 처음 넘긴 임무만 성공으로 돌려준다. 같은 보고를 다시 접수해도 아무 일도 없다.
	public List<MissionSuccess> Report(MissionRecordBook book)
	{
		var result = new List<MissionSuccess>();
		if (book == null) return result;
		var records = new List<MissionRecord>(book.Records);
		records.Sort((a, b) => string.CompareOrdinal(a.Ticket.Id, b.Ticket.Id));
		foreach (var record in records)
		{
			var ticket = record.Ticket;
			if (!_reported.TryGetValue(ticket.Id, out var merged)) _reported[ticket.Id] = merged = new MissionRecord(ticket);
			merged.MergeFrom(record);
			if (_succeeded.Contains(ticket.Id) || ticket.Target <= 0) continue;
			if (IsTargetReported(ticket, merged)) result.Add(Succeed(ticket, merged));
		}
		return result;
	}

	// 탐색은 보고된 타일 수, 소탕은 보고된 처치 수량(특정 소탕은 종별 환산)이 목표 이상인가. 회수는 보고가 아니라 반출로만 판정한다.
	static bool IsTargetReported(MissionTicket ticket, MissionRecord merged)
		=> ticket.Kind == MissionKind.Explore ? merged.Tiles.Count >= ticket.Target
			: ticket.IsSweep && merged.KillTotal() >= ticket.Target;

	// 실물 반출 — carrierTicket은 이 실물을 들고 나간 대원의 파티 임무다(주운 파티가 아니라 가져나간 파티의 수량).
	public ExportResult Export(CarriedItem item, MissionTicket carrierTicket)
	{
		var result = new ExportResult();
		if (item == null || string.IsNullOrEmpty(item.Id) || !_exportedItems.Add(item.Id)) return result;
		result.Accepted = true;
		result.Success = CountForCarrierMission(carrierTicket);

		if (item.Kind == CarriedKind.FacilityLoot)
		{
			CumulativeExports++;
			result.FacilityKey = item.SourceKey;
			result.FacilityUnderstanding = AddFacilityUnderstanding(item.SourceKey, item.FromDefenseFacility);
		}
		else if (item.Kind == CarriedKind.MonsterCorpse)
		{
			CumulativeExports++;
			result.Species = item.SourceKey;
			result.SpeciesUnderstanding = AddCorpseUnderstanding(item);
		}
		return result;
	}

	// 반출 한 건을 가져나간 파티의 회수 임무 수량에 더한다. 이 반출로 목표를 처음 채웠으면 그 성공을 돌려준다.
	MissionSuccess CountForCarrierMission(MissionTicket carrierTicket)
	{
		if (carrierTicket == null || carrierTicket.Kind != MissionKind.Recover) return null;
		int count = ExportCountOf(carrierTicket.Id) + 1;
		_exportCountByMission[carrierTicket.Id] = count;
		bool reached = carrierTicket.Target > 0 && count >= carrierTicket.Target && !_succeeded.Contains(carrierTicket.Id);
		return reached ? Succeed(carrierTicket, null) : null;
	}

	// 몬스터 시체 한 몫의 반출 — 한 시체 기준 일부 반출 누적 0.5, 전량 1이고, 이번에 새로 늘어난 차액만 돌려준다.
	float AddCorpseUnderstanding(CarriedItem item)
	{
		string corpse = item.CorpseId ?? item.Id;
		int outCount = (_corpsePortionsOut.TryGetValue(corpse, out int n) ? n : 0) + 1;
		_corpsePortionsOut[corpse] = outCount;
		float target = MissionRules.CorpseUnderstanding(outCount, item.PortionCount);
		float before = _corpseReflected.TryGetValue(corpse, out float v) ? v : 0f;
		_corpseReflected[corpse] = target;
		return Mathf.Max(0f, target - before);
	}

	public int ExportCountOf(string missionId) => _exportCountByMission.TryGetValue(missionId ?? string.Empty, out int n) ? n : 0;

	// 한도를 넘는 몫은 버린다(넘칠 때 다른 시설을 깎는 규칙은 가중치 문서 소관 — 단순 기본값).
	float AddFacilityUnderstanding(string key, bool defense)
	{
		if (string.IsNullOrEmpty(key)) return 0f;
		var d = MissionRules.Data;
		float amount = defense ? d.defenseExportUnderstanding : d.facilityExportUnderstanding;
		if (defense) _defenseKeys.Add(key);
		else amount = Mathf.Min(amount, Mathf.Max(0f, FacilityUnderstandingCap - NonCombatFacilityUnderstandingTotal()));
		float before = FacilityUnderstanding(key);
		float after = Mathf.Min(100f, before + amount);
		_facilityUnderstanding[key] = after;
		return after - before;
	}

	MissionSuccess Succeed(MissionTicket ticket, MissionRecord merged)
	{
		_succeeded.Add(ticket.Id);
		MissionRules.TryGetTrack(ticket.Kind, out MissionTrack track);
		var success = new MissionSuccess { Ticket = ticket, Track = track };
		if (track == MissionTrack.Explore)
		{
			var rewards = MissionRules.Data.exploreRewards;
			int index = _stages[(int)track]; // 보상은 인류의 몇 번째 성공인가로 정한다
			if (index < rewards.Length) success.Reward = rewards[index];
		}
		else if (track == MissionTrack.MopUp && merged != null)
		{
			success.BonusUnderstanding = MissionRules.SplitBonus(ticket.TargetSpecies, merged.Kills.Values, ticket.Target, MissionRules.BonusUnderstanding(ticket.Stage));
		}
		success.NewStage = ++_stages[(int)track];
		return success;
	}
}
