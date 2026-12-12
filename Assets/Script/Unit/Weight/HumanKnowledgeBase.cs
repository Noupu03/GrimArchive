using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Haare.Util.Logger;

// "인류 전역 기록"의 실체 — 종별/개별 누적 가중치, 전멸 위험도, 이해도 총량 한도/감소, 정보 오차를
// 관리한다. 타일·오브젝트·방 위험도/흥미도(15~21장)는 PersonalMapKnowledge로 개인유닛화돼 여기 없다.
// 순수 C#(VContainer Register<T>().AsSelf()).
public class HumanKnowledgeBase
{
	private readonly Dictionary<string, SpeciesWeightState> _species = new();
	private readonly Dictionary<string, IndividualWeightState> _individuals = new();
	private readonly List<IncidentEntry> _pendingIncidents = new();
	private readonly System.Random _rng = new();

	public int CurrentWave { get; private set; } = 0;

	// ─────────────────────────── 종/개체 조회 ───────────────────────────
	private SpeciesWeightState GetOrCreateSpecies(string speciesKey)
	{
		if (!_species.TryGetValue(speciesKey, out var s))
		{
			s = new SpeciesWeightState(speciesKey);
			_species[speciesKey] = s;
		}
		return s;
	}

	private IndividualWeightState GetOrCreateIndividual(string unitId)
	{
		if (!_individuals.TryGetValue(unitId, out var s))
		{
			s = new IndividualWeightState(unitId);
			_individuals[unitId] = s;
		}
		return s;
	}

	// ─────────────────────────── 4장/10-1장. 이벤트 기록 (개인 즉시 반영 + 전역 반영 큐잉) ───────────────────────────
	// observer: 사건을 겪은/목격한 인류 유닛(개인 판단 즉시 갱신). target: 이해도/위험도 대상(주로 몬스터).
	// incidentId: 여러 유닛이 같은 사건을 공유할 때 묶는 키 — 호출부가 사건 1건당 하나 발급해 전달한다.
	public void RecordEvent(EventId id, Unit observer, Unit target, InfoType infoType, string incidentId)
		=> RecordEventByKey(id, observer, ResolveTargetKey(target), target.isSpecialUnit, infoType, incidentId,
			target.isSpecialUnit ? target.unitType.typeName : null);

	// target이 이미 Destroy됐거나 Unity 네이티브 프로퍼티에 안전히 접근 못 할 때를 위한 경로 — 호출부가
	// 살아있을 때 미리 스냅샷한 종/개체 키를 직접 넘긴다. RecordEvent는 이 메서드의 얇은 래퍼다.
	// speciesKeyOfIndividual: 개별 대상(특수 유닛)의 종 키.
	public void RecordEventByKey(EventId id, Unit observer, string targetKey, bool isIndividualTarget, InfoType infoType, string incidentId,
		string speciesKeyOfIndividual = null)
	{
		if (!WeightEventTable.TryGet(id, out var delta))
		{
			LogHelper.Warning(LogHelper.GAME, $"[HumanKnowledgeBase] {id}는 이벤트 표에 없음 (3-2 흥미도 이벤트이거나 13장 동적 이벤트 — 전용 메서드를 쓸 것).");
			return;
		}

		MentalErrorState mentalState = GetMentalState(observer);

		if (delta.Understanding != 0f)
		{
			RecordEventForWeight(id, observer, targetKey, isIndividualTarget, WeightType.Understanding, delta.Understanding, infoType, mentalState, incidentId);
			// 7-1장: 특수 유닛 이해도 = 종별(최대 50) + 개별(최대 50)이므로 종별에도 함께 쌓는다. 위험도는 두 누적을 그대로 더하는 식이라 개별에만 쌓는다.
			if (isIndividualTarget && !string.IsNullOrEmpty(speciesKeyOfIndividual))
				RecordEventForWeight(id, observer, speciesKeyOfIndividual, false, WeightType.Understanding, delta.Understanding, infoType, mentalState, incidentId);
		}
		if (delta.Danger != 0f)
			RecordEventForWeight(id, observer, targetKey, isIndividualTarget, WeightType.Danger, delta.Danger, infoType, mentalState, incidentId);
	}

	// 일반 유닛은 종별 누적(4-3장/7장), 특수 유닛은 개별 누적(7-1장, 이해도는 종별도 함께)을 쓰므로 키도 갈라야 한다 —
	// target.name은 스폰마다 유일한 인스턴스명이라 종별 키로 쓰면 unitType.typeName 조회와 어긋난다.
	private static string ResolveTargetKey(Unit target) => target.isSpecialUnit ? target.name : target.unitType.typeName;

