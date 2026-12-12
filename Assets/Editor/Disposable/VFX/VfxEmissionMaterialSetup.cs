using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Rerunnable setup: creates dedicated emission materials and assigns them only to selected VFX.
// Shadow systems and transparent placeholder materials retain their original materials.
public static class VfxEmissionMaterialSetup
{
    private const string PrefabFolder = "Assets/Prefabs/VFX/";
    private const string MaterialFolder = "Assets/Art/Materials/VFX/";

    private static readonly string[] GlowSourceMaterials =
    {
        "M_Square", "M_Diamond", "M_CriclePulse", "M_Heal", "M_ShieldArc",
        "M_Hexagon", "M_Skull", "M_MusicalNote", "M_Sword",
    };

    // Brief focal flashes can be brighter. Wide or persistent effects stay restrained.
    // Dark/physical VFX (blood, breaking, nails, etc.) are not in this table.
    private static readonly Dictionary<string, float> PrefabIntensities = new Dictionary<string, float>
    {
        { "VFX_Burst", 1.3f },
        { "VFX_CoreBoomHuman Variant", 1.6f },
        { "VFX_CoreBoomMonster Variant", 1.6f },
        { "VFX_Curse", 0.85f },
        { "VFX_ElectricSpark", 1.3f },
        { "VFX_Fire", 1.3f },
        { "VFX_FireBall", 1.5f },
        { "VFX_Guard", 1.0f },
        { "VFX_GuardBreak", 1.1f },
        { "VFX_Heal", 1.2f },
        { "VFX_HitSpark", 1.15f },
        { "VFX_IceCloud", 1.0f },
        { "VFX_Lightning", 1.6f },
        { "VFX_Parry", 1.15f },
        { "VFX_PillarsOfLight", 1.1f },
        { "VFX_Smash", 1.0f },
        { "VFX_SongOfWarrior", 0.9f },
        { "VFX_SurpriseAttack", 1.0f },
        { "VFX_SwordStorm", 1.05f },
    };

    private static readonly string[] TargetPrefabs =
    {
        "VFX_Burst", "VFX_CoreBoomHuman Variant", "VFX_CoreBoomMonster Variant",
        "VFX_Curse", "VFX_ElectricSpark", "VFX_Fire", "VFX_FireBall",
        "VFX_Guard", "VFX_GuardBreak", "VFX_Heal", "VFX_HitSpark",
        "VFX_IceCloud", "VFX_Lightning", "VFX_Parry", "VFX_PillarsOfLight",
        "VFX_Smash", "VFX_SongOfWarrior", "VFX_SurpriseAttack", "VFX_SwordStorm",
    };

    [MenuItem("Tools(new)/VFX/Apply Emission Materials")]
    public static void Apply()
    {
        Shader shader = Shader.Find("GrimArchive/VFX/EmissionIntensity");
        if (shader == null)
        {
            Debug.LogError("[VFX Emission] Dedicated shader is missing.");
            return;
        }

        var glowMaterials = new Dictionary<string, Material>();
        foreach (string sourceName in GlowSourceMaterials)
        {
            Material source = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + sourceName + ".mat");
            if (source == null)
            {
                Debug.LogError("[VFX Emission] Source material is missing: " + sourceName);
                return;
            }

            string path = MaterialFolder + "M_Glow_" + sourceName.Substring(2) + ".mat";
            Material glow = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (glow == null)
            {
                glow = new Material(shader);
                AssetDatabase.CreateAsset(glow, path);
            }

            glow.shader = shader;
            glow.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
            glow.SetColor("_BaseColor", source.GetColor("_BaseColor"));
            glow.SetFloat("_Intensity", 1f);
            EditorUtility.SetDirty(glow);
            AssetDatabase.SaveAssetIfDirty(glow);
            glowMaterials.Add(sourceName, glow);
        }

        int changedPrefabs = 0;
        int changedMaterialSlots = 0;
        foreach (string prefabName in TargetPrefabs)
        {
            string path = PrefabFolder + prefabName + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            try
            {
                foreach (ParticleSystemRenderer renderer in root.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (renderer.gameObject.name == "Shadow") continue;

                    Material[] materials = renderer.sharedMaterials;
                    bool rendererChanged = false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        Material current = materials[i];
                        if (current == null) continue;

                        string sourceName = current.name.StartsWith("M_Glow_")
                            ? "M_" + current.name.Substring("M_Glow_".Length)
                            : current.name;
                        if (!glowMaterials.TryGetValue(sourceName, out Material glow) || current == glow)
                            continue;

                        materials[i] = glow;
                        changed = true;
                        rendererChanged = true;
                        changedMaterialSlots++;
                    }

                    if (rendererChanged) renderer.sharedMaterials = materials;
                }

                VfxEmissionIntensity emission = root.GetComponent<VfxEmissionIntensity>();
                if (emission == null)
                {
                    emission = root.AddComponent<VfxEmissionIntensity>();
                    changed = true;
                }

                float desiredIntensity = PrefabIntensities[prefabName];
                if (!Mathf.Approximately(emission.Intensity, desiredIntensity))
                {
                    emission.Configure(desiredIntensity);
                    changed = true;
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changedPrefabs++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        Debug.Log($"[VFX Emission] Assigned {changedMaterialSlots} material slots in {changedPrefabs} prefabs; Shadow particles kept unchanged.");
    }
}
