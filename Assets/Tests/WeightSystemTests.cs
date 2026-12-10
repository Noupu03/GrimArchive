#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// ========================================================================
// 대표 가중치 3종(이해도/위험도/흥미도) 연산공식 문서 v0.7의 숫자 예시를 그대로 고정하는 테스트.
// CreateMapPlayTests.cs와 동일한 컨벤션(NUnit, #if UNITY_INCLUDE_TESTS)을 따른다.
// WeightMath는 순수 함수라 Unity 오브젝트 없이 직접 검증 가능하다.
// ========================================================================

public class WeightSystemTests
{
	// ── 4장. 개인 가중치 계산 예시: 2.0 + 3 = 5.0, 적용값 5 ──
	[Test]
	public void PersonalWeightChange_Example()
	{
		float result = WeightMath.ApplyPersonalChange(2.0f, 3f, WeightType.Danger);
		Assert.AreEqual(5.0f, result, 0.0001f);
		Assert.AreEqual(5, WeightMath.AppliedValue(result));
	}

	// ── 6-1장. 전역 반영 비율 예시 1~3 ──
	[Test]
	public void ReflectionRatio_Example1_WitnessAndIndirect()
	{
		var ratios = WeightMath.ComputeReflectionRatios(new[] { InfoType.DirectWitness, InfoType.Indirect });
		Assert.AreEqual(0.6f, ratios[InfoType.DirectWitness], 0.001f);
		Assert.AreEqual(0.4f, ratios[InfoType.Indirect], 0.001f);
	}

	[Test]
	public void ReflectionRatio_Example2_ExperienceAndIndirect()
	{
		var ratios = WeightMath.ComputeReflectionRatios(new[] { InfoType.DirectExperience, InfoType.Indirect });
		Assert.AreEqual(0.71f, ratios[InfoType.DirectExperience], 0.001f);
		Assert.AreEqual(0.29f, ratios[InfoType.Indirect], 0.001f);
	}

	[Test]
	public void ReflectionRatio_Example3_WitnessOnly()
	{
		var ratios = WeightMath.ComputeReflectionRatios(new[] { InfoType.DirectWitness });
		Assert.AreEqual(1.0f, ratios[InfoType.DirectWitness], 0.001f);
	}

	// ── 6-2장. 동일 수치 정보 중복 제거 예시: B,C(직접목격+3) 중복, D(간접파악+1.5)는 남음 ──
	[Test]
	public void Dedup_IdenticalEntries_CollapseToOne()
	{
		var entries = new List<IncidentEntry>
		{
			new IncidentEntry("INCIDENT_001", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 3f, MentalErrorState.Normal, "B"),
			new IncidentEntry("INCIDENT_001", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 3f, MentalErrorState.Normal, "C"),
			new IncidentEntry("INCIDENT_001", EventId.E_HUMAN_KILL_INDIRECT, "Monster_A", WeightType.Danger, InfoType.Indirect, 1.5f, MentalErrorState.Normal, "D"),
		};
		var deduped = WeightMath.DedupExact(entries);
		Assert.AreEqual(2, deduped.Count);
	}

	// ── 6-3장. 정신력 상태로 인한 수치 오차 예시: (3 + 3.2) / 2 = 3.1 ──
	[Test]
	public void GlobalReflection_PanicNoiseAveraging_Example()
	{
		var group = new List<IncidentEntry>
		{
			new IncidentEntry("INCIDENT_020", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 3f, MentalErrorState.Normal, "B"),
			new IncidentEntry("INCIDENT_020", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 3f, MentalErrorState.Normal, "C"),
			new IncidentEntry("INCIDENT_020", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 3.2f, MentalErrorState.Fear, "D"),
		};
		// 이 경우 직접 목격만 존재하므로 전역 반영량 = 대표변화량(3.1) 그대로 (비율 3/3=1.0)
		float amount = WeightMath.ComputeGlobalReflectionAmount(group);
		Assert.AreEqual(3.1f, amount, 0.001f);
	}

