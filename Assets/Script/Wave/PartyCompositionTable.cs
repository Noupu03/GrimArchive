using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Haare.Util.Logger;

namespace GrimArchive.Wave
{
	// 튜토리얼 편성표의 파티 한 개 — 1층 튜토리얼의 첫 인류부터 첫 점령 파티까지는 기획자가 회차별 구성과 등장 시점을 직접 정한다(파티 구성 v0.9 1-1·2-8).
	public sealed class TutorialPartyDef
	{
		public string Name;
		public PartyConcept Concept;
		public PartyType Mission = PartyType.Explore;
		public bool Leaderless;                // 부랑자·도망자 — 리더 없이, 치료 역할 없이 등장(2-1)
		public float InitialLeaderMin, InitialLeaderMax; // 첫 정식 파티의 초기 리더 기본 통솔력(2-2: 10~19). 0이면 클래스 표 값
		public string LeaderUnitType;          // 편성표가 리더를 정해 두면 그 병종(typeName) 중 첫 번째가 리더다(1층 1~5차 명단·리더 고정)
		public readonly List<UnitCount> Members = new List<UnitCount>();
		public int Tiles, Rooms, Kills, Recovers; // 임무 수량 덮어쓰기 — 0이면 regular의 기본값
	}

	public sealed class TutorialWaveDef
	{
		public readonly List<TutorialPartyDef> Parties = new List<TutorialPartyDef>();
		public bool EndsTutorial;          // 이 회차에 첫 점령 파티가 출발하면 튜토리얼이 끝나고 다음 회차부터 정규 편성이다
		public bool RequiresActivatedCore; // 코어 완전 활성화 이후에만 출발(점령 파티는 1층 코어 활성화 뒤 — 아직이면 직전 회차 구성을 되풀이한다)
	}

	// 정규 침공의 공통 설정 — 파티 수·보스·점령 비중·수량·기록이 비었을 때의 대체값. 전부 문서가 콘텐츠 표로 미룬 자리표시자다.
	public sealed class RegularSettings
	{
		public int MaxParties = 8;
		public readonly List<DangerCountWeights> PartyCounts = new List<DangerCountWeights>();
		public bool BossEnabled;                    // 보스 재공략 편성(보스 임무 절차는 후속 콘텐츠라 기본 꺼짐)
		public float BossBaseWeight = 3f;
		public float OccupyBaseWeight = 2f;
		public float OccupyExtraDestinationBonus = 0.2f;
		public float OccupyReportedFactor = 0.5f;
		public readonly List<float> BossPartyCountWeights = new List<float>();
		public int SuperiorMinParties = 3;          // 이 파티 수 이상이면 상위 지휘관을 한 명 지정한다
		public int MaxOccupyBases = 2;              // 주둔 거점 상한(코어 점령 14장) — 새 점령 파티는 상한 안에서만
		public float FallbackDanger = 50f;          // 외부에 기록된 위험도·흥미도가 아직 비었을 때 쓰는 대체값(대표 가중치의 전역 흥미도가 아직 스텁)
		public float FallbackInterest = 50f;
		public float LootInterest = 10f;            // 미회수 대상 하나의 기록 흥미도(자리표시자)
		public int Tiles = 40, RoomExtra = 1, RoomBaseCap = 1, Kills = 5, SpecificKills = 3, Recovers = 1;
	}

	// 점령 충원 설정(4장) — 거점 정원은 콘텐츠 표(위험도별 거점 수·정원)가 정할 값이라 자리표시자를 둔다.
	public sealed class GarrisonSettings
	{
		public int CapacityPerBase;            // 0이면 처음 출격 인원(코어 점령 14장의 기존 자리표시자)
		public bool ExternalReinforcementEnabled = true;
	}

