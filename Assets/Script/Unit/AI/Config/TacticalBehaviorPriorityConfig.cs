using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tactical FSM 상태 안에서 BT Selector 자식 순서를 결정하는 설정(에셋: Data/AI/TacticalPriority, Addressables 주소 "FSM+BT/TacticalPriority").
/// 03문서 2-1장 기본 순서(함정 대응 > 경계 > 조사 > 대기, 공황 항상 최우선)를 따르되 포메이션은 파티
/// 보호 목적이라 별도 판단으로 최하위에 둔다. 비주얼 스크립팅 전환 시 Entry는 BT 노드
/// (TacticalBehaviorType이 타입 식별자), 순서는 Selector 자식 연결 순서, enabled는 노드 활성화 여부로 대응된다.
/// </summary>
[CreateAssetMenu(menuName = "GrimArchive/AI/TacticalBehaviorPriority", fileName = "TacticalPriority")]
public class TacticalBehaviorPriorityConfig : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        [Tooltip("행동 종류")]
        public TacticalBehaviorType behavior;
        [Tooltip("false 이면 BT에서 완전히 제외됨 (해당 행동이 절대 수행되지 않음)")]
        public bool enabled = true;
    }

    // 2026-09-04(사용자 요청): 보호 포메이션은 인류측 전부 비활성화. 되돌릴 때는 아래 enabled를
    // true로(TacticalFSMState.cs 폴백/GetPriority도 같이). 함정 대응은 그대로 자동 판정 유지 —
    // 대신 해제 시도자 선정을 "가장 가까운 1명"으로 단순화(TrapPartySystem.cs 참고).
    [Tooltip("위에서 아래 순서로 우선순위 높음. 03문서 2-1장 기준 기본값 적용.")]
    public List<Entry> order = new List<Entry>
    {
        new Entry { behavior = TacticalBehaviorType.Panic,          enabled = true },
        new Entry { behavior = TacticalBehaviorType.JoinCombatWait, enabled = true },
        new Entry { behavior = TacticalBehaviorType.TrapResponse, enabled = true },
        new Entry { behavior = TacticalBehaviorType.Alert,        enabled = true },
        new Entry { behavior = TacticalBehaviorType.Rest,         enabled = true },
        new Entry { behavior = TacticalBehaviorType.Investigate,  enabled = true },
        new Entry { behavior = TacticalBehaviorType.Wait,         enabled = true },
        new Entry { behavior = TacticalBehaviorType.Formation,    enabled = false },
        new Entry { behavior = TacticalBehaviorType.FacilityAttack, enabled = true },
        new Entry { behavior = TacticalBehaviorType.CoreAttack,   enabled = true },
        new Entry { behavior = TacticalBehaviorType.DoorAttack,   enabled = true },
    };

    public bool IsEnabled(TacticalBehaviorType type)
    {
        foreach (var e in order)
            if (e.behavior == type) return e.enabled;
        return true;
    }
}

/// <summary>
/// Tactical BT Selector 자식 노드 종류.
/// 비주얼 스크립팅 전환 시 이 enum 값이 BTNodeSO 파생 클래스의 타입 식별자가 된다.
/// </summary>
public enum TacticalBehaviorType
{
    Panic,         // [폐기 예정] 공황 무작위 걸음 — 후퇴도주 문서에서 공황은 전투 불이익 + 도주 판정이라 대체됨(panicBehaviorEnabled=false 유지). 직렬화된 enum 값이라 삭제하지 않고 남김
    // 07문서 7장/07-A 9장: 위험도 2단계+비근거리 정확 인지 적일 때 전투 합류 대기 — 소리·함정 대응보다
    // 먼저 확인해야 16-4장 우선순위 표가 성립한다.
    JoinCombatWait,
    TrapResponse,  // 함정 대응 (Disarm → Bypass → Destroy → ZoneEscape 내부 순서 고정 — 통과는 전투·긴급 보호 전용이라 여기 없다)
    Alert,         // 경계 (수상한 타일 접근 / 전투 후 주변 수색)
    Investigate,   // 조사 오브젝트 상호작용
    Wait,          // 지정 위치/목적 대기
    Formation,     // 보호 포메이션 유지
    // 자기 진영 소유가 아닌 방의 코어 공격 — 최후순위, 인류 전용. ⚠️ 플레이어 몬스터는 절대 스스로
    // 공격하지 않는다 — 반드시 플레이어 명령(PlayerCommandFSMState.ExecutePlayerAttackObject)으로만 가능하다.
    CoreAttack,
    // 인류 전용 — 이미 점령한 방의 경계 문 중 아직 다른 진영 소유인 문을 부순다. CoreAttack과 동급 최후순위.
    DoorAttack,
    // 인류 전용 — 후퇴 목적 거점에 도착해 휴식 모션으로 회복한다(후퇴도주 문서 2-1장). 경계(전투 후 수색 포함) 바로 아래, 조사·대기·코어/문 공격 위에 둔다. 설정 에셋에 항목이 없어도 TacticalFSMState가 이 자리에 자동 삽입한다(직렬화된 enum 값을 밀지 않으려 맨 뒤에 추가).
    Rest,
    // 인류 전용 — 집중 공격 지정 적을 직접 보다가 놓쳤을 때 마지막 확인 위치를 최대 5초(도착 후 확인 대기 3초 포함) 추적한다(리더 명령 12-2장). 전투(적을 보고 있음)가 아니라서 Combat이 아닌 Tactical이 맡고, 경계(Alert) 바로 위에 둔다. 설정 에셋에 항목이 없어도 TacticalFSMState가 이 자리에 자동 삽입한다(직렬화된 enum 값을 밀지 않으려 맨 뒤에 추가).
    FocusPursuit,
    // 인류 전용 — 탐색·회수·소탕 파티의 대원이 조사 정보를 확보한 비전투 시설을 채널링으로 공격한다(회의록 12.02). 집결 명령(Wait)과 교전(Combat)에 밀리고, 조사(Investigate) 후보가 없을 때만 새 대상을 고른다. 설정 에셋에 항목이 없어도 TacticalFSMState가 코어/문 공격 바로 위에 자동 삽입한다(직렬화된 enum 값을 밀지 않으려 맨 뒤에 추가).
    FacilityAttack,
}