	// ── 6-4장 예시 1. 직접경험/직접목격/간접파악 모두 존재 → 0.21 ──
	[Test]
	public void GlobalReflection_Example1_AllThreeTypes()
	{
		var group = new List<IncidentEntry>
		{
			new IncidentEntry("INCIDENT_010", EventId.E_HIT_HEAVY_SELF, "Monster_A", WeightType.Danger, InfoType.DirectExperience, 0.3f, MentalErrorState.Normal, "B"),
			new IncidentEntry("INCIDENT_010", EventId.E_HIT_HEAVY_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 0.15f, MentalErrorState.Normal, "C"),
			new IncidentEntry("INCIDENT_010", EventId.E_HIT_HEAVY_INDIRECT, "Monster_A", WeightType.Danger, InfoType.Indirect, 0.075f, MentalErrorState.Normal, "D"),
		};
		float amount = WeightMath.ComputeGlobalReflectionAmount(group);
		Assert.AreEqual(0.21f, amount, 0.001f);
		Assert.AreEqual(0, WeightMath.AppliedValue(amount)); // 적용값은 소수점 버림 -> 0
	}

	// ── 6-4장 예시 2. 직접목격+간접파악만 (직접목격 중복 제거) → 2.4 ──
	[Test]
	public void GlobalReflection_Example2_WitnessAndIndirectWithDedup()
	{
		var group = new List<IncidentEntry>
		{
			new IncidentEntry("INCIDENT_011", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 3f, MentalErrorState.Normal, "B"),
			new IncidentEntry("INCIDENT_011", EventId.E_HUMAN_KILL_SEEN, "Monster_A", WeightType.Danger, InfoType.DirectWitness, 3f, MentalErrorState.Normal, "C"),
			new IncidentEntry("INCIDENT_011", EventId.E_HUMAN_KILL_INDIRECT, "Monster_A", WeightType.Danger, InfoType.Indirect, 1.5f, MentalErrorState.Normal, "D"),
		};
		float amount = WeightMath.ComputeGlobalReflectionAmount(group);
		Assert.AreEqual(2.4f, amount, 0.001f);
		Assert.AreEqual(2, WeightMath.AppliedValue(amount));
	}

	// ── 7장. 이해도 증가 예시: 0.9 + 0.1 = 1.0, 적용값 1 ──
	[Test]
	public void UnderstandingIncrease_Example()
	{
		float result = WeightMath.ApplyPersonalChange(0.9f, 0.1f, WeightType.Understanding);
		Assert.AreEqual(1.0f, result, 0.0001f);
		Assert.AreEqual(1, WeightMath.AppliedValue(result));
	}

	// ── 7-1장. 특수 유닛 이해도 = min(종별,50) + min(개별,50) ──
	[Test]
	public void SpecialUnitUnderstanding_CapsAt50Each()
	{
		Assert.AreEqual(100f, WeightMath.ComposeUnderstanding(70f, 60f, true), 0.001f); // 50+50 캡
		Assert.AreEqual(55f, WeightMath.ComposeUnderstanding(30f, 25f, true), 0.001f); // 캡 안걸림
		Assert.AreEqual(70f, WeightMath.ComposeUnderstanding(70f, 60f, false), 0.001f); // 일반 유닛은 종별만
	}

	// ── 8장. 이해도 총량 한도/감소 예시: 초과량2, 하한6, 가능량14, 실제감소2 ──
	[Test]
	public void UnderstandingPoolDecrease_Example()
	{
		var result = WeightMath.ComputePoolDecrease(199f, 3f, 200f, 20f);
		Assert.AreEqual(2f, result.OverflowAmount, 0.001f);
		Assert.AreEqual(6f, result.DecreaseFloor, 0.001f);
		Assert.AreEqual(14f, result.DecreaseCapacity, 0.001f);
		Assert.AreEqual(2f, result.ActualDecrease, 0.001f);
	}

	[Test]
	public void UnderstandingPoolDecrease_NoOverflow_NoDecrease()
	{
		var result = WeightMath.ComputePoolDecrease(100f, 3f, 200f, 20f);
		Assert.AreEqual(0f, result.ActualDecrease, 0.001f);
	}

	// ── 9장. 미표기 내부 정보 오차 예시: 실제100, 이해도35 -> ±30%, 인식범위 70~130 ──
	[Test]
	public void HiddenInfoNoise_Example()
	{
		Assert.AreEqual(0.3f, WeightMath.HiddenInfoNoiseRatio(35), 0.0001f);

		var rng = new System.Random(1);
		for (int i = 0; i < 50; i++)
		{
			int noisy = WeightMath.ApplyHiddenInfoNoise(100, 35, rng);
			Assert.GreaterOrEqual(noisy, 70);
			Assert.LessOrEqual(noisy, 130);
		}
	}

