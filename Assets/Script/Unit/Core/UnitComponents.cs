using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct UnitStatusEffects
{
    public float stunDuration;
    public float slowDuration;
    public float poisonDuration;
    public float burnDuration;
}

[Serializable]
public struct UnitCombatState
{
    public float physicalAttackSpeed;
    public float magicalCastSpeed;
    public float actionCooldown;
    // 회피·방어·공격 실행 모션과 후딜이 끝나기 전에는 다음 행동 틱을 실행하지 않는다.
    public float actionRecoveryUntil;
    public float[] skillCooldowns;
    public bool isHitThisTurn;
    // 마지막으로 맞은 시각(Time.time, 0 이하 = 맞은 적 없음) — isHitThisTurn은 한 행동 틱만 켜져 프레임 단위로 도는 시스템(거점 공사 등)이 놓칠 수 있어 따로 기억한다.
    public float lastHitTime;
    public bool oneTimeReactUsed;
    public float evadeCooldown;
    public bool isCastingAttack;
    public float castTimer;
    public bool suppressHitVFX;
    public float currentAttackAngle;
    public float currentSpeed;
    // 07문서 17장(2026-07-31 신규): 이번 공격의 형태 — 피격 대상이 공격자를 정확 인지하지 못했을 때
    // 방향 정보를 얻을 수 있는지 판정하는 데 쓰인다(SkillAction.BeginAttackCast가 세팅).
    public AttackShape lastAttackShape;
    // 02번 문서 9번 항목: 이번 공격의 스킬 이름 — 피격자가 공격자 정체를 인지했을 때 그 스킬의 예상
    // 피해량을 직접 경험으로 확정하는 데 쓰인다(SkillAction.BeginAttackCast가 세팅).
    public string lastSkillName;
}

[Serializable]
public struct UnitPerceptionState
{
    public float stealth;
    public float baseVisibility;
    public float attackVisibilityBoostTimer;
    
    public Dictionary<object, PerceptionRecord> perceptionRecords;
    public int alertRecordCount;
    public HashSet<Vector3Int> visionOnlyNonEmptyTiles;
    public List<ThreatTileData> detectedThreats;
    public HashSet<Unit> personalSpottedEnemies;
}
