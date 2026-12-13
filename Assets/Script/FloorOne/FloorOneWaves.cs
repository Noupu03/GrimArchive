using UnityEngine;

// 1층 인류공략대 도착 규칙(방별설계 5장). 명단은 Data/party_composition.json의 tutorial(1~5차), 6차부터 정규 자동 편성.
// 1차는 게임 시작과 동시에 1번 방 입구에 나타난다(0층 입구 연출 없음 — 도망자는 이속 0.5칸/초라 0층을 걸으면 1분 넘게 걸린다). 점령 파티는 코어 잔해를 실제로 반출한 뒤 정규 침공 2회가 지나고 3번째부터 출정할 수 있다(특수 습격은 세지 않는다).
public static class FloorOneWaves
{
	public const int OccupyAfterExportInvasion = 3;
	public const float FirstWaveDelaySeconds = 0.5f; // 세션이 준비된 뒤 1차가 나타나기까지의 짧은 여유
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

	// 1차 도착 대기 — 시작 즉시(문서 "게임 시작과 동시에 입구로 들어온다"). 일반 대기가 더 짧으면 그쪽을 따른다.
	public static float FirstWaveCooldown(float normalCooldown) => Mathf.Min(normalCooldown, FirstWaveDelaySeconds);
}
