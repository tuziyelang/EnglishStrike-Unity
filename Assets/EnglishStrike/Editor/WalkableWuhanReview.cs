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
    public static class WalkableWuhanReview
    {
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWalkableWuhan.unity";
        const string Meshes = "Assets/EnglishStrike/Generated/WalkableWuhan/";
        const string Exterior = "Assets/EnglishStrike/ArtSource/WuhanArchitecture/HuanghelouExterior.fbx";
        const string StreetMats = "Assets/EnglishStrike/ArtSource/StreetArt/Materials/";
        const string TowerMats = "Assets/EnglishStrike/Generated/WuhanLookDev/";
        const string InteriorArt = "Assets/EnglishStrike/ArtSource/WuhanArchitecture/WalkableInteriors/";

        [MenuItem("English Strike/Windows Local/Prepare and Build Walkable Wuhan")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(FirstPersonRifleReview.Scene);
            Directory.CreateDirectory(Meshes);
            AssetDatabase.Refresh();
            Transform street = GameObject.Find("Street Art - 100m").transform;
            var visual = GameObject.Find(WuhanStreetVisualPass.RootName).transform;
            var arena = GameObject.Find("GRAYBOX_A_NotFinalArt").transform;
            foreach (Transform child in arena)
                if (child.name is "WestWall" or "EastWall" || child.name.StartsWith("FrameWest_", StringComparison.Ordinal) ||
                    child.name.StartsWith("FrameEast_", StringComparison.Ordinal))
                    child.gameObject.SetActive(false);
            foreach (Transform obj in street)
                if (obj.name == "Outer wall collision" || obj.name == "Street boundary" && obj.position.z > 0)
                    obj.gameObject.SetActive(false);
            BuildBuildings(street);
            BuildTower(visual, street);
            var session = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<GameSession>());
            session.FindProperty("walkableStreetX").vector2Value = new Vector2(-27, 27);
            session.FindProperty("walkableStreetZ").vector2Value = new Vector2(-34, 108);
            session.FindProperty("walkableStreetY").vector2Value = new Vector2(-.2f, 8.8f);
            session.FindProperty("desktopTextFallback").boolValue = true;
            session.FindProperty("exploreAfterTraining").boolValue = true;
            session.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true))
                throw new IOException("Walkable Wuhan scene could not be saved");
            AssetDatabase.SaveAssets();
            Build();
        }

        [MenuItem("English Strike/Windows Local/Build Walkable Wuhan")]
        public static void Build()
        {
            LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWalkableWuhan",
                "English Strike First Person Review", FirstPersonRifleReview.Notices +
                "Poly Haven CC0 interior materials: https://polyhaven.com/a/wood_floor_worn and https://polyhaven.com/a/wood_table\n",
                BuildOptions.None);
        }

        static void BuildBuildings(Transform street)
        {
            Material brick = Mat("Wuhan_Warm_Brick", TowerMats);
            Material sideWall = Mat("Facade sides");
            Material trim = Mat("Facade trim 1");
            Material sill = Mat("Facade trim 2");
            Material dark = Mat("Metal_Dark", TowerMats);
            Material glass = Mat("Facade glass");
            Material stone = Mat("Pavement");
            Material wood = Wood("Furniture Timber", "wood_table", new Vector2(1.2f, 1f), Color.white, .33f);
            Material woodFloor = Wood("Interior Plank Floor", "wood_floor_worn", new Vector2(4.4f, 3.55f),
                new Color(.82f, .83f, .79f), .25f);
            Material paintedWood = Mat("Facade_Warm_Trim", TowerMats);
            Material lit = Mat("Warm_Light", TowerMats);
            Material[] facades = { Mat("Facade plaster"), Mat("Facade sand plaster"), Mat("Facade cool plaster") };
            var masses = street.Cast<Transform>().Where(child => child.name == "Building mass")
                .OrderBy(child => child.position.x > 0).ThenBy(child => child.position.z).ToArray();
            var legacy = street.Cast<Transform>().Where(child => child.name.StartsWith("building_", StringComparison.Ordinal)).ToArray();
            if (masses.Length != 20 || legacy.Length != 20) throw new InvalidOperationException("Street facade inventory changed");
            for (int i = 0; i < masses.Length; i++)
            {
                var mass = masses[i];
                var p = mass.position;
                float sign = Mathf.Sign(p.x);
                float front = p.x - sign * 3.55f;
                float height = mass.localScale.y;
                int row = i % 10;
                bool open = row is 1 or 5;
                var facade = legacy.Single(node => Mathf.Sign(node.position.x) == sign && Mathf.Abs(node.position.z - p.z) < .05f);
                if (open) facade.gameObject.SetActive(false);
                mass.gameObject.SetActive(false);
                string id = (sign < 0 ? "West" : "East") + (row + 1).ToString("00");
                var block = new Structure(id, street, new Vector3(front, .12f, p.z), Quaternion.Euler(0, sign * 90f, 0));
                Material outer = facades[(row + (sign > 0 ? 1 : 0)) % 3];
                const float width = 8.95f, depth = 7.1f;
                block.Box(0, -.10f, depth * .5f, width, .20f, depth + .05f, open ? woodFloor : stone, true);
                block.Box(0, height + .06f, depth * .5f, width + .12f, .22f, depth + .35f, sideWall, true);
                block.Box(0, height + .25f, depth + .05f, width + .30f, .35f, .27f, sill);
                block.Box(0, height + .25f, -.09f, width + .30f, .35f, .27f, sill);
                foreach (int side in new[] { -1, 1 })
                {
                    var x = side * width / 2;
                    block.Box(x, height * .5f, depth * .5f, .29f, height, depth, outer, true);
                    block.Box(x + side * .04f, .32f, depth * .5f, .32f, .64f, depth, sill);
                    block.Box(x + side * .06f, height + .23f, depth * .5f, .28f, .34f, depth, sill);
                    for (float y = 1.64f; y < height - .7f; y += 3f)
                    {
                        block.Box(x + side * .06f, y + 1.20f, depth * .5f, .24f, .095f, depth, trim);
                        Window(block, x + side * .17f, y, 2.02f, 1.36f, 1.5f, side * 90f, trim, glass);
                        Window(block, x + side * .17f, y, 5.22f, 1.18f, 1.5f, side * 90f, trim, glass);
                    }
                }
                block.Box(0, height * .5f, depth, width, height, .28f, sideWall, true);
                block.Box(0, .31f, depth + .045f, width, .62f, .26f, sill);
                for (float y = 1.65f; y < height - .6f; y += 3f)
                {
                    block.Box(0, y + 1.19f, depth + .09f, width, .12f, .24f, trim);
                    foreach (float x in new[] { -2.65f, 0f, 2.65f })
                        Window(block, x, y, depth + .17f, 1.22f, 1.46f, 0, trim, glass);
                }
                if (open)
                {
                    bool shop = row == 1;
                    string name = shop ? (sign < 0 ? "TEA HOUSE" : "CORNER BOOKS") :
                        (sign < 0 ? "WORKSHOP" : "STREET GALLERY");
                    BuildShop(block, height, width, depth, outer, shop ? brick : paintedWood, trim, dark, glass, wood, lit);
                    Sign(block.Root, name, new Vector3(0, 2.71f, -.29f), 0, .26f);
                    block.Box(-.51f, 1.98f, depth - .18f, 2.26f, .92f, .13f, wood);
                    block.Box(-.51f, 1.98f, depth - .255f, 2.12f, .76f, .027f, dark);
                    Sign(block.Root, name, new Vector3(-.51f, 1.98f, depth - .281f), 0, .19f);
                    Lamp(block.Root, new Vector3(0, 2.66f, 3.48f), shop && sign < 0 ? new Color(1f, .78f, .50f) :
                        new Color(1f, .90f, .77f), 6f, 2.3f);
                    Lamp(block.Root, new Vector3(-2.20f, 2.65f, 5.47f), new Color(.94f, .82f, .68f), 4.4f, 1.4f);
                    if (shop && sign < 0)
                    {
                        for (int cup = 0; cup < 4; cup++)
                            Cup(block.Root, new Vector3(-3.24f + cup * .30f, 1.22f, 4.88f + (cup % 2) * .17f),
                                cup == 0 ? lit : Mat("Shop_Window_Glass", TowerMats));
                        Cup(block.Root, new Vector3(2.51f, .825f, 3.16f), lit);
                    }
                }
                else block.Box(0, height * .5f, .20f, width, height, .27f, null, true);
                block.Finish();
            }
            Debug.Log("ES_WUHAN_FRONTAGES: 20 finished shells, four walk-in rooms");
        }

        static void BuildShop(Structure room, float height, float width, float depth, Material wall, Material frontage,
            Material frame, Material dark, Material glass, Material wood, Material glow)
        {
            room.Box(0, (height + 3.12f) * .5f, .015f, width, height - 3.12f, .35f, wall, true);
            foreach (int side in new[] { -1, 1 })
            {
                room.Box(side * 2.69f, 1.56f, .02f, 3.56f, 3.12f, .26f, frontage, true);
                room.Box(side * .99f, 1.23f, -.17f, .17f, 2.46f, .21f, frame);
                Window(room, side * 2.77f, 1.55f, -.14f, 2.17f, 1.64f, 180, dark, glass);
            }
            room.Box(0, 2.83f, .02f, 2.0f, .58f, .21f, frontage, true);
            room.Box(0, 2.76f, -.17f, 4.94f, .52f, .21f, dark);
            room.Box(0, 2.49f, -.25f, width + .02f, .10f, .43f, frame);
            for (float y = 4.50f; y < height - .6f; y += 3f)
            {
                room.Box(0, y + 1.25f, -.17f, width, .12f, .22f, frame);
                foreach (float x in new[] { -2.75f, 0f, 2.75f })
                    Window(room, x, y, -.19f, 1.52f, 1.78f, 180, frame, glass);
            }
            room.Box(0, 3.20f, depth * .5f, width, .24f, depth, wall, true);
            room.Box(0, 2.99f, 3.48f, 1.85f, .06f, .24f, glow);
            room.Box(-2.16f, 2.99f, 5.45f, .75f, .055f, .25f, glow);
            room.Box(-2.58f, .54f, 4.72f, 2.33f, 1.08f, 1.18f, frontage, true);
            room.Box(-2.58f, 1.11f, 4.72f, 2.53f, .11f, 1.37f, wood);
            room.Box(2.9f, 1.18f, 6.20f, 2.28f, 2.36f, .58f, wood, true);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = .30f + shelf * .55f;
                room.Box(2.90f, y, 5.87f, 2.27f, .075f, .35f, wood);
                for (int item = 0; item < 5; item++)
                    room.Box(2.0f + item * .43f, y + .14f, 5.83f,
                        .16f + (item % 2) * .08f, .15f + (item % 3) * .058f, .23f, item % 2 == 0 ? dark : frame);
            }
            room.Box(2.62f, .72f, 3.04f, 1.39f, .12f, .82f, wood, true);
            foreach (float x in new[] { 2.06f, 3.18f })
            foreach (float z in new[] { 2.73f, 3.35f })
                room.Box(x, .32f, z, .10f, .64f, .10f, wood, true);
            foreach (float side in new[] { -1f, 1f })
            {
                room.Box(side * 4.25f, .11f, depth * .5f, .11f, .22f, depth - .12f, wood);
                room.Box(side * 4.25f, .99f, depth * .5f, .13f, .10f, depth - .12f, wood);
            }
            room.Box(0, .006f, depth - .91f, 2.35f, .012f, .72f, dark);
        }

        static void BuildTower(Transform visual, Transform street)
        {
            var tower = visual.Find(WuhanHuanghelouModelPass.VisualRoot);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Exterior);
            if (!WuhanHuanghelouModelPass.ValidateSource(source, out int triangles, out _, out string reason))
                throw new InvalidOperationException("Tower model failed validation: " + reason);
            foreach (var previous in tower.GetComponentsInChildren<MeshRenderer>(true)) previous.enabled = false;
            var imported = ((GameObject)PrefabUtility.InstantiatePrefab(source, tower)).transform;
            imported.name = "Huanghelou Exterior";
            var renderers = imported.GetComponentsInChildren<MeshRenderer>();
            var face = renderers.Single(r => r.name.StartsWith("FrontNameboard_BLACK_SIGN", StringComparison.Ordinal));
            if (face.bounds.center.z > tower.position.z) imported.localRotation = Quaternion.Euler(0, 180, 0);
            foreach (var renderer in renderers)
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                    WuhanHuanghelouModelPass.ResolveMaterial(m ? m.name : "", renderer.name)).ToArray();
                if (renderer.name.StartsWith("FrontStep") || renderer.name.StartsWith("Foundation_") ||
                    renderer.name.StartsWith("Terrace_") || renderer.name.StartsWith("Tier1_LowerFascia") || renderer.name.StartsWith("Tier1_MainCore") ||
                    renderer.name.StartsWith("Tier1_Rail") || renderer.name.StartsWith("Tier1_Baluster") ||
                    renderer.name.StartsWith("Tier1_Galleries") || renderer.name.StartsWith("Tier1_WindowMullions") ||
                    renderer.name.StartsWith("Tier1_Pillars") || renderer.name.StartsWith("Tier1_StonePillarFoot"))
                    renderer.enabled = false;
            }
            var hill = visual.Find("Wuhan_Visual_Polish/SnakeHill_Mesh_Surface");
            if (hill) hill.position = new Vector3(0, -2.5f, 122f);

            Material stone = Mat("Stone_Pavement", TowerMats);
            Material paving = Mat("Pavement");
            Material edge = Mat("Stone_Edge", TowerMats);
            Material lacquer = Mat("Tower_Red_Lacquer", TowerMats);
            Material dark = Mat("Tower_Roof_Underside", TowerMats);
            Material gold = Mat("Tower_GlazedGold", TowerMats);
            Material glass = Mat("Shop_Window_Glass", TowerMats);
            Material glow = Mat("Warm_Light", TowerMats);

            var grounds = new Structure("Forecourt", street, Vector3.zero, Quaternion.identity);
            grounds.Box(0, -.37f, 37f, 54, .72f, 143, paving, true);
            grounds.Box(0, -.10f, 83.9f, 52f, .23f, 48f, paving, true);
            foreach (int sign in new[] { -1, 1 })
            {
                grounds.Box(sign * 26.72f, .85f, 36.9f, .43f, 1.7f, 142f, edge, true);
                grounds.Box(sign * 6.5f, .31f, 65.1f, 3.1f, .60f, 1.74f, edge, true);
                grounds.Box(sign * 6.5f, .66f, 65.1f, 2.62f, .15f, 1.28f, Mat("Hill_Foliage", TowerMats));
                grounds.Box(sign * 9.8f, .47f, 62.45f, 2.18f, .13f, .61f, dark, true);
                grounds.Box(sign * 9.8f, .21f, 62.45f, 1.78f, .42f, .36f, edge, true);
            }
            grounds.Box(0, .98f, 107.85f, 53.5f, 1.96f, .5f, edge, true);
            grounds.Box(0, .65f, -34.37f, 53.6f, 1.3f, .5f, edge, true);
            grounds.Finish();

            var hall = new Structure("Huanghelou_First_Floor", tower, Vector3.zero, Quaternion.identity, true);
            const float floor = 3.4f;
            const int steps = 23;
            const float startZ = -23.9f, tread = .50f;
            for (int i = 0; i < steps; i++)
            {
                float rise = floor * (i + 1) / steps;
                float z = startZ + (i + .5f) * tread;
                hall.Box(0, rise * .5f, z, 7.25f, rise, tread + .006f, stone, true);
                hall.Box(0, rise - .03f, z - .218f, 7.38f, .066f, .08f, edge);
                foreach (float side in new[] { -1f, 1f })
                    hall.Box(side * 3.87f, rise * .5f + .22f, z, .39f, rise + .44f, tread + .006f, edge, true);
            }
            hall.Box(0, floor * .5f, 1.60f, 32.0f, floor, 28.0f, stone, true);
            foreach (float side in new[] { -1f, 1f })
                hall.Box(side * 10.04f, floor * .5f, -14.27f, 12.0f, floor, 3.86f, stone, true);
            const float wallZ = -12.02f;
            foreach (float side in new[] { -1f, 1f })
            {
                hall.Box(side * 7.47f, 6.10f, wallZ, 9.1f, 5.4f, .43f, dark, true);
                hall.Box(side * 12.04f, 6.10f, 0, .49f, 5.4f, 24.20f, dark, true);
                hall.Box(side * 2.81f, 5.46f, wallZ - .28f, .29f, 4.12f, .30f, lacquer);
                foreach (float x in new[] { 3.37f, 7.82f, 12.46f })
                {
                    hall.Box(side * x, 6.04f, -13.61f, .55f, 5.28f, .55f, lacquer, true);
                    hall.Box(side * x, 3.59f, -13.61f, .78f, .38f, .78f, stone, true);
                    hall.Box(side * x, 8.14f, -13.61f, .68f, .19f, .68f, gold);
                }
                foreach (float z in new[] { -8.2f, -2.7f, 2.7f, 8.2f })
                {
                    Window(hall, side * 11.77f, 6.7f, z, 2.62f, 2.94f, -side * 90f, lacquer, glass);
                    Window(hall, side * 12.31f, 6.7f, z, 2.62f, 2.94f, side * 90f, lacquer, glass);
                }
                foreach (float x in new[] { 5.40f, 9.16f })
                {
                    Window(hall, side * x, 6.68f, wallZ - .25f, 2.35f, 2.58f, 180, lacquer, glass);
                    Window(hall, side * x, 6.68f, wallZ + .25f, 2.35f, 2.58f, 0, lacquer, glass);
                }
                hall.Box(side * 15.78f, 3.91f, 1.42f, .44f, 1.02f, 27.0f, lacquer, true);
                hall.Box(side * 10.20f, 3.91f, -16.04f, 11.6f, 1.02f, .34f, lacquer, true);
                hall.Box(side * 7.58f, 3.7f, 3.0f, 2.50f, .60f, 1.1f, dark, true);
                hall.Box(side * 7.58f, 4.03f, 3.0f, 2.68f, .095f, 1.22f, lacquer);
                hall.Box(side * 6.93f, 3.90f, 8.56f, 3.85f, 1.0f, 1.05f, dark, true);
                hall.Box(side * 6.93f, 4.44f, 8.56f, 4.01f, .12f, 1.20f, lacquer);
                for (int i = 0; i < 5; i++)
                {
                    hall.Box(side * (5.43f + i * .68f), 4.75f, 8.59f, .34f, .54f, .46f, i % 2 == 0 ? gold : lacquer);
                    hall.Box(side * (5.43f + i * .68f), 4.48f, 8.59f, .51f, .09f, .56f, stone);
                }
                Lamp(hall.Root, new Vector3(side * 6.2f, 6.68f, -5.8f), new Color(1f, .72f, .46f), 10.0f, 4.4f);
                Lamp(hall.Root, new Vector3(side * 6.2f, 6.68f, 5.8f), new Color(1f, .77f, .54f), 10.0f, 4.0f);
            }
            hall.Box(0, 7.73f, wallZ, 5.85f, 2.10f, .45f, dark, true);
            hall.Box(0, 6.78f, wallZ - .23f, 5.85f, .24f, .26f, lacquer);
            hall.Box(0, 6.10f, 12.04f, 24.20f, 5.4f, .48f, dark, true);
            hall.Box(0, 3.91f, 15.45f, 32f, 1.02f, .42f, lacquer, true);
            hall.Box(0, 8.66f, 0, 24.02f, .28f, 24f, dark, true);
            for (int i = -4; i <= 4; i++)
            {
                float p = i * 2.61f;
                hall.Box(p, 8.39f, 0, .27f, .26f, 23.9f, lacquer);
                hall.Box(0, 8.30f, p, 23.9f, .26f, .27f, lacquer);
                hall.Box(p, floor + .008f, 0, .025f, .015f, 24.0f, edge);
                hall.Box(0, floor + .008f, p, 24.0f, .015f, .025f, edge);
            }
            foreach (float x in new[] { -6.2f, 6.2f })
            foreach (float z in new[] { -5.8f, 5.8f })
            {
                hall.Box(x, 7.49f, z, .09f, 1.48f, .09f, dark);
                hall.Box(x, 6.69f, z, .73f, .61f, .73f, glow);
                hall.Box(x, 6.34f, z, .82f, .10f, .82f, lacquer);
            }
            hall.Box(0, floor + .021f, 4.1f, 4.42f, .022f, 11.2f, lacquer);
            hall.Box(0, 6.46f, 11.75f, 9.65f, 3.82f, .16f, lacquer);
            hall.Box(0, 6.56f, 11.63f, 9.04f, 3.36f, .12f, gold);
            hall.Box(0, 6.55f, 11.53f, 8.83f, 3.13f, .12f, dark);
            Sign(hall.Root, "YELLOW CRANE TOWER", new Vector3(0, 6.44f, 11.40f), 0, .38f);
            Sign(hall.Root, "FIRST FLOOR  /  EXHIBITION HALL", new Vector3(0, 5.75f, 11.37f), 0, .25f);
            hall.Box(0, 5.71f, -14.67f, 6.37f, 1.06f, .13f, dark);
            Sign(hall.Root, "YELLOW CRANE TOWER", new Vector3(0, 5.73f, -14.75f), 0, .52f);
            hall.Finish();
            Debug.Log($"ES_WUHAN_TOWER: {triangles} exterior triangles, open entry, 23 steps and walkable exhibition hall");
        }

        static void Window(Structure structure, float x, float y, float z, float width, float height,
            float yaw, Material frame, Material pane)
        {
            var p = new Vector3(x, y, z);
            var r = Quaternion.Euler(0, yaw, 0);
            void Detail(float u, float v, float d, float w, float h, float thick, Material m) =>
                structure.Box(p + r * new Vector3(u, v, d), new Vector3(w, h, thick), m, false, r);
            Detail(0, 0, 0, width, height, .075f, pane);
            Detail(0, height * .5f, .04f, width + .18f, .11f, .18f, frame);
            Detail(0, -height * .5f, .10f, width + .23f, .14f, .29f, frame);
            foreach (float px in new[] { -width * .5f, 0, width * .5f })
                Detail(px, 0, .046f, .075f, height, .15f, frame);
            Detail(0, .21f, .05f, width, .067f, .15f, frame);
        }

        static Material Mat(string name, string path = StreetMats)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path + name + ".mat");
            if (!material) throw new FileNotFoundException(path + name + ".mat");
            return material;
        }

        static Material Wood(string name, string source, Vector2 scale, Color tone, float smoothness)
        {
            string path = InteriorArt + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            string normal = InteriorArt + source + "-nor_gl.jpg";
            if (!(AssetImporter.GetAtPath(normal) is TextureImporter importer)) throw new FileNotFoundException(normal);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_BumpScale", .45f);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(InteriorArt + source + "-Diffuse.jpg"));
            material.SetTextureScale("_BaseMap", scale);
            material.SetColor("_BaseColor", tone);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Cup(Transform parent, Vector3 basePosition, Material ceramic)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Teacup";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = basePosition;
            go.transform.localScale = new Vector3(.13f, .06f, .13f);
            go.GetComponent<Renderer>().sharedMaterial = ceramic;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static void Lamp(Transform parent, Vector3 position, Color color, float range, float intensity)
        {
            var obj = new GameObject("Interior light", typeof(Light));
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            var light = obj.GetComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
        }

        static void Sign(Transform parent, string text, Vector3 position, float yaw, float size)
        {
            var obj = new GameObject(text, typeof(TextMesh));
            obj.transform.SetParent(parent, false);
            obj.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            var sign = obj.GetComponent<TextMesh>();
            sign.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            obj.GetComponent<MeshRenderer>().sharedMaterial = sign.font.material;
            sign.text = text;
            sign.anchor = TextAnchor.MiddleCenter;
            sign.alignment = TextAlignment.Center;
            sign.fontSize = 72;
            sign.characterSize = size * .16f;
            sign.color = new Color(.97f, .85f, .60f);
        }

        sealed class Structure
        {
            readonly Dictionary<Material, WuhanStreetPolish.BoxMeshBatch> batches = new();
            public Transform Root { get; }

            public Structure(string name, Transform parent, Vector3 position, Quaternion rotation, bool local = false)
            {
                Root = new GameObject(name).transform;
                Root.SetParent(parent, false);
                if (local) Root.SetLocalPositionAndRotation(position, rotation);
                else Root.SetPositionAndRotation(position, rotation);
            }

            public void Box(float x, float y, float z, float width, float height, float depth, Material m, bool solid = false) =>
                Box(new Vector3(x, y, z), new Vector3(width, height, depth), m, solid, Quaternion.identity);

            public void Box(Vector3 center, Vector3 size, Material material, bool solid, Quaternion orientation)
            {
                if (material)
                {
                    if (!batches.TryGetValue(material, out var batch))
                        batches[material] = batch = new WuhanStreetPolish.BoxMeshBatch();
                    batch.AddBox(center, size, orientation);
                }
                if (solid)
                {
                    var box = Root.gameObject.AddComponent<BoxCollider>();
                    box.center = center;
                    box.size = size;
                }
            }

            public void Finish()
            {
                var pieces = batches.Values.Select(batch => new CombineInstance { mesh = batch.Finish() }).ToArray();
                var final = new Mesh { name = Root.name, indexFormat = IndexFormat.UInt32 };
                final.CombineMeshes(pieces, false, false);
                final.RecalculateTangents();
                foreach (var piece in pieces) UnityEngine.Object.DestroyImmediate(piece.mesh);
                string path = Meshes + Root.name + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh)
                {
                    EditorUtility.CopySerialized(final, mesh);
                    EditorUtility.SetDirty(mesh);
                    UnityEngine.Object.DestroyImmediate(final);
                }
                else { mesh = final; AssetDatabase.CreateAsset(mesh, path); }
                Root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                Root.gameObject.AddComponent<MeshRenderer>().sharedMaterials = batches.Keys.ToArray();
                Root.gameObject.isStatic = true;
            }
        }
    }
}