	// 컨셉·클래스·튜토리얼·정규 설정 — Assets/Data/party_composition.json에서 읽는다(v0.9). json의 수치는 전부 자리표시자다.
	public static class PartyCompositionTable
	{
#pragma warning disable CS0649 // JsonUtility가 리플렉션으로 채운다
		[Serializable] class JKV { public string key; public float value; }
		[Serializable] class JUnit { public string unitType; public float weight; public bool healerPrimary; public float strongWeight; }
		[Serializable] class JClass { public string name; public JUnit[] units; }
		[Serializable] class JSize { public int size; public float weight; }
		[Serializable] class JDangerRatios { public float danger; public JKV[] values; }
		[Serializable] class JDangerValue { public float danger; public float value; }
		[Serializable] class JCombo { public string[] classes; public float weight; }
		[Serializable] class JConcept
		{
			public string concept; public bool enabled; public float unlockDanger; public int minSize; public bool allowSingleMember; public float weight;
			public JSize[] sizes; public float singleWeight; public float skewedWeight; public float mixedWeight;
			public JKV[] missionWeights; public JDangerRatios[] classRatios; public JCombo[] coMainCombos; public float coMainChance; public JDangerValue[] strongRatio;
		}
		[Serializable] class JCountWeights { public float danger; public float[] weights; }
		[Serializable] class JTutorialUnit { public string unitType; public int count; }
		[Serializable] class JTutorialParty
		{
			public string name; public string concept; public string mission; public bool leaderless; public float initialLeaderMin; public float initialLeaderMax; public string leaderUnitType;
			public JTutorialUnit[] members; public int tiles; public int rooms; public int kills; public int recovers;
		}
		[Serializable] class JTutorialWave { public JTutorialParty[] parties; public bool endsTutorial; public bool requiresActivatedCore; }
		[Serializable] class JRegular
		{
			public int maxParties; public JCountWeights[] partyCounts; public bool bossEnabled; public float bossBaseWeight; public float occupyBaseWeight;
			public float occupyExtraDestinationBonus; public float occupyReportedFactor; public float[] bossPartyCountWeights; public int superiorMinParties; public int maxOccupyBases;
			public float fallbackDanger; public float fallbackInterest; public float lootInterest;
			public int tiles; public int roomExtra; public int roomBaseCap; public int kills; public int specificKills; public int recovers;
		}
		[Serializable] class JGarrison { public int capacityPerBase; public bool externalReinforcementDisabled; }
		[Serializable] class JDatabase
		{
			public JTutorialWave[] tutorial; public JRegular regular; public JClass[] classes; public JConcept[] concepts; public JGarrison garrison;
			public MissionRulesData missionResults;
		}
#pragma warning restore CS0649

		public static IReadOnlyList<TutorialWaveDef> Tutorial { get { EnsureLoaded(); return _tutorial; } }
		public static RegularSettings Regular { get { EnsureLoaded(); return _regular; } }
		public static IReadOnlyDictionary<string, ClassDef> Classes { get { EnsureLoaded(); return _classes; } }
		public static IReadOnlyList<ConceptDef> Concepts { get { EnsureLoaded(); return _concepts; } }
		public static GarrisonSettings Garrison { get { EnsureLoaded(); return _garrison; } }
		public static MissionRulesData MissionResults { get { EnsureLoaded(); return _missionResults; } }

		static List<TutorialWaveDef> _tutorial;
		static RegularSettings _regular;
		static Dictionary<string, ClassDef> _classes;
		static List<ConceptDef> _concepts;
		static GarrisonSettings _garrison;
		static MissionRulesData _missionResults;

		static void EnsureLoaded()
		{
			if (_concepts == null) Apply(DataTableSource.ReadInEditMode(AssetKeys.PartyComposition));
		}

		public static async UniTask LoadAsync() => Apply(await DataTableSource.LoadTextAsync(AssetKeys.PartyComposition));

		static void Apply(string json)
		{
			if (json == null) LogHelper.Error(LogHelper.GAME, $"[PartyCompositionTable] '{AssetKeys.PartyComposition}'를 읽지 못해 편성 계획을 만들 수 없습니다 — 인류 웨이브가 출발하지 않습니다.");
			LoadFromJson(json ?? "{}");
		}

		public static ConceptDef FindConcept(PartyConcept concept)
		{
			foreach (var c in Concepts) if (c.Concept == concept) return c;
			return null;
		}