	private void RecordEventForWeight(EventId id, Unit observer, string targetId, bool isIndividualTarget, WeightType type,
		float changeValue, InfoType infoType, MentalErrorState mentalState, string incidentId)
	{
		// 개인 즉시 반영 (4장)
		string key = PersonalWeightRecord.MakeKey(targetId, type);
		if (!observer.personalWeights.TryGetValue(key, out var record))
		{
			record = new PersonalWeightRecord(targetId, type);
			observer.personalWeights[key] = record;
		}
		record.StoredValue = WeightMath.ApplyPersonalChange(record.StoredValue, changeValue, type);
		record.LastInfoType = infoType;
		record.MentalStateAtRecord = mentalState;
		// 23장: 실제값이나 정보 상태가 바뀐 지금 이 순간에만 오차를 다시 굴려 고정한다(조회 시점에
		// 매번 새로 굴리면 "값이 안 바뀐다"는 요구를 어기게 된다).
		record.PerceivedValue = ApplyInfoValueNoise(record.AppliedValue, infoType, mentalState);

		// 전역 반영 큐잉 (6장/10-2장 — 웨이브 종료 후 생존자 정보만 반영)
		_pendingIncidents.Add(new IncidentEntry(incidentId, id, targetId, type, infoType, changeValue, mentalState, observer.name, isIndividualTarget));
	}

	// 정신력 상태 → MentalErrorState 매핑. 문서가 임계값을 전투 연산 문서로 위임해 정신력 비율
	// ((원수치+100)/2)로 임의 기준을 잡았다(25% 미만=공황, 50% 미만=공포). 후퇴도주 문서의 공황(원수치 −70 미만 = 비율 15% 미만)과는 경계가 다르다.
	// 이 상태는 더 이상 판단용 수치에 랜덤 오차를 더하지 않는다(WeightMath.InfoError — 후퇴도주 3-2·8-2장). 전역 반영 때 공황 기록을 섞는 가중치 25장(ResolvePanicBlend)에만 쓰인다.
	public static MentalErrorState GetMentalState(Unit u)
	{
		if (u == null || u.BaseStat.maxMental <= 0f) return MentalErrorState.Normal;
		float ratio = MentalMath.ToRatioPercent(u.BaseStat.mental) / 100f;
		if (ratio < 0.25f) return MentalErrorState.Panic;
		if (ratio < 0.5f) return MentalErrorState.Fear;
		return MentalErrorState.Normal;
	}

	// ─────────────────────────── 5장. 신규 진입 유닛 정보 ───────────────────────────
	// 개인 기억이 없는 신규 유닛 스폰 시 알려진 모든 종/개체의 최신 전역값을 개인 초기값으로 복사한다. party는 23장 '정보 오차는 파티 입장 시 한 번만 산출, 같은 파티 전원 공유'를 위한 공유 캐시 키다.
	public void InitializeNewUnitPersonalInfo(Unit unit, Party party)
	{
		foreach (var kv in _species)
		{
			SetPersonalInitial(unit, party, kv.Key, WeightType.Understanding, kv.Value.UnderstandingStored);
			SetPersonalInitial(unit, party, kv.Key, WeightType.Danger, kv.Value.DangerAccumulatedStored);
			SeedSkillDamageEstimates(unit, party, kv.Key);
		}
		foreach (var kv in _individuals)
		{
			SetPersonalInitial(unit, party, kv.Key, WeightType.Understanding, kv.Value.UnderstandingStored);
			SetPersonalInitial(unit, party, kv.Key, WeightType.Danger, kv.Value.DangerAccumulatedStored);
		}
	}

	// 02번 문서 9번 항목: 이 종의 공격 스킬마다 "기본 스탯 × 배율" 근사치를 예상 피해량으로 시딩한다.
	// 비공격형(치유/보호막/버프) 스킬은 대상이 아니다. 개인 기억이 이미 있으면 덮어쓰지 않는다(5-2장).
	private static readonly HashSet<string> _nonDamageSkillArchetypes = new HashSet<string> { "Heal", "Shield", "PartyBuff" };
	private static readonly HashSet<string> _magicalSkillArchetypes = new HashSet<string> { "GroundAoE", "Curse" };

