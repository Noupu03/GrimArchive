using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

// 인류(Human) 유닛 개인이 들고 있는 "지도" — 연산공식 문서 15~21장(타일/오브젝트/방 위험도·흥미도)의
// 실체. 개인 인지 정보라 Human.Memory.personalMap(Unit.cs)로만 보유하며, 진영 전체 지도나
// HumanKnowledgeBase 13장 전역 누적값은 다루지 않는다.
public class PersonalMapKnowledge : IKnownTerrain
{
	// ─────────────────────────── 15장. 타일 위험도 ───────────────────────────
	private readonly Dictionary<Vector3Int, float> _tileDanger = new();
	private readonly Dictionary<Vector3Int, float> _tileSafetyElapsed = new();

	// ─────────────────────────── 16장. 타일 흥미도 확인 시간 (v0.7 (1) 개정판 신설) ───────────────────────────
	// 미탐사 기본 흥미도도 15장 위험도처럼 확인 시간을 거쳐야 0이 된다 — _tileDanger와 대칭 구조.
	private readonly Dictionary<Vector3Int, float> _tileInterest = new();
	private readonly Dictionary<Vector3Int, float> _tileInterestConfirmElapsed = new();

	// 이 유닛이 확인 시간을 흘려보내야 할 타일 목록 — KnownDangerTiles와 동일한 용도(매 프레임 순회 대상).
	public IEnumerable<Vector3Int> KnownInterestTiles => _tileInterest.Keys;

	// 매 프레임 호출 — 새 흥미 요소가 있으면 타이머를 리셋하고 없으면 단계별 확인 시간 후 제거한다.
	// TickTileSafety와 달리 threatPresent를 외부에서 받지 않고 자기완결적으로 판단한다.
	public void TickTileInterestConfirm(Vector3Int pos, float deltaTime)
	{
		if (!_tileInterest.TryGetValue(pos, out var interest) || interest <= 0f) return;

		string objId = GetObjectIdAtTile(pos);
		bool newInterestPresent = objId != null && _objectInterest.TryGetValue(objId, out var oi) && oi > 0f;
		if (newInterestPresent) { _tileInterestConfirmElapsed[pos] = 0f; return; }

		float elapsed = _tileInterestConfirmElapsed.GetValueOrDefault(pos) + deltaTime;

		var stage = WeightMath.GetInterestStage(Mathf.FloorToInt(interest));
		if (elapsed >= WeightMath.TileInterestCheckSeconds(stage))
		{
			// TickTileSafety와 동일한 이유로 0을 남기지 않고 기록 자체를 지운다(죽은 항목이 KnownInterestTiles
			// 순회 대상에 계속 쌓이는 것을 방지).
			_tileInterest.Remove(pos);
			_tileInterestConfirmElapsed.Remove(pos);
		}
		else
		{
			_tileInterestConfirmElapsed[pos] = elapsed;
		}
	}

	public float GetTileDanger(Vector3Int pos, bool explored)
	{
		float baseTileDanger = _tileDanger.TryGetValue(pos, out var v)
			? v
			: (explored ? WeightMath.ExploredSafeTileBaseDanger : WeightMath.UnexploredTileBaseDanger);

		// 15장(v0.7 (1) 개정판): 이 타일 위 오브젝트의 위험도를 항상 더한다 — 몬스터 기록 위험도
		// 유무와 무관한 별도 가산항(16장 오브젝트 흥미도 가산과 동일 구조).
		string objId = GetObjectIdAtTile(pos);
		float objectDanger = (objId != null && _objectDanger.TryGetValue(objId, out var od)) ? od : 0f;
		return WeightMath.ComposeTileDanger(baseTileDanger, objectDanger);
	}

	public void SetTileDangerFromUnit(Vector3Int pos, float unitFinalDanger)
	{
		_tileDanger[pos] = unitFinalDanger;
		_tileSafetyElapsed[pos] = 0f; // 위험 요소 갱신되면 안전 확인 타이머 리셋
		// 새 위험을 확인했다 — 그 타일의 안전 기록만 고친다(지도 명세 2장 "새 위험을 확인하면 해당 기록을 수정한다"). 지형을 다시 보는 것만으로는 여기 오지 않는다.
		if (unitFinalDanger > 0f && _safeTiles.Remove(pos)) Facts.ApplySafety(pos, false, MapClock.Now, InfoType.DirectWitness);
	}

	// 이 유닛이 위험도를 기록해 둔 타일 목록 — 매 프레임 TickTileSafety를 돌릴 대상 읽기 전용 노출
	// (UnitFunction.OnUpdate에서 순회).
	public IEnumerable<Vector3Int> KnownDangerTiles => _tileDanger.Keys;

	// 매 프레임(또는 스캔 주기) 호출 — threatPresent가 false인 채로 단계별 안전확인시간이 지나면 0으로 감소.
	public void TickTileSafety(Vector3Int pos, bool threatPresent, float deltaTime)
	{
		if (!_tileDanger.TryGetValue(pos, out var danger) || danger <= 0f) return;
		if (threatPresent) { _tileSafetyElapsed[pos] = 0f; return; }

		float elapsed = _tileSafetyElapsed.GetValueOrDefault(pos) + deltaTime;

		var stage = WeightMath.GetDangerStage(Mathf.FloorToInt(danger));
		if (elapsed >= WeightMath.TileSafetyCheckSeconds(stage))
		{
			// 값을 0으로 남기지 않고 기록 자체를 지운다 — 안 지우면 죽은 항목이 KnownDangerTiles 등
			// 매 프레임 순회 대상에 계속 쌓인다.
			_tileDanger.Remove(pos);
			_tileSafetyElapsed.Remove(pos);
			// 안전 확인 시간을 채웠다 = 이 대원이 그 타일을 안전하다고 확인했다(지도 명세 2장). 식별하지 못한 숨은 함정이 있어도 기록은 안전으로 남을 수 있다(실제와 어긋날 수 있다는 규정과 같다).
			if (_safeTiles.Add(pos)) Facts.ApplySafety(pos, true, MapClock.Now, InfoType.DirectWitness);
		}
		else
		{
			_tileSafetyElapsed[pos] = elapsed;
		}
	}

	// ─────────────────────────── 지형 밝히기 (벽/바닥) ───────────────────────────
	// GameSession의 FactionData.discoveredMap과 같은 정보를 인류 개인 기준으로 들고 있으며, UnitFunction.
	// CastRay가 시야가 지나가는 모든 타일마다 채운다(값 관례도 동일: 0=미탐색/1=바닥/2=벽).
	private readonly Dictionary<Vector3Int, int> _tileTerrain = new();
	// 층별 텍스처 캐시 — 매번 새 Texture2D를 만들면 낭비/누수가 생기므로, 층이 더러워졌을 때만 다시
	// 그리고 크기가 그대로면 재사용한다.
	private readonly Dictionary<int, Texture2D> _terrainTextures = new();
	private readonly HashSet<int> _dirtyTerrainFloors = new();