		// 테스트와 로드가 함께 쓴다. 파싱에 실패한 항목은 건너뛰고 경고만 남긴다.
		public static void LoadFromJson(string json)
		{
			_tutorial = new List<TutorialWaveDef>();
			_regular = new RegularSettings();
			_classes = new Dictionary<string, ClassDef>();
			_concepts = new List<ConceptDef>();
			_garrison = new GarrisonSettings();
			_missionResults = MissionRules.Normalize(null);
			var db = JsonUtility.FromJson<JDatabase>(json);
			if (db == null) return;
			_missionResults = MissionRules.Normalize(db.missionResults);

			if (db.classes != null)
				foreach (var c in db.classes)
					if (c != null && !string.IsNullOrEmpty(c.name)) _classes[c.name] = ParseClass(c);

			if (db.regular != null) ParseRegular(db.regular);
			if (db.concepts != null)
				foreach (var c in db.concepts)
					if (c != null && TryParseConcept(c, out ConceptDef def)) _concepts.Add(def);
			if (db.tutorial != null)
				foreach (var w in db.tutorial)
					if (w != null) _tutorial.Add(ParseTutorialWave(w));
			if (db.garrison != null)
			{
				_garrison.CapacityPerBase = Mathf.Max(0, db.garrison.capacityPerBase);
				_garrison.ExternalReinforcementEnabled = !db.garrison.externalReinforcementDisabled;
			}
		}

		static ClassDef ParseClass(JClass c)
		{
			var def = new ClassDef { Name = c.name };
			if (c.units != null)
				foreach (var u in c.units)
					if (u != null && !string.IsNullOrEmpty(u.unitType))
						def.Units.Add(new ClassUnit { UnitType = u.unitType, Weight = u.weight > 0f ? u.weight : 1f, HealerPrimary = u.healerPrimary, StrongWeight = Mathf.Max(0f, u.strongWeight) });
			return def;
		}

		static void ParseRegular(JRegular r)
		{
			if (r.maxParties > 0) _regular.MaxParties = r.maxParties;
			if (r.partyCounts != null)
				foreach (var row in r.partyCounts)
				{
					if (row == null || row.weights == null) continue;
					var a = new DangerCountWeights { Danger = row.danger };
					a.Weights.AddRange(row.weights);
					_regular.PartyCounts.Add(a);
				}
			_regular.PartyCounts.Sort((a, b) => a.Danger.CompareTo(b.Danger));
			_regular.BossEnabled = r.bossEnabled;
			if (r.bossBaseWeight > 0f) _regular.BossBaseWeight = r.bossBaseWeight;
			if (r.occupyBaseWeight > 0f) _regular.OccupyBaseWeight = r.occupyBaseWeight;
			if (r.occupyExtraDestinationBonus > 0f) _regular.OccupyExtraDestinationBonus = r.occupyExtraDestinationBonus;
			if (r.occupyReportedFactor > 0f) _regular.OccupyReportedFactor = Mathf.Clamp01(r.occupyReportedFactor);
			if (r.bossPartyCountWeights != null) _regular.BossPartyCountWeights.AddRange(r.bossPartyCountWeights);
			if (r.superiorMinParties > 0) _regular.SuperiorMinParties = r.superiorMinParties;
			if (r.maxOccupyBases > 0) _regular.MaxOccupyBases = r.maxOccupyBases;
			if (r.fallbackDanger > 0f) _regular.FallbackDanger = r.fallbackDanger;
			if (r.fallbackInterest > 0f) _regular.FallbackInterest = r.fallbackInterest;
			if (r.lootInterest > 0f) _regular.LootInterest = r.lootInterest;
			if (r.tiles > 0) _regular.Tiles = r.tiles;
			if (r.roomExtra >= 0 && r.roomBaseCap >= 0 && (r.roomExtra > 0 || r.roomBaseCap > 0)) { _regular.RoomExtra = r.roomExtra; _regular.RoomBaseCap = r.roomBaseCap; }
			if (r.kills > 0) _regular.Kills = r.kills;
			if (r.specificKills > 0) _regular.SpecificKills = r.specificKills;
			if (r.recovers > 0) _regular.Recovers = r.recovers;
		}

