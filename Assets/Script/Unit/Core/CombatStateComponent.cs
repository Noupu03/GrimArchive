using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class CombatStateComponent : IUnitComponent
{
    private Unit _owner;
    
    public UnitCombatState State = new UnitCombatState { skillCooldowns = new float[8] }; // 1층 장난감 왕은 기술 6개(평타+액티브 5)

    
    public CombatStateComponent() { }

    public CombatStateComponent(Unit owner)
    {
        _owner = owner;
    }

    public void OnUpdate(float deltaTime) {}
    public void OnDespawn() {}
}