	// "가장 가까운 미탐사 타일 찾기"가 매번 전체 BFS를 돌지 않도록 _frontierTilesByFloor(미탐사지만
	// 밝혀진 바닥과 인접한 타일)만 층별로 유지해 그 안에서만 탐색한다. 대각선 인접은 제외 — 코너 커팅
	// 방지 규칙상 대각선 후보는 RevealTile이 결코 호출 안 되는 좀비로 남기 때문(직교 4방향만 사용).
	private readonly Dictionary<int, HashSet<Vector2Int>> _frontierTilesByFloor = new();

	private HashSet<Vector2Int> GetOrCreateFrontierSet(int floor)
	{
		if (!_frontierTilesByFloor.TryGetValue(floor, out var set))
		{
			set = new HashSet<Vector2Int>();
			_frontierTilesByFloor[floor] = set;
		}
		return set;
	}

	// 지도 명세 2·3·6·11장 — 관측 시각·출처가 붙은 사실 기록. 길찾기·경계·위험도 같은 기존 판단은 위의 개인 지도 필드를 그대로 쓰고, 이 저장소는 "보고할 수 있는 범위"(ExportReport)와 병합 규칙을 위해 병행 보관한다.
	public readonly MapFactStore Facts = new MapFactStore();

	// 이 대원이 실제로 시야로 본 타일. "알고 있음"(_tileTerrain)과 구분한다 — 출정 때 받은 공용 기록으로 아는 타일은 탐색 집계(방 확인 완료·탐색 수량)에 들어가지 않는다(지도 명세 10장 "실제로 본 타일만 지형 탐색에 집계한다").
	private readonly HashSet<Vector3Int> _seenTiles = new HashSet<Vector3Int>();
	// 안전하다고 확인한(또는 안전 정보를 전달받은) 타일 — 첫 직접 시야에서 기본 위험도를 다시 얹지 않는 근거다(지형을 다시 보는 것만으로 안전 기록을 초기화하지 않는다).
	private readonly HashSet<Vector3Int> _safeTiles = new HashSet<Vector3Int>();
	public bool IsTileSafeConfirmed(Vector3Int pos) => _safeTiles.Contains(pos);

	// 방 소속·거점 상태를 다시 표본할 때가 됐는가(방마다 RefreshSeconds 간격) — 시야 패스마다 모든 타일에서 불리므로 직전에 표본한 방은 사전 없이 바로 거른다.
	private int _lastRoomFloor = -1, _lastRoomId = -1;
	private float _lastRoomAt = float.NegativeInfinity;
	private readonly Dictionary<(int floor, int roomId), float> _roomSampleAt = new Dictionary<(int, int), float>();

	public bool ShouldSampleRoom(int floor, int roomId, float now)
	{
		if (floor == _lastRoomFloor && roomId == _lastRoomId && now - _lastRoomAt < MapObservation.RefreshSeconds) return false;
		var key = (floor, roomId);
		if (_roomSampleAt.TryGetValue(key, out float last) && now - last < MapObservation.RefreshSeconds) return false;
		_roomSampleAt[key] = now;
		_lastRoomFloor = floor; _lastRoomId = roomId; _lastRoomAt = now;
		return true;
	}

	// 반환값: 이 대원이 이 타일을 처음 "실제로 본" 것이면 true — 탐색 집계(ObserveRoomTileRevealed·Party.OnTileRevealedInRoom·Quota.CountTile)와
	// 3-2장 E_EXPLORED_SAFE_TILE 이벤트 시점이 정확히 이 순간이다. 공용 기록으로 이미 아는 타일도 처음 직접 보는 순간에는 true를 돌려준다.
	// structureOnly: 벽이 아니라 시설(건물)이 차지해 길을 막는 타일 — 길찾기는 벽처럼 다루되 보고 기록에는 바닥으로 남긴다(공용 지도에 시설이 벽으로 그려지지 않게).
	public bool RevealTile(Vector3Int pos, bool isWall, bool structureOnly = false)
	{
		bool isFirstSeen = _seenTiles.Add(pos);
		_tileTerrain.TryGetValue(pos, out int previousTerrain);
		SetKnownTerrain(pos, isWall);

		// 매 패스 같은 타일을 다시 볼 때는 보고용 사실을 다시 쓰지 않는다(핫패스) — 처음 보거나 지형이 바뀐 때만 기록한다.
		int terrain = isWall ? 2 : 1;
		if (isFirstSeen || previousTerrain != terrain)
		{
			Facts.ApplyTerrain(pos, (byte)(isWall && !structureOnly ? 2 : 1), MapClock.Now, InfoType.DirectWitness);
			UpdateFrontierAfterSeen(pos, isWall, isFirstSeen);
		}
		return isFirstSeen;
	}

	// 프론티어는 "아는 지형"이 아니라 "직접 본 타일" 기준이다 — 출정 때 받은 공용 기록으로 아는 타일도 직접 보기 전까지는 탐색 대상으로 남아야 파티의 방 탐색 완료(Party.IsRoomActivityComplete의 프론티어 근사)가 실제로 본 범위만으로 판정된다(지도 명세 10장).
	// 직접 본 바닥 타일의 직교 이웃 중 아직 직접 보지 않은 칸이 새 후보다(이미 벽으로 아는 칸은 탐색 대상이 아니라 제외).
	private void UpdateFrontierAfterSeen(Vector3Int pos, bool isWall, bool isFirstSeen)
	{
		if (isFirstSeen && _frontierTilesByFloor.TryGetValue(pos.z, out var existingFrontier))
			existingFrontier.Remove(new Vector2Int(pos.x, pos.y));
		if (isWall) return;

		var frontier = GetOrCreateFrontierSet(pos.z);
		AddFrontierCandidateIfUnexplored(frontier, pos.x + 1, pos.y, pos.z);
		AddFrontierCandidateIfUnexplored(frontier, pos.x - 1, pos.y, pos.z);
		AddFrontierCandidateIfUnexplored(frontier, pos.x, pos.y + 1, pos.z);
		AddFrontierCandidateIfUnexplored(frontier, pos.x, pos.y - 1, pos.z);
	}

	// 직접 보지 않고 공용 기록·전달로 알게 된 타일 — 길찾기·프론티어에는 반영하되 "직접 봄"으로 치지 않는다(탐색 집계 제외).
	// safe: 안전하다고 확인된 타일이면 첫 직접 시야에서도 기본 위험도를 얹지 않는다. 반환: 이 대원이 처음 아는 타일이면 true.
	public bool LearnTile(Vector3Int pos, bool isWall, bool safe)
	{
		if (safe) _safeTiles.Add(pos);
		bool wasKnown = _tileTerrain.ContainsKey(pos);
		SetKnownTerrain(pos, isWall);
		return !wasKnown;
	}

	// 공용 기록·전달로 "안전 확인"을 받았다 — 이 대원 지도에서 미확인 기본 위험도/흥미도만 걷는다(적이 있었던 위험 기록은 건드리지 않는다).
	public void MarkSafeFromReport(Vector3Int pos)
	{
		if (!_safeTiles.Add(pos)) return;
		if (_tileDanger.TryGetValue(pos, out float danger) && Mathf.Approximately(danger, WeightMath.UnexploredTileBaseDanger))
		{
			_tileDanger.Remove(pos);
			_tileSafetyElapsed.Remove(pos);
		}
		if (_tileInterest.TryGetValue(pos, out float interest) && Mathf.Approximately(interest, WeightMath.UnexploredTileBaseInterest))
		{
			_tileInterest.Remove(pos);
			_tileInterestConfirmElapsed.Remove(pos);
		}
	}

