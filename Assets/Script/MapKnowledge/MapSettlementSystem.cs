using System.Collections.Generic;
using System.Linq;

// 보고 접수 · 웨이브 정산 · 출정 지급(지도 설계명세서 v0.1 5·11-1장, 순서도 "공용 지도 정산과 출정").
// 흐름: 0층 바깥으로 퇴장한 대원의 보고 접수(Accept) → 보관 → [그 웨이브 소속이 모두 결정됐거나 / 다음 정규·특수 파티가 출정하기 직전] 마감(SettleThrough)
//       → 공용 지도 갱신(Shared) → 출정하는 파티에 출정 시점의 스냅샷 지급(Depart).
// 순수 C#(VContainer 싱글턴으로 등록) — 게임 객체에 의존하지 않아 사례 02·03·06을 그대로 테스트할 수 있다.
public sealed class MapSettlementSystem
{
	public HumanSharedMap Shared { get; } = new HumanSharedMap();

	private readonly List<MapReport> _pending = new List<MapReport>();
	private readonly HashSet<string> _accepted = new HashSet<string>();
	// 웨이브별로 아직 생환/사망이 결정되지 않은 대원 — 억류·잔류(점령 상주 등)는 여기 남아 마감을 출정 직전으로 미룬다.
	private readonly Dictionary<int, HashSet<string>> _unresolved = new Dictionary<int, HashSet<string>>();
	private int _closedThrough = -1;

	public int PendingCount => _pending.Count;
	public int AcceptedCount => _accepted.Count;
	public int ClosedThroughWave => _closedThrough;
	public bool IsWaveRegistered(int wave) => _unresolved.ContainsKey(wave);

	// 웨이브 출정 때 호출 — 이 웨이브 소속 대원을 등록한다. 같은 웨이브의 파티가 여럿이면 여러 번 불러도 합쳐진다.
	public void RegisterSortie(int wave, IEnumerable<string> memberNames)
	{
		if (!_unresolved.TryGetValue(wave, out var set)) _unresolved[wave] = set = new HashSet<string>();
		if (memberNames != null) foreach (var n in memberNames) if (!string.IsNullOrEmpty(n)) set.Add(n);
	}

	// 바깥 퇴장 접수 또는 사망 — 이 대원의 결과가 결정됐다. 웨이브 전원이 결정되면 마감한다.
	public void MarkResolved(int wave, string memberName)
	{
		if (!_unresolved.TryGetValue(wave, out var set)) return;
		set.Remove(memberName);
		if (set.Count == 0) SettleThrough(wave);
	}

	// 보고 접수. 같은 (대원, 퇴장 이벤트)는 몇 번을 재처리해도 1건이다. 이미 마감된 웨이브의 늦은 보고와 출정 등록이 없는 보고는 원래 관측 시각으로 곧바로 병합한다(이미 출발한 파티에는 소급되지 않는다).
	// 반환: 새로 접수했으면 true, 중복이면 false.
	public bool Accept(MapReport report)
	{
		if (report == null || string.IsNullOrEmpty(report.Reporter)) return false;
		if (!_accepted.Add(report.Key)) return false;

		if (report.SortieWave <= _closedThrough || !_unresolved.ContainsKey(report.SortieWave))
		{
			Shared.ApplyReport(report);
			return true;
		}
		_pending.Add(report);
		return true;
	}

	// wave 이하 웨이브의 보관 보고를 공용 지도에 병합한다. 접수된 보고가 0건이면 지도는 그대로다 — 미보고를 부재나 안전의 근거로 쓰지 않는다(사례 06).
	public int SettleThrough(int wave)
	{
		int changed = 0;
		var due = _pending.Where(r => r.SortieWave <= wave).OrderBy(r => r.ExitedAt).ThenBy(r => r.Key).ToList();
		foreach (var report in due)
		{
			changed += Shared.ApplyReport(report);
			_pending.Remove(report);
		}
		if (wave > _closedThrough) _closedThrough = wave;
		return changed;
	}

	// 파티 출정 — [필요 시 마감 → 스냅샷 생성] 한 번에 처리해 같은 시점을 다시 지나도 같은 결과를 낸다(11-1장).
	// departingWave: 지금 출발하는 파티의 웨이브 번호. 정규·특수 파티(점령 파티 아님)의 출정이면 그 이전 웨이브까지 마감한다. 점령 파티는 마감을 일으키지 않지만 지도는 받는다.
	public MapFactStore Depart(int departingWave, bool isOccupyParty)
	{
		if (!isOccupyParty) SettleThrough(departingWave - 1);
		return Shared.CreateSnapshot();
	}
}
