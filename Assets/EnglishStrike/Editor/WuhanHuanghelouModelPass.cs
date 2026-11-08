using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Transactional, purely visual import for the Git-tracked Huanghelou A2.
    /// A broken OBJ or missing material must never hide the old landmark or
    /// interrupt the playable CombatLab scene generation.
    /// </summary>
    public static class WuhanHuanghelouModelPass
    {
        public const string SourceModelPath =
            "Assets/EnglishStrike/ArtSource/WuhanArchitecture/ES_Huanghelou_A2.obj";
        public const string VisualRoot = "Huanghelou_FiveTier_Landmark_Proxy";
        public const string ImportedObject = "Huanghelou_A2_ImportedGeometry";
        const string Materials = "Assets/EnglishStrike/Generated/WuhanLookDev/";
        const int MinimumTriangles = 10000;
        const float MinimumHeight = 49f, MaximumHeight = 53f;

        /// <summary>
        /// Validate that Unity imported genuine mesh geometry at the intended
        /// scene scale. This also catches an accidental cm-versus-m conversion.
        /// Only reads the model asset; it does not modify the scene.
        /// </summary>
        public static bool ValidateSource(GameObject prefab, out int triangles,
            out float height, out string reason)
        {
            triangles = 0; height = 0; reason = string.Empty;
            if (!prefab) { reason = "Missing imported A2 OBJ"; return false; }
            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0 || filters.Length == 0)
            {
                reason = "No renderable mesh"; return false;
            }
            float bottom = float.PositiveInfinity, top = float.NegativeInfinity;
            int readable = 0;
            foreach (var filter in filters)
            {
                if (!filter || !filter.sharedMesh) continue;
                // A MeshFilter without an enabled MeshRenderer contributes no
                // visible triangles. Do not accept invisible helper geometry
                // as evidence that the landmark replacement is renderable.
                var renderer = filter.GetComponent<MeshRenderer>();
                if (!renderer || !renderer.enabled || !IsActiveInPrefabHierarchy(filter.transform, prefab.transform))
                    continue;
                var mesh = filter.sharedMesh;
                for (int part = 0; part < mesh.subMeshCount; part++)
                {
                    // Lines and points are not triangles; counting their
                    // indices as faces could falsely accept a broken OBJ.
                    if (mesh.GetTopology(part) != MeshTopology.Triangles)
                    {
                        reason = "Non-triangle topology in " + filter.name +
                            " submesh " + part;
                        return false;
                    }
                    uint indexCount = mesh.GetIndexCount(part);
                    if (indexCount % 3 != 0)
                    {
                        reason = "Incomplete triangle index buffer in " +
                            filter.name + " submesh " + part;
                        return false;
                    }
                    // Avoid overflow before the minimum-triangle check.
                    triangles = (int)Math.Min((long)int.MaxValue,
                        (long)triangles + indexCount / 3);
                }
                // Use transformed mesh BOUNDS (eight corners) rather than
                // reading every vertex during import; OBJ still has UV/vertex
                // validity checked by a separate Unity import test.
                var bounds = mesh.bounds;
                // Invalid bounds can bypass a naive height comparison (NaN)
                // and poison scene culling even when triangle counts look valid.
                var center = bounds.center;
                var extents = bounds.extents;
                if (!IsFinite(center.x) || !IsFinite(center.y) ||
                    !IsFinite(center.z) || !IsFinite(extents.x) ||
                    !IsFinite(extents.y) || !IsFinite(extents.z) ||
                    extents.x < 0f || extents.y < 0f || extents.z < 0f)
                {
                    reason = "Invalid mesh bounds in " + filter.name;
                    return false;
                }
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    var localCorner = bounds.center + new Vector3(
                        x * bounds.extents.x, y * bounds.extents.y, z * bounds.extents.z);
                    var inRoot = prefab.transform.InverseTransformPoint(
                        filter.transform.TransformPoint(localCorner));
                    // Local bounds may be finite while transforms overflow.
                    if (!IsFinite(inRoot.x) || !IsFinite(inRoot.y) ||
                        !IsFinite(inRoot.z))
                    {
                        reason = "Non-finite transformed mesh corner in " + filter.name;
                        return false;
                    }
                    bottom = Mathf.Min(bottom, inRoot.y);
                    top = Mathf.Max(top, inRoot.y);
                }
                readable++;
            }
            height = readable == 0 ? 0 : top - bottom;
            if (!IsFinite(height))
            {
                reason = "Non-finite model height";
                return false;
            }
            if (triangles < MinimumTriangles)
            {
                reason = "Only " + triangles + " triangles; expected a five-tier model";
                return false;
            }
            if (height < MinimumHeight || height > MaximumHeight)
            {
                reason = "Model height " + height.ToString("F2") +
                    "m outside expected 51.4m scale";
                return false;
            }
            return true;
        }

        // Prefab assets are not necessarily active in a loaded scene, so
        // activeInHierarchy cannot reliably validate source visibility here.
        // Check activeSelf up to and including the prefab root instead.
        private static bool IsActiveInPrefabHierarchy(Transform node, Transform root)
        {
            for (var current = node; current; current = current.parent)
            {
                if (!current.gameObject.activeSelf) return false;
                if (current == root) return true;
            }
            return false;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        public static bool Apply(Transform visualPassRoot)
        {
            if (!visualPassRoot) return false;
            var tower = visualPassRoot.Find(VisualRoot);
            if (!tower) return false;
            // Restore any previous attempt before doing *anything* irreversible.
            Restore(tower);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SourceModelPath);
            if (!ValidateSource(prefab, out int triangleCount, out float modelHeight,
                    out string reason))
            {
                Debug.LogWarning("ES_HHL_A2: " + reason +
                    "; keeping original generated Huanghelou visible.");
                return false;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab, tower) as GameObject;
            if (!instance)
            {
                Debug.LogWarning("ES_HHL_A2: instantiation failed; keeping original tower.");
                return false;
            }

            var originalVisibility = new Dictionary<MeshRenderer, bool>();
            try
            {
                instance.name = ImportedObject;
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                // Build a complete replacement material plan before hiding a
                // single legacy MeshRenderer, so missing PBR materials cannot
                // leave a half-replaced landmark in the playable scene.
                var planned = new Dictionary<MeshRenderer, Material[]>();
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (!filter || !filter.sharedMesh || filter.sharedMesh.subMeshCount == 0)
                        throw new InvalidOperationException(
                            "A2 renderer has no valid mesh/submeshes: " + renderer.name);
                    var source = renderer.sharedMaterials;
                    // Every submesh needs its own resolved material slot.
                    // Source OBJ material arrays can be shorter than submeshCount;
                    // otherwise Unity silently reuses the last material.
                    var assigned = new Material[filter.sharedMesh.subMeshCount];
                    for (int i = 0; i < assigned.Length; i++)
                    {
                        string imported = i < source.Length && source[i] ? source[i].name : "";
                        assigned[i] = ResolveMaterial(imported, renderer.gameObject.name);
                    }
                    planned.Add(renderer, assigned);
                }
                if (planned.Count == 0)
                    throw new InvalidOperationException("A2 has no MeshRenderer after import.");

                foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(collider);
                foreach (var pair in planned)
                {
                    pair.Key.sharedMaterials = pair.Value;
                    pair.Key.gameObject.layer = 0;
                    pair.Key.gameObject.isStatic = true;
                }
                // Store the pre-swap states on the imported object so a later
                // Restore() can recover them even after a scene/domain reload.
                // Retain a local copy as an exception-safe rollback fallback.
                foreach (var renderer in tower.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer && !renderer.transform.IsChildOf(instance.transform))
                        originalVisibility.Add(renderer, renderer.enabled);
                var snapshot = instance.AddComponent<EnglishStrike.HuanghelouVisibilitySnapshot>();
                snapshot.CaptureAndHide(tower);

                Debug.Log("ES_HHL_A2: imported " + triangleCount + " triangles, " +
                    modelHeight.ToString("F2") + "m tall. Old tower hidden; no new colliders.");
                return true;
            }
            catch (Exception ex)
            {
                // Important: no old renderer is hidden until all material
                // assignments and physics stripping complete. Undo any partial
                // renderer changes and retain the original generated tower.
                UnityEngine.Object.DestroyImmediate(instance);
                foreach (var pair in originalVisibility)
                    if (pair.Key) pair.Key.enabled = pair.Value;
                Debug.LogError("ES_HHL_A2: import rolled back. " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Restore old generated 3D renderers and remove only the imported A2.
        /// No impact on road, NavMesh, target colliders or game logic.
        /// </summary>
        public static int Restore(Transform tower)
        {
            if (!tower) return 0;
            var imported = tower.Find(ImportedObject);
            if (!imported) return 0;
            var snapshot = imported.GetComponent<EnglishStrike.HuanghelouVisibilitySnapshot>();
            if (snapshot)
                snapshot.Restore();
            else
                Debug.LogWarning("ES_HHL_A2: legacy import has no visibility snapshot; " +
                    "leaving old renderer states unchanged rather than forcing them enabled.");
            UnityEngine.Object.DestroyImmediate(imported.gameObject);
            return 1;
        }

        /// <summary>Pure material classification: does not require Unity assets.</summary>
        public static string ClassifyMaterial(string declared, string nodeName)
        {
            string description = ((declared ?? "") + " " + (nodeName ?? "")).ToUpperInvariant();
            if (description.Contains("GOLD_GLAZE") ||
                description.Contains("GOLD_DETAILS") ||
                description.Contains("CURVEDGLAZEDROOF") ||
                description.Contains("ROOFSPINE") ||
                description.Contains("FINIAL") ||
                description.Contains("TOPCROWN"))
                return "Tower_GlazedGold";
            if (description.Contains("DARK_TIMBER") ||
                description.Contains("MAINCORE") ||
                description.Contains("ROOFUNDER"))
                return "Tower_Roof_Underside";
            if (description.Contains("RED_LACQUER") ||
                description.Contains("LANTERN_RED") ||
                description.Contains("PILLARS") ||
                description.Contains("BALUSTER") ||
                description.Contains("WINDOWMULLIONS") ||
                description.Contains("FRONTLANTERNS"))
                return "Tower_Red_Lacquer";
            if (description.Contains("WINDOW_GLASS") ||
                description.Contains("GALLERIES"))
                return "Shop_Window_Glass";
            if (description.Contains("BLACK_SIGN"))
                return "Metal_Dark";
            return "Stone_Pavement";
        }

        public static Material ResolveMaterial(string declared, string nodeName)
        {
            var materialName = ClassifyMaterial(declared, nodeName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                Materials + materialName + ".mat");
            if (!material)
                throw new InvalidOperationException("Missing generated URP material " + materialName);
            return material;
        }
    }
}