	// 공용 기록·전달로 "새 위험 확인"을 받았다 — 안전 확인만 거둔다(위험 수치 자체는 일시 판단이라 넘기지 않는다, 지도 명세 2-1장).
	public void MarkUnsafeFromReport(Vector3Int pos) => _safeTiles.Remove(pos);

	// 아는 지형을 기록하고 프론티어·초기 위험도/흥미도를 정리한다(직접 봄/전달 공통). 처음 아는 타일에서만 프론티어와 기본값을 만진다.
	private void SetKnownTerrain(Vector3Int pos, bool isWall)
	{
		bool isFirstReveal = !_tileTerrain.TryGetValue(pos, out int previousTerrain);
		int terrain = isWall ? 2 : 1;
		_tileTerrain[pos] = terrain;
		if (isFirstReveal || previousTerrain != terrain) TerrainRevision++;
		_dirtyTerrainFloors.Add(pos.z);

		// 프론티어는 직접 본 타일 기준이라 RevealTile이 따로 갱신한다(UpdateFrontierAfterSeen) — 전달받은 지형은 프론티어를 줄이지 않는다.

		// 미탐사 타일 기본 위험도도 다른 기록 위험도와 동일하게 안전 확인 절차를 거쳐야 내려간다(이미
		// 더 높은 값이 기록돼 있으면 덮어쓰지 않음, 벽은 유닛이 설 수 없어 대상 제외). 안전 확인된 타일은 제외한다.
		if (isFirstReveal && !isWall && !_tileDanger.ContainsKey(pos) && !_safeTiles.Contains(pos))
		{
			_tileDanger[pos] = WeightMath.UnexploredTileBaseDanger;
			_tileSafetyElapsed[pos] = 0f;
		}

		// 16장(v0.7 (1) 개정판): 미탐사 기본 흥미도도 처음 시야에 들어오는 순간 바로 0이 되지 않고
		// 확인 시간을 거친다(TickTileInterestConfirm이 감소시킴).
		if (isFirstReveal && !isWall && !_tileInterest.ContainsKey(pos) && !_safeTiles.Contains(pos))
		{
			_tileInterest[pos] = WeightMath.UnexploredTileBaseInterest;
			_tileInterestConfirmElapsed[pos] = 0f;
		}
	}

	// pos가 벽(2)으로 기록돼 있으면 지워 미탐사(0) 상태로 되돌린다.
	public void ClearWallCache(Vector3Int pos)
	{
		if (_tileTerrain.TryGetValue(pos, out var terrain) && terrain == 2)
		{
			_tileTerrain.Remove(pos);
			TerrainRevision++;
			_dirtyTerrainFloors.Add(pos.z);
		}
	}

	// RevealTile 전용 헬퍼 — (x,y,z)가 아직 미탐사(_tileTerrain에 없음)면 층별 프론티어 집합에 추가.
	private void AddFrontierCandidateIfUnexplored(HashSet<Vector2Int> frontier, int x, int y, int z)
	{
		var key = new Vector3Int(x, y, z);
		if (_seenTiles.Contains(key)) return;
		if (_tileTerrain.TryGetValue(key, out int known) && known == 2) return; // 벽으로 아는 칸은 탐색 대상이 아니다
		frontier.Add(new Vector2Int(x, y));
	}

	// 0=미탐색, 1=바닥, 2=벽 — discoveredMap과 동일한 값 관례.
	public int GetTileTerrain(Vector3Int pos) => _tileTerrain.GetValueOrDefault(pos, 0);

	// 아는 지형이 실제로 바뀔 때마다 오른다(처음 밝힘·바닥↔벽 변경·벽 캐시 삭제) — IKnownTerrain, 경로 판정 메모의 서명.
	public int TerrainRevision { get; private set; }

	public bool IsTileRevealed(Vector3Int pos) => _tileTerrain.ContainsKey(pos);

	// 층별 프론티어(미탐사지만 밝혀진 바닥과 직교 인접한 타일) — 거리 추정(RouteAssessment)이 '시야를 넓힐 위치' 후보로 쓴다. 호출부는 순회만 하고 수정하면 안 된다.
	public IReadOnlyCollection<Vector2Int> GetFrontierTiles(int floor)
		=> _frontierTilesByFloor.TryGetValue(floor, out var frontier) ? frontier : (IReadOnlyCollection<Vector2Int>)System.Array.Empty<Vector2Int>();

	// NavigationFSMState.RandomExplore 전용 — from과 가장 가까운 프론티어 타일을 직선거리로 반환한다(최단 경로가 아닐 수 있으나 호출부의 A* 실패 재시도가 흡수). exclude: 호출부가 제외할 타일(닿지 못해 막힘 기록된 프론티어).
	public bool TryGetNearestFrontierTile(int floor, Vector2Int from, out Vector2Int nearest, System.Predicate<Vector2Int> exclude = null)
	{
		nearest = default;
		if (!_frontierTilesByFloor.TryGetValue(floor, out var frontier) || frontier.Count == 0)
			return false;

		float bestDistSq = float.MaxValue;
		bool found = false;
		foreach (var t in frontier)
		{
			if (exclude != null && exclude(t)) continue;
			float dx = t.x - from.x, dy = t.y - from.y;
			float distSq = dx * dx + dy * dy;
			if (distSq < bestDistSq)
			{
				bestDistSq = distSq;
				nearest = t;
				found = true;
			}
		}
		return found;
	}

	// 개인 탐색을 지금 있는 방 안으로 제한할 때 쓴다 — bounds 안의 프론티어 중 from과 가장 가까운 타일(없으면 false).
	public bool TryGetNearestFrontierTileInBounds(int floor, Vector2Int from, RectInt bounds, out Vector2Int nearest, System.Predicate<Vector2Int> exclude = null)
	{
		nearest = default;
		if (!_frontierTilesByFloor.TryGetValue(floor, out var frontier) || frontier.Count == 0) return false;
		return PartyFormationMath.TryNearestInRect(frontier, from, bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax, out nearest, exclude);
	}

	// 탐색 파티의 '현재 방 지형 전체 확인' 판정용(01번 7-1장) — 방 경계(bounds) 안에 이 유닛이 못 본 프론티어 타일이 남았는지만 본다(리더 개인 지도 기준 근사, 파티 시야 합산은 Party.IsRoomActivityComplete 참고). exclude: 리더가 닿지 못해 막힘 기록한 프론티어는 탐색 완료를 붙들지 않는다.
	public bool HasFrontierTileInBounds(int floor, RectInt bounds, System.Predicate<Vector2Int> exclude = null)
	{
		if (!_frontierTilesByFloor.TryGetValue(floor, out var frontier)) return false;
		foreach (var t in frontier)
		{
			if (bounds.Contains(t) && (exclude == null || !exclude(t))) return true;
		}
		return false;
	}

