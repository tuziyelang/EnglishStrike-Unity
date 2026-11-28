using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.Editor
{
    public static partial class WuhanStreetLook
    {
        [Serializable] sealed class ImportedMaterial
        {
            public string name, colorMap, normalMap, roughMap;
            public float[] color;
            public float metallic, roughness;
        }
        [Serializable] sealed class ImportedMaterials { public ImportedMaterial[] entries; }

        static Dictionary<string, Material> ImportMaterials(string key)
        {
            var source = JsonUtility.FromJson<ImportedMaterials>(File.ReadAllText(Art + key + "-materials.json"));
            var result = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in source.entries)
            {
                var color = new Color(entry.color[0], entry.color[1], entry.color[2], entry.color[3]).gamma;
                if (!string.IsNullOrEmpty(entry.colorMap)) color = Color.white;
                if (key == "Sedan" && entry.name.Contains("glass", StringComparison.OrdinalIgnoreCase))
                    color = new Color(.15f, .206f, .218f);
                var mat = Surface(key + " " + entry.name.Replace('/', '_'), color,
                    Mathf.Clamp01(entry.metallic), Mathf.Clamp01(1 - entry.roughness));
                var tex = Texture(entry.colorMap);
                if (tex) mat.SetTexture("_BaseMap", tex);
                var normal = Texture(entry.normalMap, true, true);
                if (normal)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (key == "Tree" && entry.name.Contains("leav", StringComparison.OrdinalIgnoreCase))
                {
                    mat.SetFloat("_Cull", 0);
                    mat.SetFloat("_AlphaClip", 1);
                    mat.SetFloat("_Cutoff", .34f);
                    if (AssetImporter.GetAtPath(Art + entry.colorMap) is TextureImporter leaves && !leaves.mipMapsPreserveCoverage)
                    {
                        leaves.mipMapsPreserveCoverage = true;
                        leaves.alphaTestReferenceValue = .34f;
                        leaves.SaveAndReimport();
                    }
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                    mat.SetFloat("_Smoothness", .20f);
                    mat.SetColor("_BaseColor", new Color(.82f,.91f,.79f));
                }
                result.Add(entry.name, mat);
                EditorUtility.SetDirty(mat);
            }
            return result;
        }

        static GameObject Model(string id, Transform parent, Dictionary<string, Material> materials)
        {
            string assetPath = Art + id + ".fbx";
            if (AssetImporter.GetAtPath(assetPath) is ModelImporter importer &&
                (!importer.isReadable || !importer.bakeAxisConversion || !importer.preserveHierarchy))
            {
                importer.isReadable = true;
                importer.bakeAxisConversion = true;
                importer.preserveHierarchy = true;
                importer.SaveAndReimport();
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (!source) throw new FileNotFoundException(assetPath);
            var model = UnityEngine.Object.Instantiate(source, parent, false);
            model.name = id;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] && materials.TryGetValue(slots[i].name, out var mat)) slots[i] = mat;
                renderer.sharedMaterials = slots;
            }
            return model;
        }

        static void BuildImportedProps(Transform root)
        {
            var sedan = BuildLodModel("Sedan", "停靠车辆", root, 1.51f);
            var tree = BuildLodModel("Tree", "沿街行道树", root, 6.65f);
            PlaceCar(sedan, new Vector3(-8.37f, .023f, -12.8f), 90);
            PlaceCar(UnityEngine.Object.Instantiate(sedan, root), new Vector3(8.36f, .023f, 9.7f), -90);
            PlaceCar(UnityEngine.Object.Instantiate(sedan, root), new Vector3(-8.41f, .023f, 38f), 87);
            var trees = new[] { new Vector3(-11.75f,.116f,-24), new Vector3(11.40f,.116f,-8),
                new Vector3(-11.7f,.116f,12), new Vector3(11.8f,.116f,29), new Vector3(-11.9f,.116f,51),
                new Vector3(12.4f,.116f,55) };
            for (int i = 0; i < trees.Length; i++)
            {
                var copy = i == trees.Length - 1 ? tree : UnityEngine.Object.Instantiate(tree, root);
                copy.transform.SetPositionAndRotation(trees[i], Quaternion.Euler(0, 37f * i, 0));
                copy.transform.localScale = Vector3.one * Mathf.Lerp(.85f, 1.13f, (i % 4) / 3f);
                var trunk = copy.AddComponent<CapsuleCollider>();
                trunk.center = Vector3.up * 1.2f;
                trunk.height = 2.4f;
                trunk.radius = .23f;
            }
        }

        static void PlaceCar(GameObject body, Vector3 point, float yaw)
        {
            body.transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
            if (body.GetComponent<BoxCollider>()) return;
            var collider = body.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, .61f, 0);
            collider.size = new Vector3(4.52f, 1.2f, 1.94f);
        }

        static GameObject BuildLodModel(string key, string title, Transform root, float desiredHeight)
        {
            var group = new GameObject(title, typeof(LODGroup));
            group.transform.SetParent(root, false);
            var materials = ImportMaterials(key);
            var shares = new[] { .18f, .075f, .014f };
            var levels = new LOD[shares.Length];
            for (int level = 0; level < levels.Length; level++)
            {
                var model = Model(key + level, group.transform, materials);
                var source = model.GetComponentsInChildren<MeshRenderer>();
                var bounds = new Bounds(source[0].bounds.center, Vector3.zero);
                foreach (var renderer in source) bounds.Encapsulate(renderer.bounds);
                float size = desiredHeight / Mathf.Max(.01f, bounds.size.y);
                model.transform.localScale = Vector3.one * size;
                model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * size;
                var merged = CombineByMaterial(group.transform, model.transform, key + " LOD " + level);
                UnityEngine.Object.DestroyImmediate(model);
                levels[level] = new LOD(shares[level], merged);
                EditorUtility.UnloadUnusedAssetsImmediate();
            }
            var lod = group.GetComponent<LODGroup>();
            lod.SetLODs(levels);
            lod.RecalculateBounds();
            return group;
        }

        static Renderer[] CombineByMaterial(Transform target, Transform source, string segment, bool staticMeshes = true)
        {
            var lots = new Dictionary<Material, List<CombineInstance>>();
            foreach (var renderer in source.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var transform = target.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var materials = renderer.sharedMaterials;
                for (int slot = 0; slot < Mathf.Min(materials.Length, filter.sharedMesh.subMeshCount); slot++)
                {
                    var material = materials[slot];
                    if (!material) continue;
                    if (!lots.TryGetValue(material, out var lot)) lots.Add(material, lot = new List<CombineInstance>());
                    lot.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = slot, transform = transform });
                }
                renderer.enabled = false;
            }
            var renderers = new List<Renderer>();
            int index = 0;
            foreach (var lot in lots)
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(lot.Value.ToArray(), true, true);
                var piece = new GameObject(segment + " " + lot.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(target, false);
                string path = Art + segment + " mesh " + index++ + ".asset";
                piece.GetComponent<MeshFilter>().sharedMesh = SaveAsset(mesh, path);
                var mr = piece.GetComponent<MeshRenderer>();
                mr.sharedMaterial = lot.Key;
                piece.isStatic = staticMeshes;
                renderers.Add(mr);
            }
            return renderers.ToArray();
        }

        static void AddDroneModels()
        {
            var materials = ImportMaterials("Drone");
            var all = UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            GameObject assembled = null;
            foreach (var drone in all.Where(enemy => enemy.kind == EnemyBrain.Kind.Drone && enemy.visual))
            {
                foreach (var renderer in drone.visual.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
                var model = assembled ? UnityEngine.Object.Instantiate(assembled, drone.visual, false) :
                    Model("Drone0", drone.visual, materials);
                model.transform.localPosition = new Vector3(0, 1.95f, .02f);
                model.transform.localScale = Vector3.one * .79f;
                model.transform.localRotation = Quaternion.Euler(0, 180, 0);
                var pivots = model.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name.Length == "RotorPivot_0".Length &&
                        t.name.StartsWith("RotorPivot_", StringComparison.Ordinal))
                    .OrderBy(t => t.name).ToArray();
                if (pivots.Length != 4) throw new InvalidDataException($"Patrol drone {drone.name} has {pivots.Length} rotor pivots. " +
                    string.Join(", ", model.GetComponentsInChildren<Transform>(true).Take(18).Select(t => t.name)));
                if (!assembled)
                {
                    foreach (var pivot in pivots)
                    {
                        CombineByMaterial(pivot, pivot, pivot.name, false);
                        foreach (var member in pivot.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.enabled))
                            UnityEngine.Object.DestroyImmediate(member.gameObject);
                    }
                    foreach (var pivot in pivots) pivot.SetParent(drone.visual, true);
                    CombineByMaterial(model.transform, model.transform, "Drone hull", false);
                    foreach (var member in model.GetComponentsInChildren<MeshRenderer>(true).Where(r => !r.enabled))
                        UnityEngine.Object.DestroyImmediate(member.gameObject);
                    foreach (var pivot in pivots) pivot.SetParent(model.transform, true);
                    model.AddComponent<DroneFlightVisual>().rotors = pivots;
                    assembled = model;
                }
                foreach (var piece in model.GetComponentsInChildren<Transform>(true)) piece.gameObject.layer = 10;
            }
        }
    }
}
