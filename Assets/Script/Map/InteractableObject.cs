using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class InteractableObject
{
    public string Id;
    // 대표 타일(멀티 타일 오브젝트는 가장 작은 좌표) — 개인 지도 등록·정보 패널 생존 확인이 이 값을 쓴다.
    public Vector3Int Position;
    // 멀티 타일 오브젝트(문 1×2 묶음)가 차지하는 모든 타일. null이면 Position 한 칸. GameSession이 이 타일 전부를 objectGrid에 같은 오브젝트로 등록하므로(별칭)
    // 타일 키로 조회하는 코드는 어느 칸에서든 같은 오브젝트를 얻는다.
    public List<Vector3Int> OccupiedTiles;
    public float BaseInterest;
    // 타일 최종 위험도 = 기본 탐사 위험도 + 오브젝트 위험도. 순수 루팅 대상은 기본값 0.
    public float BaseDanger;
    // 대상 기본 가시성 — 오브젝트가 타일의 가시성(일반 100/벽 0)을 무효화하고 대신 갖는 자기 값. 기본값 0.
    public float BaseVisibility = 0f;
    // "완전 차단 오브젝트" — 벽과 동일하게 시야(레이)를 물리적으로 막는 구조물 성격인지.
    // BaseVisibility(그 대상 자신이 인지되는지)와는 완전히 별개 속성이다 — 가시성이 낮아도 완전
    // 차단이 아니면 시야를 막지 않고, 반대로 가시성이 높아도 완전 차단이면 막는다.
    public bool IsFullyBlocking = false;
    public bool IsCollected;
    // 조사(investigate) 완료 여부 — Loot 오브젝트에만 의미가 있다(조사 50%감소 → 회수 0%감소 2단계).
    // Corpse/WipeoutTrace는 확인 즉시 흥미도 0으로 가는 단일 단계라 이 필드를 안 쓴다.
    public bool IsInvestigated;

    // 회수물이 차지하는 소지 한도 개분 — 일반 1, 2×2 이상 시설의 파괴 회수물 2. 시체는 이 값이 아니라 CarrySystem.UnitsOf가 3으로 본다.
    public int CarryUnits = 1;

    // 시설을 부숴 생긴 회수물이면 원래 시설 종류(FacilityKind 이름). 비어 있으면 일반 전리품.
    public string FacilityLootKey;
    public bool FacilityLootFromDefense;
    // 부서진 시설의 원래 건설비 — 플레이어가 되찾으면 20%를 돌려받는다.
    public Dictionary<ResourceType, int> FacilityLootCost;
    // 바닥·대원·파티를 거쳐도 같은 실물임을 알아보는 번호. null이면 Id. 내려놓으면 Id는 새로 받는다(개인 지도가 '수거된 것'으로 기억한 번호를 다시 쓰지 않는다).
    public string ItemId;
    // 인류 시체에 남은 물품(운반 중 사망) — 다른 인류가 꺼내 가고, 시체를 들면 그 자리에 떨어진다.
    public List<InteractableObject> ContainedItems;

    // 시체/전리품 등을 구분하기 위한 태그
    public List<string> Tags = new List<string>();
    // 시체(흔적)인 경우, 원인 제공자의 위험도 단계
    public DangerStage CauserStage;
    // WipeoutTrace 태그일 때만 사용 — HumanKnowledgeBase.RegisterWipeoutTrace()가 발급한 흔적 ID.
    // 생환 파티가 발견하면 OnWipeoutTraceReflected(TraceId)로 동일 ID당 1회만 던전 위험도에 반영한다.
    public string TraceId;

    // 인류 시체(Tags에 "Human" 포함)일 때만 사용 — 이 시체를 남긴 파티의 Party.Id. 어느 유닛이든
    // 이 시체를 처음 정확 인지하면 PartyDeathSystem이 이 값으로 원본 파티를 찾아 갱신한다.
    public string OwnerPartyId;

    // E_MONSTER_KILL_INDIRECT 연결용 — 몬스터 시체(Tags에 "Monster" 포함)일 때만 사용. 몬스터는
    // Destroy된 뒤라 Unit 참조로 종/개체 키를 다시 조회할 수 없으므로 RemoveDeadUnit이 Destroy 전에
    // 스냅샷해 둔다. MonsterKilledByHuman이 false면(야생 개체끼리 등) 간접 확인 대상이 아니다.
    public bool MonsterKilledByHuman;
    public string MonsterSpeciesKey;
    public bool MonsterIsSpecialUnit;
    public string MonsterIndividualKey;

    // 캐릭터별 시체 스프라이트 — Corpse 태그일 때만 의미가 있다. 죽은 유닛의 corpseSprite를 Destroy
    // 전에 스냅샷해 둔다. null이면 GameSession.SpawnObject가 공용 시체 스프라이트로 폴백한다.
    public Sprite CorpseSpriteOverride;

    // 시체는 스폰 웨이브 + 2가 되는 시점에 정리된다(시간이 아닌 웨이브 카운트 기준, 현재 웨이브
    // 포함) — 스폰 시점의 WaveNumber를 스냅샷해두면 DespawnCorpsesForNewWave가 새 웨이브마다 정리한다.
    public int SpawnWaveNumber;

    // Trap 태그일 때만 의미가 있다(그 외 태그는 전부 0) — Action_TrapDestroy가 매 틱 TrapHp를 깎는다.
    public float TrapHp;
    public float TrapMaxHp;
    // "예상 피해 오차 범위" — 통과 판정은 항상 TrapDamageMax(최대 예상 피해)를 쓴다.
    public float TrapDamageMin;
    public float TrapDamageMax;

    // CoreTag가 붙은 오브젝트에만 의미가 있다(코어 점령 v0.2). 체력이 0이 되면 CoreDestroyed가 켜지고 코어는 파괴 상태로 남는다 — 수복 명령(CoreSystem.TryRestore)으로만 돌아온다.
    public float CoreHp;
    public float CoreMaxHp;
    // 최초 완전 활성화 이력 — 파괴·수복과 무관하게 유지되고, 켜지기 전에는 누구도 공격할 수 없다(CoreMath.IsAttackable).
    public bool CoreEverActivated;
    public bool CoreDestroyed;

    // 문도 방어건물화: DoorTag가 붙은 오브젝트에만 의미가 있다. 체력이 0이 되면 DoorSystem.RemoveDoor가
    // 오브젝트를 제거해 통로가 뚫리고, 이후 배치 모드로만(원래 게이트 타일 자리에 한해) 재설치할 수 있다.
    public float DoorHp;
    public float DoorMaxHp;

    // 코어/문 자동 회복 — 마지막으로 채널링 데미지를 받은 뒤 흐른 시간. 데미지 적용 시 0으로
    // 리셋되고, 공격이 없는 동안 누적되다 회복 지연시간을 넘기면 회복을 시작한다. 기본값
    // float.MaxValue = "데미지 이력 없음"(회복 대상 아님).
    public float TimeSinceLastDamaged = float.MaxValue;

    // DoorSystem.UpdateProcess가 매 프레임 계산해 캐싱하는 현재 시각적 개폐 상태(스프라이트/
    // IsFullyBlocking 중복 재적용 방지용) — 실제 통행 가능 여부(진영 일치)와는 별개로,
    // 그쪽은 DoorSystem.IsBlockedByClosedDoor가 상시 판정하므로 이 값에 의존하지 않는다.
    public bool DoorIsOpenVisual;

    // 문 소유 진영은 방 소유권과 분리되어 생성/재설치되는 순간에만 고정되고 이후 방 점령과 무관하게
    // 유지된다. 최초 스폰 시엔 그 시점 방 소유 진영을 스냅샷(SpawnDoors), 파괴 후 재설치 시엔
    // 재설치한 플레이어 진영으로 고정(RebuildDoorAt).
    public FactionType DoorOwnerFaction = FactionType.Wild;

    // 보유 진영(지금은 플레이어)이 문을 클릭해 "열어 둔" 상태(코어 점령 v0.2 4·6장 문 제어). true면 닫힌 문의 진영 판정을 건너뛰어 누구나 통과하고(DoorSystem.IsBlockedByClosedDoor) 시야도 열린다.
    // 기본(false)은 기존 동작 — 항상 닫힘이고 보유 진영만 통과. 문이 파괴되면 오브젝트와 함께 사라지고 재설치된 문은 다시 false로 시작한다.
    public bool DoorManualOpen;

    // 인류 문 자동 개폐(코어 점령 v0.2 5-1·6장): 인류 소유 문은 인류가 접근하면 실제로 열리고(DoorSystem.NotifyApproachAttempt) 문 앞·뒤 2칸에 어느 진영이든 유닛이 있는 동안 열려 있어 몬스터도 따라 지나갈 수 있다. 구역이 비면 닫힌다.
    // 플레이어 문의 DoorManualOpen과 달리 AI가 정하는 상태다. DoorAutoOpenSince/DoorNextCloseCheck는 닫기 검사 스로틀용.
    public bool DoorAutoOpen;
    public float DoorAutoOpenSince;
    public float DoorNextCloseCheck;

    // 목책 전용 — 같은 기초 시설에 속한 문. 그 문이 열려 있는 동안 목책도 통과할 수 있다(문 안쪽 한 칸에 서는 목책이 열린 문을 따라 들어오는 흐름을 막지 않게). 파괴된 문(IsCollected)이면 연결이 끊긴 것이다.
    public InteractableObject LinkedGateDoor;

    // 명세서 v0.2 11~14항: 시체 진영 출처·정제 보상·누적 기준 진화 비용을 보관한다(시체 부패는 회의록 12.02로 제거됐다).
    public CorpseRecord CorpseEconomyData;

    // 명세서 v0.2 20-2·20-3항: 이동용 분해 완료 후 낙하한 1타일 분해 시설 오브젝트의 보존 페이로드.
    public const string DismantledFacilityTag = "Object/DismantledFacility";
    public BuildingData DismantledBuildingPayload;

    // 명세서 v0.2 12-표2·20-3-표1: 인접 낙하 공간 없이 운반자가 사망했을 때 같은 타일에 함께 보존되는 별도 회수 대상(시체 또는 1타일 분해 시설).
    public List<InteractableObject> CoexistingObjects;

    // 바닥에 다시 놓을 때 쓰는 복사본 — 같은 실물이지만 새 Id의 단일 타일 오브젝트다.
    public InteractableObject CloneForDrop(string newId, Vector3Int position)
    {
        var copy = (InteractableObject)MemberwiseClone();
        copy.ItemId = ItemId ?? Id;
        copy.Id = newId;
        copy.Position = position;
        copy.OccupiedTiles = null;
        copy.Tags = new List<string>(Tags);
        copy.CoexistingObjects = null;
        copy.IsCollected = false;
        copy.IsInvestigated = true;
        copy.MonsterKilledByHuman = false; // 처치 간접 확인은 원래 시체에서만 한다
        return copy;
    }

    public IEnumerable<Vector3Int> AllTiles()
    {
        if (OccupiedTiles == null) { yield return Position; yield break; }
        foreach (var t in OccupiedTiles) yield return t;
    }

    // 코어/문/함정 파괴는 인접 1칸에서만 가능 — 문은 두 칸이라 어느 칸에든 인접하면 된다(DoorGeometry).
    public bool IsAdjacentTo(Vector2Int pos, int radius = 1)
    {
        if (OccupiedTiles == null) return Mathf.Max(Mathf.Abs(pos.x - Position.x), Mathf.Abs(pos.y - Position.y)) <= radius;
        return DoorGeometry.IsAdjacentToAny(pos, OccupiedTiles, radius);
    }

    // pos에서 가장 가까운 점유 타일 — 접근 목적지·채널링 대상 타일·바라볼 방향에 쓴다.
    public Vector2Int NearestTileTo(Vector2Int pos)
        => OccupiedTiles == null ? new Vector2Int(Position.x, Position.y) : DoorGeometry.NearestTile(pos, OccupiedTiles);

    public InteractableObject(string id, Vector3Int position, float baseInterest, float baseDanger = 0f, List<string> tags = null, DangerStage causerStage = DangerStage.Stage0, string traceId = null, float baseVisibility = 0f, bool isFullyBlocking = false, float trapHp = 0f, float trapDamageMin = 0f, float trapDamageMax = 0f, float coreHp = 0f, float doorHp = 0f)
    {
        Id = id;
        Position = position;
        BaseInterest = baseInterest;
        BaseDanger = baseDanger;
        BaseVisibility = baseVisibility;
        IsFullyBlocking = isFullyBlocking;
        IsCollected = false;
        TrapHp = trapHp;
        TrapMaxHp = trapHp;
        TrapDamageMin = trapDamageMin;
        TrapDamageMax = trapDamageMax;
        CoreHp = coreHp;
        CoreMaxHp = coreHp;
        DoorHp = doorHp;
        DoorMaxHp = doorHp;

        if (tags != null)
        {
            Tags = new List<string>(tags);
        }
        else
        {
            // 기본값은 지나갈 수 있는 전리품("Object/Passable/Loot")으로 처리
            Tags = new List<string> { "Object/Passable/Loot" };
        }

        CauserStage = causerStage;
        TraceId = traceId;
    }
}
