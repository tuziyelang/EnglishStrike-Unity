using System;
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
                if (meshRenderers.Length < 8 || meshRenderers.Length > 32)
                    throw new InvalidOperationException(
                        "Expected batched G03 import (8–32 mesh renderers), got " +
                        meshRenderers.Length);

                // No extra hitboxes or gameplay trigger volumes.
                foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(collider);
                foreach (var renderer in meshRenderers)
                {
                    string name = renderer.gameObject.name;
                    var material = MaterialFor(name);
                    var slots = renderer.sharedMaterials;
                    var mapped = new Material[Mathf.Max(1, slots.Length)];
                    for (int i = 0; i < mapped.Length; i++)
                    {
                        string matName = i < slots.Length && slots[i] ?
                            slots[i].name : name;
                        mapped[i] = MaterialFor(matName + " " + name);
                    }
                    renderer.sharedMaterials = mapped;
                }
                foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = 10;
                // After a complete successful load, hide the old A1/fallback
                // MeshRenderers. Restore() can undo this without touching AI.
                foreach (var renderer in original.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer && !renderer.transform.IsChildOf(instance.transform))
                        renderer.enabled = false;
                return true;
            }
            catch (Exception e)
            {
                UnityEngine.Object.DestroyImmediate(instance);
                foreach (var renderer in original.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer) renderer.enabled = true;
                throw new InvalidOperationException("G03 preview rolled back: " + e.Message, e);
            }
        }

        public static int Restore(Transform visualRoot)
        {
            if (!visualRoot) return 0;
            var imported = visualRoot.Find(ImportedNodeName);
            if (!imported) return 0;
            foreach (var renderer in visualRoot.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer && !renderer.transform.IsChildOf(imported))
                    renderer.enabled = true;
            UnityEngine.Object.DestroyImmediate(imported.gameObject);
            return 1;
        }

        public static Material MaterialFor(string semantic)
        {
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