	private void SeedSkillDamageEstimates(Unit unit, Party party, string speciesKey)
	{
		if (unit.Generate == null || !unit.Generate.TryGetBaseCombatStats(speciesKey, out float baseP, out float baseM)) return;

		var skillDataList = unit.Generate.GetSkillDataList(speciesKey);
		foreach (var sd in skillDataList)
		{
			if (sd == null || string.IsNullOrEmpty(sd.skillName) || _nonDamageSkillArchetypes.Contains(sd.skillArchetype)) continue;

			string key = PersonalSkillDamageRecord.MakeKey(speciesKey, sd.skillName);
			if (unit.personalSkillDamage.ContainsKey(key)) continue;

			float baseAtk = _magicalSkillArchetypes.Contains(sd.skillArchetype) ? baseM : baseP;
			float multiplier = sd.damageMultiplier > 0f ? sd.damageMultiplier : 1f;

			var record = new PersonalSkillDamageRecord(speciesKey, sd.skillName)
			{
				StoredValue = baseAtk * multiplier,
				LastInfoType = InfoType.Indirect, // 전역지식 상속 = 23장 "간접 파악"
				MentalStateAtRecord = GetMentalState(unit),
			};
			record.PerceivedValue = ApplyInfoValueNoiseForParty(party, key, record.AppliedValue, record.LastInfoType, record.MentalStateAtRecord);
			unit.personalSkillDamage[key] = record;
		}
	}

	private void SetPersonalInitial(Unit unit, Party party, string targetId, WeightType type, float value)
	{
		string key = PersonalWeightRecord.MakeKey(targetId, type);
		if (unit.personalWeights.ContainsKey(key)) return; // 이미 개인 기억이 있으면 덮어쓰지 않음(5-2장)
		var record = new PersonalWeightRecord(targetId, type)
		{
			StoredValue = value,
			// 전역 지식을 직접 경험 없이 물려받는 것 자체가 23장 "간접 파악"에 해당.
			LastInfoType = InfoType.Indirect,
			MentalStateAtRecord = GetMentalState(unit),
		};
		record.PerceivedValue = ApplyInfoValueNoiseForParty(party, key, record.AppliedValue, record.LastInfoType, record.MentalStateAtRecord);
		unit.personalWeights[key] = record;
	}

	// ─────────────────────────── 6장/8장/10-2장. 웨이브 종료 — 생존자 전역 반영 ───────────────────────────
	// 웨이브 종료 — 아직 던전 안에 있는 생존자의 기록을 반영하고(웨이브 종료 시점에 이미 밖으로 나간 인원은 이탈 때 DeliverRecords로 전달했다), 아직 전달되지 않은 나머지 기록(사망자·전달 못 한 인원)은 버린 뒤 웨이브 번호를 올린다.
	public void OnWaveEnd(List<Unit> survivors)
	{
		// 던전에서 0층으로 돌아왔지만 아직 바깥으로 퇴장하지 않은 대원은 여기서 반영하지 않는다 — 보고는 0층 바깥 퇴장 때 접수된다(지도 설계명세서 v0.1 5장, OutsideExitSystem).
		var survivorNames = new HashSet<string>(survivors.Where(u => u != null && !OutsideExitSystem.IsExitPending(u.name)).Select(u => u.name));
		ReflectDelivered(_pendingIncidents.Where(e => survivorNames.Contains(e.ObserverUnitName)).ToList());

		// 아직 퇴장하지 않은 대원의 대기 사건은 남기고(퇴장 때 접수), 사망자·전달 못 한 인원의 기록만 버린다.
		_pendingIncidents.RemoveAll(e => !OutsideExitSystem.IsExitPending(e.ObserverUnitName));
		CurrentWave++;
		PruneDeliveredLedger();
		TickWipeoutTraces();
	}

	// 마감 뒤에 들어오는 늦은 보고는 "이미 반영한 값과의 차액만" 반영해야 하므로(지도 명세 5-표1·6-1) 전달 장부를 웨이브마다 비우지 않고 일정 웨이브 동안 보존한다.
	// 보존 웨이브 수는 문서에 없어 내부 판단(자리표시자)이다 — 지나면 그 사건의 늦은 보고는 새 사건으로 취급된다.
	public const int LateReportRetentionWaves = 3;
	private readonly Dictionary<(string incidentId, string targetId, WeightType weightType), int> _deliveredFirstWave = new();

	private void PruneDeliveredLedger()
	{
		List<(string, string, WeightType)> expired = null;
		foreach (var kv in _deliveredFirstWave)
			if (CurrentWave - kv.Value >= LateReportRetentionWaves) (expired ??= new List<(string, string, WeightType)>()).Add(kv.Key);
		if (expired == null) return;
		foreach (var key in expired)
		{
			_deliveredFirstWave.Remove(key);
			_deliveredByKey.Remove(key);
			_deliveredAmount.Remove(key);
		}
	}