	// ── 10장. 위험도 증가 예시: 2.0 + 0.3 = 2.3, 적용값 2 ──
	[Test]
	public void DangerIncrease_Example()
	{
		float result = WeightMath.ApplyPersonalChange(2.0f, 0.3f, WeightType.Danger);
		Assert.AreEqual(2.3f, result, 0.0001f);
		Assert.AreEqual(2, WeightMath.AppliedValue(result));
	}

	// ── 11-1장. 총 피해량 기준 감소 판정 예시: 2 - 12 = -10, 충족 ──
	[Test]
	public void TotalDamageDecrease_Example()
	{
		bool qualifies = WeightMath.TotalDamageDecreaseQualifies(2f, 12f, out float judgement);
		Assert.AreEqual(-10f, judgement, 0.001f);
		Assert.IsTrue(qualifies);
	}

	// ── 11-2장. 타격 1회 기준 판정 ──
	[Test]
	public void PerHitDecrease_QualifiesWhenDiffAtLeastOne()
	{
		Assert.IsTrue(WeightMath.PerHitDecreaseQualifies(12f, 10f, out float diff));
		Assert.AreEqual(2f, diff, 0.001f);
		Assert.IsFalse(WeightMath.PerHitDecreaseQualifies(12f, 11.5f, out _));
	}

	// ── 11장. 위험도 감소 하한 ──
	[Test]
	public void DangerDecrease_RespectsFloor()
	{
		Assert.AreEqual(3f, WeightMath.ApplyDangerDecrease(3.5f, -1f, false), 0.001f); // 일반 유닛 하한 3
		Assert.AreEqual(10f, WeightMath.ApplyDangerDecrease(10.2f, -1f, true), 0.001f); // 보스/네메시스 하한 10
	}

	// ── 12장. 위험도 단계 경계값 ──
	[Test]
	public void DangerStage_Boundaries()
	{
		Assert.AreEqual(DangerStage.Stage0, WeightMath.GetDangerStage(0));
		Assert.AreEqual(DangerStage.Stage0, WeightMath.GetDangerStage(99));
		Assert.AreEqual(DangerStage.Stage1, WeightMath.GetDangerStage(100));
		Assert.AreEqual(DangerStage.Stage1, WeightMath.GetDangerStage(299));
		Assert.AreEqual(DangerStage.Stage2, WeightMath.GetDangerStage(300));
		Assert.AreEqual(DangerStage.Stage2, WeightMath.GetDangerStage(599));
		Assert.AreEqual(DangerStage.Stage3, WeightMath.GetDangerStage(600));
		Assert.AreEqual(DangerStage.Stage3, WeightMath.GetDangerStage(799));
		Assert.AreEqual(DangerStage.StageMax, WeightMath.GetDangerStage(800));
		Assert.AreEqual(DangerStage.StageMax, WeightMath.GetDangerStage(999));
	}

	// ── 12-1장. 최종 위험도 = 기본 + 종별 + 개별 ──
	[Test]
	public void FinalDanger_Composition()
	{
		float result = WeightMath.ComposeFinalDanger(baseDanger: 10f, speciesAccumulated: 640f, individualAccumulated: 480f);
		Assert.AreEqual(999f, result, 0.001f); // 999 클램프 (10+640+480=1130 -> 999)
	}

	// ── 17장. 오브젝트 흥미도 감소/복구 예시 ──
	[Test]
	public void ObjectInterest_InvestigateAndDrop_Examples()
	{
		Assert.AreEqual(60f, WeightMath.ObjectInterestAfterInvestigate(120f), 0.001f);
		Assert.AreEqual(60f, WeightMath.ObjectInterestAfterDrop(120f), 0.001f);
	}

	// ── 16장. 타일 흥미도 예시: 미탐사5 + 오브젝트120 = 125 ──
	[Test]
	public void TileInterest_Example()
	{
		Assert.AreEqual(125f, WeightMath.ComposeTileInterest(5f, 120f), 0.001f);
	}

	// ── 15장(v0.7 (1) 개정판). 타일 최종 위험도 = 기본 탐사 위험도 + 오브젝트 위험도 ──
	// (16장 예시와 동일 구조 — 문서에 별도 숫자 예시는 없어 대칭 구조를 그대로 검증)
	[Test]
	public void TileDanger_ObjectComposition()
	{
		Assert.AreEqual(42f, WeightMath.ComposeTileDanger(2f, 40f), 0.001f);
	}

	// ── 18장. 유닛 흥미도-이해도 관계 예시: 100 * 65% = 65 ──
	[Test]
	public void UnitInterestFromUnderstanding_Example()
	{
		Assert.AreEqual(65f, WeightMath.UnitInterestFromUnderstanding(100f, 35), 0.001f);
	}

