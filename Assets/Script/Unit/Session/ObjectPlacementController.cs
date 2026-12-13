using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Haare.Util.Logger;

// 오브젝트(O)/함정(P)/문 재설치 배치 모드 — 빌드 모드와 동일한 고스트 하나를 공유하고 모양/색만
// 종류별로 바꿔 쓴다. 몬스터(M)/코어(C) 배치 모드는 각각 건축물 생산 MVP와 코어 전면 개편으로
// 대체돼 제거됐다. InputManager 비대화를 막기 위해 분리됐고, 모드 간 배타 진입은 InputManager.Update()가 조율한다.
public class ObjectPlacementController
{
    public bool IsActive => _isObjectPlaceMode || _isTrapPlaceMode || _isDoorRepairMode || _isWallConvertMode || _isDummyBuildingMode;
    // BottomMenuBar의 개별 서브버튼(오브젝트/함정/문 재설치) 하이라이트·토글용.
    public bool IsObjectModeActive => _isObjectPlaceMode;
    public bool IsTrapModeActive => _isTrapPlaceMode;
    public bool IsDoorRepairModeActive => _isDoorRepairMode;
    // debug 전용 — 바닥 타일을 벽으로 전환하는 모드(BottomMenuBar debug 서브메뉴).
    public bool IsWallConvertModeActive => _isWallConvertMode;
    // 더미 건물 배치 모드(debug 전용) — 기능 없이 건물 판정만 있는 더미 건물. 어느 더미 건물이
    // 켜져 있는지는 표시용 이름(ActiveDummyBuildingName)으로 구분한다.
    public bool IsDummyBuildingModeActive => _isDummyBuildingMode;
    public string ActiveDummyBuildingName => _dummyBuildingDisplayName;

    // debug 전용 토글 — 켜져 있으면 돌 자원을 소모하지 않고, 배치 후에도 모드를 유지해 연속으로 계속 배치할 수 있다.
    public bool DebugUnlimitedTrapPlacement;

    private readonly GameSession _gameSession;
    private readonly UnitGenerate _unitGenerate;
    private readonly ResourceManager _resourceManager;
    private readonly BuildingManager _buildingManager;
    private readonly PlacementGhost _ghost = new PlacementGhost("PlacementGhost");
    // 문 재설치 고스트가 매 프레임 쓰는 버퍼(할당 방지) — 묶음의 칸 목록과 그 월드 중심.
    private readonly List<Vector3Int> _doorGhostTiles = new List<Vector3Int>();
    private readonly List<Vector3> _doorGhostCenters = new List<Vector3>();

    private bool _isObjectPlaceMode;
    private bool _isTrapPlaceMode;
    private bool _isDoorRepairMode;
    private bool _isWallConvertMode;
    private bool _isDummyBuildingMode;

    // 고스트 스프라이트는 모드 진입 때 Addressables로 불러와 보여 준다(PlacementGhost.ShowAsync).
    private Sprite _dummyBuildingSprite;
    private string _dummyBuildingDisplayName;

    public ObjectPlacementController(GameSession gameSession, UnitGenerate unitGenerate, ResourceManager resourceManager, BuildingManager buildingManager)
    {
        _gameSession = gameSession;
        _unitGenerate = unitGenerate;
        _resourceManager = resourceManager;
        _buildingManager = buildingManager;
    }

    public void EnterObjectMode()
    {
        if (_isObjectPlaceMode) return;
        _isTrapPlaceMode = false;
        _isDoorRepairMode = false;
        _isWallConvertMode = false;
        _isDummyBuildingMode = false;
        _isObjectPlaceMode = true;

        _ghost.ShowAsync(AssetKeys.CoreSprite, () => _isObjectPlaceMode).Forget();
        LogHelper.Log(LogHelper.GAME, "오브젝트 배치 모드 진입 (우클릭: 생성)");
    }

    public void EnterTrapMode()
    {
        if (_isTrapPlaceMode) return;
        _isObjectPlaceMode = false;
        _isDoorRepairMode = false;
        _isWallConvertMode = false;
        _isDummyBuildingMode = false;
        _isTrapPlaceMode = true;

        _ghost.ShowAsync(AssetKeys.TrapSprite, () => _isTrapPlaceMode).Forget();
        string costNotice = DebugUnlimitedTrapPlacement ? "debug 무제한 설치 — 자원 소모 없음" : $"생명 에너지 {ResourceManager.TrapPlaceLifeEnergyCost} 소모";
        LogHelper.Log(LogHelper.GAME, $"함정 배치 모드 진입 ({costNotice}, 우클릭: 생성)");
    }