	// ─────────────────────────── 후퇴도주 10장. 생환자의 기록 전달 ───────────────────────────
	// 던전 안에서 목표를 달성했다는 사실만으로는 기록이 반영되지 않는다 — 기록을 가진 생존자가 던전 밖으로 나가 전달한 기록만 중복 제거 후 전역 기록에 반영한다. 미전달 기록의 생존 보유자가 모두 사라지면(전멸·웨이브 종료) 그 기록은 반영되지 않는다. 같은 사건을 여러 생존자가 각자 시점에 나가며 전달해도 사건 단위 중복 제거가 유지되도록, 전달된 기록을 사건별로 누적해 합산량의 증가분만 반영한다.
	private readonly Dictionary<(string incidentId, string targetId, WeightType weightType), List<IncidentEntry>> _deliveredByKey = new();
	private readonly Dictionary<(string incidentId, string targetId, WeightType weightType), float> _deliveredAmount = new();

	public void DeliverRecords(Unit observer)
	{
		if (observer == null) return;
		var mine = _pendingIncidents.Where(e => e.ObserverUnitName == observer.name).ToList();
		if (mine.Count == 0) return;
		_pendingIncidents.RemoveAll(e => e.ObserverUnitName == observer.name);
		ReflectDelivered(mine);
	}

	private void ReflectDelivered(List<IncidentEntry> delivered)
	{
		foreach (var group in delivered.GroupBy(e => (e.IncidentId, e.TargetId, e.WeightType)))
		{
			if (!_deliveredByKey.TryGetValue(group.Key, out var all))
			{
				all = new List<IncidentEntry>();
				_deliveredByKey[group.Key] = all;
				_deliveredFirstWave[group.Key] = CurrentWave;
			}
			all.AddRange(group);

			float amount = WeightMath.ComputeGlobalReflectionAmount(all);
			float previous = _deliveredAmount.TryGetValue(group.Key, out float p) ? p : 0f;
			float delta = amount - previous;
			// 이미 반영한 값과의 차액을 그대로 반영한다 — 반대 순서로 늦게 도착해 평균이 낮아지면 감소분도 반영한다(지도 명세 6-표1: 직접 목격 +3만 먼저 반영했다면 간접 +1.5 접수 때 최종 2.4에 맞춰 −0.6).
			// 같은 보고를 다시 접수해도 합산량이 같아 차액은 0이다.
			if (Mathf.Abs(delta) < 1e-6f) continue;

			string targetId = group.Key.TargetId;
			// 기록 당시 target.isSpecialUnit을 그대로 들고 온다 — _individuals.ContainsKey 추측은 호출 순서에 따라 틀릴 수 있다.
			bool isIndividual = group.First().IsIndividualTarget;

			if (group.Key.WeightType == WeightType.Understanding)
				ApplyUnderstandingGlobal(targetId, isIndividual, delta);
			else if (group.Key.WeightType == WeightType.Danger)
				ApplyDangerGlobal(targetId, isIndividual, delta, isCorrection: previous != 0f);
			_deliveredAmount[group.Key] = amount;
		}
	}

	// 사건 기록이 아니라 이미 외부에 도착한 결과로 종별 이해도를 더한다(임무 성공의 추가 이해도·시체 반출).
	public void AddUnderstanding(string speciesKey, float amount)
	{
		if (!string.IsNullOrEmpty(speciesKey) && amount > 0f) ApplyUnderstandingGlobal(speciesKey, false, amount);
	}

	// ─────────────────────────── 7장/7-1장/8장. 이해도 전역 반영 (총량 한도 포함) ───────────────────────────
	private void ApplyUnderstandingGlobal(string targetId, bool isIndividual, float delta)
	{
		float currentTotal = ComputeUnderstandingTotal();

		// 감소 대상 후보: 2웨이브 이상 미갱신 것 중 "가장 오래된 것" 하나로 단순화(원래는 미갱신/최대치 도달 2순위 규칙).
		var staleCandidate = FindStaleUnderstandingTarget();

		var overflow = staleCandidate != null
			? WeightMath.ComputePoolDecrease(currentTotal, delta, WeightMath.ValidationUnderstandingPoolCap, staleCandidate.Value.currentValue)
			: default;

		if (staleCandidate != null && overflow.ActualDecrease > 0f)
		{
			ApplyRawUnderstanding(staleCandidate.Value.key, staleCandidate.Value.isIndividual, -overflow.ActualDecrease, touchWave: false);
		}

		ApplyRawUnderstanding(targetId, isIndividual, delta, touchWave: true);
	}

	private void ApplyRawUnderstanding(string key, bool isIndividual, float delta, bool touchWave)
	{
		if (isIndividual)
		{
			var ind = GetOrCreateIndividual(key);
			ind.UnderstandingStored = WeightMath.Clamp(ind.UnderstandingStored + delta, WeightType.Understanding);
			if (touchWave) ind.LastUnderstandingUpdateWave = CurrentWave;
		}
		else
		{
			var sp = GetOrCreateSpecies(key);
			sp.UnderstandingStored = WeightMath.Clamp(sp.UnderstandingStored + delta, WeightType.Understanding);
			if (touchWave) sp.LastUnderstandingUpdateWave = CurrentWave;
		}
	}