	// ── 19장 / 13-2장. 위험도 단계 보정값 ──
	[Test]
	public void DangerStageBonus_Table()
	{
		Assert.AreEqual(0f, WeightMath.DangerStageBonus(DangerStage.Stage0));
		Assert.AreEqual(5f, WeightMath.DangerStageBonus(DangerStage.Stage1));
		Assert.AreEqual(10f, WeightMath.DangerStageBonus(DangerStage.Stage2));
		Assert.AreEqual(15f, WeightMath.DangerStageBonus(DangerStage.Stage3));
		Assert.AreEqual(20f, WeightMath.DangerStageBonus(DangerStage.StageMax));
	}

	// ── 23장. 정보 오차 예시: 간접파악, 실제100 -> ±10%, 인식범위 90~110 ──
	[Test]
	public void InfoError_IndirectExample()
	{
		var (tileError, valueRatio) = WeightMath.InfoError(InfoType.Indirect, MentalErrorState.Normal);
		Assert.AreEqual(1, tileError);
		Assert.AreEqual(0.10f, valueRatio, 0.0001f);

		var rng = new System.Random(2);
		for (int i = 0; i < 50; i++)
		{
			int noisy = WeightMath.ApplyValueNoise(100, valueRatio, rng);
			Assert.GreaterOrEqual(noisy, 90);
			Assert.LessOrEqual(noisy, 110);
		}
	}

	[Test]
	public void InfoError_MentalStateAddsNoRandomError()
	{
		// 후퇴도주 3-2·8-2장: 공포·공황은 판단용 수치에 랜덤 오차를 더하지 않는다 — 정보 유형 오차(직접 목격 ±5%)만 남는다.
		foreach (var mental in new[] { MentalErrorState.Normal, MentalErrorState.Fear, MentalErrorState.Panic })
		{
			var (tileError, valueRatio) = WeightMath.InfoError(InfoType.DirectWitness, mental);
			Assert.AreEqual(0, tileError, mental.ToString());
			Assert.AreEqual(0.05f, valueRatio, 0.0001f, mental.ToString());
		}
		var (directTile, directRatio) = WeightMath.InfoError(InfoType.DirectExperience, MentalErrorState.Panic);
		Assert.AreEqual(0, directTile);
		Assert.AreEqual(0f, directRatio, 0.0001f, "직접 경험은 공황이어도 오차가 없다");
	}

	// ── 25장. 공황 단계 정보 평균 처리 예시: 140*0.3 + 100*0.7 = 112 ──
	[Test]
	public void PanicBlend_Example()
	{
		float result = WeightMath.BlendPanicValue(140f, 100f);
		Assert.AreEqual(112f, result, 0.001f);
	}

	// ── 13-1장. 파티 전멸 던전 위험도 증가값 ──
	[Test]
	public void PartyWipeout_DungeonDangerIncrease()
	{
		var kb = new HumanKnowledgeBase();
		kb.OnPartyWipeout();
		Assert.AreEqual(WeightMath.PartyWipeoutDungeonDangerIncrease, kb.GetDungeonDanger(), 0.001f);
	}

	// ── 13-2장. 전멸 흔적 발견 전역 반영값 = 25 + 단계보정, IncidentID당 1회만 반영 ──
	[Test]
	public void WipeoutTrace_ReflectsOncePerTraceId()
	{
		var kb = new HumanKnowledgeBase();
		string traceId = kb.RegisterWipeoutTrace(DangerStage.Stage2); // +10 보정
		kb.OnWipeoutTraceReflected(traceId);
		kb.OnWipeoutTraceReflected(traceId); // 중복 호출 — 반영되면 안 됨
		Assert.AreEqual(35f, kb.GetDungeonDanger(), 0.001f); // 25 + 10
	}

	// ── 19장(2026-07-20 가중치_수정예정 항목 1 반영): 전멸 흔적도 시체/흔적과 동일하게 원인 대상
	// 위험도 단계 보정을 받는다 — 13-2장과 동일 공식(25 + 단계보정). 예전엔 고정값 25만 썼다.
	[Test]
	public void WipeoutTraceInterest_AppliesCauserStageBonus()
	{
		var map = new PersonalMapKnowledge();
		var pos = new Vector3Int(1, 1, 0);
		map.RegisterObject("trace_1", pos, baseDanger: 0f, baseInterest: 0f,
			tags: new List<string> { "Object/Passable/WipeoutTrace" },
			causerStage: DangerStage.Stage2); // +10 보정

		Assert.AreEqual(35f, map.GetTileInterest(pos, explored: true, objectIdAtTile: "trace_1"), 0.001f); // 25 + 10
	}

