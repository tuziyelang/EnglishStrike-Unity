using System;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Imports an independently Git-tracked five-tier Huanghelou A2 OBJ into
    /// the already-generated Wuhan street pass. Purely decorative: old collision
    /// and NavMesh are untouched. Fallback remains the old parametric tower.
    /// </summary>
    public static class WuhanHuanghelouModelPass
    {
        public const string SourceModelPath =
            "Assets/EnglishStrike/ArtSource/WuhanArchitecture/ES_Huanghelou_A2.obj";
        public const string VisualRoot = "Huanghelou_FiveTier_Landmark_Proxy";
        public const string ImportedObject = "Huanghelou_A2_ImportedGeometry";
        const string Mats = "Assets/EnglishStrike/Generated/WuhanLookDev/";

        static Material Mat(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");
        }

        /// <summary>
        /// Returns true only if the model was imported and had real geometry.
        /// On failure, the existing five-tier parametric model stays visible.
        /// </summary>
        public static bool Apply(Transform visualPassRoot)
        {
            if (!visualPassRoot) return false;
            var tower = visualPassRoot.Find(VisualRoot);
            if (!tower) return false;
            Restore(tower);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SourceModelPath);
            if (!prefab)
            {
                Debug.LogWarning("ES_HHL_A2: OBJ missing or not yet imported; using original parametric tower.");
                return false;
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab, tower) as GameObject;
            if (!instance)
            {
                Debug.LogWarning("ES_HHL_A2: unable to instantiate imported OBJ, keeping fallback.");
                return false;
            }

            instance.name = ImportedObject;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            var meshRenderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            var meshFilters = instance.GetComponentsInChildren<MeshFilter>(true);
            int triangleCount = 0;
            foreach (var filter in meshFilters)
            {
                if (!filter || !filter.sharedMesh) continue;
                var mesh = filter.sharedMesh;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    triangleCount += (int)(mesh.GetIndexCount(sub) / 3);
            }
            if (meshRenderers.Length == 0 || triangleCount < 10000)
            {
                UnityEngine.Object.DestroyImmediate(instance);
                Debug.LogWarning("ES_HHL_A2: incomplete imported mesh, keeping original parametric tower.");
                return false;
            }

            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(collider);

            foreach (var renderer in meshRenderers)
            {
                // OBJ may import either multiple nodes, or multiple submeshes
                // under one node. Respect the imported material name first.
                var old = renderer.sharedMaterials;
                var output = new Material[Mathf.Max(1, old.Length)];
                for (int slot = 0; slot < output.Length; slot++)
                {
                    string declared = slot < old.Length && old[slot] ? old[slot].name : "";
                    output[slot] = ResolveMaterial(declared, renderer.gameObject.name);
                }
                renderer.sharedMaterials = output;
                renderer.gameObject.layer = 0;
                renderer.gameObject.isStatic = true; // Geometry and lighting never animate.
            }

            // Keep old tower as a reversible fallback, but never draw two
            // overlapping roof systems (z-fighting and double draw calls).
            foreach (var renderer in tower.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer && !renderer.transform.IsChildOf(instance.transform))
                    renderer.enabled = false;
            Debug.Log("ES_HHL_A2: imported landmark mesh, " + triangleCount +
                " triangles; old generated tower renderers safely hidden.");
            return true;
        }

        public static int Restore(Transform tower)
        {
            if (!tower) return 0;
            var imported = tower.Find(ImportedObject);
            if (!imported) return 0;
            foreach (var renderer in tower.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer && !renderer.transform.IsChildOf(imported))
                    renderer.enabled = true;
            UnityEngine.Object.DestroyImmediate(imported.gameObject);
            return 1;
        }

        public static Material ResolveMaterial(string declared, string nodeName)
        {
            var description = (declared + " " + nodeName).ToUpperInvariant();
            string chosen;
            if (description.Contains("GOLD_GLAZE") ||
                description.Contains("GOLD_DETAILS"))
                chosen = "Tower_GlazedGold";
            else if (description.Contains("DARK_TIMBER"))
                chosen = "Tower_Roof_Underside";
            else if (description.Contains("RED_LACQUER") ||
                     description.Contains("LANTERN_RED"))
                chosen = "Tower_Red_Lacquer";
            else if (description.Contains("WINDOW_GLASS"))
                chosen = "Shop_Window_Glass";
            else if (description.Contains("BLACK_SIGN"))
                chosen = "Metal_Dark";
            else chosen = "Stone_Pavement";
            var material = Mat(chosen);
            if (!material)
                throw new InvalidOperationException("ES_HHL_A2: missing generated URP material " + chosen);
            return material;
        }
    }
}