    // debug 전용 — 바닥 타일을 벽으로 전환하는 모드 진입.
    public void EnterWallConvertMode()
    {
        if (_isWallConvertMode) return;
        _isObjectPlaceMode = false;
        _isTrapPlaceMode = false;
        _isDoorRepairMode = false;
        _isDummyBuildingMode = false;
        _isWallConvertMode = true;

        // MapRandering과 같은 벽 스프라이트 — 실제 벽 타일과 같은 아트로 미리보기.
        _ghost.ShowAsync(AssetKeys.WallSprite, () => _isWallConvertMode).Forget();
        LogHelper.Log(LogHelper.GAME, "debug 벽 변환 모드 진입 (우클릭: 바닥 타일을 벽으로 전환)");
    }

    // 문도 방어건물화 — 파괴된 문을 원래 게이트 자리에만 재설치.
    public void EnterDoorRepairMode()
    {
        if (_isDoorRepairMode) return;
        _isObjectPlaceMode = false;
        _isTrapPlaceMode = false;
        _isWallConvertMode = false;
        _isDummyBuildingMode = false;
        _isDoorRepairMode = true;

        _ghost.ShowAsync(AssetKeys.DoorOpenSprite, () => _isDoorRepairMode).Forget();
        LogHelper.Log(LogHelper.GAME, $"문 재설치 모드 진입 (생명 에너지 {ResourceManager.DoorRepairLifeEnergyCost} 소모, 파괴된 문 자리만 선택 가능, 우클릭: 설치)");
    }

    // 더미 건물 배치 모드(debug 전용) — spriteKey는 Addressables 주소(AssetKeys), displayName은
    // BuildingControlPanel/로그에 쓰일 표시 이름이다. 같은 그룹의 다른 더미 스프라이트로 전환할
    // 때도(이미 이 모드여도) 다시 진입시켜 스프라이트/이름을 갱신한다.
    public void EnterDummyBuildingMode(string spriteKey, string displayName)
    {
        _isObjectPlaceMode = false;
        _isTrapPlaceMode = false;
        _isDoorRepairMode = false;
        _isWallConvertMode = false;
        _isDummyBuildingMode = true;

        _dummyBuildingSprite = null; // 로드가 끝날 때까지는 설치하지 않는다
        _dummyBuildingDisplayName = displayName;
        ShowDummyBuildingGhostAsync(spriteKey, displayName).Forget();
        LogHelper.Log(LogHelper.GAME, $"더미 건물({displayName}) 배치 모드 진입 (기능 없음, 건물 판정만, 우클릭: 설치)");
    }

    private async UniTaskVoid ShowDummyBuildingGhostAsync(string spriteKey, string displayName)
    {
        Sprite sprite = await _ghost.ShowAsync(spriteKey, () => _isDummyBuildingMode && _dummyBuildingDisplayName == displayName);
        if (sprite != null) _dummyBuildingSprite = sprite;
    }

    private static void WarnOrderFailed(string message)
    {
        LogHelper.Warning(LogHelper.GAME, message);
        NoticeCenter.Instance?.PushMomentary(message, NoticeCenter.WarningColor);
    }

    public void ExitMode()
    {
        _isObjectPlaceMode = false;
        _isTrapPlaceMode = false;
        _isDoorRepairMode = false;
        _isWallConvertMode = false;
        _isDummyBuildingMode = false;
        _ghost.Hide();
    }

