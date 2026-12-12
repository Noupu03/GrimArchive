using UnityEngine;

// Keeps pooled blood particles in the intended draw bands on every activation.
// Airborne renderers are assigned in the prefab; every other renderer is ground blood.
[DisallowMultipleComponent]
public sealed class BloodVfxSorting : MonoBehaviour
{
    [SerializeField] private ParticleSystemRenderer[] airborneRenderers;

    private ParticleSystemRenderer[] _renderers;

    public void Configure(ParticleSystemRenderer[] airborne)
    {
        airborneRenderers = airborne;
        Apply();
    }

    private void OnEnable() => Apply();

    public void Apply()
    {
        if (_renderers == null)
            _renderers = GetComponentsInChildren<ParticleSystemRenderer>(true);

        foreach (ParticleSystemRenderer renderer in _renderers)
            if (renderer != null) renderer.sortingOrder = UnitVisualSorting.GroundBlood;

        if (airborneRenderers == null) return;
        foreach (ParticleSystemRenderer renderer in airborneRenderers)
            if (renderer != null) renderer.sortingOrder = UnitVisualSorting.AirborneBlood;
    }
}
