using System;
using System.Collections.Generic;
using GrimArchive.Wave;
using UnityEngine;

// 파티 임무 – 달성 결과(설계명세서 v0.1, 2026-12-10)의 수치와 순수 계산. 값은 party_composition.json의 "missionResults"가 덮어쓴다.

// 달성 단계를 따로 세는 종류 — 일반 소탕과 특정 소탕은 같은 단계를 쓴다(4장).
public enum MissionTrack { Explore = 0, MopUp = 1, Recover = 2 }

// 문서의 세 번째 보상 "기록된 길의 비전투 이동 속도"는 기준(어느 길인지)·수치가 미정이라 아직 없다.
public enum ExploreRewardKind { Vision, Propagation }

[Serializable]
public sealed class ExploreRewardDef
{
	public string kind;  // ExploreRewardKind 이름
	public float value;  // 타일 수

	public bool Is(ExploreRewardKind k) => string.Equals(kind, k.ToString(), StringComparison.OrdinalIgnoreCase);
}

// 상위 병종 짝(5-2항) — 짝·비율이 미정이라 표가 비어 있다. 지금은 누적 반출량과 자격만 기록하고 편성에는 반영하지 않는다(사용자 확정 2026-12-11).
[Serializable]
public sealed class UpperUnitDef
{
	public string baseUnit;
	public string upperUnit;
	public int requiredExports; // 0이면 firstUpperUnitExports
}

[Serializable]
public sealed class MissionRulesData
{
	// 첫 세 단계 목표(3-2·4-표1·5-1). 네 번째 단계부터는 미정이라 마지막 값을 유지한다.
	public int[] exploreTargets;
	public int[] mopUpTargets;
	public int[] specificTargets;
	public int[] recoverTargets;
	public float offTargetKillCount;          // 특정 소탕에서 비지정종 1마리의 수량
	public float[] mopUpBonusUnderstanding;   // 발급 단계별 추가 이해도(2단계부터 미정 — 마지막 값 유지)
	public ExploreRewardDef[] exploreRewards; // n번째 성공의 보상(1단계만 확정, 표 밖 단계는 보상 없음)
	public float facilityCapBase;             // 비전투 시설 이해도 총량 한도
	public float facilityCapPerExplore;
	public float facilityExportUnderstanding; // 생산·자원·연구 시설 회수물 1개 반출
	public float defenseExportUnderstanding;
	public float corpsePartialUnderstanding;  // 몬스터 시체 일부 반출 누적
	public float corpseFullUnderstanding;     // 전량 반출 누적
	public int firstUpperUnitExports;
	public UpperUnitDef[] upperUnits;
}

public static class MissionRules
{
	public static MissionRulesData Data => PartyCompositionTable.MissionResults;

	// 빠진 값은 문서의 시험값으로 채운다.
	public static MissionRulesData Normalize(MissionRulesData d)
	{
		d ??= new MissionRulesData();
		if (d.exploreTargets == null || d.exploreTargets.Length == 0) d.exploreTargets = new[] { 60, 70, 80 };
		if (d.mopUpTargets == null || d.mopUpTargets.Length == 0) d.mopUpTargets = new[] { 5, 6, 7 };
		if (d.specificTargets == null || d.specificTargets.Length == 0) d.specificTargets = new[] { 3, 4, 5 };
		if (d.recoverTargets == null || d.recoverTargets.Length == 0) d.recoverTargets = new[] { 5, 6, 7 };
		if (d.offTargetKillCount <= 0f) d.offTargetKillCount = 0.5f;
		if (d.mopUpBonusUnderstanding == null || d.mopUpBonusUnderstanding.Length == 0) d.mopUpBonusUnderstanding = new[] { 5f };
		if (d.exploreRewards == null || d.exploreRewards.Length == 0) d.exploreRewards = new[] { new ExploreRewardDef { kind = nameof(ExploreRewardKind.Vision), value = 1f } };
		if (d.facilityCapBase <= 0f) d.facilityCapBase = 240f;
		if (d.facilityCapPerExplore <= 0f) d.facilityCapPerExplore = 10f;
		if (d.facilityExportUnderstanding <= 0f) d.facilityExportUnderstanding = 10f;
		if (d.defenseExportUnderstanding <= 0f) d.defenseExportUnderstanding = 1f;
		if (d.corpsePartialUnderstanding <= 0f) d.corpsePartialUnderstanding = 0.5f;
		if (d.corpseFullUnderstanding <= 0f) d.corpseFullUnderstanding = 1f;
		if (d.firstUpperUnitExports <= 0) d.firstUpperUnitExports = 10;
		d.upperUnits ??= new UpperUnitDef[0];
		return d;
	}

