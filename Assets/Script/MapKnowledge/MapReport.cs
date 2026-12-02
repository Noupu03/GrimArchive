using UnityEngine;

// 지도 관측 시각의 단일 출처 — 일시정지 중에는 Time.timeScale이 거의 0이라 Time.time도 사실상 멈춘다(관측 시각이 그 사이 흐르지 않는다). 테스트에서는 NowProvider를 교체한다.
public static class MapClock
{
	public static System.Func<float> NowProvider = () => Time.time;
	public static float Now => NowProvider();
}

// 대원 한 명이 0층에서 던전 바깥으로 퇴장할 때 접수되는 보고(지도 설계명세서 v0.1 5장). 대원이 보유한 사실 범위만 담는다 —
// 본인이 보았거나 실제로 전달받은 사실뿐이고, 사망자의 미전달 정보는 어디에도 복사하지 않는다(11장 대원 개인).
public sealed class MapReport
{
	public string Reporter;      // 보고 주체(대원 이름)
	public string ExitEventId;   // 퇴장 한 번에 하나 — 같은 퇴장을 재처리해도 접수 1건이다(사례 02)
	public int SortieWave;       // 이 대원이 출정한 웨이브 번호(정산 마감 단위)
	public float ExitedAt;       // 퇴장 시각 — 병합 우선순위에는 쓰지 않는다(수신·퇴장 시각은 관측 시각을 덮어쓰지 않는다, 2-1장)
	public MapFactStore Facts;   // 보고 시점의 사본

	public string Key => Reporter + "|" + ExitEventId;
}