	// 진단용(Party.TryStartRally의 '집결 불가' 사유 로그): 방 경계 안에 남은 프론티어 수와 그중 하나의 위치 — 어느 타일이 방 탐색 종료를 막는지 보여 주며 읽기만 한다.
	public int CountFrontierTilesInBounds(int floor, RectInt bounds, out Vector2Int sample, System.Predicate<Vector2Int> exclude = null)
	{
		sample = default;
		if (!_frontierTilesByFloor.TryGetValue(floor, out var frontier)) return 0;
		int count = 0;
		foreach (var t in frontier)
		{
			if (!bounds.Contains(t) || (exclude != null && exclude(t))) continue;
			if (count == 0) sample = t;
			count++;
		}
		return count;
	}

	// 지형이 밝혀졌으면 explored를 직접 넘길 필요 없이 이 오버로드로 자동 판단한다(기존 오버로드는
	// 호환 위해 유지).
	public float GetTileDanger(Vector3Int pos) => GetTileDanger(pos, IsTileRevealed(pos));

	// 밝혀진 타일이 하나라도 있는 층 번호 목록 — 인스펙터가 층별로 텍스처를 그릴 때 순회용.
	public IEnumerable<int> KnownTerrainFloors => _tileTerrain.Keys.Select(k => k.z).Distinct().OrderBy(f => f);

	// GameSession.UpdateFactionTextures()와 같은 방식(흰색=바닥/회색=벽/검정=미탐색)으로 이 유닛이
	// 개인적으로 밝힌 지형만 그리며, 밝혀진 타일 경계 상자 안의 미탐사 칸은 검정으로 남는다.
	public Texture2D GetTerrainTexture(int floor)
	{
		var tilesOnFloor = _tileTerrain.Where(kv => kv.Key.z == floor).ToList();
		if (tilesOnFloor.Count == 0) return null;

		if (!_dirtyTerrainFloors.Contains(floor) && _terrainTextures.TryGetValue(floor, out var cached))
			return cached;

		int minX = tilesOnFloor.Min(kv => kv.Key.x);
		int maxX = tilesOnFloor.Max(kv => kv.Key.x);
		int minY = tilesOnFloor.Min(kv => kv.Key.y);
		int maxY = tilesOnFloor.Max(kv => kv.Key.y);
		int w = maxX - minX + 1;
		int h = maxY - minY + 1;

		if (!_terrainTextures.TryGetValue(floor, out var tex) || tex == null || tex.width != w || tex.height != h)
		{
			tex = new Texture2D(w, h) { filterMode = FilterMode.Point };
			_terrainTextures[floor] = tex;
		}

		var pixels = new Color[w * h];
		for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.black; // 경계 상자 안이지만 아직 못 밝힌 칸
		foreach (var kv in tilesOnFloor)
		{
			int px = kv.Key.x - minX;
			int py = kv.Key.y - minY;
			pixels[py * w + px] = kv.Value == 2 ? Color.gray : Color.white;
		}
		tex.SetPixels(pixels);
		tex.Apply();

		_dirtyTerrainFloors.Remove(floor);
		return tex;
	}

	// ─────────────────────────── 15장/16장/17장. 오브젝트 위치·위험도·흥미도 ───────────────────────────
	// InteractableObject(Assets/Script/Map/InteractableObject.cs)의 objectId(=Id)를 그대로 키로 쓴다.
	private readonly Dictionary<string, float> _objectBaseInterest = new();
	private readonly Dictionary<string, float> _objectInterest = new();
	private readonly Dictionary<string, float> _objectBaseDanger = new();
	private readonly Dictionary<string, float> _objectDanger = new();
	private readonly Dictionary<string, Vector3Int> _objectTile = new();

	// 이 관찰자가 아는 함정 오브젝트(id → 타일) — 이동 계층(TrapAvoidance)이 '개인이 아는 활성 함정 구역'을 만드는 근거다. RegisterObject가 'Trap' 태그를 보면 기록하고 수거·파괴를 알게 되면 지운다(태그는 위 색인에 저장되지 않아 여기서만 구분된다).
	private readonly Dictionary<string, Vector3Int> _knownTrapTiles = new();
	public IReadOnlyDictionary<string, Vector3Int> KnownTrapTiles => _knownTrapTiles;

	public void RegisterObject(string objectId, Vector3Int tile, float baseDanger, float baseInterest, System.Collections.Generic.List<string> tags = null, DangerStage causerStage = DangerStage.Stage0)
	{
		_objectBaseDanger[objectId] = baseDanger;
		_objectDanger[objectId] = baseDanger;
		_objectBaseInterest[objectId] = baseInterest;
		_objectInterest[objectId] = baseInterest;
		_objectTile[objectId] = tile;

		if (tags != null)
		{
			// Tags는 "Object/Passable/Corpse"류 계층형 문자열이라 정확 일치가 아니라 부분 일치로 검사한다.
			if (tags.Any(t => t.Contains("Trap"))) _knownTrapTiles[objectId] = tile;

			if (tags.Any(t => t.Contains("WipeoutTrace")))
			{
				// 19장도 13-2장과 동일하게 원인 대상 위험도 단계 보정을 받는다.
				_objectInterest[objectId] = WeightMath.WipeoutTraceInterest(causerStage);
			}
			else if (tags.Any(t => t.Contains("Corpse")))
			{
				_objectInterest[objectId] = WeightMath.CorpseTraceInterest(causerStage);
			}
			// Loot 태그는 별도 이벤트 없음 (기본 오브젝트 처리)
		}
	}

	// 오브젝트 등록 + 보고용 사실 기록. 직접 본 것은 기본값(직접 목격·지금 시각)이고, 동료에게 전달받은 것은 호출부가 source=Indirect와 원래 관측 시각을 넘긴다
	// (지도 명세 4장 재전파 — 원래 관측 시각 유지, 수신 시각으로 덮어쓰지 않는다). 문은 발견 사실로, 인류 측 구조물은 기록하지 않는다.
	public void RegisterObject(InteractableObject obj, InfoType source = InfoType.DirectWitness, float? observedAt = null)
	{
		if (obj == null) return;
		RegisterObject(obj.Id, obj.Position, obj.BaseDanger, obj.BaseInterest, obj.Tags, obj.CauserStage);
		RecordObjectFact(obj, MapObjectState.Present, source, observedAt ?? MapClock.Now);
	}

	// 보고용 사실만 기록한다(개인 지도의 위험도·흥미도 구조는 건드리지 않는다).
	public void RecordObjectFact(InteractableObject obj, MapObjectState state, InfoType source, float observedAt)
	{
		if (obj == null) return;
		if (obj.Tags != null && obj.Tags.Contains(DoorSystem.DoorTag))
		{
			if (state == MapObjectState.Present) Facts.ApplyDoor(obj.Id, obj.OccupiedTiles ?? new List<Vector3Int> { obj.Position }, MapFactStore.DoorFact.Found, observedAt, source);
			return;
		}
		MapObjectCategory category = MapObservation.CategoryOf(obj.Tags);
		if (category == MapObjectCategory.HumanSide) return;
		Facts.ApplyObject(new ObjectFactRecord { Id = obj.Id, Category = category, Tile = obj.Position, State = state, ObservedAt = observedAt, Source = source });
	}

	// 이 관찰자가 이 오브젝트를 이미 등록(발견)했는지 — 흥미도 수치로 추측하면 감쇠된 오브젝트를
	// 오판해 RegisterObject가 값을 기본값으로 되돌리는 버그가 생긴다.
	public bool IsObjectKnown(string objectId) => _objectTile.ContainsKey(objectId);

