using System.Collections.Generic;
using UnityEngine;

namespace GrimArchive.Wave
{
	// 세션에서 편성 입력을 모은다 — 조회만 하고 상태를 바꾸지 않는다. 위험도·흥미도·방·회수물·몬스터 종류는 "외부에 기록된" 값이어야 하지만 전역 기록 API가 아직 부분적이라(HumanKnowledgeBase.GetDungeonInterest는 0 스텁)
	// 비어 있으면 json의 대체값(regular.fallbackDanger/fallbackInterest)을 쓰고, 회수물·몬스터 종류는 던전의 현재 상태로 근사한다(구현현황 문서의 '근사' 항목).
	public static class PartyPlanContextBuilder
	{
		public static PlannerContext Build(GameSession session, HumanKnowledgeBase knowledge, int nextWaveNumber, int targetFloor, IReadOnlyList<Human> survivors, int regularInvasionsDeparted)
		{
			var settings = PartyCompositionTable.Regular;
			var ctx = new PlannerContext { NextWaveNumber = nextWaveNumber };

			float danger = knowledge != null ? knowledge.GetDungeonDanger() : 0f;
			float interest = knowledge != null ? knowledge.GetDungeonInterest() : 0f;
			ctx.Danger = danger > 0f ? danger : settings.FallbackDanger;
			ctx.Interest = interest > 0f ? interest : settings.FallbackInterest;
			if (MissionSystem.Enabled) ctx.MissionStages = session?.Missions.StageSnapshot() ?? new int[3];
			else ctx.SharedGeneralMission = true;
			if (session == null) return ctx;

			ctx.CoreActivated = session.Core != null && session.Core.IsFloorCoreEverActivated(targetFloor)
				&& FloorOneWaves.OccupyAllowed(regularInvasionsDeparted); // 1층: 코어 잔해 반출 뒤 3번째 정규 침공부터 점령(방별설계 5장)
			CountRooms(session, targetFloor, survivors, ctx);
			CollectLoot(session, targetFloor, settings, ctx);
			CollectSpecies(session, targetFloor, ctx);
			ctx.BossNeeded = BossAlive(session, targetFloor);

			OccupationSystem occupation = session.Occupation;
			if (occupation != null)
			{
				ctx.OccupyDestinations = occupation.NewOccupationSlots(settings.MaxOccupyBases);
				occupation.CollectGarrisons(ctx);
				// 다음 정규 침공이 건설 시작 뒤 몇 번째인가 — 2회마다 외부 충원을 계산한다(사례 19).
				int next = regularInvasionsDeparted + 1;
				ctx.ExternalReinforcementDue = occupation.FirstConstructionInvasion >= 0
					&& ReinforcementMath.IsExternalCycle(next - occupation.FirstConstructionInvasion);
			}
			return ctx;
		}

		static void CountRooms(GameSession session, int floor, IReadOnlyList<Human> survivors, PlannerContext ctx)
		{
			if (session.allRooms == null) return;
			foreach (var room in session.allRooms)
			{
				if (room == null) continue;
				if (room.BaseStage != BaseStage.None) ctx.HumanBaseExists = true;
				if (room.Floor != floor || room.CoreObjectId != null) continue; // 알려진 보스방은 일반 방 수에 넣지 않는다
				ctx.KnownNormalRooms++;
				if (!IsExploredBySurvivor(room.RoomId, survivors)) ctx.UnfinishedNormalRooms++;
			}
		}

		// 회수 가능한 미회수 대상의 기록 흥미도 합 — 대상 하나의 흥미도는 자리표시자(regular.lootInterest)다.
		static void CollectLoot(GameSession session, int floor, RegularSettings settings, PlannerContext ctx)
		{
			if (session.objectGrid == null) return;
			int count = 0;
			foreach (var obj in session.objectGrid.Values)
				if (obj != null && !obj.IsCollected && obj.Position.z == floor && obj.Tags != null && obj.Tags.Exists(t => t.Contains("Loot"))) count++;
			ctx.RecoverableInterest = count * settings.LootInterest;
			ctx.TotalInterest = Mathf.Max(ctx.Interest, ctx.RecoverableInterest);
		}

		// 소탕 가능한 종류별 기록 위험도 합 — 목표 층에 살아 있는 몬스터를 종류별로 모은다(개체 하나의 위험도 = 유닛의 baseDanger, 없으면 1).
		static void CollectSpecies(GameSession session, int floor, PlannerContext ctx)
		{
			if (session.units == null) return;
			foreach (var u in session.units)
			{
				if (u == null || u is Human || u.hp <= 0f || u.currentFloor != floor || u.unitType == null) continue;
				string key = u.unitType.typeName;
				ctx.SpeciesDanger[key] = (ctx.SpeciesDanger.TryGetValue(key, out float d) ? d : 0f) + Mathf.Max(1f, u.baseDanger);
			}
		}

		// 보스가 살아 있어 인류가 못 들어가는 보스방이 있으면 재공략이 필요하다고 본다(보스 임무 절차는 후속 콘텐츠라 json의 regular.bossEnabled가 꺼져 있으면 쓰이지 않는다).
		static bool BossAlive(GameSession session, int floor)
		{
			if (session.allRooms == null) return false;
			foreach (var room in session.allRooms)
				if (room != null && room.Floor == floor && room.CoreObjectId != null && BossRoomAccess.IsClosedToHumans(session, room)) return true;
			return false;
		}

		static bool IsExploredBySurvivor(int roomId, IReadOnlyList<Human> survivors)
		{
			if (survivors == null) return false;
			foreach (var s in survivors)
				if (s != null && s.hp > 0f && s.personalMap != null && s.personalMap.IsRoomExploreComplete(roomId)) return true;
			return false;
		}
	}
}