	// ── E_MONSTER_KILL_INDIRECT 연결(2026-08-05): 죽은 몬스터는 Destroy돼 target Unit을 다시 못 쓰므로
	// RecordEventByKey(스냅샷 키 직접 전달)로 우회한다 — RecordEvent(target Unit)와 동일한 개인 즉시
	// 반영 결과(4장)가 나오는지 확인. weight_events.json: E_MONSTER_KILL_INDIRECT(understanding +0.25,
	// danger -0.125).
	[Test]
	public void RecordEventByKey_AppliesSamePersonalDeltaAsRecordEvent()
	{
		var kb = new HumanKnowledgeBase();
		var observer = ScriptableObject.CreateInstance<Human>();

		kb.RecordEventByKey(EventId.E_MONSTER_KILL_INDIRECT, observer, "근접 탱커", false, InfoType.Indirect, "INC_KILL_1");

		// danger는 -0.125지만 개인 즉시 반영값은 [0,999]로 클램프되므로(WeightMath.DangerMin=0) 0으로
		// 관측된다 — 클램프 전 델타가 실제로 적용됐다는 신호는 클램프 영향이 없는 understanding(+0.25,
		// [0,100] 범위 안)으로 확인한다.
		string dangerKey = PersonalWeightRecord.MakeKey("근접 탱커", WeightType.Danger);
		string understandingKey = PersonalWeightRecord.MakeKey("근접 탱커", WeightType.Understanding);
		Assert.AreEqual(0f, observer.personalWeights[dangerKey].StoredValue, 0.0001f);
		Assert.AreEqual(0.25f, observer.personalWeights[understandingKey].StoredValue, 0.0001f);
	}

	// 7-1장: 특수 유닛 이해도 = 종별(최대 50) + 개별(최대 50) — 한 사건이 양쪽에 쌓여야 50을 넘길 수 있다.
	[Test]
	public void SpecialUnit_Understanding_AccumulatesToSpeciesAndIndividual()
	{
		var kb = new HumanKnowledgeBase();
		var observer = ScriptableObject.CreateInstance<Human>();
		observer.name = "관찰자";
		const string boss = "보스 골렘_1_1_1";

		for (int i = 0; i < 8; i++) // 이해도 +0.25 × 8
			kb.RecordEventByKey(EventId.E_MONSTER_KILL_INDIRECT, observer, boss, true, InfoType.Indirect, "INC_BOSS_" + i, "보스 골렘");
		kb.DeliverRecords(observer);

		Assert.AreEqual(2f, kb.PeekUnderstanding("보스 골렘", null), 0.0001f, "종별");
		Assert.AreEqual(4f, kb.PeekUnderstanding("보스 골렘", boss), 0.0001f, "종별 2 + 개별 2");
	}

	// ── 02번 문서 9번 항목: 공격 원인까지 확인된 피격은 예상 피해량을 실측치로 통째 교체(직접경험=0%
	// 오차)한다 — 시딩값이 있든 없든 결과는 동일해야 한다.
	[Test]
	public void RecordSkillDamageObserved_OverwritesWithDirectExperience()
	{
		var kb = new HumanKnowledgeBase();
		var observer = ScriptableObject.CreateInstance<Human>();

		kb.RecordSkillDamageObserved(observer, "놀", "할퀴기", 42f);

		string key = PersonalSkillDamageRecord.MakeKey("놀", "할퀴기");
		var record = observer.personalSkillDamage[key];
		Assert.AreEqual(42f, record.StoredValue, 0.0001f);
		Assert.AreEqual(InfoType.DirectExperience, record.LastInfoType);
		Assert.AreEqual(42, record.PerceivedValue); // 직접경험 = 0% 오차이므로 실측값과 정확히 일치
	}

	[Test]
	public void TryGetExpectedSkillDamage_UnknownSkill_ReturnsFalse()
	{
		var kb = new HumanKnowledgeBase();
		var observer = ScriptableObject.CreateInstance<Human>();

		bool found = kb.TryGetExpectedSkillDamage(observer, "놀", "미기록스킬", out int dmg);

		Assert.IsFalse(found); // 미확인 피해량은 0으로 대체하지 않고 반환 실패로 표현한다
		Assert.AreEqual(0, dmg);
	}