	private float ComputeUnderstandingTotal()
		=> _species.Values.Sum(s => s.UnderstandingStored) + _individuals.Values.Sum(i => i.UnderstandingStored);

	private (string key, bool isIndividual, float currentValue)? FindStaleUnderstandingTarget()
	{
		(string key, bool isIndividual, float currentValue, int lastWave)? best = null;
		foreach (var kv in _species)
		{
			if (CurrentWave - kv.Value.LastUnderstandingUpdateWave < WeightMath.UnderstandingDecayStaleWaves) continue;
			if (best == null || kv.Value.LastUnderstandingUpdateWave < best.Value.lastWave)
				best = (kv.Key, false, kv.Value.UnderstandingStored, kv.Value.LastUnderstandingUpdateWave);
		}
		foreach (var kv in _individuals)
		{
			if (CurrentWave - kv.Value.LastUnderstandingUpdateWave < WeightMath.UnderstandingDecayStaleWaves) continue;
			if (best == null || kv.Value.LastUnderstandingUpdateWave < best.Value.lastWave)
				best = (kv.Key, true, kv.Value.UnderstandingStored, kv.Value.LastUnderstandingUpdateWave);
		}
		return best == null ? null : (best.Value.key, best.Value.isIndividual, best.Value.currentValue);
	}

	// 7-1장: 특수 유닛 최종 이해도 조회 (종별 50 + 개별 50 캡)
	public float GetUnderstanding(string speciesKey, string individualIdOrNull)
	{
		GetOrCreateSpecies(speciesKey);
		if (!string.IsNullOrEmpty(individualIdOrNull)) GetOrCreateIndividual(individualIdOrNull);
		return PeekUnderstanding(speciesKey, individualIdOrNull);
	}

	// 도감용 조회 — 기록이 없는 대상에 항목을 만들지 않는다(GetUnderstanding은 만들어서 이해도 감소 후보에 끼어든다).
	public float PeekUnderstanding(string speciesKey, string individualIdOrNull)
	{
		float speciesApplied = _species.TryGetValue(speciesKey, out var s) ? WeightMath.AppliedValue(s.UnderstandingStored) : 0f;
		if (string.IsNullOrEmpty(individualIdOrNull)) return speciesApplied;
		float individualApplied = _individuals.TryGetValue(individualIdOrNull, out var ind) ? WeightMath.AppliedValue(ind.UnderstandingStored) : 0f;
		return WeightMath.ComposeUnderstanding(speciesApplied, individualApplied, isSpecialUnit: true);
	}

	// ─────────────────────────── 10장/11장/12장/12-1장. 위험도 전역 반영/조회 ───────────────────────────
	// isCorrection: 같은 사건의 늦은 보고로 이미 반영한 값과의 차액을 맞추는 보정(지도 명세 6-표1 −0.6). 위험도 감소 이벤트의 하한(일반 3·보스 10)은 감소 "이벤트"에 걸린 규칙이라 보정에는 적용하지 않는다 — 안 그러면 3.0 → 2.4 같은 재계산이 하한에 막힌다.
	private void ApplyDangerGlobal(string targetId, bool isIndividual, float delta, bool isCorrection = false)
	{
		bool isBossOrNemesis = isIndividual; // 개별 누적값을 갖는 대상 = 특수 유닛으로 취급
		if (isIndividual)
		{
			var ind = GetOrCreateIndividual(targetId);
			ind.DangerAccumulatedStored = delta >= 0f
				? Mathf.Min(ind.DangerAccumulatedStored + delta, WeightMath.DangerMax)
				: isCorrection ? Mathf.Max(ind.DangerAccumulatedStored + delta, WeightMath.DangerMin)
				: WeightMath.ApplyDangerDecrease(ind.DangerAccumulatedStored, delta, isBossOrNemesis);
		}
		else
		{
			var sp = GetOrCreateSpecies(targetId);
			sp.DangerAccumulatedStored = delta >= 0f
				? Mathf.Min(sp.DangerAccumulatedStored + delta, WeightMath.DangerMax)
				: isCorrection ? Mathf.Max(sp.DangerAccumulatedStored + delta, WeightMath.DangerMin)
				: WeightMath.ApplyDangerDecrease(sp.DangerAccumulatedStored, delta, isBossOrNemesis);
		}
	}

