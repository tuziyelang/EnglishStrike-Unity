using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Developer-initiated PBR Laser rifle preview on the existing Weapon
    /// viewmodel. Safe fallback: keep original weapon, muzzle, recoil and
    /// gameplay; restore every original renderer's exact enabled state.
    /// Not called during the normal ProjectBuilder or cloud build.
    /// </summary>
    public static class LaserNativeVisualPreview
    {
        public const string PreviewObjectName = "ES_Laser_Native_PBR_Experimental";

        [MenuItem("English Strike/Art/Experimental/Preview Native Laser on Selected Weapon (No APK)")]
        public static void PreviewMenu()
        {
            var current = Selection.activeGameObject;
            var weapon = current ?
                current.GetComponentInParent<EnglishStrike.Weapon>() : null;
            if (!weapon || !weapon.model || !weapon.muzzle)
            {
                Debug.LogWarning("ES_LASER: select the Player XR24 weapon in the scene " +
                    "(model/muzzle required).");
                return;
            }
            try
            {
                if (Preview(weapon))
                    Debug.Log("ES_LASER: experimental PBR gun visible. " +
                        "Existing muzzle, shot logic and previous XR24 are unchanged. " +
                        "Run art restore to remove preview. Verify gun orientation!");
            }
            catch (Exception ex)
            {
                Debug.LogError("ES_LASER: preview refused and restored original: " +
                    ex.Message);
            }
        }

        public static bool Preview(EnglishStrike.Weapon weapon)
        {
            if (!weapon || !weapon.model || !weapon.muzzle) return false;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                LaserNativeArtImporter.GeneratedPrefab);
            if (!prefab)
            {
                Debug.LogWarning("ES_LASER: prepare the Git-tracked native PBR rifle " +
                    "using the Experimental/Prepare menu first.");
                return false;
            }

            var modelRoot = weapon.model;
            Restore(modelRoot);
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, modelRoot)
                as GameObject;
            if (!instance) return false;
            try
            {
                instance.name = PreviewObjectName;
                instance.transform.localPosition = Vector3.zero;
                // Source Laser rifle points toward local -X; +90 yaw maps
                // that direction toward the existing XR24's local +Z.
                instance.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                instance.transform.localScale = Vector3.one * .80f;

                int tris = 0, uvMeshes = 0;
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    if (!mesh) continue;
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        tris += (int)(mesh.GetIndexCount(i) / 3);
                    if (mesh.uv != null && mesh.uv.Length == mesh.vertexCount)
                        uvMeshes++;
                }
                if (tris != LaserNativeArtImporter.Faces || uvMeshes == 0)
                    throw new InvalidOperationException("Wrong model faces/UV: " +
                        tris + " / " + uvMeshes);

                var newRenderers = instance.GetComponentsInChildren<MeshRenderer>(true);
                if (newRenderers.Length == 0)
                    throw new InvalidOperationException("Native rifle has no renderers.");
                foreach (var renderer in newRenderers)
                {
                    foreach (var material in renderer.sharedMaterials)
                    {
                        if (!material || !material.shader ||
                            !material.shader.name.StartsWith(
                                "Universal Render Pipeline", StringComparison.Ordinal))
                            throw new InvalidOperationException("Imported rifle lacks URP material.");
                    }
                }
                foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(collider);
                foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = 9;

                // Capture renderers BEFORE hiding, preserving those intentionally
                // disabled by the older A1/graybox look passes.
                var originals = modelRoot.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => r && !r.transform.IsChildOf(instance.transform))
                    .Cast<Renderer>().ToArray();
                var state = instance.AddComponent<EnglishStrike.ExperimentalVisualRestoreState>();
                state.Capture(originals);
                state.HideCaptured();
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

        public static int Restore(Transform weaponModel)
        {
            if (!weaponModel) return 0;
            var instance = weaponModel.Find(PreviewObjectName);
            if (!instance) return 0;
            var state = instance.GetComponent<EnglishStrike.ExperimentalVisualRestoreState>();
            if (state) state.Restore();
            UnityEngine.Object.DestroyImmediate(instance.gameObject);
            return 1;
        }
    }
}
