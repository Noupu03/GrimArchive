using System.Linq;
using UnityEditor;
using UnityEngine;

// Rerunnable prefab setup: records which blood emitters float in front of units.
public static class BloodVfxSortingSetup
{
    private static readonly string[] PrefabNames = { "VFX_BloodDrip", "VFX_BloodSplash" };

    [MenuItem("Tools(new)/VFX/Apply Blood Sorting")]
    public static void Apply()
    {
        foreach (string name in PrefabNames)
        {
            string path = "Assets/Prefabs/VFX/" + name + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ParticleSystemRenderer[] renderers = root.GetComponentsInChildren<ParticleSystemRenderer>(true);
                BloodVfxSorting sorting = root.GetComponent<BloodVfxSorting>();
                if (sorting == null)
                {
                    // Capture the prefab's existing front emitters before AddComponent invokes OnEnable.
                    ParticleSystemRenderer[] airborne = renderers.Where(r => r.sortingOrder == UnitVisualSorting.AirborneBlood).ToArray();
                    sorting = root.AddComponent<BloodVfxSorting>();
                    sorting.Configure(airborne);
                }
                else sorting.Apply();

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"[Blood Sorting] {name}: {renderers.Length} emitters, "
                    + $"{renderers.Count(r => r.sortingOrder == UnitVisualSorting.AirborneBlood)} airborne.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