	// _objectTile은 objectId→tile 단방향 색인이라(오브젝트 수가 적어 역색인 없음), 타일→objectId
	// 조회는 호출 빈도가 낮은 확인 타이머/클릭 조회에서 선형 탐색으로 처리한다.
	public string GetObjectIdAtTile(Vector3Int pos)
		=> _objectTile.FirstOrDefault(kv => kv.Value == pos).Key;

	public float GetTileInterest(Vector3Int pos, bool explored, string objectIdAtTile)
	{
		// 16장(v0.7 (1) 개정판): 확인 시간이 아직 안 지나 _tileInterest에 기록이 남아있으면 그 값을
		// 우선 쓴다 — 방금 밝혀진 타일은 즉시 0이 아니라 여전히 기본 미탐사 흥미도(5)를 유지한다.
		float baseTileInterest = _tileInterest.TryGetValue(pos, out var recorded)
			? recorded
			: (explored ? WeightMath.ExploredTileBaseInterest : WeightMath.UnexploredTileBaseInterest);
		float objectInterest = (objectIdAtTile != null && _objectInterest.TryGetValue(objectIdAtTile, out var oi)) ? oi : 0f;
		// ComposeTileInterest는 2항 합산 함수라 오브젝트+유닛 흥미도를 미리 더해서 넘긴다.
		float unitInterest = GetUnitInterestAtTile(pos);
		return WeightMath.ComposeTileInterest(baseTileInterest, objectInterest + unitInterest);
	}

	// 16장 "유닛 흥미도" 항 — 이 관찰자가 그 타일에서 마지막으로 목격한 몬스터(들)의 흥미도 스냅샷 합
	// (_objectTile과 마찬가지로 역방향 색인 없이 선형 탐색).
	private float GetUnitInterestAtTile(Vector3Int pos)
	{
		float sum = 0f;
		foreach (var sighting in _monsterSightings.Values)
			if (sighting.Tile == pos) sum += sighting.InterestSnapshot;
		return sum;
	}

	// GetTileDanger(pos)와 동일한 이유의 편의 오버로드 — 지형 밝히기 기록으로 탐사 여부를 자동 판단.
	public float GetTileInterest(Vector3Int pos, string objectIdAtTile) => GetTileInterest(pos, IsTileRevealed(pos), objectIdAtTile);

	public void OnObjectInvestigated(string objectId)
	{
		if (_objectInterest.TryGetValue(objectId, out var v))
			_objectInterest[objectId] = WeightMath.ObjectInterestAfterInvestigate(v);
	}

	// 회수/파괴된 오브젝트는 흥미도/위험도가 0이 되고 20/21장 방 확인목록에서도 제거한다 — 안 지우면 사라진 오브젝트의 옛 목격값이 방 위험도/흥미도에 계속 잡힌다.
	// _knownCollectedObjects는 '직접 확인했거나 허용된 전파로 전달받은 수거 사실'만 담는다(00-07 정보 격리) — MoveToInvestigateTarget은 도달 전까지 이 기록만 보고 전역 objectGrid를 원거리에서 읽지 않으며, 도착한 뒤의 objectGrid 조회만 직접 확인으로 인정한다.
	private readonly HashSet<string> _knownCollectedObjects = new();

	// source/observedAt: 직접 수거를 확인했으면 기본값, 동료에게 전달받은 수거 사실이면 호출부가 Indirect와 원래 관측 시각을 넘긴다.
	public void OnObjectCollected(string objectId, InfoType source = InfoType.DirectWitness, float? observedAt = null)
	{
		_objectInterest[objectId] = 0f;
		_objectDanger[objectId] = 0f;
		_knownCollectedObjects.Add(objectId);
		_knownTrapTiles.Remove(objectId);
		ClearObjectFromRooms(objectId);
		RecordGoneFact(objectId, MapObjectState.Collected, source, observedAt ?? MapClock.Now);
	}

	public bool IsKnownCollected(string objectId) => _knownCollectedObjects.Contains(objectId);

	public void OnObjectDestroyed(string objectId, InfoType source = InfoType.DirectWitness, float? observedAt = null)
	{
		_objectInterest[objectId] = 0f;
		_objectDanger[objectId] = 0f;
		_knownTrapTiles.Remove(objectId);
		ClearObjectFromRooms(objectId);
		RecordGoneFact(objectId, MapObjectState.Destroyed, source, observedAt ?? MapClock.Now);
	}

	// 이미 아는 오브젝트의 수거·파괴 확인을 보고용 사실로 남긴다(모르는 오브젝트는 위치를 몰라 기록하지 않는다 — 부재만으로 새 아이콘을 만들지 않는다).
	private void RecordGoneFact(string objectId, MapObjectState state, InfoType source, float observedAt)
	{
		if (!_objectTile.TryGetValue(objectId, out Vector3Int tile)) return;
		MapObjectCategory category = Facts.TryGetObject(objectId, out ObjectFactRecord known) ? known.Category : MapObjectCategory.Other;
		Facts.ApplyObject(new ObjectFactRecord { Id = objectId, Category = category, Tile = tile, State = state, ObservedAt = observedAt, Source = source });
	}

	private void ClearObjectFromRooms(string objectId)
	{
		foreach (var room in _rooms.Values) room.ConfirmedObjects.Remove(objectId);
	}

	public void OnObjectDroppedByCarrierDeath(string objectId)
	{
		if (_objectBaseInterest.TryGetValue(objectId, out var baseInterest))
			_objectInterest[objectId] = WeightMath.ObjectInterestAfterDrop(baseInterest);
	}

	// ─────────────────────────── 03문서 9-2/9-3장. 함정 개인 지식(기록 여부/예상 성공률) ───────────────────────────
	// 기록 여부/예상 해제 성공률은 지도 기록 전반과 동일하게 관찰자 개인 소유다. "함정 정보 전파"
	// (9-3장)는 07_전파 문서가 없어 UnitFunction.BroadcastWitnessEvent와 동일한 근사로 구현한다.
	private readonly HashSet<string> _trapRecorded = new();
	private readonly Dictionary<string, float> _trapExpectedSuccessRate = new();

	public bool IsTrapRecorded(string trapObjectId) => _trapRecorded.Contains(trapObjectId);

	public float GetTrapExpectedSuccessRate(string trapObjectId) => _trapExpectedSuccessRate.GetValueOrDefault(trapObjectId, 0f);

	// 9-2장: 시도 결과로 관측된 예상 해제 성공률을 기록해 이후 판단(9-4장 50% 기준)에 쓴다 — 오차
	// 범위 축소 공식이 없어 "시도 = 기록 확정"으로 단순화했다.
	public void RecordTrapAttempt(string trapObjectId, float observedRate)
	{
		_trapRecorded.Add(trapObjectId);
		_trapExpectedSuccessRate[trapObjectId] = observedRate;
	}

