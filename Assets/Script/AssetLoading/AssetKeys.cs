// 코드가 불러오는 Addressables 주소 모음 — Assets/AddressableAssetsData/AssetGroups의 m_Address와 반드시
// 같아야 한다(주소는 파일 위치와 무관해서 파일을 옮겨도 그대로다). 새 에셋을 코드에서 불러오려면 에셋을
// 종류별 폴더에 두고 → Addressables 그룹에 주소를 등록하고 → 여기 상수를 추가한 뒤 GameAssets로 불러온다.
// 주소 문자열은 Resources 시절 경로를 그대로 이어받았다(2026-10-02 전환).
public static class AssetKeys
{
    // ── 유닛 프리팹 (Prefabs/Units) — 주소 "Units/{유닛 타입 이름}", 전부 "Units" 라벨 ──
    public const string UnitsLabel = "Units";
    public static string Unit(string unitTypeName) => "Units/" + unitTypeName;

    // ── 데이터 (Data) ──
    public const string Map = "Data/map";
    public const string WaveData = "WaveData";
    public const string CodexManuscripts = "Data/codex_manuscripts";
    public const string PartyComposition = "Data/party_composition"; // PartyCompositionTable
    public const string LeaderCommands = "Data/leader_commands";     // LeaderCommandTable
    public const string WeightEvents = "Data/weight_events";         // WeightEventTable
    public const string Floor1Layout = "Data/floor1_layout"; // 1층 고정 레이아웃(방 배치 편집기 형식) — Data/floor1_layout.json

    // 1층 장난감 왕국 오브젝트 그림(선택 — 등록돼 있지 않으면 자리표시자). 파일: Art/Sprites/Objects/FloorOne/{주소의 obj/ 뒤}.png, 등록: Tools(new)/1층/리소스 주소 등록.
    public const string F1ClockTowerSprite = "obj/f1_clock_tower";   // 행진 시계탑 2×2
    public const string F1CarouselSprite   = "obj/f1_carousel";      // 회전목마 3×3
    public const string F1WorkshopSprite   = "obj/f1_workshop";      // 서랍식 수선소 3×2
    public const string F1PopupStudioSprite = "obj/f1_popup_studio"; // 팝업 설계실 2×2
    public const string F1KeyCoreSprite    = "obj/f1_key_core";      // 열쇠 코어 2×2
    public const string F1BlockWallSprite  = "obj/f1_block_wall";    // 조립 블록 성벽 1×1
    public const string F1RelicSprite      = "obj/f1_relic";         // 왕국의 유물 1×1
    public const string F1TrapBookSprite   = "obj/f1_trap_book";     // 덮이는 그림책 1×2
    public const string F1TrapBoxSprite    = "obj/f1_trap_box";      // 깜짝 상자 1×1
    public const string F1TrapLegoSprite   = "obj/f1_trap_lego";     // 폭발 레고 1×1
    // 왕 사망 뒤 환각이 풀린 장난감 모습 — 유닛별 SpriteLibraryAsset(라벨 구조는 원래 라이브러리와 같게). 파일: Art/Sprites/Units/ToyForm/{타입명}.spriteLib
    public static string F1ToyForm(string typeName) => "Units/ToyForm/" + typeName;
    public const string FloorColorThemes = "MapColorTheme_FloorAssignments";
    // Tools(new)/유닛/FSM+BT 설정 에셋 생성으로 만든다 — 없으면 각 FSMState가 내부 기본값을 쓴다.
    public const string AIBehaviorConfig = "FSM+BT/AIBehaviorConfig";
    public const string TacticalPriority = "FSM+BT/TacticalPriority";

    // ── 타일 (Art/Sprites/Tiles) ──
    public const string WallSprite = "Tile_StoneWall";
    public const string FloorSprite = "FloorTexture";
    public const string TileSpriteLibrary = "Tile/TileSpriteLibrary"; // "Floor" 카테고리(바닥 변형)만 쓴다
    public const string WallAutoTile = "Tile/WallAutoTile";           // 유니티 AutoTile(3×3 마스크) — Tools(new)/맵/벽 오토타일 생성

    // ── 머티리얼 (Art/Materials) — 코드로 만든 스프라이트·타일맵용 2D 조명 머티리얼(SpriteLit). Shader.Find로 만들면 빌드에서 셰이더가 빠져 null이 된다.
    public const string SpriteLitMaterial = "Materials/SpriteLit";

    // ── 오브젝트 스프라이트 (Art/Sprites/Objects) ──
    public const string CoreSprite = "obj/core";
    public const string TrapSprite = "obj/trap";
    public const string CorpseSprite = "obj/colapse";
    public const string LootSprite = "obj/obj1";
    public const string DoorOpenSprite = "obj/door_open";
    public const string DoorClosedSprite = "obj/door_closed";
    public const string DoorFrameSprite = "obj/door_frame"; // 회색조 — 층 벽 색을 입혀 쓴다
    public const string FogSprite = "obj/fog";
    // 파일 이름과 실제 그림이 반대다(stair_up2 = 내려가는 계단 그림) — MapRandering이 바꿔 배정한다.
    public const string StairUp2Sprite = "obj/stair_up2";
    public const string StairDown2Sprite = "obj/stair_down2";
    public const string ResourceBuildingSprite = "obj/GothicClocktower";
    public const string UnitBuildingSprite = "obj/GothicDollhouse";
    // debug 더미 건물(예전 유닛/자원 생산 건물 그림).
    public const string DummyUnitBuildingSprite = "obj/building";
    public const string DummyResourceBuildingSprite = "obj/resource_building";

    // ── VFX (Prefabs/VFX, Art/Sprites/VFX) ──
    public const string TorchPrefab = "Prefabs/VFX/Torch";
    public const string BlockBreakingVfx = "Prefabs/VFX/VFX_BlockBreaking";
    public const string CoreBoomHumanVfx = "Prefabs/VFX/VFX_CoreBoomHuman Variant";
    public const string CoreBoomMonsterVfx = "Prefabs/VFX/VFX_CoreBoomMonster Variant";
    public const string AttackZoneLibrary = "attackZone";

    // ── UI (Art/Sprites/UI) ──
    public const string WaveGaugeSprite = "UI/KtoDUI_1";
    public const string UIThemeAtlas = "UI/ui_theme"; // 공용 UI 테마 아틀라스(UITheme) — Art/Sprites/UI/Theme/ui_theme.png
}
