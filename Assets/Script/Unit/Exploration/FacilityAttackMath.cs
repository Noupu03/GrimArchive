using System.Collections.Generic;
using UnityEngine;

// 인류의 비전투 시설 공격(회의록 12.02, 행동경로 01·03·05 변경 요약) 순수 판정. 수치는 문서가 정하지 않아 전부 자리표시자다(구현현황 문서 참고).
//  - 탐색·회수·소탕 파티 모두 조사 정보를 확보한 비전투 시설을 공격할 수 있다. 각 대원이 리더 승인 없이 판단하고, 다른 파티와 같은 시설을 공격해도 소속은 유지한다.
//  - 공격 중에는 더 높은 점수의 시설을 발견해도 현재 대상을 유지한다. 회수 대상을 새로 고를 때는 이미 회수할 수 있는 물품을 먼저, 없으면 시설을 파괴한 뒤 회수한다.
public static class FacilityAttackMath
{
	// 문·코어 채널링과 같은 고정 초당 피해(사용자 확정 2026-12-03 "문·코어 공격과 같은 채널링") — 인원 수만큼 합산된다. 자리표시자.
	public const float DamagePerSecond = 20f;
	// 시설의 기본 흥미도 — 시설에는 흥미도 설정이 아직 없어 모두 같은 값으로 두고 거리만 점수를 가른다. 자리표시자.
	public const float FacilityInterest = 40f;
	// 이 시간(초) 동안 공격 행동이 한 번도 돌지 않았으면 중단된 것으로 보고 대상을 비운다(집결 명령·교전에 밀린 경우) — 다시 판단한다. 자리표시자.
	public const float StaleSeconds = 1.5f;
	// 공격 행동이 돈 뒤 채널링 피해를 허용하는 유예 시간(초) — 행동이 멈추면 곧 피해도 멈춘다.
	public const float ActiveGraceSeconds = 0.6f;
	// 시설 공격을 교전이 끊은 뒤의 전투 후 경계 시간(초) — 회의록 03 행동전환 "적과 전투가 끝나면 5초 경계 후 현재 임무를 다시 판단". 일반 전투 후 경계(기본 10초)와 다른 값이다.
	public const float PostCombatAlertSeconds = 5f;

	// 시설을 공격할 수 있는 파티 종류 — 탐색·회수·소탕 파티 모두(회의록). 점령·코어 파괴·보스 파티는 각자 임무가 있어 제외한다.
	public static bool CanPartyTypeAttackFacilities(PartyType type)
		=> type == PartyType.Explore || type == PartyType.Recover || type == PartyType.MopUp;

	// 점수 = 흥미도 ÷ (거리 + 1) — 같은 흥미도면 가까운 시설이 앞선다(행동경로 01 비전투 목표 점수와 같은 형태의 단순형).
	public static float Score(float interest, int distanceTiles) => interest / (Mathf.Max(0, distanceTiles) + 1f);

	public struct Candidate
	{
		public string Id;
		public int Distance;
	}

	// 현재 대상이 아직 유효하면 점수와 무관하게 유지하고(공격 중 더 높은 점수의 시설을 발견해도 바꾸지 않는다), 없을 때만 가장 높은 점수의 후보를 고른다. 후보가 없으면 null.
	public static string ChooseTarget(string currentTargetId, bool currentStillValid, IReadOnlyList<Candidate> candidates)
	{
		if (!string.IsNullOrEmpty(currentTargetId) && currentStillValid) return currentTargetId;
		string best = null;
		float bestScore = float.MinValue;
		if (candidates != null)
		{
			foreach (var c in candidates)
			{
				float s = Score(FacilityInterest, c.Distance);
				if (s > bestScore || (Mathf.Approximately(s, bestScore) && string.CompareOrdinal(c.Id, best) < 0)) { bestScore = s; best = c.Id; }
			}
		}
		return best;
	}

	// 공격 행동이 최근에 돌았는가(중단되지 않았는가).
	public static bool IsActive(float now, float activeUntil) => now <= activeUntil;

	// 마지막으로 돈 뒤 StaleSeconds가 지났으면 중단된 것이다.
	public static bool IsStale(float now, float activeUntil) => now - activeUntil > StaleSeconds;
}