	// ─────────────────────────── 신규. "지금 보고 있는 몬스터" 위치 기록 ───────────────────────────
	// 15장/18장 수치를 목격 시점 스냅샷으로 저장한다(실시간 조회 아닌 "마지막 확인 기록") — UnitFunction.
	// CastRay가 적 발견 시마다 호출하며, 24장의 "유닛 마지막 확인 위치"가 이 기록이다. RecordedInfoType으로
	// 정보 유형을 남겨 PriorityRank/ShouldReplace가 낮은 우선순위 정보로 안 덮이게 막는다.
	private class MonsterSighting
	{
		public Vector3Int Tile;
		public float DangerSnapshot;
		public float InterestSnapshot;
		public InfoType RecordedInfoType;
		// 전파 정보(PropagatedInfoRecord.LastKnownTimestamp)와 어느 쪽이 최신인지 비교할 때 쓴다
		// (PropagationSystem.GetLatestKnownPosition).
		public float Timestamp;
		public string Species; // 식별된 종류(보고용 — 공용 지도 확대 시 종류까지 구분한다)
	}
	private readonly Dictionary<string, MonsterSighting> _monsterSightings = new();

	// monsterKey: target.name(인스턴스 식별자 — 위치는 개체별 정보라 HumanKnowledgeBase의 종/개체 누적 키와 별개). infoType 기본값 DirectWitness는 유일한 호출부(CastRay)가 시야 직접 목격이기 때문이며, 다른 정보 유형이 갱신하려 들면 아래 우선순위 게이트가 작동한다. timestamp 생략 시 Time.time이며, 간접(Indirect) 정보가 호출하면 실제 사건 시각을 넘겨야 한다(candidateIsNewer 기준).
	public void ObserveMonster(string monsterKey, Vector3Int tile, float dangerSnapshot, float interestSnapshot, InfoType infoType = InfoType.DirectWitness, float? timestamp = null, string speciesName = null)
	{
		float ts = timestamp ?? Time.time;

		// 24장 1~6번 규칙: 같은 기준(isLatest:true)으로 랭크를 매겨 비교하면 "직접 경험 > 직접 목격 >
		// 간접 파악", "같은 유형끼리는 더 최근 것"이 그대로 성립한다.
		if (_monsterSightings.TryGetValue(monsterKey, out var existing))
		{
			int candidateRank = WeightMath.PriorityRank(infoType, isLatest: true);
			int existingRank  = WeightMath.PriorityRank(existing.RecordedInfoType, isLatest: true);
			if (!WeightMath.ShouldReplace(candidateRank, existingRank, candidateIsNewer: ts >= existing.Timestamp)) return;
		}

		_monsterSightings[monsterKey] = new MonsterSighting
		{
			Tile = tile,
			DangerSnapshot = dangerSnapshot,
			InterestSnapshot = interestSnapshot,
			RecordedInfoType = infoType,
			Timestamp = ts,
			Species = speciesName,
		};
		// 보고용 사실: 식별한 적의 마지막 위치(지도 명세 3-표1). 소리 방향·미식별 피격만으로는 이 경로에 오지 않는다 — 호출부가 식별된 몬스터만 넘긴다.
		Facts.ApplyObject(new ObjectFactRecord { Id = monsterKey, Category = MapObjectCategory.Monster, TypeName = speciesName, Tile = tile, State = MapObjectState.Present, ObservedAt = ts, Source = infoType });
		SetTileDangerFromUnit(tile, dangerSnapshot); // 15장: "적이 있거나 있었던 타일은 그 적의 기록 위험도를 가짐"
		// 시야에서 벗어나도 이 항목을 지우지 않는다 — 15장 "유닛 사라짐 → 기록 위험도 유지 →
		// 안전 확인 후 감소"를 그대로 따른다. 오래된 목격 정보를 치우는 것은 이번 스코프 밖.
	}

	public bool TryGetMonsterSighting(string monsterKey, out Vector3Int tile, out float danger, out float interest)
		=> TryGetMonsterSighting(monsterKey, out tile, out danger, out interest, out _);

	public bool TryGetMonsterSighting(string monsterKey, out Vector3Int tile, out float danger, out float interest, out float timestamp)
	{
		if (_monsterSightings.TryGetValue(monsterKey, out var s))
		{
			tile = s.Tile; danger = s.DangerSnapshot; interest = s.InterestSnapshot; timestamp = s.Timestamp;
			return true;
		}
		tile = default; danger = 0f; interest = 0f; timestamp = 0f;
		return false;
	}

	// ─────────────────────────── 20장/21장/7-1장. 방 위험도·흥미도 ───────────────────────────
	// "인류가 방에 들어가면 시야로 확인한 정보로 방 위험도/흥미도 추정값이 실시간 반영된다"(v3 문서
	// 7-1장) — UnitFunction.CastRay가 자동 연동하며, 아래 클래스/메서드가 그 실체다.
	public enum RoomExploreState { Unexplored, Exploring, Complete }

	private class RoomKnowledge
	{
		public RoomExploreState State = RoomExploreState.Unexplored;
		public bool IsBossRoom;
		// 유닛/오브젝트 키별 마지막 확인값으로 저장 — 누적(+=)이 아니라 키로 덮어쓰기만 한다(CastRay가
		// 매 프레임 같은 키로 다시 부르므로 누적형이면 값이 폭증한다).
		public readonly Dictionary<string, (float danger, float interest)> ConfirmedUnits = new();
		public readonly Dictionary<string, (float danger, float interest)> ConfirmedObjects = new();
		// 이 방에서 이 유닛(관찰자)이 지금까지 처음 밝힌 바닥 타일 수 — Exploring→Complete 판정용.
		public int RevealedFloorTiles;
	}
	private readonly Dictionary<int, RoomKnowledge> _rooms = new();

	private RoomKnowledge GetOrCreateRoom(int roomId, bool isBossRoom)
	{
		if (!_rooms.TryGetValue(roomId, out var r))
		{
			r = new RoomKnowledge { IsBossRoom = isBossRoom };
			_rooms[roomId] = r;
		}
		return r;
	}

	public void SetRoomExploreState(int roomId, bool isBossRoom, RoomExploreState state)
		=> GetOrCreateRoom(roomId, isBossRoom).State = state;

	// 편성 계획이 미완료 방 수 B를 셀 때 생존자의 기억을 읽는다.
	public bool IsRoomExploreComplete(int roomId)
		=> _rooms.TryGetValue(roomId, out var r) && r.State == RoomExploreState.Complete;

	// 01번 문서 9장(검증문서 01-10): '보스를 정확 인지 + 방 확인'을 모두 충족해야 보스방으로 기록한다.
	// 다른 Observe*는 전부 isBossRoom=false로만 호출되므로 이 메서드가 IsBossRoom을 true로 승격시키는
	// 유일한 경로이며, UnitFunction.RecordSpottedEnemyKnowledge가 AccuratePerception으로 UnitType.isBoss 유닛을 인지했을 때만 호출한다.
	public void ConfirmBossRoom(int roomId)
		=> GetOrCreateRoom(roomId, false).IsBossRoom = true;

	// 04번 문서 4장: '알려진 적 공격 범위'를 회피 이동에 쓰려면 그 종의 공격범위를 '안다'는 게이트가 필요하다
	// — ConfirmBossRoom처럼 단순 setter이고 게이팅은 호출부(UnitFunction.RecordSpottedEnemyKnowledge)가 맡는다.
	// 스킬 구성은 고정이라 최초 확인이 곧 정답이다.
	private readonly Dictionary<string, int> _knownAttackRange = new Dictionary<string, int>();

