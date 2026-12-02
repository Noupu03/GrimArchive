// 던전 바깥 퇴장 이동 상태(지도 설계명세서 v0.1 5장) — 던전에서 0층으로 돌아온 인류가 0층 대기 공간으로 걸어 들어가 퇴장하는 동안의 상태다. RetreatFSMState와 같이 UnitFSM.SelectState가 OutsideExitSystem.WantsExitWalk로 직접 강제 배정한다.
public class OutsideExitFSMState : IFSMState
{
	private readonly BTNode _bt = new BTLeaf(unit => unit is Human human ? OutsideExitSystem.Step(human) : BTStatus.Failure);

	public float GetPriority(Unit unit)    => 0f; // SelectState가 직접 강제 배정 — 배열 비교 대상 아님.
	public bool  IsSticky(Unit unit)       => false;
	public bool  ShouldInterrupt(Unit unit)=> true;
	public void  OnEnter(Unit unit)        { unit.currentAlertSearch = null; }
	public void  OnExit(Unit unit)         { }
	public BTStatus Tick(Unit unit)        => _bt.Tick(unit);
	public string GetLabel(Unit unit)      => "귀환";
}
