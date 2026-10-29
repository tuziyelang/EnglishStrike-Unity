using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Developer-only, reversible preview of a licensed PBR candidate. Normal
    /// scene generation still uses the old Sentry. No AI, Collider, Muzzle,
    /// EnglishTarget, score, save, or touch input state is replaced.
    /// </summary>
    public static class MaulPbrVisualPreview
    {
        public const string ImportedNodeName = "ES_Maul_PBR_Experimental";

        [MenuItem("English Strike/Art/Experimental/Preview Maul PBR on Selected Sentry (No APK)")]
        public static void PreviewSelected()
        {
            var selected = Selection.activeGameObject;
            var enemy = selected ? selected.GetComponentInParent<EnglishStrike.EnemyBrain>() : null;
            if (!enemy || enemy.kind != EnglishStrike.EnemyBrain.Kind.Sentry || !enemy.visual)
            {
                Debug.LogWarning("ES_MAUL: select a Sentry enemy in the generated scene.");
                return;
            }
            try
            {
                if (!Preview(enemy))
                    Debug.LogWarning("ES_MAUL: preview rejected; original enemy left unchanged.");
            }
            catch (Exception ex)
            {
                Debug.LogError("ES_MAUL: preview rolled back: " + ex.Message);
            }
        }

        public static bool Preview(EnglishStrike.EnemyBrain enemy)
        {
            if (!enemy || enemy.kind != EnglishStrike.EnemyBrain.Kind.Sentry || !enemy.visual)
                return false;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                MaulPbrArtImporter.PrefabPath);
            if (!prefab)
            {
                Debug.LogWarning("ES_MAUL: install the CC BY 4.0 Maul PBR asset via " +
                    "the explicit Experimental/Install menu first (requires internet).");
                return false;
            }

            var root = enemy.visual;
            Restore(root);
            SentryG03VisualPreview.Restore(root);
            var instance = PrefabUtility.InstantiatePrefab(prefab, root) as GameObject;
            if (!instance) return false;
            try
            {
                instance.name = ImportedNodeName;
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                int tris = 0, renderers = 0;
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!filter.sharedMesh) continue;
                    for (int i = 0; i < filter.sharedMesh.subMeshCount; i++)
                        tris += (int)(filter.sharedMesh.GetIndexCount(i) / 3);
                }
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderers++;
                    foreach (var mat in renderer.sharedMaterials)
                    {
                        if (!mat || !mat.shader || !mat.shader.name.Contains("Universal Render Pipeline"))
                            throw new InvalidOperationException(
                                "Maul renderer is missing a URP PBR material.");
                    }
                }
                if (renderers == 0 || tris < 24000 || tris > 26000)
                    throw new InvalidOperationException("Invalid Maul geometry, triangles=" +
                        tris + ", renderers=" + renderers);

                foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(collider);
                foreach (var t in instance.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = 10;

                // Preserve existing colliders, AI and the exact visibility of
                // previously hidden graybox / A1 renderers on every restore.
                // Capture only AFTER the candidate passed all geometry/PBR checks.
                var originals = new List<Renderer>();
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer && !renderer.transform.IsChildOf(instance.transform))
                        originals.Add(renderer);
                var state = instance.AddComponent<EnglishStrike.ExperimentalVisualRestoreState>();
                state.Capture(originals.ToArray());
                state.HideCaptured();
                Debug.Log("ES_MAUL: experimental PBR mesh preview, " + tris +
                    " triangles. Not validated in Android or PlayMode.");
                return true;
            }
            catch
            {
                var state = instance.GetComponent<EnglishStrike.ExperimentalVisualRestoreState>();
                if (state) state.Restore();
                UnityEngine.Object.DestroyImmediate(instance);
                throw;
            }
        }

        public static int Restore(Transform visual)
        {
            if (!visual) return 0;
            var obj = visual.Find(ImportedNodeName);
            if (!obj) return 0;
            var state = obj.GetComponent<EnglishStrike.ExperimentalVisualRestoreState>();
            if (state) state.Restore();
            UnityEngine.Object.DestroyImmediate(obj.gameObject);
            return 1;
        }
    }
}