	// 11-1장: 총 피해량 기준 위험도 감소 판정 — 조건 충족 시 해당 종 위험도 -1
	public void ApplyTotalDamageDangerDecreaseCheck(string speciesKey, float totalDamageTaken, float baselineDamage)
	{
		if (WeightMath.TotalDamageDecreaseQualifies(totalDamageTaken, baselineDamage, out _))
			ApplyDangerGlobal(speciesKey, false, -1f);
	}

	// 11-2장: 타격 1회별 기준 피해량 미만 판정 — 몬스터 인스턴스별 누적 감소량(전투당 상한 -1).
	// "같은 전투" 경계가 없어 이 몬스터가 살아있는 동안 전체를 하나의 전투로 근사한다.
	private readonly Dictionary<string, float> _perHitDecreaseAccum = new();

	// rawDamage: 방어/저항 적용 전 원래 피해량(공격자 공격력이 기준값 역할). actualDamage: 방어력/저항 적용 후 실제 피해량.
	public void ApplyPerHitDangerDecreaseCheck(Unit monster, float rawDamage, float actualDamage)
	{
		if (!WeightMath.PerHitDecreaseQualifies(rawDamage, actualDamage, out _)) return;

		string key = monster.name;
		float accumulated = _perHitDecreaseAccum.GetValueOrDefault(key);
		if (accumulated <= WeightMath.PerHitDecreaseMaxAccumPerBattle) return; // 이미 -1 상한 도달

		float decrease = Mathf.Max(WeightMath.PerHitDecreaseValue, WeightMath.PerHitDecreaseMaxAccumPerBattle - accumulated);
		_perHitDecreaseAccum[key] = accumulated + decrease;

		ApplyDangerGlobal(ResolveTargetKey(monster), monster.isSpecialUnit, decrease);
	}

	// 12-1장: 최종 위험도 = 기본 + 종별 누적 + 개별 누적
	public float GetFinalDanger(string speciesKey, string individualIdOrNull, float baseDanger)
	{
		float species = GetOrCreateSpecies(speciesKey).DangerAccumulatedStored;
		float individual = string.IsNullOrEmpty(individualIdOrNull) ? 0f : GetOrCreateIndividual(individualIdOrNull).DangerAccumulatedStored;
		return WeightMath.ComposeFinalDanger(baseDanger, species, individual);
	}

	public DangerStage GetDangerStage(string speciesKey, string individualIdOrNull, float baseDanger)
		=> WeightMath.GetDangerStage(Mathf.FloorToInt(GetFinalDanger(speciesKey, individualIdOrNull, baseDanger)));

	// ─────────────────── 개인 지도(PersonalMapKnowledge)용 — 관찰자 개인 기준 즉시 반영 ───────────────────
	// 전역 누적값은 OnWaveEnd가 있어야 갱신되므로(6장) 웨이브 루프가 없으면 영원히 0이다 —
	// observer.personalWeights는 RecordEvent 즉시 갱신되므로(4장) 개인 지도는 baseDanger/baseInterest에 이쪽만 얹는다.
	public float GetPersonalDanger(Unit observer, Unit target)
	{
		string targetId = ResolveTargetKey(target);
		string key = PersonalWeightRecord.MakeKey(targetId, WeightType.Danger);
		// 23장: 실제 누적값(StoredValue)이 아니라 정보 오차가 낀 PerceivedValue를 판단에 쓴다 —
		// baseDanger(종 고유 기초값)는 오차 대상이 아니라 그대로 둔다.
		float personalAccum = observer.personalWeights.TryGetValue(key, out var record) ? record.PerceivedValue : 0f;
		return WeightMath.ComposeFinalDanger(target.BaseStat.baseDanger, personalAccum, 0f);
	}

	// 공격 원인까지 확인된 피격 시점에 실측 피해량으로 예상치를 통째 교체한다(02번 9항, 직접 경험 = 0% 오차 — 23장). actualRawDamage는 방어 적용 전 값이어야 시딩 공식(기본공격력×배율)과 같은 기준이라 비교가 성립한다.
	public void RecordSkillDamageObserved(Unit observer, string speciesKey, string skillName, float actualRawDamage)
	{
		if (string.IsNullOrEmpty(skillName)) return;

		string key = PersonalSkillDamageRecord.MakeKey(speciesKey, skillName);
		MentalErrorState mental = GetMentalState(observer);
		if (!observer.personalSkillDamage.TryGetValue(key, out var record))
		{
			record = new PersonalSkillDamageRecord(speciesKey, skillName);
			observer.personalSkillDamage[key] = record;
		}
		record.StoredValue = actualRawDamage;
		record.LastInfoType = InfoType.DirectExperience;
		record.MentalStateAtRecord = mental;
		record.PerceivedValue = ApplyInfoValueNoise(record.AppliedValue, record.LastInfoType, mental);
	}

