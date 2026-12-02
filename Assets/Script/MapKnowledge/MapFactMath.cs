// 지도 설계명세서 v0.1 6장 — 같은 대상·항목의 두 사실 중 무엇을 채택하는가. 순수 함수(부수효과 없음).
// 규칙: 실제 관측 시각이 더 늦은 사실을 채택하고, 시각까지 같으면 직접 경험 > 직접 목격 > 간접 순이다. 수신·퇴장·정산 시각은 이 판정에 쓰지 않는다.
// 같은 시각·같은 출처면 기존 값을 유지한다(같은 보고를 다시 접수해도 결과가 같다 — 11장 재처리 기준).
public static class MapFactMath
{
	public const float TimeEpsilon = 0.0001f;

	// 값이 작을수록 우선한다.
	public static int SourceRank(InfoType source)
	{
		switch (source)
		{
			case InfoType.DirectExperience: return 0;
			case InfoType.DirectWitness: return 1;
			default: return 2;
		}
	}

	// true면 incoming이 existing을 대체한다.
	public static bool IsPreferred(float existingAt, InfoType existingSource, float incomingAt, InfoType incomingSource)
	{
		if (incomingAt > existingAt + TimeEpsilon) return true;
		if (incomingAt < existingAt - TimeEpsilon) return false;
		return SourceRank(incomingSource) < SourceRank(existingSource);
	}

	// 사실을 전달받은 쪽이 기록하는 출처: 전달받은 정보는 원래 관측 시각을 유지한 채 간접 정보가 된다(4장 재전파 — 원래 관측 시각 유지).
	public static InfoType ReceivedSource(InfoType original) => InfoType.Indirect;

	// 상태가 "그 자리에 대상이 없다/쓸 수 없다"는 뜻인가 — 공용 지도에서 아이콘을 거둔다.
	public static bool IsGone(MapObjectState state)
		=> state == MapObjectState.Absent || state == MapObjectState.Destroyed || state == MapObjectState.Collected;
}