	public static bool TryGetTrack(MissionKind kind, out MissionTrack track)
	{
		switch (kind)
		{
			case MissionKind.Explore: track = MissionTrack.Explore; return true;
			case MissionKind.MopUpFixed:
			case MissionKind.MopUpSpecific: track = MissionTrack.MopUp; return true;
			case MissionKind.Recover: track = MissionTrack.Recover; return true;
			default: track = default; return false;
		}
	}

	static T AtStage<T>(T[] table, int stage) => table[Mathf.Clamp(stage, 0, table.Length - 1)];

	// stage는 0이 첫 단계. 일반 임무가 아니면 0.
	public static int TargetFor(MissionKind kind, int stage)
	{
		var d = Data;
		switch (kind)
		{
			case MissionKind.Explore: return AtStage(d.exploreTargets, stage);
			case MissionKind.MopUpFixed: return AtStage(d.mopUpTargets, stage);
			case MissionKind.MopUpSpecific: return AtStage(d.specificTargets, stage);
			case MissionKind.Recover: return AtStage(d.recoverTargets, stage);
			default: return 0;
		}
	}

	// 처치 1건이 소탕 목표에 기여하는 수량 — 지정종이 없으면 모두 1.
	public static float KillCount(string targetSpecies, string killedSpecies)
		=> string.IsNullOrEmpty(targetSpecies) || targetSpecies == killedSpecies ? 1f : Data.offTargetKillCount;

	public static float BonusUnderstanding(int stage) => AtStage(Data.mopUpBonusUnderstanding, stage);

	// 소탕 성공의 추가 이해도 배분(4-표1) — 특정 소탕은 지정종에 전부, 일반 소탕은 목표를 채울 때까지의 종별 처치 수에 비례한다.
	public static Dictionary<string, float> SplitBonus(string targetSpecies, IEnumerable<KillFact> kills, int target, float bonus)
	{
		var result = new Dictionary<string, float>();
		if (bonus <= 0f) return result;
		if (!string.IsNullOrEmpty(targetSpecies)) { result[targetSpecies] = bonus; return result; }

		var ordered = new List<KillFact>(kills);
		ordered.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.VictimId, b.VictimId));
		var counts = new Dictionary<string, float>();
		float sum = 0f;
		foreach (var k in ordered)
		{
			if (sum >= target) break; // 목표를 채운 뒤의 처치는 기본 보고에만 반영한다
			if (string.IsNullOrEmpty(k.Species)) continue;
			counts[k.Species] = counts.TryGetValue(k.Species, out float n) ? n + 1f : 1f;
			sum += 1f;
		}
		if (sum <= 0f) return result;
		foreach (var kv in counts) result[kv.Key] = bonus * kv.Value / sum;
		return result;
	}

	// 시체 한 구에서 지금까지 반출한 몫이 주는 누적 이해도(5-표1).
	public static float CorpseUnderstanding(int exportedPortions, int totalPortions)
	{
		if (exportedPortions <= 0) return 0f;
		return exportedPortions >= Mathf.Max(1, totalPortions) ? Data.corpseFullUnderstanding : Data.corpsePartialUnderstanding;
	}
}