	// 조회 API — "미상"은 값이 아니라 반환 실패로 표현한다(미확인 피해량을 0으로 대체하지 않는다는
	// 문서 요구와 일치, TryGetPathLength와 동일한 관례).
	public bool TryGetExpectedSkillDamage(Unit observer, string speciesKey, string skillName, out int expectedDamage)
	{
		string key = PersonalSkillDamageRecord.MakeKey(speciesKey, skillName);
		if (observer.personalSkillDamage.TryGetValue(key, out var record))
		{
			expectedDamage = record.PerceivedValue;
			return true;
		}
		expectedDamage = 0;
		return false;
	}

	// 18장 공식(흥미도 = 기본흥미도 × (100-이해도)%)을 그대로 쓰되 이해도는 전역 종별이 아닌 관찰자
	// 개인의 이해도로 계산한다(baseInterest=0이면 결과도 0 — 데이터 문제지 이벤트 연동 문제 아님).
	public float GetPersonalInterest(Unit observer, Unit target)
	{
		if (target.isInterestTarget) return WeightMath.Clamp(target.BaseStat.baseInterest, WeightType.Interest);

		string targetId = ResolveTargetKey(target);
		string key = PersonalWeightRecord.MakeKey(targetId, WeightType.Understanding);
		// 23장: PerceivedValue(오차 적용값) 사용 — GetPersonalDanger와 동일 근거.
		float personalUnderstanding = observer.personalWeights.TryGetValue(key, out var record) ? record.PerceivedValue : 0f;
		int understandingApplied = Mathf.FloorToInt(WeightMath.Clamp(personalUnderstanding, WeightType.Understanding));
		return WeightMath.UnitInterestFromUnderstanding(target.BaseStat.baseInterest, understandingApplied);
	}

	// ─────────────────────────── 14장. 특수 행동 누적 ───────────────────────────
	public void AccumulateSpecialAction(string speciesKey, EventId kind, float delta)
	{
		var sp = GetOrCreateSpecies(speciesKey);
		switch (kind)
		{
			case EventId.E_SUMMON_SEEN: sp.AccumulateSummon(delta); break;
			case EventId.E_BUFF_SEEN: sp.AccumulateBuff(delta); break;
			case EventId.E_DEBUFF_SEEN: sp.AccumulateDebuff(delta); break;
		}
	}

	// ─────────────────────────── 13장. 전멸 위험도 ───────────────────────────
	private float _dungeonWipeoutDangerAccum;
	private float _wipeoutTraceGlobalAccum;

	private class WipeoutTraceRecord
	{
		public string TraceId;
		public int RemainingWaves;
		public DangerStage CauserStage;
		public bool Reflected;
	}
	private readonly Dictionary<string, WipeoutTraceRecord> _wipeoutTraces = new();

	public void OnPartyWipeout()
	{
		_dungeonWipeoutDangerAccum += WeightMath.PartyWipeoutDungeonDangerIncrease;
	}

	public string RegisterWipeoutTrace(DangerStage causerStage)
	{
		string traceId = Guid.NewGuid().ToString();
		_wipeoutTraces[traceId] = new WipeoutTraceRecord
		{
			TraceId = traceId,
			RemainingWaves = WeightMath.WipeoutTraceLifespanWaves,
			CauserStage = causerStage,
			Reflected = false,
		};
		return traceId;
	}

	// 전멸 흔적 발견 → 생환 시 1회만 전역 던전 위험도 반영 (13-2장)
	public void OnWipeoutTraceReflected(string traceId)
	{
		if (!_wipeoutTraces.TryGetValue(traceId, out var rec) || rec.Reflected) return;
		_wipeoutTraceGlobalAccum += WeightMath.WipeoutTraceGlobalReflection(rec.CauserStage);
		rec.Reflected = true;
	}

	private void TickWipeoutTraces()
	{
		var expired = new List<string>();
		foreach (var kv in _wipeoutTraces)
		{
			kv.Value.RemainingWaves--;
			if (kv.Value.RemainingWaves <= 0) expired.Add(kv.Key);
		}
		foreach (var id in expired) _wipeoutTraces.Remove(id);
	}

	// 15~17장/20~21장(타일·오브젝트·방 위험도/흥미도)은 원래도 개인 인지 정보라 PersonalMapKnowledge로 개인유닛화됐다.