	public void ConfirmAttackRange(string speciesKey, int hitRange)
	{
		if (!_knownAttackRange.ContainsKey(speciesKey)) _knownAttackRange[speciesKey] = hitRange;
	}

	public bool TryGetKnownAttackRange(string speciesKey, out int hitRange)
		=> _knownAttackRange.TryGetValue(speciesKey, out hitRange);

	// unitKey: 대상 유닛의 인스턴스 식별자(Unit.name) — 같은 유닛을 매 프레임 다시 불러도 최신값으로
	// 덮어쓸 뿐 중복 가산되지 않는다.
	public void ObserveUnitInRoom(int roomId, bool isBossRoom, string unitKey, float unitFinalDanger, float unitInterest)
		=> GetOrCreateRoom(roomId, isBossRoom).ConfirmedUnits[unitKey] = (unitFinalDanger, unitInterest);

	public void ObserveObjectInRoom(int roomId, bool isBossRoom, string objectKey, float objectDanger, float objectInterest)
		=> GetOrCreateRoom(roomId, isBossRoom).ConfirmedObjects[objectKey] = (objectDanger, objectInterest);

	// 20장 "인류는 방 전체 크기를 모른다"는 플레이어에게 진행률(%)을 노출하지 않는다는 뜻으로 해석 —
	// 완료 판정 자체는 내부적으로 totalFloorTilesInRoom(ground-truth)을 받아 누적, 도달 시 Complete로
	// 전환한다(비가역).
	public void ObserveRoomTileRevealed(int roomId, bool isBossRoom, int totalFloorTilesInRoom, Human owner)
	{
		var r = GetOrCreateRoom(roomId, isBossRoom);
		if (r.State == RoomExploreState.Complete) return;

		if (r.State == RoomExploreState.Unexplored)
			r.State = RoomExploreState.Exploring;

		r.RevealedFloorTiles++;
		if (totalFloorTilesInRoom > 0 && r.RevealedFloorTiles >= totalFloorTilesInRoom)
		{
			r.State = RoomExploreState.Complete;
			owner?.party?.OnRoomExploreCompleted(roomId); // 01번 문서 2장: 파티 단위 B+E 집계
		}
	}

	public float GetRoomDanger(int roomId, bool isBossRoom)
	{
		var r = GetOrCreateRoom(roomId, isBossRoom);
		float confirmed = r.ConfirmedUnits.Values.Sum(v => v.danger) + r.ConfirmedObjects.Values.Sum(v => v.danger);
		return r.State switch
		{
			RoomExploreState.Unexplored => isBossRoom ? WeightMath.UnexploredBossRoomBaseDanger : WeightMath.UnexploredNormalRoomBaseDanger,
			RoomExploreState.Exploring => confirmed + (isBossRoom ? WeightMath.ExploringBossRoomFixedDanger : WeightMath.ExploringNormalRoomFixedDanger),
			RoomExploreState.Complete => confirmed,
			_ => 0f,
		};
	}

	// 이 인류가 "지도로 아는" 방의 위험도 — 한 번이라도 들어가 시야로 밝힌(Exploring 이상) 방만 안다고 본다. 미탐색 방은 기본 가정값뿐이라 알려진 정보가 아니다(재출격의 "인류 지도상 안전한 진출 방" 판정용, 후퇴도주 2-3장). 읽기 전용이라 방 기록을 새로 만들지 않는다.
	public bool TryGetKnownRoomDanger(int roomId, out float danger)
	{
		danger = 0f;
		if (!_rooms.TryGetValue(roomId, out var r) || r.State == RoomExploreState.Unexplored) return false;
		danger = GetRoomDanger(roomId, r.IsBossRoom);
		return true;
	}

	public float GetRoomInterest(int roomId, bool isBossRoom)
	{
		var r = GetOrCreateRoom(roomId, isBossRoom);
		float confirmed = r.ConfirmedUnits.Values.Sum(v => v.interest) + r.ConfirmedObjects.Values.Sum(v => v.interest);
		return r.State switch
		{
			RoomExploreState.Unexplored => isBossRoom ? WeightMath.UnexploredBossRoomBaseInterest : WeightMath.UnexploredNormalRoomBaseInterest,
			RoomExploreState.Exploring => confirmed + (isBossRoom ? WeightMath.ExploringBossRoomFixedInterest : WeightMath.ExploringNormalRoomFixedInterest),
			RoomExploreState.Complete => confirmed,
			_ => 0f,
		};
	}

	// 방 탐사 상태를 조회 전용으로 노출 — 디버그 표시/외부 판단 로직에서 상태만 읽고 싶을 때 사용.
	public RoomExploreState GetRoomExploreState(int roomId) => _rooms.TryGetValue(roomId, out var r) ? r.State : RoomExploreState.Unexplored;

	// 이 유닛이 개인적으로 아는 방들의 합산값이다 — 22장 "던전 전체 위험도"와 달리 파티전멸/전멸흔적
	// 같은 진영 데이터는 포함하지 않는다(HumanKnowledgeBase 13장 소관).
	public float GetPersonalDungeonDanger() => _rooms.Keys.Sum(id => GetRoomDanger(id, _rooms[id].IsBossRoom));
	public float GetPersonalDungeonInterest() => _rooms.Keys.Sum(id => GetRoomInterest(id, _rooms[id].IsBossRoom));

	// ─────────────────────────── 거점 안 정보 전달 (후퇴도주 7-2장·R45, 코어 점령 6장·12-1장) ───────────────────────────
	// 거점에서 만난 인류끼리 서로가 아는 정보를 현장 지도에 반영한다. "허용된 전달 정보"의 범위는 문서가 정하지 않아 지도가 담는 것 중 사실 정보만 옮긴다:
	// 지형(벽·바닥), 오브젝트 위치와 위험도·흥미도(함정·문·코어 포함, 수거 사실), 몬스터 마지막 목격(간접 파악으로 — 24장 우선순위가 내 직접 정보를 지킨다), 방 탐사 상태·확인된 유닛/오브젝트·보스방 표시, 적 공격범위.
	// 내가 이미 아는 항목은 덮어쓰지 않는다. 전달받은 쪽이 직접 보지 않은 정보이므로 개인 기억·전역 지식(HumanKnowledgeBase)은 건드리지 않고(외부 기록 전달·생환 경험치 정산이 아니다) 던전 안 지도만 갱신한다.
	public struct SharedMapSummary
	{
		public int Tiles, Objects, Monsters, Rooms;
		public bool Any => Tiles + Objects + Monsters + Rooms > 0;
	}

