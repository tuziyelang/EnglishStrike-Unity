using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.Editor
{
    public static class WuhanRiverReview
    {
        const string Art = "Assets/EnglishStrike/ArtSource/WuhanArchitecture/WuhanRiver/";
        const string Source = "Assets/EnglishStrike/Generated/WindowsWuhanVocabulary.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWuhanRiver.unity";
        const string StreetMats = "Assets/EnglishStrike/ArtSource/StreetArt/Materials/";
        const string TowerMats = "Assets/EnglishStrike/Generated/WuhanLookDev/";

        [MenuItem("English Strike/Windows Local/Prepare and Build Wuhan River")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            var forecourt = GameObject.Find("Forecourt");
            OpenWestSide(forecourt);
            var root = new GameObject("长江与武汉长江大桥").transform;
            var stone = Get("Stone_Edge", TowerMats);
            var paving = TerracePaving();
            var greenery = Get("Hill_Foliage", TowerMats);
            var park = new Batches(root, "武昌江滩");
            park.Box(new Vector3(-39.7f, -.1f, 90), new Vector3(28, .43f, 26), paving, true);
            park.Box(new Vector3(-53.45f, -1.68f, 89), new Vector3(.85f, 3.4f, 84), stone);
            park.Box(new Vector3(-53.38f, .65f, 90), new Vector3(.51f, 1.08f, 26), stone, true);
            for (int side = -1; side <= 1; side += 2)
            {
                park.Box(new Vector3(-39.65f, .64f, 90 + side * 13.0f), new Vector3(27.4f, 1.07f, .44f), stone, true);
                for (int i = 0; i < 3; i++)
                {
                    float x = -30 - i * 7.5f;
                    park.Box(new Vector3(x, .40f, 90 + side * 10.85f), new Vector3(4.3f, .56f, 2.92f), stone, true);
                    park.Box(new Vector3(x, .71f, 90 + side * 10.85f), new Vector3(3.84f, .30f, 2.58f), greenery);
                }
            }
            park.Box(new Vector3(-26.72f, .85f, 21.62f), new Vector3(.43f, 1.70f, 111.44f), stone, true);
            park.Box(new Vector3(-26.72f, .85f, 105.45f), new Vector3(.43f, 1.70f, 5.08f), stone, true);
            park.Finish();
            PlantPromenade(root);

            var water = MaterialAsset("Yangtze", "English Strike/Yangtze Water", Color.white, .5f);
            var surface = new Batches(root, "长江");
            surface.Box(new Vector3(-146, -3.35f, 142), new Vector3(185, .12f, 520), water);
            surface.Box(new Vector3(-44, -2.55f, 120), new Vector3(18.7f, 3.6f, 270), stone);
            surface.Box(new Vector3(-295, -2.1f, 145), new Vector3(113, 4.1f, 520), greenery);
            surface.Box(new Vector3(-241, -1.2f, 145), new Vector3(4.8f, 2.1f, 400), stone);
            surface.Finish();
            Bridge(root, stone);
            FarBank(root, greenery);
            Boat(root);
            Sign(root);
            var session = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<GameSession>());
            session.FindProperty("walkableStreetX").vector2Value = new Vector2(-53.3f, 27);
            session.ApplyModifiedPropertiesWithoutUndo();
            Camera.main.farClipPlane = 640;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException(Scene);
            AssetDatabase.SaveAssets();
            LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanRiver", "English Strike First Person Review",
                FirstPersonRifleReview.Notices +
                "Wuhan Yangtze River Bridge references: https://www.wuhan.gov.cn/ztzl/25zt/qiao/whzjdq/index.shtml\n",
                BuildOptions.None);
        }

        static void OpenWestSide(GameObject court)
        {
            foreach (var collider in court.GetComponents<BoxCollider>())
                if (Mathf.Abs(collider.center.x + 26.72f) < .1f && collider.size.z > 130) collider.enabled = false;
            var filter = court.GetComponent<MeshFilter>();
            Mesh mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
            var vertices = mesh.vertices;
            for (int part = 0; part < mesh.subMeshCount; part++)
            {
                int[] original = mesh.GetTriangles(part);
                var keep = new List<int>(original.Length);
                for (int index = 0; index < original.Length; index += 3)
                {
                    bool wall = true;
                    for (int k = 0; k < 3; k++)
                        wall &= Mathf.Abs(vertices[original[index + k]].x + 26.72f) < .24f;
                    if (!wall) { keep.Add(original[index]); keep.Add(original[index + 1]); keep.Add(original[index + 2]); }
                }
                mesh.SetTriangles(keep, part);
            }
            filter.sharedMesh = SaveMesh("Open western plaza", mesh);
        }

        static void Bridge(Transform root, Material stone)
        {
            var steel = MaterialAsset("Weathered bridge steel", "Universal Render Pipeline/Lit", new Color(.21f, .30f, .34f), .34f);
            var road = Get("Asphalt", StreetMats);
            var trim = Get("Facade sand plaster", StreetMats);
            var rail = MaterialAsset("Timber sleepers", "Universal Render Pipeline/Lit", new Color(.22f, .16f, .12f), .22f);
            var bridge = new Batches(root, "武汉长江大桥");
            bridge.Root.position = new Vector3(-47, 0, 114);
            bridge.Root.rotation = Quaternion.LookRotation(new Vector3(-1, 0, .22f));
            const float length = 204, spread = 6.8f, floor = 7.2f, deck = 12.4f;
            bridge.Box(new Vector3(0, deck, length * .5f), new Vector3(15.7f, .61f, length + 21), road);
            bridge.Box(new Vector3(0, floor -.28f, length * .5f), new Vector3(13.7f, .49f, length + 18), steel);
            for (int i = 1; i <= 8; i++)
            {
                float z = length * i / 9f;
                bridge.Box(new Vector3(0, 1.8f, z), new Vector3(9.1f, 10.65f, 4.31f), stone);
                bridge.Box(new Vector3(0, 6.75f, z), new Vector3(14, 1.18f, 5.4f), stone);
                bridge.Box(new Vector3(0, -1.21f, z), new Vector3(10.5f, 1.7f, 5.2f), stone);
            }
            foreach (float x in new[] { -spread, spread })
            {
                bridge.Box(new Vector3(x, deck - .43f, length * .5f), new Vector3(.51f, .61f, length), steel);
                bridge.Box(new Vector3(x, floor, length * .5f), new Vector3(.57f, .67f, length), steel);
                bridge.Box(new Vector3(x * 1.105f, deck + 1.08f, length * .5f), new Vector3(.13f, .16f, length), steel);
                for (int i = 0; i < 54; i++)
                {
                    float a = length * i / 54, b = length * (i + 1) / 54;
                    bridge.Beam(new Vector3(x, floor, a), new Vector3(x, deck, a), .28f, steel);
                    Vector3 low = new Vector3(x, floor, i % 2 == 0 ? a : b);
                    Vector3 high = new Vector3(x, deck - .38f, i % 2 == 0 ? b : a);
                    bridge.Beam(low, high, .31f, steel);
                    bridge.Beam(new Vector3(x * 1.105f, deck, a), new Vector3(x * 1.105f, deck + 1.08f, a), .12f, steel);
                }
            }
            foreach (float x in new[] { -3.5f, -1.9f, 1.9f, 3.5f })
                bridge.Box(new Vector3(x, floor + .04f, length * .5f), new Vector3(.12f, .14f, length), steel);
            for (int i = 0; i < 165; i++)
                bridge.Box(new Vector3(0, floor -.018f, 1.24f * i), new Vector3(9f, .09f, .24f), rail);
            foreach (float end in new[] { -3f, length + 2f })
            foreach (float x in new[] { -8.6f, 8.6f })
            {
                bridge.Box(new Vector3(x, 8.1f, end), new Vector3(4.9f, 17.5f, 4.8f), trim);
                bridge.Box(new Vector3(x, 16.75f, end), new Vector3(5.33f, .8f, 5.2f), stone);
                bridge.Box(new Vector3(x, 17.41f, end), new Vector3(4.56f, .66f, 4.4f), trim);
                bridge.Box(new Vector3(x, 18f, end), new Vector3(3.62f, .61f, 3.59f), steel);
                bridge.Box(new Vector3(x, 18.81f, end), new Vector3(1.54f, 1.02f, 1.54f), steel);
            }
            bridge.Finish();
        }

        static void FarBank(Transform root, Material greenery)
        {
            var plaster = Get("Facade cool plaster", StreetMats);
            var concrete = Get("Facade sides", StreetMats);
            var panes = Get("Facade glass", StreetMats);
            var distant = new Batches(root, "汉阳江岸");
            for (int i = 0; i < 28; i++)
            {
                float z = 18 + i * 9.1f;
                float x = -256 - (i % 3) * 10.5f;
                float h = 5 + (i * 79 % 19);
                distant.Box(new Vector3(x, h * .5f, z), new Vector3(10, h, 6.8f), i % 3 == 0 ? concrete : plaster);
                for (float y = 2; y < h - 1; y += 2.7f)
                    distant.Box(new Vector3(x + 5.03f, y, z), new Vector3(.09f, .61f, 5.85f), panes);
            }
            distant.Finish();
            var ridge = new GameObject("龟山山脊", typeof(MeshFilter), typeof(MeshRenderer));
            ridge.transform.SetParent(root, false);
            ridge.transform.SetPositionAndRotation(new Vector3(-307f, -.03f, 162), Quaternion.Euler(0, 90f, 0));
            ridge.transform.localScale = new Vector3(1.52f, 3.35f, 1.89f);
            ridge.GetComponent<MeshFilter>().sharedMesh = SaveMesh(ridge.name, WuhanStreetPolish.BuildHillMesh());
            ridge.GetComponent<MeshRenderer>().sharedMaterial = greenery;
        }

        static Material TerracePaving()
        {
            const string path = Art + "Riverfront stone paving.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Get("Pavement", StreetMats));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTextureScale("_BaseMap", new Vector2(10f, 9f));
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PlantPromenade(Transform root)
        {
            var street = GameObject.Find("Street Art - 100m").transform;
            var shrub = street.Cast<Transform>().FirstOrDefault(item => item.name.StartsWith("shrub_01", StringComparison.Ordinal));
            if (!shrub) return;
            foreach (float side in new[] { -1f, 1f })
            for (int index = 0; index < 3; index++)
            for (int plant = -1; plant <= 1; plant++)
            {
                var clone = UnityEngine.Object.Instantiate(shrub, root);
                clone.name = "江滩绿植";
                clone.SetPositionAndRotation(new Vector3(-30f - index * 7.5f + plant * 1.1f, .77f, 90 + side * 10.85f),
                    Quaternion.Euler(0, 34f * index + 73 * plant, 0));
                clone.localScale *= .82f + (plant + 1) * .09f;
            }
        }

        static void Boat(Transform root)
        {
            var cargo = new Batches(root, "江面货船");
            cargo.Root.position = new Vector3(-115, -3.0f, 96);
            cargo.Root.rotation = Quaternion.Euler(0, 194, 0);
            var hull = MaterialAsset("Oxide red hull", "Universal Render Pipeline/Lit", new Color(.25f, .062f, .042f), .3f);
            var top = Get("Facade sand plaster", StreetMats);
            cargo.Box(new Vector3(0, .02f, 0), new Vector3(5.3f, 1.9f, 27f), hull);
            cargo.Box(new Vector3(0, .42f, 14), new Vector3(4.0f, 1.35f, 3.3f), hull);
            cargo.Box(new Vector3(0, 1.91f, -8.1f), new Vector3(4.7f, 2.4f, 7f), top);
            cargo.Box(new Vector3(0, 3.21f, -8.3f), new Vector3(4.9f, .23f, 7.3f), hull);
            for (int i = -1; i <= 2; i++) cargo.Box(new Vector3(0, 1.31f, 2 + i * 3), new Vector3(4.7f, .57f, 2.72f), top);
            cargo.Finish();
        }

        static void Sign(Transform root)
        {
            var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name = "武汉长江大桥观景点";
            sign.transform.SetParent(root, false);
            sign.transform.SetPositionAndRotation(new Vector3(-49, 1.42f, 99.5f), Quaternion.identity);
            sign.transform.localScale = new Vector3(5.33f, 1.32f, 1);
            UnityEngine.Object.DestroyImmediate(sign.GetComponent<Collider>());
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "BridgePlaque.png");
            var mat = MaterialAsset("Bridge Plaque", "Universal Render Pipeline/Unlit", Color.white, 0);
            mat.SetTexture("_BaseMap", map);
            EditorUtility.SetDirty(mat);
            sign.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static Material Get(string name, string dir) => AssetDatabase.LoadAssetAtPath<Material>(dir + name + ".mat");
        static Material MaterialAsset(string name, string shaderName, Color color, float smoothness)
        {
            string path = Art + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                var shader = Shader.Find(shaderName);
                if (!shader) throw new InvalidOperationException(shaderName);
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Mesh SaveMesh(string name, Mesh mesh)
        {
            string path = Art + name + ".asset";
            mesh.name = name;
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!existing) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        sealed class Batches
        {
            readonly Dictionary<Material, WuhanStreetPolish.BoxMeshBatch> groups = new();
            public Transform Root { get; }
            public Batches(Transform world, string name)
            { Root = new GameObject(name).transform; Root.SetParent(world, false); }
            public void Box(Vector3 center, Vector3 size, Material material, bool collision = false)
            {
                Add(center, size, material, Quaternion.identity);
                if (!collision) return;
                var box = Root.gameObject.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
            }
            public void Beam(Vector3 a, Vector3 b, float width, Material material) =>
                Add((a + b) * .5f, new Vector3(width, width, Vector3.Distance(a, b)), material, Quaternion.LookRotation(b - a));
            void Add(Vector3 center, Vector3 size, Material material, Quaternion rotation)
            {
                if (!groups.TryGetValue(material, out var batch)) groups[material] = batch = new WuhanStreetPolish.BoxMeshBatch();
                batch.AddBox(center, size, rotation);
            }
            public void Finish()
            {
                var parts = groups.Values.Select(batch => new CombineInstance { mesh = batch.Finish() }).ToArray();
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(parts, false, false);
                mesh.RecalculateTangents();
                foreach (var part in parts) UnityEngine.Object.DestroyImmediate(part.mesh);
                Root.gameObject.AddComponent<MeshFilter>().sharedMesh = SaveMesh(Root.name, mesh);
                Root.gameObject.AddComponent<MeshRenderer>().sharedMaterials = groups.Keys.ToArray();
                Root.gameObject.isStatic = true;
            }
        }
    }
}
