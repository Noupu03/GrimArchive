// 연구 연동 스위치(연구 명세 v0.2) — 이상 동작이 의심되면 먼저 꺼서 확인한다. 기본은 둘 다 켜짐(명세 그대로).
public static class ResearchSettings
{
	// 개별 시설 강화를 연구로 해금한 단계까지만 허용(§9-1). 끄면 예전처럼 누구나 강화할 수 있다.
	public static bool UpgradeGateEnabled = true;

	// 종류×층 건설 수량 한도(§1·§9). 끄면 한도 없이 건설할 수 있다.
	public static bool BuildLimitEnabled = true;
}