	public SharedMapSummary MergeSharedFrom(PersonalMapKnowledge other)
	{
		var summary = new SharedMapSummary();
		if (other == null || ReferenceEquals(other, this)) return summary;

		// 지형 — 모르는 타일만 밝힌다(프론티어·지형 개정 번호는 RevealTile이 갱신).
		foreach (var kv in other._tileTerrain)
		{
			if (_tileTerrain.ContainsKey(kv.Key)) continue;
			LearnTile(kv.Key, kv.Value == 2, other._safeTiles.Contains(kv.Key)); // 전달받은 지형은 아는 것이지 직접 본 것이 아니다(탐색 집계 제외)
			summary.Tiles++;
		}

		// 오브젝트 — 아직 모르는 것만 위치와 위험도·흥미도를 옮기고, 상대가 수거·파괴를 안 사실은 반영한다.
		foreach (var kv in other._objectTile)
		{
			string id = kv.Key;
			if (other._knownCollectedObjects.Contains(id))
			{
				if (_knownCollectedObjects.Contains(id)) continue;
				if (!_objectTile.ContainsKey(id)) _objectTile[id] = kv.Value;
				OnObjectCollected(id);
				summary.Objects++;
				continue;
			}
			if (_objectTile.ContainsKey(id)) continue;

			_objectBaseDanger[id] = other._objectBaseDanger.GetValueOrDefault(id);
			_objectDanger[id] = other._objectDanger.GetValueOrDefault(id);
			_objectBaseInterest[id] = other._objectBaseInterest.GetValueOrDefault(id);
			_objectInterest[id] = other._objectInterest.GetValueOrDefault(id);
			_objectTile[id] = kv.Value;
			if (other._knownTrapTiles.ContainsKey(id)) _knownTrapTiles[id] = kv.Value;
			summary.Objects++;
		}

		// 몬스터 마지막 목격 — 간접 파악 정보로 전한다. 같은 몬스터에 대한 내 기록이 더 우선이거나 더 최신이면 ObserveMonster의 24장 게이트가 유지한다.
		foreach (var kv in other._monsterSightings)
		{
			bool known = _monsterSightings.ContainsKey(kv.Key);
			var s = kv.Value;
			ObserveMonster(kv.Key, s.Tile, s.DangerSnapshot, s.InterestSnapshot, InfoType.Indirect, s.Timestamp, s.Species);
			if (!known && _monsterSightings.ContainsKey(kv.Key)) summary.Monsters++;
		}

		// 방 기록 — 탐사 상태는 높은 쪽(미탐사 < 탐사 중 < 완료), 확인된 유닛·오브젝트는 내가 모르는 키만 더한다. 이게 재출격 판정의 "인류 지도상 안전한 진출 방"(TryGetKnownRoomDanger)의 근거가 된다.
		foreach (var kv in other._rooms)
		{
			var src = kv.Value;
			if (src.State == RoomExploreState.Unexplored && !src.IsBossRoom) continue;
			var dst = GetOrCreateRoom(kv.Key, src.IsBossRoom);
			bool changed = false;
			if (src.IsBossRoom && !dst.IsBossRoom) { dst.IsBossRoom = true; changed = true; }
			if (src.State > dst.State) { dst.State = src.State; changed = true; }
			foreach (var u in src.ConfirmedUnits)
				if (!dst.ConfirmedUnits.ContainsKey(u.Key)) { dst.ConfirmedUnits[u.Key] = u.Value; changed = true; }
			foreach (var o in src.ConfirmedObjects)
				if (!dst.ConfirmedObjects.ContainsKey(o.Key) && !_knownCollectedObjects.Contains(o.Key)) { dst.ConfirmedObjects[o.Key] = o.Value; changed = true; }
			if (changed) summary.Rooms++;
		}

		foreach (var kv in other._knownAttackRange) ConfirmAttackRange(kv.Key, kv.Value);

		// 보고용 사실도 항목별 관측 시각 규칙으로 병합한다 — 전달받은 사실은 원래 관측 시각을 유지한 채 간접 정보가 된다(지도 명세 4장).
		Facts.MergeFrom(other.Facts, InfoType.Indirect);
		return summary;
	}

	// ─────────────────────────── 디버그 표시 (인스펙터/로그용) ───────────────────────────
	public string BuildDebugSummary()
	{
		var sb = new StringBuilder();

		// 지형 밝히기는 칸 수가 금방 늘어나 텍스트 나열이 어려우므로 개수/층만 요약하고, 실제 모양은
		// GetTerrainTexture()로 그린 그림에서 확인한다.
		sb.AppendLine($"[지형 밝히기] {_tileTerrain.Count}칸 밝혀짐 (층: {string.Join(", ", KnownTerrainFloors)}) — 아래 텍스처 참고");

		sb.AppendLine($"[타일 위험도] {_tileDanger.Count}개");
		foreach (var kv in _tileDanger)
			sb.AppendLine($"  {kv.Key}: danger={kv.Value:0.##} (안전확인 경과 {_tileSafetyElapsed.GetValueOrDefault(kv.Key):0.#}s)");

		// 16장(v0.7 (1) 개정판): 확인 시간 중이라 아직 0으로 안 내려간 타일은 위 타일 위험도와
		// 동일하게 딕셔너리에 남아있다 — 그 목록을 그대로 보여준다.
		sb.AppendLine($"[타일 흥미도 확인중] {_tileInterest.Count}개 (기본값: 미탐사={WeightMath.UnexploredTileBaseInterest:0.##} / 탐사완료={WeightMath.ExploredTileBaseInterest:0.##})");
		foreach (var kv in _tileInterest)
			sb.AppendLine($"  {kv.Key}: interest={kv.Value:0.##} (확인 경과 {_tileInterestConfirmElapsed.GetValueOrDefault(kv.Key):0.#}s)");
		if (_objectTile.Count > 0)
		{
			foreach (var kv in _objectTile)
				sb.AppendLine($"  {kv.Value} (오브젝트 {kv.Key} 있음): 타일흥미도={GetTileInterest(kv.Value, kv.Key):0.##}");
		}

		sb.AppendLine($"[오브젝트] {_objectTile.Count}개");
		foreach (var kv in _objectTile)
		{
			float baseI = _objectBaseInterest.GetValueOrDefault(kv.Key);
			float curI = _objectInterest.GetValueOrDefault(kv.Key);
			float baseD = _objectBaseDanger.GetValueOrDefault(kv.Key);
			float curD = _objectDanger.GetValueOrDefault(kv.Key);
			sb.AppendLine($"  {kv.Key}: tile={kv.Value} interest={curI:0.##}(기본 {baseI:0.##}) danger={curD:0.##}(기본 {baseD:0.##})");
		}

		sb.AppendLine($"[몬스터 목격] {_monsterSightings.Count}개");
		foreach (var kv in _monsterSightings)
			sb.AppendLine($"  {kv.Key}: tile={kv.Value.Tile} danger={kv.Value.DangerSnapshot:0.##} interest={kv.Value.InterestSnapshot:0.##}");

		sb.AppendLine($"[방] {_rooms.Count}개 (개인 던전 위험도 {GetPersonalDungeonDanger():0.##} / 흥미도 {GetPersonalDungeonInterest():0.##})");
		foreach (var kv in _rooms)
			sb.AppendLine($"  room#{kv.Key} ({(kv.Value.IsBossRoom ? "보스방" : "일반")}, {kv.Value.State}, 바닥타일확인 {kv.Value.RevealedFloorTiles}칸, 확인유닛 {kv.Value.ConfirmedUnits.Count}/오브젝트 {kv.Value.ConfirmedObjects.Count}): danger={GetRoomDanger(kv.Key, kv.Value.IsBossRoom):0.##} interest={GetRoomInterest(kv.Key, kv.Value.IsBossRoom):0.##}");

		return sb.ToString();
	}
}