	// 18장: 일반 유닛 흥미도 = 기본흥미도 × (100-이해도)%. IsInterestTarget이면 감소식 미적용(그대로 유지).
	public float GetUnitInterest(Unit unit)
	{
		if (unit.isInterestTarget) return WeightMath.Clamp(unit.BaseStat.baseInterest, WeightType.Interest);
		int understanding = Mathf.FloorToInt(GetUnderstanding(unit.unitType.typeName, unit.isSpecialUnit ? unit.name : null));
		return WeightMath.UnitInterestFromUnderstanding(unit.BaseStat.baseInterest, understanding);
	}

	// 19장: 시체/흔적 흥미도 = 기본값 + 원인대상 위험도단계 보정
	public float GetCorpseTraceInterest(string causerSpeciesKey, string causerIndividualIdOrNull, float causerBaseDanger)
	{
		var stage = GetDangerStage(causerSpeciesKey, causerIndividualIdOrNull, causerBaseDanger);
		return WeightMath.CorpseTraceInterest(stage);
	}

	// 20장/21장(방 위험도·흥미도)과 22장 방 합산도 PersonalMapKnowledge로 이전 — 아래 두 메서드는
	// 진영 차원에서 관리하는 파티전멸/전멸흔적 누적값만 반환한다(13장).
	public float GetDungeonDanger() => _dungeonWipeoutDangerAccum + _wipeoutTraceGlobalAccum;

	public float GetDungeonInterest() => 0f;

	// 22장 공식: 던전 전체 위험도 = 방 위험도 합산 + 파티 전멸 누적값 + 전멸 흔적 반영값.
	// "모든 기록된 방"은 진영 전체 지도가 없어 이 관찰자 개인이 아는 방 전체로 근사한다.
	public float GetDungeonDanger(Human observer) => observer.Memory.personalMap.GetPersonalDungeonDanger() + GetDungeonDanger();

	public float GetDungeonInterest(Human observer) => observer.Memory.personalMap.GetPersonalDungeonInterest();

	// ─────────────────────────── 9장/23장. 정보 오차 ───────────────────────────
	// 판단용 수치 랜덤 오차는 꺼져 있다(WeightMath.JudgementErrorEnabled) — 기본은 실제 값을 그대로 돌려준다.
	public int ApplyHiddenInfoNoise(int actualValue, int understandingApplied)
		=> WeightMath.JudgementErrorEnabled ? WeightMath.ApplyHiddenInfoNoise(actualValue, understandingApplied, _rng) : actualValue;

	public int ApplyInfoValueNoise(int actualValue, InfoType info, MentalErrorState mental)
	{
		if (!WeightMath.JudgementErrorEnabled) return actualValue;
		var (_, ratio) = WeightMath.InfoError(info, mental);
		return WeightMath.ApplyValueNoise(actualValue, ratio, _rng);
	}

	// ─────────────────────────── 23장. 파티 입장 시 정보 오차 공유 ───────────────────────────
	// 같은 파티의 모든 유닛은 동일한 오차 수치를 공유해야 한다(23장) — 호출마다 _rng로 새로 굴리는
	// ApplyHiddenInfoNoise/ApplyInfoValueNoise 대신, 파티+cacheKey 조합으로 최초 1회만 계산해 캐시한다.
	private readonly Dictionary<string, int> _partyInfoNoiseCache = new();

	private static string PartyCacheKey(Party party, string cacheKey) => party.Id + "|" + cacheKey;

	public int ApplyHiddenInfoNoiseForParty(Party party, string cacheKey, int actualValue, int understandingApplied)
	{
		string key = PartyCacheKey(party, cacheKey);
		if (_partyInfoNoiseCache.TryGetValue(key, out var cached)) return cached;
		int result = ApplyHiddenInfoNoise(actualValue, understandingApplied);
		_partyInfoNoiseCache[key] = result;
		return result;
	}

	public int ApplyInfoValueNoiseForParty(Party party, string cacheKey, int actualValue, InfoType info, MentalErrorState mental)
	{
		string key = PartyCacheKey(party, cacheKey);
		if (_partyInfoNoiseCache.TryGetValue(key, out var cached)) return cached;
		int result = ApplyInfoValueNoise(actualValue, info, mental);
		_partyInfoNoiseCache[key] = result;
		return result;
	}

	// 파티 재입장 시 오차를 다시 산출하는 API — 지금은 WaveSpawner가 매번 새 Party를 만들어 필수 호출은 아니다.
	public void ClearPartyInfoNoiseCache(Party party)
	{
		string prefix = party.Id + "|";
		var keysToRemove = new List<string>();
		foreach (var k in _partyInfoNoiseCache.Keys)
			if (k.StartsWith(prefix)) keysToRemove.Add(k);
		foreach (var k in keysToRemove) _partyInfoNoiseCache.Remove(k);
	}
}
