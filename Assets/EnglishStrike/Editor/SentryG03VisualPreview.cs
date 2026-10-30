using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Strictly opt-in visual-only comparison of the more detailed G03 Sentry.
    /// Never used by the normal combat scene builder, so unverified materials,
    /// scale and mobile performance cannot silently replace shipped A1 content.
    /// </summary>
    public static class SentryG03VisualPreview
    {
        public const string ImportedNodeName = "ES_G03_Experimental_Detailed_Sentry";
        const string LookDev = "Assets/EnglishStrike/Generated/WuhanLookDev/";
        const float ExperimentalModelScale = .65f; // G03 source 3.24m to approx 2.1m tall
        // BatchByMaterial uses StringComparer.Ordinal, so material slot order
        // stays deterministic if Unity combines OBJ parts into one renderer.
        static readonly string[] OrderedMaterialNames = {
            "01_G03_SoftIvoryPaint", "02_G03_HighlightPorcelain",
            "03_G03_SideWornCeramic", "04_G03_CarbonJoint",
            "05_G03_MachinedSteel", "06_G03_Gunmetal",
            "07_G03_ServiceOrange", "08_G03_ActuatorBrass",
            "09_G03_CoreEmission", "10_G03_EyeEmission",
            "12_G03_DarkPanelWells"
        };

        [MenuItem("English Strike/Art/Experimental/Preview G03 on Selected Sentry (No APK)")]
        public static void OnMenu()
        {
            var selected = Selection.activeGameObject;
            var sentry = selected ?
                selected.GetComponentInParent<EnglishStrike.EnemyBrain>() : null;
            if (!sentry || !sentry.visual ||
                sentry.kind != EnglishStrike.EnemyBrain.Kind.Sentry)
            {
                Debug.LogWarning("ES_G03: select an existing Sentry enemy in the scene; " +
                    "not a Drone or the first-person Weapon.");
                return;
            }
            try
            {
                if (Preview(sentry))
                    Debug.Log("ES_G03: experimental visual preview only. " +
                        "No changes to EnemyBrain, original colliders, weapon, HUD or build.");
            }
            catch (Exception e)
            {
                Debug.LogError("ES_G03: import preview rejected: " + e.Message);
            }
        }

        public static bool Preview(EnglishStrike.EnemyBrain sentry)
        {
            if (!sentry || !sentry.visual ||
                sentry.kind != EnglishStrike.EnemyBrain.Kind.Sentry)
                return false;
            var prefab = SentryG03SourceAssembly.PrepareSource();
            if (!prefab) return false;

            Transform original = sentry.visual;
            // Do not stack two experimental meshes: Maul can hide the old G03.
            // Restoring it first also recovers the exact A1 renderer states.
            MaulPbrVisualPreview.Restore(original);
            Restore(original);
            var instance = PrefabUtility.InstantiatePrefab(prefab, original) as GameObject;
            if (!instance) return false;
            try
            {
                instance.name = ImportedNodeName;
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one * ExperimentalModelScale;
                var meshRenderers = instance.GetComponentsInChildren<MeshRenderer>(true);
                int triangles = 0;
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter.sharedMesh) continue;
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                        triangles += (int)(filter.sharedMesh.GetIndexCount(sub) / 3);
                }
                if (meshRenderers.Length == 0 ||
                    triangles < 49000 || triangles > 52000)
                    throw new InvalidOperationException(
                        "Expected valid G03 mesh, got renderers=" +
                        meshRenderers.Length + " faces=" + triangles);

                // No extra hitboxes or gameplay trigger volumes.
                foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(collider);
                foreach (var renderer in meshRenderers)
                {
                    string name = renderer.gameObject.name;
                    var filter = renderer.GetComponent<MeshFilter>();
                    // Rev8 OBJ has incomplete UV coverage. Never apply the
                    // micro normal to an untextured/degenerate UV mesh.
                    bool hasUsableUv = filter && HasUsableUv(filter.sharedMesh);
                    var slots = renderer.sharedMaterials;
                    var mapped = new Material[Mathf.Max(1, slots.Length)];
                    for (int i = 0; i < mapped.Length; i++)
                    {
                        string matName = i < slots.Length && slots[i] ?
                            slots[i].name : name;
                        // If all MTL slots are generic, recover the material
                        // meaning from source group order; no single gray blob.
                        bool generic = string.IsNullOrEmpty(matName) ||
                            matName.IndexOf("default", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            matName.IndexOf("material", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (generic && slots.Length == OrderedMaterialNames.Length)
                            matName = OrderedMaterialNames[i];
                        mapped[i] = MaterialFor(matName + " " + name, hasUsableUv);
                    }
                    renderer.sharedMaterials = mapped;
                }
                foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = 10;
                // Capture exact enabled flags. Previously hidden graybox
                // meshes must remain hidden after the experiment is removed.
                var originals = new List<Renderer>();
                foreach (var renderer in original.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer && !renderer.transform.IsChildOf(instance.transform))
                        originals.Add(renderer);
                var state = instance.AddComponent<EnglishStrike.ExperimentalVisualRestoreState>();
                state.Capture(originals.ToArray());
                state.HideCaptured();
                return true;
            }
            catch (Exception e)
            {
                var state = instance.GetComponent<EnglishStrike.ExperimentalVisualRestoreState>();
                if (state) state.Restore();
                UnityEngine.Object.DestroyImmediate(instance);
                throw new InvalidOperationException("G03 preview rolled back: " + e.Message, e);
            }
        }

        public static int Restore(Transform visualRoot)
        {
            if (!visualRoot) return 0;
            var imported = visualRoot.Find(ImportedNodeName);
            if (!imported) return 0;
            var state = imported.GetComponent<EnglishStrike.ExperimentalVisualRestoreState>();
            if (state) state.Restore();
            UnityEngine.Object.DestroyImmediate(imported.gameObject);
            return 1;
        }

        public static bool HasUsableUv(Mesh mesh)
        {
            if (!mesh || mesh.vertexCount < 3) return false;
            var uv = mesh.uv;
            if (uv == null || uv.Length != mesh.vertexCount) return false;
            Vector2 first = uv[0];
            for (int i = 1; i < uv.Length; i++)
                if ((uv[i] - first).sqrMagnitude > 0.00000001f) return true;
            return false;
        }

        public static Material MaterialFor(string semantic)
        {
            return MaterialFor(semantic, false);
        }

        public static Material MaterialFor(string semantic, bool usePortableNormal)
        {
            // True Blender rev10 tactical palette for the original G03 source
            // groups. These are URP scalar PBR parameters, NOT baked textures.
            // The original source and default gameplay remain untouched.
            var tactical = G03TacticalPbrPalette.GetOrCreate(semantic, usePortableNormal);
            if (tactical) return tactical;
            string s = (semantic ?? "").ToLowerInvariant();
            string selected;
            if (s.Contains("emission") || s.Contains("optic") || s.Contains("eye"))
                selected = "Robot_Visor_Red";
            else if (s.Contains("ivory") || s.Contains("porcelain") ||
                     s.Contains("ceramic"))
                selected = "Stone_Pavement";
            else if (s.Contains("orange") || s.Contains("brass"))
                selected = "Warm_Light";
            else if (s.Contains("gunmetal") || s.Contains("graphite") ||
                     s.Contains("carbon") || s.Contains("steel") || s.Contains("wells"))
                selected = "Metal_Dark";
            else selected = "Stone_Edge";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                LookDev + selected + ".mat");
            if (!mat)
                throw new InvalidOperationException("Missing preview URP material: " +
                    selected + " (generate Wuhan visual pass first)");
            return mat;
        }
    }
}
