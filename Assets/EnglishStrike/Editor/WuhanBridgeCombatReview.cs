using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace EnglishStrike.Editor
{
    public static class WuhanBridgeCombatReview
    {
        const string Source = "Assets/EnglishStrike/Generated/WindowsWuhanPhotoReview.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWuhanBridgeCombat.unity";
        const string NavPath = "Assets/EnglishStrike/Generated/WuhanUpperBridgeNavMesh.asset";
        const string Art = "Assets/EnglishStrike/ArtSource/RotaryView/";

        [MenuItem("English Strike/Windows Local/Prepare and Build Bridge Combat")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            var bridge = GameObject.Find("武汉长江大桥").transform;
            var pavement = AssetDatabase.LoadAssetAtPath<Material>("Assets/EnglishStrike/ArtSource/StreetArt/Materials/Asphalt.mat");
            var limestone = AssetDatabase.LoadAssetAtPath<Material>("Assets/EnglishStrike/ArtSource/WuhanArchitecture/PhotoReference/桥头堡米灰石材.mat");
            var access = new GameObject("登桥通道").transform;
            access.SetParent(bridge, false);
            const float surfaceY = 12.765f;
            var foot = new Vector3(0, .075f, -39.2f);
            var crest = new Vector3(0, surfaceY, -11.0f);
            var dir = crest - foot;
            var tilt = Quaternion.LookRotation(dir);
            Block(access, "Playable approach", (foot + crest) / 2 - tilt * Vector3.up * .30f,
                new Vector3(9.9f, .6f, dir.magnitude), tilt, pavement);
            Block(access, "Bridge approach joint", new Vector3(0, surfaceY - .27f, -10.60f),
                new Vector3(12f, .54f, 1.1f), Quaternion.identity, pavement);
            Block(access, "Upper asphalt road", new Vector3(0, surfaceY - .18f, 100.9f),
                new Vector3(15.5f, .36f, 223f), Quaternion.identity, DeckAsphalt(pavement));
            foreach (float sign in new[] { -1f, 1f })
            {
                Block(access, "Approach parapet", (foot + crest) / 2 + new Vector3(sign * 4.82f, .48f, 0),
                    new Vector3(.27f, .98f, dir.magnitude), tilt, limestone);
                Block(access, "Deck parapet collision", new Vector3(sign * 7.52f, surfaceY + .51f, 100f),
                    new Vector3(.23f, 1.02f, 220.2f), Quaternion.identity, null);
            }
            Block(access, "Far deck barrier", new Vector3(0, surfaceY + .53f, 207f),
                new Vector3(15.5f, 1.06f, .59f), Quaternion.identity, limestone);
            for (int i = 0; i < 24; i++)
                Block(access, "Road centre marking", new Vector3(0, surfaceY + .012f, -5 + 8.65f * i),
                    new Vector3(.135f, .014f, 3.8f), Quaternion.identity,
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/EnglishStrike/ArtSource/StreetArt/Materials/Faded road paint.mat"), false);
            AddWayfinding(bridge, access);

            var nav = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            nav.BuildNavMesh();
            if (!nav.navMeshData) throw new InvalidOperationException("Bridge navigation bake did not produce data");
            var stored = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);
            if (stored)
            {
                EditorUtility.CopySerialized(nav.navMeshData, stored);
                nav.RemoveData();
                nav.navMeshData = stored;
                nav.AddData();
                EditorUtility.SetDirty(stored);
            }
            else AssetDatabase.CreateAsset(nav.navMeshData, NavPath);
            var patrols = GameObject.Find("Street patrols").transform;
            Spawn(patrols, bridge, "1. Sentry", new Vector3(-3.25f, surfaceY, 19), new Vector3(-4.8f, surfaceY, 24));
            Spawn(patrols, bridge, "1. Drone", new Vector3(3.65f, surfaceY, 30), new Vector3(4.4f, surfaceY, 25));

            var game = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<GameSession>());
            game.FindProperty("routeEnemyCount").intValue = patrols.childCount;
            game.FindProperty("walkableStreetX").vector2Value = new Vector2(-258, 27);
            game.FindProperty("walkableStreetY").vector2Value = new Vector2(-.2f, 15f);
            game.FindProperty("walkableStreetZ").vector2Value = new Vector2(-34, 167f);
            game.ApplyModifiedPropertiesWithoutUndo();
            ConfigureRotary(UnityEngine.Object.FindFirstObjectByType<Weapon>());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException(Scene);
            AssetDatabase.SaveAssets();
            Build();
        }

        public static void Build() => LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanBridgeCombat",
            "English Strike First Person Review", FirstPersonRifleReview.Notices +
            "Gatling / Mini Gun game mesh, Tech Knight, CC0: https://opengameart.org/content/gatlingmini-gun\n" +
            "Kloppenheim 05 (Pure Sky), Greg Zaal and Jarod Guest, CC0: https://polyhaven.com/a/kloppenheim_05_puresky\n",
            BuildOptions.None);

        static void Spawn(Transform parent, Transform bridge, string source, Vector3 start, Vector3 end)
        {
            if (!NavMesh.SamplePosition(bridge.TransformPoint(start), out var from, .55f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(bridge.TransformPoint(end), out var to, .55f, NavMesh.AllAreas))
                throw new InvalidOperationException("Upper bridge patrol cannot navigate");
            var template = parent.Find(source).GetComponent<EnemyBrain>();
            var enemy = UnityEngine.Object.Instantiate(template, from.position, bridge.rotation * Quaternion.Euler(0, 180, 0), parent);
            enemy.name = $"5. {enemy.kind}";
            enemy.stableId = $"wuhan-patrol-5-{enemy.kind}";
            enemy.patrol = new[] { from.position, to.position };
            enemy.gameObject.SetActive(true);
        }

        static void ConfigureRotary(Weapon weapon)
        {
            var root = new GameObject("Gatling view model").transform;
            root.SetParent(weapon.model.parent, false);
            root.localPosition = new Vector3(.245f, -.27f, .65f);
            root.localScale = Vector3.one * .83f;
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "RotaryView.fbx");
            if (!imported) throw new FileNotFoundException("RotaryView.fbx");
            var visual = ((GameObject)PrefabUtility.InstantiatePrefab(imported, root)).transform;
            PrefabUtility.UnpackPrefabInstance(visual.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            int layer = weapon.model.Find("Receiver").gameObject.layer;
            var parts = visual.GetComponentsInChildren<Transform>();
            var pivot = parts.Single(t => t.name == "PivotMarker");
            var forward = parts.Single(t => t.name == "ForwardMarker");
            var up = parts.Single(t => t.name == "UpMarker");
            visual.localRotation = Quaternion.Inverse(Quaternion.LookRotation(
                visual.InverseTransformVector(forward.position - pivot.position),
                visual.InverseTransformVector(up.position - pivot.position)));
            visual.localPosition -= root.InverseTransformPoint(pivot.position);
            var rotor = new GameObject("Animated barrel cluster").transform;
            rotor.SetParent(root, false);
            parts.Single(t => t.name == "RotorVisual").SetParent(rotor, true);
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(part =>
                    Metal(part && part.name.Contains("Dark"))).ToArray();
                renderer.gameObject.layer = layer;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            var muzzle = parts.Single(t => t.name == "TipMarker");
            var light = muzzle.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .51f, .22f);
            light.intensity = 1.2f;
            light.range = 1.25f;
            light.enabled = false;
            var flash = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flash.name = "Rotary muzzle burst";
            flash.layer = layer;
            flash.transform.SetParent(root, false);
            flash.transform.localPosition = root.InverseTransformPoint(muzzle.position) + Vector3.forward * .02f;
            flash.transform.localScale = Vector3.one * .14f;
            UnityEngine.Object.DestroyImmediate(flash.GetComponent<Collider>());
            var rendererFlash = flash.GetComponent<MeshRenderer>();
            rendererFlash.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/EnglishStrike/ArtSource/FirstPersonReview/MuzzleBurst.mat");
            rendererFlash.shadowCastingMode = ShadowCastingMode.Off;
            flash.SetActive(false);
            weapon.gameObject.AddComponent<RotaryPresentation>().Configure(root, rotor, muzzle, light, flash.transform);
            root.gameObject.SetActive(false);
        }

        static Material DeckAsphalt(Material pavement)
        {
            const string path = Art + "Upper bridge asphalt.mat";
            var asphalt = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!asphalt) { asphalt = new Material(pavement); AssetDatabase.CreateAsset(asphalt, path); }
            asphalt.SetTextureScale("_BaseMap", new Vector2(4.7f, 67f));
            EditorUtility.SetDirty(asphalt);
            return asphalt;
        }

        static void AddWayfinding(Transform bridge, Transform parent)
        {
            const string materialPath = Art + "Bridge access sign.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mat, materialPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "BridgeAccess.png"));
            EditorUtility.SetDirty(mat);
            foreach (var position in new[] { new Vector3(-15, 1.55f, 63), new Vector3(-21, 1.55f, 96),
                         bridge.TransformPoint(new Vector3(-3.6f, 1.55f, -38.75f)) })
            {
                var sign = GameObject.CreatePrimitive(PrimitiveType.Quad);
                sign.name = "登桥指示牌";
                sign.transform.SetParent(parent, false);
                sign.transform.SetPositionAndRotation(position, Quaternion.identity);
                sign.transform.localScale = new Vector3(2.85f, .72f, 1);
                UnityEngine.Object.DestroyImmediate(sign.GetComponent<Collider>());
                sign.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        static Material Metal(bool dark)
        {
            string file = Art + (dark ? "Graphite.mat" : "Brushed frame.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, file);
            }
            mat.SetColor("_BaseColor", dark ? new Color(.14f, .155f, .158f) : new Color(.285f, .306f, .31f));
            mat.SetFloat("_Metallic", .62f);
            mat.SetFloat("_Smoothness", dark ? .34f : .42f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void Block(Transform parent, string name, Vector3 position, Vector3 scale, Quaternion rotation,
            Material material, bool collision = true)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.SetLocalPositionAndRotation(position, rotation);
            obj.transform.localScale = scale;
            if (material) obj.GetComponent<Renderer>().sharedMaterial = material;
            else UnityEngine.Object.DestroyImmediate(obj.GetComponent<Renderer>());
            if (!collision) UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
        }
    }
}
