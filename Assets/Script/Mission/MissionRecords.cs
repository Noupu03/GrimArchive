using System.Collections.Generic;
using GrimArchive.Wave;
using UnityEngine;

// 발급한 임무 한 건 — 파티가 다르면 같은 종류·단계여도 별도 임무다. 보고에는 원래 소속과 발급값이 그대로 실린다.
public sealed class MissionTicket
{
	public string Id;
	public MissionKind Kind;
	public int Stage;            // 발급 단계(0 = 첫 단계)
	public int Target;
	public string TargetSpecies; // 특정 소탕만
	public string PartyName;
	public bool FixedTarget;     // 편성표가 수량을 직접 정했다 — 출정 때 단계 표로 다시 정하지 않는다

	public bool IsSweep => Kind == MissionKind.MopUpFixed || Kind == MissionKind.MopUpSpecific;
}

public readonly struct KillFact
{
	public readonly string VictimId;
	public readonly string Species;
	public readonly int Order; // 처치가 일어난 순서 — 추가 이해도를 "목표 달성까지의 처치"로 나눌 때 쓴다

	public KillFact(string victimId, string species, int order) { VictimId = victimId; Species = species; Order = order; }
}

// 한 임무에 대해 어떤 대원이 아는 사건 — 직접 확인했거나 실제로 전달받은 것만 담긴다.
public sealed class MissionRecord
{
	public readonly MissionTicket Ticket;
	public readonly HashSet<Vector3Int> Tiles = new HashSet<Vector3Int>();
	public readonly Dictionary<string, KillFact> Kills = new Dictionary<string, KillFact>();

	public MissionRecord(MissionTicket ticket) { Ticket = ticket; }

	// 서로 다른 타일·처치만 합친다. 늘어난 것이 있으면 true.
	public bool MergeFrom(MissionRecord other)
	{
		bool changed = false;
		foreach (var t in other.Tiles) changed |= Tiles.Add(t);
		foreach (var kv in other.Kills)
		{
			if (Kills.ContainsKey(kv.Key)) continue;
			Kills[kv.Key] = kv.Value;
			changed = true;
		}
		return changed;
	}

	public float KillTotal()
	{
		float sum = 0f;
		foreach (var k in Kills.Values) sum += MissionRules.KillCount(Ticket.TargetSpecies, k.Species);
		return sum;
	}
}

// 대원 한 명이 들고 있는 임무 기록. 다른 파티의 기록도 원래 소속을 유지한 채 함께 담긴다.
public sealed class MissionRecordBook
{
	readonly Dictionary<string, MissionRecord> _records = new Dictionary<string, MissionRecord>();

	public int Revision { get; private set; } // 내용이 늘 때마다 오른다 — 재전파를 건너뛸지 판단
	public bool IsEmpty => _records.Count == 0;
	public IEnumerable<MissionRecord> Records => _records.Values;

	public bool TryGet(string missionId, out MissionRecord record) => _records.TryGetValue(missionId, out record);

	MissionRecord Of(MissionTicket ticket)
	{
		if (!_records.TryGetValue(ticket.Id, out var r)) _records[ticket.Id] = r = new MissionRecord(ticket);
		return r;
	}

	public void NoteTile(MissionTicket ticket, Vector3Int tile)
	{
		if (ticket == null) return;
		if (Of(ticket).Tiles.Add(tile)) Revision++;
	}

	public void NoteKill(MissionTicket ticket, KillFact kill)
	{
		if (ticket == null || string.IsNullOrEmpty(kill.VictimId)) return;
		var r = Of(ticket);
		if (r.Kills.ContainsKey(kill.VictimId)) return;
		r.Kills[kill.VictimId] = kill;
		Revision++;
	}

	public bool MergeFrom(MissionRecordBook other)
	{
		if (other == null || other == this) return false;
		bool changed = false;
		foreach (var r in other._records.Values) changed |= Of(r.Ticket).MergeFrom(r);
		if (changed) Revision++;
		return changed;
	}

	public void Clear()
	{
		if (_records.Count == 0) return;
		_records.Clear();
		Revision++;
	}
}