	// ── 04번 문서 4장: "공격범위를 아는가" 게이트 — ConfirmBossRoom과 동일하게 최초 확인이 곧 정답,
	// 재확인해도 안 바뀐다.
	[Test]
	public void AttackRange_ConfirmedOnce_FirstValueSticks()
	{
		var map = new PersonalMapKnowledge();
		map.ConfirmAttackRange("놀", 3);
		map.ConfirmAttackRange("놀", 7); // 재확인 — 최초값 유지돼야 함

		Assert.IsTrue(map.TryGetKnownAttackRange("놀", out int range));
		Assert.AreEqual(3, range);
	}

	[Test]
	public void AttackRange_UnknownSpecies_ReturnsFalse()
	{
		var map = new PersonalMapKnowledge();
		Assert.IsFalse(map.TryGetKnownAttackRange("미확인종", out _));
	}

	// ── 24장. 위치 및 상태 기록 충돌 처리 규칙 1: 직접 경험은 나중에 들어온 직접 목격보다 우선한다 ──
	[Test]
	public void MonsterSighting_DirectExperienceBeatsLaterDirectWitness()
	{
		var map = new PersonalMapKnowledge();
		map.ObserveMonster("Orc_1", new Vector3Int(5, 5, 0), 50f, 10f, InfoType.DirectExperience);
		// 우선순위가 더 낮은 직접 목격 정보가 나중에 들어와도 기존 직접 경험 기록을 덮어쓰면 안 됨.
		map.ObserveMonster("Orc_1", new Vector3Int(9, 9, 0), 999f, 999f, InfoType.DirectWitness);

		map.TryGetMonsterSighting("Orc_1", out var tile, out var danger, out _);
		Assert.AreEqual(new Vector3Int(5, 5, 0), tile);
		Assert.AreEqual(50f, danger, 0.001f);
	}

	// ── 24장 규칙 3: 같은 정보 유형끼리는 더 최근 정보를 우선한다 ──
	[Test]
	public void MonsterSighting_SameInfoTypeUsesNewer()
	{
		var map = new PersonalMapKnowledge();
		map.ObserveMonster("Orc_2", new Vector3Int(1, 1, 0), 10f, 10f, InfoType.DirectWitness);
		map.ObserveMonster("Orc_2", new Vector3Int(2, 2, 0), 20f, 20f, InfoType.DirectWitness);

		map.TryGetMonsterSighting("Orc_2", out var tile, out var danger, out _);
		Assert.AreEqual(new Vector3Int(2, 2, 0), tile);
		Assert.AreEqual(20f, danger, 0.001f);
	}

	// ── 24장 규칙 2: 직접 목격은 간접 파악보다 우선한다 ──
	[Test]
	public void MonsterSighting_DirectWitnessBeatsIndirect()
	{
		var map = new PersonalMapKnowledge();
		map.ObserveMonster("Orc_3", new Vector3Int(3, 3, 0), 30f, 30f, InfoType.DirectWitness);
		map.ObserveMonster("Orc_3", new Vector3Int(7, 7, 0), 70f, 70f, InfoType.Indirect);

		map.TryGetMonsterSighting("Orc_3", out var tile, out var danger, out _);
		Assert.AreEqual(new Vector3Int(3, 3, 0), tile);
		Assert.AreEqual(30f, danger, 0.001f);
	}