		static bool TryParseConcept(JConcept c, out ConceptDef def)
		{
			def = null;
			if (!Enum.TryParse(c.concept, out PartyConcept parsed))
			{
				LogHelper.Warning(LogHelper.GAME, $"[PartyCompositionTable] 알 수 없는 컨셉 '{c.concept}'");
				return false;
			}
			def = new ConceptDef
			{
				Concept = parsed, Enabled = c.enabled, UnlockDanger = Mathf.Max(0f, c.unlockDanger), MinSize = c.minSize > 0 ? c.minSize : 2,
				AllowSingleMember = c.allowSingleMember, Weight = c.weight > 0f ? c.weight : 1f,
				SingleWeight = c.singleWeight, SkewedWeight = c.skewedWeight, MixedWeight = c.mixedWeight, CoMainChance = Mathf.Clamp01(c.coMainChance),
			};
			if (c.singleWeight <= 0f && c.skewedWeight <= 0f && c.mixedWeight <= 0f) { def.SingleWeight = def.SkewedWeight = def.MixedWeight = 1f; } // 유형 비중을 안 적으면 균등

			if (c.sizes != null)
				foreach (var s in c.sizes)
					if (s != null && s.size > 0) def.Sizes.Add(new SizeOption { Size = s.size, Weight = s.weight > 0f ? s.weight : 1f });
			if (c.missionWeights != null)
				foreach (var kv in c.missionWeights)
				{
					if (kv == null) continue;
					if (Enum.TryParse(kv.key, out MissionKind kind)) def.MissionWeights[kind] = Mathf.Max(0f, kv.value);
					else LogHelper.Warning(LogHelper.GAME, $"[PartyCompositionTable] 컨셉 '{c.concept}'의 알 수 없는 임무 '{kv.key}'");
				}
			if (c.classRatios != null)
				foreach (var row in c.classRatios)
				{
					if (row == null || row.values == null) continue;
					var ratios = new DangerRatios { Danger = row.danger };
					foreach (var kv in row.values) if (kv != null && !string.IsNullOrEmpty(kv.key)) ratios.Values[kv.key] = kv.value;
					def.ClassRatios.Add(ratios);
				}
			def.ClassRatios.Sort((a, b) => a.Danger.CompareTo(b.Danger));
			if (c.coMainCombos != null)
				foreach (var combo in c.coMainCombos)
				{
					if (combo?.classes == null || combo.classes.Length < 2) continue;
					var def2 = new CoMainCombo { Weight = combo.weight > 0f ? combo.weight : 1f };
					def2.Classes.AddRange(combo.classes);
					def.CoMainCombos.Add(def2);
				}
			if (c.strongRatio != null)
				foreach (var v in c.strongRatio) if (v != null) def.StrongRatio.Add(new DangerValue(v.danger, Mathf.Clamp01(v.value)));
			def.StrongRatio.Sort((a, b) => a.Danger.CompareTo(b.Danger));
			return true;
		}

		static TutorialWaveDef ParseTutorialWave(JTutorialWave w)
		{
			var wave = new TutorialWaveDef { EndsTutorial = w.endsTutorial, RequiresActivatedCore = w.requiresActivatedCore };
			if (w.parties == null) return wave;
			foreach (var p in w.parties)
			{
				if (p == null) continue;
				var party = new TutorialPartyDef
				{
					Name = string.IsNullOrEmpty(p.name) ? "튜토리얼 파티" : p.name, Leaderless = p.leaderless,
					InitialLeaderMin = Mathf.Max(0f, p.initialLeaderMin), InitialLeaderMax = Mathf.Max(0f, p.initialLeaderMax), LeaderUnitType = p.leaderUnitType,
					Tiles = p.tiles, Rooms = p.rooms, Kills = p.kills, Recovers = p.recovers,
				};
				if (!Enum.TryParse(p.concept, out party.Concept)) { LogHelper.Warning(LogHelper.GAME, $"[PartyCompositionTable] 튜토리얼의 알 수 없는 컨셉 '{p.concept}'"); continue; }
				if (!string.IsNullOrEmpty(p.mission) && !Enum.TryParse(p.mission, out party.Mission)) { LogHelper.Warning(LogHelper.GAME, $"[PartyCompositionTable] 튜토리얼의 알 수 없는 임무 '{p.mission}'"); continue; }
				if (p.members != null)
					foreach (var m in p.members)
						if (m != null && !string.IsNullOrEmpty(m.unitType) && m.count > 0) party.Members.Add(new UnitCount(m.unitType, m.count));
				if (party.Members.Count > 0) wave.Parties.Add(party);
			}
			return wave;
		}

		public static void ResetForTests()
		{
			_tutorial = null; _regular = null; _classes = null; _concepts = null; _garrison = null;
		}
	}
}
