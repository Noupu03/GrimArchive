using System;
using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 편성 입력 스냅샷 — PartyPlanContextBuilder가 세션에서 모은다. 위험도·흥미도·방·회수물·몬스터 종류는 "외부에 기록된" 값이다(편성 시점의 지도·기록, 파티 구성 v0.9 3-3).
	public sealed class PlannerContext
	{
		public int NextWaveNumber;
		public float Danger;                      // 현재 위험도(외부 기록, 비었으면 호출부가 대체값)
		public float Interest;
		public bool CoreActivated;                // 목표 층 코어의 완전 활성화 이력
		public bool HumanBaseExists;
		public int KnownNormalRooms;              // 기록된 일반 방 수
		public int UnfinishedNormalRooms;         // 미완료 일반 방 수(알려진 보스방 제외)
		public float RecoverableInterest;         // 회수 가능한 미회수 대상의 기록 흥미도 합
		public float TotalInterest;
		public readonly Dictionary<string, float> SpeciesDanger = new Dictionary<string, float>(); // 종류별 기록 위험도 합(소탕 가능 종류)
		public bool AllWipedException;            // 종류 기록 없이 전멸이 확인됨
		public int[] MissionStages;               // 종류별 달성 단계(MissionTrack 순) — 있으면 임무 수량을 단계 표에서 정한다(임무 결과 명세). 없으면 party_composition.json의 고정 수량
		public bool SharedGeneralMission;         // true면 일반 파티 전원에 같은 임무(예전 방식). 기본은 파티마다 따로 추첨한다
		public bool BossNeeded;                   // 보스 재공략이 필요하다
		public int OccupyDestinations;            // 새 점령 파티가 필요한 신규 목적지 수
		public bool OccupyProgressReported;       // 복귀자가 외부에 보고한 점령 진척이 있다
		public bool ExternalReinforcementDue;     // 이번 정규 침공이 외부 충원 주기(같은 컨셉 첫 건설 시작 뒤 2회마다)다
		public PartyConcept GarrisonConcept;      // 충원을 받는 점령 병력의 컨셉
		public readonly List<GarrisonSlot> FrontGarrisons = new List<GarrisonSlot>();
		public readonly List<GarrisonSlot> RearGarrisons = new List<GarrisonSlot>();
		// 주둔 거점 하나의 (방 층, 방 번호) — GarrisonSlot.Id로 조회한다.
		public readonly Dictionary<int, (int floor, int roomId)> GarrisonRooms = new Dictionary<int, (int, int)>();
	}

	// 튜토리얼 편성표와 정규 침공의 출발 편성(파티 구성 v0.9 2·3·4장). 표와 컨텍스트만 읽는 순수 계산이다(세션 조회는 PartyPlanContextBuilder).
	public static class PartyPlanner
	{
		// 유닛 종류 하나의 인구수 — 테스트는 기본값(1), 런타임은 PartyPlanContextBuilder가 유닛 데이터로 바꿔 끼운다.
		public static Func<string, int> PopulationOf = unitType => 1;

		// ── 튜토리얼 ──

		// 1층 튜토리얼의 첫 인류부터 첫 점령 파티까지는 기획자가 정한 회차별 구성을 쓴다(1-1·2-8). index가 표 끝을 넘으면 null — 튜토리얼이 끝났다.
		// advance가 false면 이번 회차는 조건(코어 활성화 전의 점령 파티)이 안 맞아 직전 회차 구성을 되풀이한 것이라 호출부가 회차를 올리지 않는다.
		public static WavePlan BuildTutorialPlan(int index, PlannerContext ctx, out bool advance)
		{
			advance = true;
			var table = PartyCompositionTable.Tutorial;
			if (index < 0 || index >= table.Count) return null;

			TutorialWaveDef wave = table[index];
			if (wave.RequiresActivatedCore && !ctx.CoreActivated)
			{
				if (index == 0) return null;
				advance = false;
				wave = table[index - 1]; // 첫 점령 파티는 코어 완전 활성화 뒤에만 출발하므로 그때까지는 직전 회차를 되풀이한다
			}

			var plan = new WavePlan { WaveNumber = ctx.NextWaveNumber, IsTutorial = true };
			foreach (var def in wave.Parties) plan.Parties.Add(BuildTutorialParty(def, ctx));
			return plan.Parties.Count > 0 ? plan : null;
		}

		static PartyPlan BuildTutorialParty(TutorialPartyDef def, PlannerContext ctx)
		{
			var party = new PartyPlan
			{
				Name = def.Name, Concept = def.Concept, Mission = def.Mission, Kind = KindOf(def.Mission), IsTutorial = true,
				IsIndependent = def.Leaderless, InitialLeaderMinLeadership = def.InitialLeaderMin, InitialLeaderMaxLeadership = def.InitialLeaderMax, LeaderUnitType = def.LeaderUnitType,
			};
			party.Members.AddRange(def.Members);
			party.TargetSize = party.MemberTotal;
			party.HasFixedQuota = def.Tiles > 0 || def.Kills > 0 || def.Recovers > 0;
			if (!def.Leaderless) party.Quota = MakeQuota(party.Kind, ctx, def.Tiles, def.Rooms, def.Kills, def.Recovers);
			return party;
		}

		static MissionKind KindOf(PartyType type) => type switch
		{
			PartyType.Explore => MissionKind.Explore,
			PartyType.Recover => MissionKind.Recover,
			PartyType.MopUp => MissionKind.MopUpFixed,
			PartyType.Occupy => MissionKind.Occupy,
			PartyType.Boss => MissionKind.Boss,
			_ => MissionKind.CoreDestroy,
		};

		// 일반 임무 수량 — 발급 시 고정하고 진행 중 새 방을 발견해도 늘리지 않는다. 단계 표(MissionStages)가 있으면 그 값(탐색은 타일만 센다), 없으면 고정 자리표시자.
		static QuotaTargets MakeQuota(MissionKind kind, PlannerContext ctx, int tilesOverride = 0, int roomsOverride = 0, int killsOverride = 0, int recoversOverride = 0)
		{
			var r = PartyCompositionTable.Regular;
			int tiles, rooms, kills, recovers;
			if (ctx.MissionStages != null && MissionRules.TryGetTrack(kind, out MissionTrack track))
			{
				int target = MissionRules.TargetFor(kind, ctx.MissionStages[(int)track]);
				tiles = kills = recovers = target;
				rooms = 0; // 방 전체 확인은 집결·이동 기준이며 탐색 달성 수량에는 타일만 센다(3-1항)
			}
			else
			{
				tiles = r.Tiles;
				rooms = MissionQuotaMath.RoomRequirement(ctx.UnfinishedNormalRooms, r.RoomBaseCap, r.RoomExtra);
				kills = kind == MissionKind.MopUpSpecific ? r.SpecificKills : r.Kills;
				recovers = r.Recovers;
			}
			if (tilesOverride > 0) tiles = tilesOverride;
			if (roomsOverride > 0) rooms = roomsOverride;
			if (killsOverride > 0) kills = killsOverride;
			if (recoversOverride > 0) recovers = recoversOverride;
			return MissionQuotaMath.ForMission(kind.ToPartyType(), tiles, rooms, kills, recovers);
		}

		// ── 정규 침공 ──

		// 정규 침공 한 번의 출발 편성 — ①~② 전체 파티 수 → ③~④ 보스·새 점령 우선 + 일반 임무(파티마다) → ⑤ 컨셉·인원·유형·클래스 → ⑥ 강한 유닛 → ⑦ 유닛 확정 → 외부 충원.
		// 컨셉 연속 출발 기록(⑧)은 실제 출발 때 호출부가 남긴다 — 여기서는 기록을 복사해 같은 침공의 앞 파티 결과만 바로 반영한다. 만들 수 없으면(표가 비었거나 컨셉이 없음) null.
		public static WavePlan BuildRegularPlan(PlannerContext ctx, ConceptHistory history, PartyType? forcedMission, Func<float> rand)
		{
			var settings = PartyCompositionTable.Regular;
			float danger = PartyDangerMath.WholeDanger(ctx.Danger);
			var plan = new WavePlan { WaveNumber = ctx.NextWaveNumber };

			var kinds = ChooseMissionKinds(ctx, settings, danger, forcedMission, rand);
			if (kinds.Count == 0) return null;

			var working = history != null ? history.Clone() : new ConceptHistory();
			var built = new List<BuiltParty>();
			var nameCounts = new Dictionary<string, int>();
			foreach (var kind in kinds)
			{
				BuiltParty party = BuildParty(kind, ctx, danger, working, rand);
				if (party == null) continue;
				string baseName = $"{party.Plan.Concept.ToKorean()} {party.Plan.Mission.ToKorean()} 파티";
				nameCounts[baseName] = nameCounts.TryGetValue(baseName, out int n) ? n + 1 : 1;
				party.Plan.Name = nameCounts[baseName] > 1 ? $"{baseName} {nameCounts[baseName]}" : baseName;
				built.Add(party);
			}
			if (built.Count == 0) return null;

			AssignStrongUnits(built, ctx, settings, danger, rand);
			foreach (var b in built)
			{
				b.Plan.Members.Clear();
				b.Plan.Members.AddRange(Aggregate(b.Members));
				b.Plan.TargetSize = b.Members.Count;
				plan.Parties.Add(b.Plan);
			}

			if (plan.Parties.Count >= settings.SuperiorMinParties) plan.Parties[0].HasSuperiorCommander = true;
			AttachReinforcements(plan, ctx, rand);
			return plan;
		}

		sealed class BuiltParty
		{
			public PartyPlan Plan;
			public ConceptDef Concept;
			public List<PlannedMember> Members;
		}

		// ①~④ — 출발 파티 수를 정하고 보스 재공략·새 점령을 먼저 배정한 뒤, 남은 일반 파티마다 일반 임무를 따로 추첨한다(임무 결과 명세 1장, 사용자 확정 2026-12-11).
		static List<MissionKind> ChooseMissionKinds(PlannerContext ctx, RegularSettings settings, float danger, PartyType? forcedMission, Func<float> rand)
		{
			var kinds = new List<MissionKind>();
			if (forcedMission.HasValue) // 사건이 임무를 지정하면 그 결과를 쓴다(자격과 무관, 1파티)
			{
				kinds.Add(KindOf(forcedMission.Value));
				return kinds;
			}

			int total = settings.PartyCounts.Count > 0 ? PartyCountMath.Pick(settings.PartyCounts, danger, rand, settings.MaxParties) : 1;
			var priority = PriorityMissionMath.Assign(new PriorityMissionContext
			{
				TotalParties = total,
				BossNeeded = settings.BossEnabled && ctx.BossNeeded,
				OccupyDestinations = ctx.CoreActivated ? ctx.OccupyDestinations : 0,
				OccupyProgressReported = ctx.OccupyProgressReported,
				BossBaseWeight = settings.BossBaseWeight,
				OccupyBaseWeight = settings.OccupyBaseWeight,
				OccupyExtraDestinationBonus = settings.OccupyExtraDestinationBonus,
				ReportedProgressFactor = settings.OccupyReportedFactor,
				BossPartyCountWeights = settings.BossPartyCountWeights,
			}, rand);

			for (int i = 0; i < priority.Boss; i++) kinds.Add(MissionKind.Boss);
			for (int i = 0; i < priority.Occupy; i++) kinds.Add(MissionKind.Occupy);
			if (priority.General > 0)
			{
				MissionKind general = PickGeneralMission(ctx, settings, rand);
				for (int i = 0; i < priority.General; i++)
				{
					if (i > 0 && !ctx.SharedGeneralMission) general = PickGeneralMission(ctx, settings, rand);
					kinds.Add(general);
				}
			}
			return kinds;
		}

		// 3-3 일반 임무 확률 — 던전 위험도·흥미도와 기록된 방·회수물·몬스터 종류로 4종의 비중을 구해 한 번 추첨한다. 발급할 수 있는 일반 임무가 없으면 탐색.
		static MissionKind PickGeneralMission(PlannerContext ctx, RegularSettings settings, Func<float> rand)
		{
			float total = 0f, max = 0f;
			foreach (var kv in ctx.SpeciesDanger) { total += kv.Value; max = Mathf.Max(max, kv.Value); }

			var shares = GeneralMissionMath.Shares(new GeneralMissionContext
			{
				Danger = ctx.Danger, Interest = ctx.Interest,
				KnownNormalRooms = ctx.KnownNormalRooms, UnfinishedNormalRooms = ctx.UnfinishedNormalRooms,
				RecoverableInterest = ctx.RecoverableInterest, TotalInterest = Mathf.Max(ctx.TotalInterest, ctx.RecoverableInterest),
				MopUpDangerSum = total, MopUpSpeciesMax = max, HasSpeciesRecords = ctx.SpeciesDanger.Count > 0, AllWipedException = ctx.AllWipedException,
			});
			if (shares.Count == 0) return MissionKind.Explore;

			var list = new List<(MissionKind kind, float share)>();
			foreach (var kv in shares) list.Add((kv.Key, kv.Value));
			return PartyRandom.PickWeighted(list, e => e.share, rand).kind;
		}

		// ⑤~⑦ 한 파티 — 임무를 수행할 수 있는 컨셉을 연속 출현 보정으로 고르고, 구성이 불가능한 컨셉은 후보에서 제외해 다시 고른다.
		static BuiltParty BuildParty(MissionKind kind, PlannerContext ctx, float danger, ConceptHistory working, Func<float> rand)
		{
			var classes = PartyCompositionTable.Classes;
			var candidates = new List<(PartyConcept concept, float baseWeight)>();
			foreach (var c in PartyCompositionTable.Concepts)
				if (c.Enabled && c.UnlockDanger <= danger && c.Sizes.Count > 0 && c.MissionWeight(kind) > 0f) candidates.Add((c.Concept, c.MissionWeight(kind)));

			while (candidates.Count > 0)
			{
				if (!PartyConceptSelector.TryPick(candidates, working, rand, out PartyConcept picked, out bool forcedSingle)) return null;
				ConceptDef def = PartyCompositionTable.FindConcept(picked);
				if (def != null && PartyShapeMath.TryBuildShape(def, classes, danger, rand, out PartyShape shape)
					&& PartyShapeMath.TryPickUnits(shape, classes, rand, out List<PlannedMember> members))
				{
					working.RecordDeparture(picked, forcedSingle);
					var plan = new PartyPlan { Concept = picked, Mission = kind.ToPartyType(), Kind = kind, TargetSize = members.Count, ConceptWasForced = forcedSingle };
					plan.Quota = MakeQuota(kind, ctx);
					if (kind == MissionKind.MopUpSpecific) plan.TargetSpecies = PickSpecies(ctx, rand);
					return new BuiltParty { Plan = plan, Concept = def, Members = members };
				}
				candidates.RemoveAll(c => c.concept == picked); // 허용된 모든 인원으로도 구성을 완성할 수 없는 컨셉은 이번 후보에서 제외
			}
			return null;
		}

		// 특정 몬스터 소탕의 실제 종류 — 가능한 종류별 기록 위험도 합에 비례해 추첨하고, 합이 모두 0이면 균등 추첨한다(9-2항).
		static string PickSpecies(PlannerContext ctx, Func<float> rand)
		{
			bool anyPositive = false;
			foreach (var kv in ctx.SpeciesDanger) anyPositive |= kv.Value > 0f;

			var list = new List<(string species, float danger)>();
			foreach (var kv in ctx.SpeciesDanger)
			{
				float weight = anyPositive ? kv.Value : 1f; // 위험도 합이 모두 0이면 균등
				if (weight > 0f) list.Add((kv.Key, weight));
			}
			return list.Count == 0 ? null : PartyRandom.PickWeighted(list, e => e.danger, rand).species;
		}

		// ⑥ 침공 전체의 강한 유닛 — 목표 인원을 한 번 정수화해 파티별 빈자리의 후보 비율대로 배분하고, 고른 자리를 그 클래스의 강한 후보 종류로 바꾼다.
		static void AssignStrongUnits(List<BuiltParty> built, PlannerContext ctx, RegularSettings settings, float danger, Func<float> rand)
		{
			var classes = PartyCompositionTable.Classes;
			var concepts = new List<(float, IReadOnlyList<SizeOption>)>();
			float ratioSum = 0f, weightSum = 0f;
			foreach (var c in PartyCompositionTable.Concepts)
			{
				if (!c.Enabled || c.UnlockDanger > danger) continue;
				concepts.Add((c.Weight, c.Sizes));
				ratioSum += c.Weight * PartyDangerMath.Evaluate(c.StrongRatio, danger);
				weightSum += c.Weight;
			}
			float ratio = weightSum > 0f ? ratioSum / weightSum : 0f;
			if (ratio <= 0f) return;

			var counts = PartyCountMath.Evaluate(settings.PartyCounts, danger);
			int minParties = 1, maxParties = Mathf.Max(1, built.Count);
			for (int i = 0; i < counts.Count; i++) if (counts[i] > 0f) { minParties = i + 1; break; }
			for (int i = counts.Count - 1; i >= 0; i--) if (counts[i] > 0f) { maxParties = Mathf.Min(i + 1, settings.MaxParties); break; }

			float baseTarget = StrongUnitMath.BaseTarget(StrongUnitMath.ExpectedPartySize(concepts) * minParties, ratio);
			int target = PartyDangerMath.RollRounded(StrongUnitMath.ScaledTarget(baseTarget, built.Count, minParties, maxParties), rand);
			if (target <= 0) return;

			var slots = new List<IReadOnlyList<float>>(built.Count);
			foreach (var b in built)
			{
				var r = new float[b.Members.Count];
				for (int i = 0; i < r.Length; i++) r[i] = StrongCandidateRatio(classes, b.Members[i].ClassName);
				slots.Add(r);
			}

			var picks = StrongUnitMath.Allocate(target, slots, rand);
			for (int p = 0; p < built.Count; p++)
				foreach (int slot in picks[p])
				{
					PlannedMember m = built[p].Members[slot];
					m.UnitType = PickStrongType(classes, m.ClassName, m.UnitType, rand);
					m.Strong = true;
					built[p].Members[slot] = m;
				}
		}

		// 클래스 안의 강한 후보 비율 = 강한 후보 비중 합 ÷ 전체 비중 합(0이면 이 자리는 강한 유닛이 될 수 없다).
		static float StrongCandidateRatio(IReadOnlyDictionary<string, ClassDef> classes, string className)
		{
			if (!classes.TryGetValue(className, out ClassDef cls)) return 0f;
			float strong = 0f, all = 0f;
			foreach (var u in cls.Units) { all += u.Weight; strong += u.StrongWeight; }
			return all > 0f ? strong / all : 0f;
		}

		static string PickStrongType(IReadOnlyDictionary<string, ClassDef> classes, string className, string current, Func<float> rand)
		{
			if (!classes.TryGetValue(className, out ClassDef cls)) return current;
			var pool = new List<ClassUnit>();
			foreach (var u in cls.Units) if (u.StrongWeight > 0f) pool.Add(u);
			return pool.Count == 0 ? current : PartyRandom.PickWeighted(pool, u => u.StrongWeight, rand).UnitType;
		}

		static List<UnitCount> Aggregate(IReadOnlyList<PlannedMember> members)
		{
			var order = new List<(string type, bool strong)>();
			var counts = new Dictionary<(string, bool), int>();
			foreach (var m in members)
			{
				var key = (m.UnitType, m.Strong);
				if (!counts.ContainsKey(key)) { counts[key] = 0; order.Add(key); }
				counts[key]++;
			}
			var result = new List<UnitCount>(order.Count);
			foreach (var key in order) result.Add(new UnitCount(key.type, counts[key], key.strong));
			return result;
		}

		// 외부 충원 — 같은 컨셉 첫 주둔 거점 건설 시작 뒤 정규 침공 2회마다, 같은 컨셉 거점 정원 합계의 20% 한도 안에서 전방 → 후방 순으로. 충원병은 같은 컨셉의 정규 파티가 함께 데려가고(없으면 첫 파티, 4-4 동행 원정),
		// 원정 인원·등급을 줄이지 않는다. 합류 목적지는 거점마다 따로이고 도착한 순서대로 점령 병력에 편입한다.
		static void AttachReinforcements(WavePlan plan, PlannerContext ctx, Func<float> rand)
		{
			if (!ctx.ExternalReinforcementDue || !PartyCompositionTable.Garrison.ExternalReinforcementEnabled || ctx.FrontGarrisons.Count + ctx.RearGarrisons.Count == 0) return;

			int capacity = 0, shortfall = 0;
			foreach (var g in ctx.FrontGarrisons) { capacity += g.Capacity; shortfall += g.Shortfall; }
			foreach (var g in ctx.RearGarrisons) { capacity += g.Capacity; shortfall += g.Shortfall; }
			int limit = ReinforcementMath.ExternalLimit(capacity, shortfall);
			if (limit <= 0) return;

			var classes = PartyCompositionTable.Classes;
			var orders = ReinforcementMath.PlanExternal(ctx.FrontGarrisons, ctx.RearGarrisons, limit,
				(garrison, cls, room) =>
				{
					if (!classes.TryGetValue(cls, out ClassDef def)) return null;
					var pool = new List<(ClassUnit unit, int pop)>();
					foreach (var u in def.Units) if (u.Weight > 0f && PopulationOf(u.UnitType) <= room) pool.Add((u, PopulationOf(u.UnitType)));
					if (pool.Count == 0) return null;
					var pick = PartyRandom.PickWeighted(pool, e => e.unit.Weight, rand);
					return (pick.unit.UnitType, pick.pop);
				}, rand);
			if (orders.Count == 0) return;

			PartyPlan carrier = plan.Parties.Find(p => p.Concept == ctx.GarrisonConcept) ?? plan.Parties[0];
			foreach (var o in orders)
			{
				ctx.GarrisonRooms.TryGetValue(o.Garrison.Id, out var room);
				carrier.Reinforcements.Add(new ReinforcementPlan { GarrisonFloor = room.floor, GarrisonRoomId = room.roomId, ClassName = o.ClassName, UnitType = o.UnitType, Population = o.Population });
			}
		}
	}
}