	// ── UnitFunction.RecordSpottedEnemyKnowledge: 적을 AccuratePerception으로 인지한 시점의 개인 지식 기록 ──
	// PersonalMapKnowledge 메서드를 직접 부르는 테스트로는 게임이 그 메서드를 부르는지 알 수 없어, 실제 인지 경로가 부르는 진입점(목격 위치·방 확인 유닛·보스방 승격·공격범위)을 고정한다.
	private static void InjectKnowledge(Unit u, HumanKnowledgeBase kb)
	{
		typeof(Unit).GetField("_knowledgeBase", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
			.SetValue(u, kb);
	}

	private static Monster MakeEnemy(string name, UnitType type, float baseDanger)
	{
		var enemy = ScriptableObject.CreateInstance<Monster>();
		enemy.name = name;
		enemy.unitType = type;
		enemy.BaseStat.baseDanger = baseDanger;
		return enemy;
	}

	[Test]
	public void SpottedEnemy_RecordsSightingAndRoomUnit()
	{
		var human = ScriptableObject.CreateInstance<Human>();
		var kb = new HumanKnowledgeBase();
		InjectKnowledge(human, kb);
		var enemy = MakeEnemy("orc_a", new MeleeTank(), 20f);
		var tile = new Vector3Int(4, 5, 0);

		human.RecordSpottedEnemyKnowledge(enemy, tile, 7);

		Assert.IsTrue(human.personalMap.TryGetMonsterSighting("orc_a", out var seenTile, out var seenDanger, out _));
		Assert.AreEqual(tile, seenTile);
		Assert.AreEqual(kb.GetPersonalDanger(human, enemy), seenDanger, 0.001f);
		Assert.Greater(seenDanger, 0f);

		// 방 위험도는 탐사 완료 상태에서만 확인 유닛 합산값이 그대로 나온다.
		human.personalMap.SetRoomExploreState(7, false, PersonalMapKnowledge.RoomExploreState.Complete);
		Assert.AreEqual(seenDanger, human.personalMap.GetRoomDanger(7, false), 0.001f);
	}

	[Test]
	public void SpottedEnemy_OnlyBossPromotesRoomToBossRoom()
	{
		var human = ScriptableObject.CreateInstance<Human>();
		InjectKnowledge(human, new HumanKnowledgeBase());

		human.RecordSpottedEnemyKnowledge(MakeEnemy("orc_b", new MeleeTank(), 0f), new Vector3Int(1, 1, 0), 3);
		Assert.AreEqual(WeightMath.UnexploredNormalRoomBaseDanger, human.personalMap.GetPersonalDungeonDanger(), 0.001f);

		human.RecordSpottedEnemyKnowledge(MakeEnemy("golem_a", new BossGolem(), 0f), new Vector3Int(2, 2, 0), 3);
		Assert.AreEqual(WeightMath.UnexploredBossRoomBaseDanger, human.personalMap.GetPersonalDungeonDanger(), 0.001f);
	}

	// 테스트 환경에는 스킬 출처(UnitGenerate)가 없다 — 예외 없이 "공격범위 모름"으로 남아야 한다
	// (공격범위를 실제로 채우는 경로는 플레이로만 확인된다).
	[Test]
	public void SpottedEnemy_AttackRangeStaysUnknown_WhenSkillSourceMissing()
	{
		var human = ScriptableObject.CreateInstance<Human>();
		InjectKnowledge(human, new HumanKnowledgeBase());
		var enemy = MakeEnemy("orc_c", new MeleeTank(), 0f);

		Assert.DoesNotThrow(() => human.RecordSpottedEnemyKnowledge(enemy, new Vector3Int(1, 1, 0), 1));
		Assert.IsFalse(human.personalMap.TryGetKnownAttackRange(enemy.unitType.typeName, out _));
	}

	[Test]
	public void SpottedEnemy_MonsterObserverRecordsNothing()
	{
		var observer = ScriptableObject.CreateInstance<Monster>();
		var enemy = MakeEnemy("orc_d", new MeleeTank(), 20f);

		Assert.DoesNotThrow(() => observer.RecordSpottedEnemyKnowledge(enemy, new Vector3Int(1, 1, 0), 1));
	}

	// ── 판단용 수치 랜덤 오차 제거(후퇴도주 8-2장, 사용자 결정 2026-10-25) — 기본은 꺼짐, 켜면 예전 표대로 동작 ──

	[Test]
	public void JudgementError_OffByDefault_ReturnsActualValues_AndCanBeSwitchedBackOn()
	{
		var kb = new HumanKnowledgeBase();
		Assert.IsFalse(WeightMath.JudgementErrorEnabled, "판단용 수치 오차는 기본으로 꺼져 있다");
		Assert.AreEqual(100, kb.ApplyInfoValueNoise(100, InfoType.Indirect, MentalErrorState.Panic), "간접 파악·공황이어도 실제 값 그대로");
		Assert.AreEqual(100, kb.ApplyInfoValueNoise(100, InfoType.DirectWitness, MentalErrorState.Normal));
		Assert.AreEqual(100, kb.ApplyHiddenInfoNoise(100, 35));

		WeightMath.JudgementErrorEnabled = true;
		try
		{
			for (int i = 0; i < 50; i++)
			{
				int noisy = kb.ApplyInfoValueNoise(100, InfoType.Indirect, MentalErrorState.Normal);
				Assert.GreaterOrEqual(noisy, 90);
				Assert.LessOrEqual(noisy, 110);
			}
		}
		finally { WeightMath.JudgementErrorEnabled = false; }
	}

	// ── 거점 안 정보 전달: PersonalMapKnowledge.MergeSharedFrom (후퇴도주 7-2장·R45, 코어 점령 12-1장) ──

	[Test]
	public void MergeShared_CopiesUnknownTerrainObjectsMonstersAndRooms_KeepsOwnKnowledge()
	{
		var giver = new PersonalMapKnowledge();
		var receiver = new PersonalMapKnowledge();
		giver.RevealTile(new Vector3Int(1, 1, 1), isWall: false);
		giver.RevealTile(new Vector3Int(2, 1, 1), isWall: true);
		receiver.RevealTile(new Vector3Int(1, 1, 1), isWall: true); // 내가 이미 아는 칸은 덮어쓰지 않는다
		giver.RegisterObject("Trap_A", new Vector3Int(1, 1, 1), 30f, 0f, new List<string> { "Object/Building/Passable/Trap" });
		giver.ObserveMonster("orc_a", new Vector3Int(5, 5, 1), 40f, 8f, InfoType.DirectWitness, timestamp: 10f);
		giver.SetRoomExploreState(7, false, PersonalMapKnowledge.RoomExploreState.Complete);
		giver.ObserveUnitInRoom(7, false, "orc_a", 40f, 8f);

		var summary = receiver.MergeSharedFrom(giver);

		Assert.AreEqual(1, summary.Tiles, "모르는 타일 하나만 새로 밝힌다");
		Assert.AreEqual(2, receiver.GetTileTerrain(new Vector3Int(1, 1, 1)), "내 기록(벽)은 유지");
		Assert.AreEqual(2, receiver.GetTileTerrain(new Vector3Int(2, 1, 1)));
		Assert.IsTrue(receiver.IsObjectKnown("Trap_A"));
		Assert.IsTrue(receiver.KnownTrapTiles.ContainsKey("Trap_A"), "함정 위치도 전해진다 — 이동 계층이 피해 가는 근거");
		Assert.IsTrue(receiver.TryGetMonsterSighting("orc_a", out var tile, out float danger, out _));
		Assert.AreEqual(new Vector3Int(5, 5, 1), tile);
		Assert.AreEqual(40f, danger, 0.001f);
		Assert.AreEqual(PersonalMapKnowledge.RoomExploreState.Complete, receiver.GetRoomExploreState(7));
		Assert.IsTrue(receiver.TryGetKnownRoomDanger(7, out float roomDanger), "전달받은 방은 '인류 지도상 아는 방'이 되어 재출격 안전 방 판정에 쓰인다");
		Assert.AreEqual(40f, roomDanger, 0.001f);
		Assert.IsTrue(summary.Any);
	}

	[Test]
	public void MergeShared_MonsterSightingIsIndirect_OwnDirectWitnessIsKept()
	{
		var giver = new PersonalMapKnowledge();
		var receiver = new PersonalMapKnowledge();
		giver.ObserveMonster("orc_a", new Vector3Int(9, 9, 1), 99f, 1f, InfoType.DirectWitness, timestamp: 50f);
		receiver.ObserveMonster("orc_a", new Vector3Int(2, 2, 1), 40f, 8f, InfoType.DirectWitness, timestamp: 10f);

		receiver.MergeSharedFrom(giver);

		receiver.TryGetMonsterSighting("orc_a", out var tile, out float danger, out _);
		Assert.AreEqual(new Vector3Int(2, 2, 1), tile, "전해 들은 간접 정보(24장 4~5순위)가 내 직접 목격(3순위)을 덮지 않는다");
		Assert.AreEqual(40f, danger, 0.001f);
	}

	[Test]
	public void MergeShared_CollectedObjectFactAndSecondMergeIsNoop()
	{
		var giver = new PersonalMapKnowledge();
		var receiver = new PersonalMapKnowledge();
		giver.RegisterObject("Loot_1", new Vector3Int(3, 3, 1), 0f, 10f);
		receiver.RegisterObject("Loot_1", new Vector3Int(3, 3, 1), 0f, 10f);
		giver.OnObjectCollected("Loot_1");

		var first = receiver.MergeSharedFrom(giver);
		Assert.IsTrue(receiver.IsKnownCollected("Loot_1"), "수거된 사실도 전해진다");
		Assert.AreEqual(1, first.Objects);

		var second = receiver.MergeSharedFrom(giver);
		Assert.IsFalse(second.Any, "이미 반영한 정보는 다시 세지 않는다");
		Assert.IsFalse(receiver.MergeSharedFrom(receiver).Any, "자기 자신과는 교환하지 않는다");
	}
}
#endif