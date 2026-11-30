using UnityEngine;

namespace GrimArchive.Wave
{
	// 한 웨이브에서 추적 중인 원정 파티 하나의 진행 상태. 정규 침공은 파티 1~8개가 함께 출발하므로(파티 구성 v0.9 2-5) 퇴각·잔해·문 찾기처럼 파티마다 따로 흐르는 상태를 파티별로 둔다.
	// 목표 방(보스방)과 탈출 지점은 웨이브 전체가 공유한다(HumanWaveManager).
	public sealed class WaveRun
	{
		public Party Party;
		public PartyPlan Plan;                 // 계획 없이 만든 파티(수동 WaveData)는 null

		// 웨이브 승리 조건(코어 파괴 → 잔해 획득 → 반출)을 파티가 달성해 퇴각 단계에 들어갔는가 — 잔해 운반자가 죽으면 다시 풀린다.
		public bool Retreating;
		// 이 웨이브 시작 시점까지 반출된 잔해 수 — 이보다 늘었으면 이번 웨이브에서 반출에 성공한 것이다.
		public int SalvageExportsAtStart;

		// 방 이동 결정 로그 폭주 방지 — "다음 문을 모름"은 상태가 바뀔 때 한 번만, 코어 경로의 반복 발행은 일정 간격으로만 남긴다.
		public bool DoorSearchLogged;
		// 리더가 방 안에서 다음 이동 문을 못 찾기 시작한 시각(음수 = 찾는 중 아님) — 오래 못 찾으면 리더의 개인 탐색 방 제한을 푼다(Party.LeaderMayExploreBeyondRoom).
		public float DoorSearchSince = -1f;
		public float NextCoreAdvanceLogTime;
		public float NextDoorApproachCheckTime;

		public bool Ended;
		public bool Succeeded;
		public bool HandedOff;                 // 점령 병력으로 넘겨 던전에 그대로 남는다
	}
}
