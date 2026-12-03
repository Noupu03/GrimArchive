// 연구 예약·공개 검사가 읽는 게임 세계 상태 — ResourceManager(종류 획득)·CoreSystem(코어 활성화)·층별 문명 표(자리표시자)를 IResearchWorld로 묶는다.
public sealed class ResourceResearchWorld : IResearchWorld
{
	private readonly ResourceManager _resources;

	public ResourceResearchWorld(ResourceManager resources) { _resources = resources; }

	// 영혼 파편 소비·연구시설 건설 해금 = 첫 코어 완전 활성화 이후(자원경제 2-표1, 15-표1).
	public bool IsAnyCoreEverActivated => _resources != null && _resources.IsSoulShardSpendUnlocked;

	public bool IsFloorCoreEverActivated(int floor)
		=> GameSession.Instance?.Core != null && GameSession.Instance.Core.IsFloorCoreEverActivated(floor);

	public bool IsMonsterSpeciesAcquired(string speciesTypeName)
		=> _resources != null && _resources.IsMonsterSpeciesUnlocked(speciesTypeName);

	public bool IsFacilityKindAcquired(FacilityKind kind)
		=> _resources != null && _resources.IsFacilityKindUnlocked(kind);

	public string CivilizationOfFloor(int floor) => FloorCivilizationTable.CivilizationOfFloor(floor);
}
