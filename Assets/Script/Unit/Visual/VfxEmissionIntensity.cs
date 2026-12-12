using UnityEngine;

// Prefab-level brightness. Shared glow materials keep the original particle textures;
// each VFX instance applies its own intensity without changing other effects.
[DisallowMultipleComponent]
public sealed class VfxEmissionIntensity : MonoBehaviour
{
    private const string GlowShaderName = "GrimArchive/VFX/EmissionIntensity";
    private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

    [SerializeField, Range(0.5f, 2f)] private float intensity = 1f;

    private ParticleSystemRenderer[] _renderers;
    private MaterialPropertyBlock _propertyBlock;

    public float Intensity => intensity;

    // Used by the editor setup tool to store the chosen value on each prefab.
    public void Configure(float value)
    {
        intensity = Mathf.Clamp(value, 0.5f, 2f);
        Apply();
    }

    private void OnEnable() => Apply();

    private void Apply()
    {
        if (_renderers == null)
            _renderers = GetComponentsInChildren<ParticleSystemRenderer>(true);
        if (_propertyBlock == null)
            _propertyBlock = new MaterialPropertyBlock();

        foreach (ParticleSystemRenderer renderer in _renderers)
        {
            if (renderer == null || renderer.gameObject.name == "Shadow") continue;

            bool hasGlowMaterial = false;
            foreach (Material material in renderer.sharedMaterials)
            {
                if (material != null && material.shader != null && material.shader.name == GlowShaderName)
                {
                    hasGlowMaterial = true;
                    break;
                }
            }
            if (!hasGlowMaterial) continue;

            renderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetFloat(IntensityId, intensity);
            renderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
