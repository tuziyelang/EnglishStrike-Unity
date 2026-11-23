using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EnglishStrike.Editor
{
    public static class WuhanUnderBridgeReview
    {
        const string Source = "Assets/EnglishStrike/Generated/WindowsWuhanBridgeCombat.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWuhanUnderBridge.unity";
        const string Art = "Assets/EnglishStrike/ArtSource/WuhanArchitecture/UnderBridge/";
        const float PlazaZ = 67.13f, WalkX = -50.15f;

        [MenuItem("English Strike/Windows Local/Prepare and Build Under-Bridge Walk")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            var game = UnityEngine.Object.FindFirstObjectByType<GameSession>();
            if (!game.extraction) throw new InvalidOperationException("Legacy extraction beacon missing");
            game.extraction.gameObject.SetActive(false);
            var street = GameObject.Find("Street Art - 100m").transform;
            var building = street.Find("West10");
            var facade = street.Cast<Transform>().Single(child => child.gameObject.activeSelf &&
                child.name.StartsWith("building_", StringComparison.Ordinal) && child.position.x < 0 &&
                Mathf.Abs(child.position.z - building.position.z) < .05f);
            foreach (var piece in new[] { building, facade })
            {
                piece.position -= Vector3.forward * .95f;
                piece.localScale = Vector3.Scale(piece.localScale, new Vector3(.9f, 1, 1));
            }

            var park = GameObject.Find("武昌江滩");
            CutParapets(park);
            var root = new GameObject("黄鹤楼至长江大桥桥下步道").transform;
            root.SetParent(park.transform.parent, false);
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/EnglishStrike/Generated/WuhanLookDev/Stone_Edge.mat");
            var oldPavers = AssetDatabase.LoadAssetAtPath<Material>("Assets/EnglishStrike/ArtSource/WuhanArchitecture/WuhanRiver/Riverfront stone paving.mat");
            var pavers = Material("Under-bridge paving", oldPavers.shader, oldPavers);
            TilePaving(pavers, new Vector2(2.0f, 27.0f));
            var crossPavers = Material("Cross-path paving", oldPavers.shader, oldPavers);
            TilePaving(crossPavers, new Vector2(20.0f, 1.0f));
            var platformPavers = Material("Lookout paving", oldPavers.shader, oldPavers);
            TilePaving(platformPavers, new Vector2(3.0f, 3.0f));
            var rails = Material("Walk railing", Shader.Find("Universal Render Pipeline/Lit"));
            rails.SetColor("_BaseColor", new Color(.25f, .31f, .28f));
            rails.SetFloat("_Metallic", .28f);
            EditorUtility.SetDirty(rails);

            WallX(root, -26.72f, -34.10f, PlazaZ - 1.02f, stone);
            WallX(root, -26.72f, PlazaZ + 1.02f, 77.33f, stone);
            foreach (float edge in new[] { 77f, 103f })
            {
                WallZ(root, edge, -53.35f, WalkX - 1.86f, stone);
                WallZ(root, edge, WalkX + 1.86f, -25.95f, stone);
            }
            // The east connector passes between the last frontage and the terrace.
            Box(root, "广场西侧接驳石径", new Vector3(-30.75f, -.018f, PlazaZ), new Vector3(39.0f, .255f, 1.73f), crossPavers);
            Box(root, "沿江连续步道", new Vector3(WalkX, -.019f, 93), new Vector3(3.45f, .28f, 52.5f), pavers);
            Box(root, "桥下观景平台", new Vector3(-50.13f, -.030f, 119.48f), new Vector3(5.4f, .29f, 5.4f), platformPavers);

            Rail(root, -51.80f, 66.16f, 77.0f, rails);
            Rail(root, -51.80f, 102.95f, 117.25f, rails);
            Rail(root, -52.75f, 117.18f, 122.1f, rails);
            Box(root, "观景平台护栏接驳", new Vector3(-52.275f, .63f, 117.25f),
                new Vector3(.95f, 1.05f, .14f), stone);
            Rail(root, -47.72f, 103.12f, 117.5f, rails);
            Box(root, "观景平台端护栏", new Vector3(-50.13f, .59f, 122.1f), new Vector3(5.42f, .93f, .18f), stone);
            Box(root, "观景平台东护栏", new Vector3(-47.5f, .59f, 119.9f), new Vector3(.20f, .93f, 4.4f), stone);
            Sign(root, "台阶旁桥下步道指路牌", new Vector3(-7.30f, 1.65f, 67.65f), Quaternion.identity,
                rails, "UnderBridgeArrow", false);
            Sign(root, "广场方向牌", new Vector3(-24.65f, 1.49f, PlazaZ + .76f), Quaternion.Euler(0, -90, 0), rails);
            Sign(root, "江边方向牌", new Vector3(-51.70f, 1.43f, 100.15f), Quaternion.identity, rails);
            Sign(root, "桥下步道终点", new Vector3(-50.4f, 1.40f, 121.99f), Quaternion.identity, rails);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException(Scene);
            AssetDatabase.SaveAssets();
            Build();
        }

        public static void Build() => LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanUnderBridge",
            "English Strike First Person Review", FirstPersonRifleReview.Notices +
            "Gatling / Mini Gun by Tech Knight, CC0: https://opengameart.org/content/gatlingmini-gun\n" +
            "Kloppenheim 05 (Pure Sky) by Greg Zaal and Jarod Guest, CC0: https://polyhaven.com/a/kloppenheim_05_puresky\n",
            BuildOptions.None);

        static void CutParapets(GameObject park)
        {
            var walls = park.GetComponents<BoxCollider>().Where(box =>
                (Mathf.Abs(box.center.x + 26.72f) < .03f && box.size.z > 100) ||
                (Mathf.Abs(box.center.x + 39.65f) < .03f && box.size.x > 26 &&
                    (Mathf.Abs(box.center.z - 77) < .03f || Mathf.Abs(box.center.z - 103) < .03f))).ToArray();
            if (walls.Length != 3) throw new InvalidOperationException("Expected three pre-existing parapets");
            var edits = new List<Bounds>();
            foreach (var wall in walls)
            {
                edits.Add(new Bounds(wall.center, wall.size + Vector3.one * .016f));
                wall.enabled = false;
            }
            var filter = park.GetComponent<MeshFilter>();
            var mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
            var source = mesh.vertices;
            for (int slot = 0; slot < mesh.subMeshCount; slot++)
            {
                var indices = mesh.GetTriangles(slot);
                var keep = new List<int>(indices.Length);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    if (edits.Any(b => b.Contains(source[indices[i]]) &&
                        b.Contains(source[indices[i + 1]]) && b.Contains(source[indices[i + 2]]))) continue;
                    keep.Add(indices[i]);
                    keep.Add(indices[i + 1]);
                    keep.Add(indices[i + 2]);
                }
                mesh.SetTriangles(keep, slot);
            }
            const string path = Art + "Promenade with open gates.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old)
            {
                EditorUtility.CopySerialized(mesh, old);
                EditorUtility.SetDirty(old);
                UnityEngine.Object.DestroyImmediate(mesh);
                filter.sharedMesh = old;
            }
            else { AssetDatabase.CreateAsset(mesh, path); filter.sharedMesh = mesh; }
        }

        static void WallX(Transform root, float x, float a, float b, Material stone) =>
            Box(root, "石挡墙", new Vector3(x, .85f, (a + b) * .5f), new Vector3(.43f, 1.70f, b - a), stone);
        static void WallZ(Transform root, float z, float a, float b, Material stone) =>
            Box(root, "江滩矮墙", new Vector3((a + b) * .5f, .64f, z), new Vector3(b - a, 1.07f, .44f), stone);

        static void Rail(Transform root, float x, float a, float b, Material rails)
        {
            Box(root, "临江连续扶手", new Vector3(x, 1.10f, (a + b) * .5f), new Vector3(.11f, .115f, b - a), rails, false);
            Box(root, "护栏碰撞", new Vector3(x, .63f, (a + b) * .5f), new Vector3(.15f, 1.03f, b - a), null);
            for (float z = a; z <= b + .02f; z += 1.42f)
                Box(root, "立柱", new Vector3(x, .61f, z), new Vector3(.093f, .98f, .093f), rails, false);
        }

        static void TilePaving(Material material, Vector2 tiling)
        {
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTextureScale("_BumpMap", tiling);
            EditorUtility.SetDirty(material);
        }

        static void Sign(Transform root, string title, Vector3 position, Quaternion rotation, Material metal,
            string textureName = "UnderBridgeSign", bool freestanding = true)
        {
            string materialName = freestanding ? "Chinese footpath sign" : "Chinese directional sign";
            var mat = Material(materialName, Shader.Find("Universal Render Pipeline/Unlit"));
            string path = Art + textureName + ".png";
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!map) throw new FileNotFoundException(path);
            mat.SetTexture("_BaseMap", map);
            EditorUtility.SetDirty(mat);

            var frame = new GameObject(title).transform;
            frame.SetParent(root, false);
            frame.SetPositionAndRotation(position, rotation);
            Box(frame, "路牌背板", new Vector3(0, 0, .035f), new Vector3(1.45f, .42f, .06f), metal, false);
            if (freestanding)
            {
                float height = position.y - .10f;
                Box(frame, "标牌立柱", new Vector3(0, -height * .5f, .077f),
                    new Vector3(.072f, height, .076f), metal, false);
            }
            var obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
            obj.name = "标牌文字";
            obj.transform.SetParent(frame, false);
            obj.transform.localScale = new Vector3(1.40f, .39f, 1);
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        }

        static Material Material(string name, Shader shader, Material basis = null)
        {
            string path = Art + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = basis ? new Material(basis) : new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void Box(Transform root, string name, Vector3 p, Vector3 size, Material m, bool solid = true)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(root, false);
            obj.transform.localPosition = p;
            obj.transform.localScale = size;
            obj.isStatic = true;
            var renderer = obj.GetComponent<MeshRenderer>();
            if (m) renderer.sharedMaterial = m;
            else UnityEngine.Object.DestroyImmediate(renderer);
            if (!solid) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        }
    }
}