    public void Update(Vector3 floorOffset, int currentFloor)
    {
        Vector2 mousePos = GameInputScheme.PointerScreenPos;
        Vector3Int gridPos = ScreenGridUtil.ScreenToGridPos(mousePos, floorOffset, currentFloor);

        // 이미 다른 오브젝트가 있거나(objectGrid) 벽/유닛으로 막혀있으면(IsAreaClear) 놓을 수 없다.
        // 문 재설치 모드는 "원래 게이트(복도) 자리"인지만, 벽 변환 모드(debug)는 "아직 벽이 아닌
        // 타일"인지만, 더미 건물 모드(debug)는 BuildingManager.CanInstallAt(다른 건물과 동일한
        // 판정 규칙)인지만 확인한다 — 다 자유로운 위치 배치가 아니다.
        bool canPlace = _gameSession != null && _unitGenerate != null
            && !_gameSession.objectGrid.ContainsKey(gridPos)
            && (_isDoorRepairMode ? _gameSession.IsRepairableDoorTile(gridPos)
                : _isWallConvertMode ? _gameSession.IsFloorTileConvertibleToWall(gridPos)
                // 더미 건물은 점령 여부 무관, 바닥 타일이면 어디든 설치 가능.
                : _isDummyBuildingMode ? (_buildingManager != null && _buildingManager.CanInstallAt(gridPos, Vector2Int.one, requireOwnership: false))
                : _unitGenerate.IsAreaClear(new Vector2Int(gridPos.x, gridPos.y), Vector2.one, currentFloor));

        // 함정 설치·문 재설치도 건설이라 담당 코어가 파괴된 층에서는 할 수 없다(코어 점령 v0.2 4-1장 — debug 무제한 설치는 예외).
        bool needsCoreFunctions = (_isTrapPlaceMode && !DebugUnlimitedTrapPlacement) || _isDoorRepairMode;
        bool coreBlocked = needsCoreFunctions && !BuildingManager.AreCoreFunctionsActive(gridPos.z);
        if (coreBlocked) canPlace = false;

        // 문 재설치·함정 설치(debug 무제한 설치 제외)는 건설과 같은 현장 작업이라 자리가 다른 건설 계획·오브젝트와 겹치면 지정할 수 없다 — 문은 묶음 전체를 본다.
        if (canPlace && _buildingManager != null && (_isDoorRepairMode || (_isTrapPlaceMode && !DebugUnlimitedTrapPlacement)))
            canPlace = _isDoorRepairMode
                ? _buildingManager.GetDoorSiteBlockReason(gridPos, out _, out _) == null
                : _buildingManager.GetTrapSiteBlockReason(gridPos) == null;

        // 문 재설치는 방 쪽 줄(1×2 묶음) 전체가 한 번에 생기므로 고스트도 칸마다 한 장씩, 실제 문과 같은 방향으로 보여 준다.
        if (_isDoorRepairMode && _gameSession != null && _gameSession.TryGetDoorGroupTiles(gridPos, _doorGhostTiles, out float groupRotation))
        {
            _doorGhostCenters.Clear();
            foreach (var t in _doorGhostTiles) _doorGhostCenters.Add(new Vector3(t.x + 0.5f, t.y + 0.5f, 0f) + floorOffset);
            _ghost.UpdateTiles(_doorGhostCenters, groupRotation, canPlace);
        }
        else
            _ghost.UpdatePosition(gridPos, floorOffset, canPlace);

        // 우클릭 취소는 없다 — 취소는 BottomMenuBar에서 다른 메뉴로 전환하거나 같은 서브 버튼을
        // 다시 눌러야 한다. 설치 확정 입력은 "좌클릭=선택, 우클릭=실행" 관례에 따라 우클릭이다.
        if (GameInputScheme.SecondaryDown && coreBlocked && !GUIMouseUtil.IsPointerOverAnyPanel())
            NoticeCenter.Instance?.PushMomentary(BuildingManager.DescribeBlock(BuildBlock.CoreDestroyed), NoticeCenter.WarningColor);

        if (GameInputScheme.SecondaryDown && canPlace)
        {
            if (!GUIMouseUtil.IsPointerOverAnyPanel())
            {
                if (_isObjectPlaceMode)
                {
                    _gameSession.SpawnLootObjectAt(gridPos);
                    ExitMode();
                }
                else if (_isTrapPlaceMode)
                {
                    // debug 무제한 설치면 자원·작업 없이 즉시 설치하고 모드를 유지한다. 평소엔 건설과 같은 현장 작업이다 — 비용을 선점한 계획이 서고
                    // 작업자가 도착해 끝내면 함정이 선다(BuildingManager.SiteWork). 자원이 부족하면 모드를 유지해 자원을 모은 뒤 같은 위치에 다시 시도할 수 있다.
                    if (DebugUnlimitedTrapPlacement)
                    {
                        _gameSession.SpawnTrapAt(gridPos);
                    }
                    else
                    {
                        string trapFailure = "함정을 지정할 수 없습니다.";
                        if (_buildingManager != null && _buildingManager.TryOrderTrapSite(gridPos, out trapFailure)) ExitMode();
                        else WarnOrderFailed(trapFailure);
                    }
                }
                else if (_isWallConvertMode)
                {
                    // debug 도구라 배치 후에도 모드를 유지 — 연속으로 여러 타일을 벽으로 바꿀 수 있다.
                    _gameSession.DebugConvertFloorTileToWall(gridPos);
                }
                else if (_isDoorRepairMode)
                {
                    // 문 재설치도 건설과 같은 현장 작업이다 — 비용을 선점한 계획이 서고 작업자가 도착해 끝내면 문이 선다. 자원이 부족하면 모드를 유지한다.
                    string doorFailure = "문을 재설치할 수 없습니다.";
                    if (_buildingManager != null && _buildingManager.TryOrderDoorSite(gridPos, out doorFailure)) ExitMode();
                    else WarnOrderFailed(doorFailure);
                }
                else if (_isDummyBuildingMode && _dummyBuildingSprite != null)
                {
                    // debug 도구라 자원 소모 없이, 배치 후에도 모드를 유지해 연속으로 여러 개 설치할 수
                    // 있다(바닥 → 벽 변환 모드와 동일한 관례).
                    _buildingManager?.InstallDummyBuilding(gridPos, _dummyBuildingSprite, _dummyBuildingDisplayName);
                }
            }
        }
    }
}
