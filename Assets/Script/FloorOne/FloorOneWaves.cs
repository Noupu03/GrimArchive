using UnityEngine;

// 1층 인류공략대 도착 규칙(방별설계 5장). 명단은 Data/party_composition.json의 tutorial(1~5차), 6차부터 정규 자동 편성.
// 1차는 게임 시작 직후 1번 방으로 들어온다. 점령 파티는 코어 잔해를 실제로 반출한 뒤 정규 침공 2회가 지나고 3번째부터 출정할 수 있다(특수 습격은 세지 않는다).
public static class FloorOneWaves
{
	public const int OccupyAfterExportInvasion = 3;
	private static int _exportedAtRegularCount = -1;

	public static bool Active => FixedFloorLayout.Current != null;

	public static void Reset() => _exportedAtRegularCount = -1;

	// CoreSalvage.OnExported — 첫 반출 시점의 정규 침공 출발 횟수를 기억한다.
	public static void OnSalvageExported(int regularInvasionsDeparted)
	{
		if (_exportedAtRegularCount < 0) _exportedAtRegularCount = regularInvasionsDeparted;
	}

	// 다음 정규 침공이 점령 파티를 낼 수 있는가(1층 레이아웃이 아니면 기존 규칙 그대로).
	public static bool OccupyAllowed(int regularInvasionsDeparted)
		=> !Active || (_exportedAtRegularCount >= 0 && regularInvasionsDeparted + 1 - _exportedAtRegularCount >= OccupyAfterExportInvasion);

	// 1차 도착 대기 — 숨은 0층 청크에서 걸어 들어오는 시간만 남긴다(즉시 진입).
	public static float FirstWaveCooldown(float normalCooldown, float walkInSeconds) => Mathf.Min(normalCooldown, walkInSeconds + 0.5f);
}
