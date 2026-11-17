using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Collision-free Wuhan visual look-dev layer for the existing FPS arena.
    /// The original baked NavMesh, robots, raycast layers and touch HUD are never moved.
    /// This is a geometrically authored placeholder, not a photogrammetric reconstruction.
    /// </summary>
    public static class WuhanStreetVisualPass
    {
        public const string RootName = "WUHAN_STREET_ALPHA_VISUAL_PASS";
        const string MaterialDirectory = "Assets/EnglishStrike/Generated/WuhanLookDev";
        const int RoofSegmentsPerSide = 12;

        static Material asphalt, stone, brick, plaster, darkMetal, glass, trim;
        static Material gold, roofDark, pillarRed, leaves, bark, light, roadMark, stoneDark;

        [MenuItem("English Strike/Art/Apply Wuhan Street + Huanghelou Visual Pass")]
        public static void ApplyToCombatLab()
        {
            const string path = ProjectBuilder.ScenePath;
            if (!File.Exists(path)) throw new InvalidOperationException(
                "Generate CombatLab from English Strike menu before applying Wuhan visuals.");
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (!camera) throw new InvalidOperationException("CombatLab has no player camera.");
            BuildVisuals(camera);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log("ES_WUHAN_VISUAL: wrote street look-dev and 5-tier Yellow Crane Tower to " + path);
        }

        /// <summary>
        /// Safe to call during ProjectBuilder.GenerateScene after player creation.
        /// Generated objects have no Collider and cannot block navmesh, targeting or shots.
        /// </summary>
        public static void BuildVisuals(Camera playerCamera)
        {
            SetupMaterials();
            // Restore only the *original arena renderers* before replacing this pass.
            // Physics colliders and baked NavMesh are never toggled or reauthored.
            RestoreLegacyRendering();
            SetLegacyLightsVisible(true);
            var old = GameObject.Find(RootName);
            if (old)
            {
                var previousEnvironment = old.GetComponent<EnglishStrike.WuhanVisualEnvironmentState>();
                if (previousEnvironment) previousEnvironment.Restore();
                UnityEngine.Object.DestroyImmediate(old);
            }

            var root = new GameObject(RootName);
            BuildRoad(root.transform);
            BuildWallFacades(root.transform);
            BuildBackdropCity(root.transform);
            BuildHillAndTrees(root.transform);
            BuildTower(root.transform);
            BuildCombatModelAccents();
            WuhanCombatSilhouettePass.Build();
            WuhanStreetPolish.Build(root.transform);
            WuhanFacadeDetailPass.Build(root.transform);
            WuhanRoofSilhouettePass.Build(root.transform);
            // Prefer the Git-tracked 51.4m A2 OBJ. On missing/incomplete import
            // keep the original five-tier generated landmark and its roof details.
            WuhanHuanghelouModelPass.Apply(root.transform);
            var sun = CreateOutdoorSun(root.transform);
            var sky = CreateOutdoorSkyMaterial();
            var outdoorState = root.AddComponent<EnglishStrike.WuhanVisualEnvironmentState>();
            outdoorState.Apply(playerCamera, sky, sun);
            SuppressLegacyRendering();
            SetLegacyLightsVisible(false);
            Debug.Log("ES_WUHAN_VISUAL: collision-free street, hillside and landmark; legacy graybox mesh renderers hidden.");
        }

        [MenuItem("English Strike/Art/Remove Wuhan Visual Pass (Restore Graybox)")]
        public static void RemoveFromCombatLab()
        {
            if (!File.Exists(ProjectBuilder.ScenePath)) return;
            var scene = EditorSceneManager.OpenScene(ProjectBuilder.ScenePath, OpenSceneMode.Single);
            RemoveVisuals();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ProjectBuilder.ScenePath);
            AssetDatabase.SaveAssets();
        }

        public static void RemoveVisuals()
        {
            // Before removing the decorative shell, restore the original
            // MeshRenderers that the imported OBJ replaced; physics is untouched.
            WuhanCombatSilhouettePass.RestoreImportedVisuals();
            RestoreLegacyRendering();
            SetLegacyLightsVisible(true);
            var root = GameObject.Find(RootName);
            if (root)
            {
                var environment = root.GetComponent<EnglishStrike.WuhanVisualEnvironmentState>();
                if (environment) environment.Restore();
                UnityEngine.Object.DestroyImmediate(root);
            }
            foreach (var robot in UnityEngine.Object.FindObjectsByType<EnglishStrike.EnemyBrain>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (robot && robot.visual)
                {
                    var detail = robot.visual.Find("Wuhan_Robot_Armor_Detail");
                    if (detail) UnityEngine.Object.DestroyImmediate(detail.gameObject);
                    var shell = robot.visual.Find("Wuhan_Bevelled_Combat_Shell");
                    if (shell) UnityEngine.Object.DestroyImmediate(shell.gameObject);
                }
            foreach (var weapon in UnityEngine.Object.FindObjectsByType<EnglishStrike.Weapon>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (weapon && weapon.model)
                {
                    var detail = weapon.model.Find("Wuhan_XR24_Visual_Detail");
                    if (detail) UnityEngine.Object.DestroyImmediate(detail.gameObject);
                    var shell = weapon.model.Find("Wuhan_Bevelled_Combat_Shell");
                    if (shell) UnityEngine.Object.DestroyImmediate(shell.gameObject);
                }
        }

        // Only visual components: no Collider, NavMeshAgent, EnemyBrain or target
        // components are changed. The collision shells of old covers remain visible.
        public static int SetLegacyVisualsVisible(bool visible)
        {
            var legacy = GameObject.Find("GRAYBOX_A_NotFinalArt");
            if (!legacy) return 0;
            int affected = 0;
            foreach (var renderer in legacy.GetComponentsInChildren<MeshRenderer>(true))
            {
                string name = renderer.gameObject.name;
                if (name == "Cover" || name == "CoverBand" ||
                    name.StartsWith("Crate", StringComparison.Ordinal) ||
                    name.StartsWith("Barrel", StringComparison.Ordinal))
                    continue;
                renderer.enabled = visible;
                affected++;
            }
            return affected;
        }

        // The original arena uses indoor blue ceiling lights. Replacing their
        // enabled state (not deleting or moving them) prevents an artificial
        // indoor cast while preserving a single directional sun on low-end phones.
        public static int SetLegacyLightsVisible(bool visible)
        {
            int changed = 0;
            foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.name != "KeyLight" && light.name != "CeilingLight") continue;
                light.enabled = visible;
                changed++;
            }
            return changed;
        }

        static Light CreateOutdoorSun(Transform root)
        {
            var sun = new GameObject("Wuhan_Outdoor_Afternoon_Sun", typeof(Light));
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(45, -30, 0);
            var light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.28f;
            light.color = new Color(1f, .88f, .73f);
            light.shadows = LightShadows.Soft;
            return light;
        }

        static Material CreateOutdoorSkyMaterial()
        {
            string path = MaterialDirectory + "/Sky_WuhanAfternoon.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky) return sky;
            var shader = Shader.Find("Skybox/Procedural");
            if (!shader)
            {
                Debug.LogWarning("ES_WUHAN_SKY: procedural skybox shader unavailable; using outdoor camera clear color.");
                return null;
            }
            sky = new Material(shader) { name = "Sky_WuhanAfternoon" };
            if (sky.HasProperty("_SkyTint"))
                sky.SetColor("_SkyTint", new Color(.49f, .66f, .79f));
            if (sky.HasProperty("_GroundColor"))
                sky.SetColor("_GroundColor", new Color(.38f, .47f, .52f));
            if (sky.HasProperty("_AtmosphereThickness"))
                sky.SetFloat("_AtmosphereThickness", 1.08f);
            if (sky.HasProperty("_SunSize"))
                sky.SetFloat("_SunSize", .023f);
            if (sky.HasProperty("_Exposure"))
                sky.SetFloat("_Exposure", 1.18f);
            AssetDatabase.CreateAsset(sky, path);
            return sky;
        }

        static void SuppressLegacyRendering() => SetLegacyVisualsVisible(false);
        static void RestoreLegacyRendering() => SetLegacyVisualsVisible(true);

        static void SetupMaterials()
        {
            Directory.CreateDirectory(MaterialDirectory);
            AssetDatabase.Refresh();
            asphalt = Mat("Road_Asphalt", new Color(.18f, .22f, .24f), 0, .11f, "Asphalt");
            stone = Mat("Stone_Pavement", new Color(.56f, .55f, .51f), 0, .16f, "Stone");
            stoneDark = Mat("Stone_Edge", new Color(.33f, .34f, .33f), 0, .12f, "Stone");
            brick = Mat("Wuhan_Warm_Brick", new Color(.50f, .28f, .23f), 0, .22f, "Brick");
            plaster = Mat("Facade_Plasters", new Color(.72f, .68f, .60f), 0, .19f, "Plaster");
            darkMetal = Mat("Metal_Dark", new Color(.14f, .21f, .25f), .66f, .46f, null);
            glass = Mat("Shop_Window_Glass", new Color(.09f, .20f, .24f), .28f, .81f, null);
            trim = Mat("Facade_Warm_Trim", new Color(.57f, .39f, .26f), .2f, .34f, null);
            gold = Mat("Tower_GlazedGold", new Color(.83f, .52f, .13f), .16f, .44f, "Gold");
            roofDark = Mat("Tower_Roof_Underside", new Color(.24f, .13f, .07f), .1f, .25f, null);
            pillarRed = Mat("Tower_Red_Lacquer", new Color(.45f, .13f, .10f), .16f, .34f, null);
            leaves = Mat("Hill_Foliage", new Color(.17f, .33f, .21f), 0, .17f, "Leaves");
            bark = Mat("Tree_Bark", new Color(.31f, .23f, .16f), 0, .16f, null);
            light = Mat("Warm_Light", new Color(.91f, .72f, .40f), .11f, .38f, null);
            roadMark = Mat("Road_White_Mark", new Color(.83f, .81f, .72f), 0, .19f, null);

            // CC0 ambientCG-derived, colour-graded V7 *study* textures are copied
            // unchanged from our separate roof review branch. Reuse their actual
            // albedo/normal/mask channels on the proxy only; never claim this
            // geometry is a faithful or physically surveyed Huanghelou model.
            ApplyRoofPhotoPbr(gold, "glaze");
            ApplyRoofPhotoPbr(roofDark, "timber");
            ApplyRoofPhotoPbr(pillarRed, "lacquer");
        }

        public static bool ApplyRoofPhotoPbr(Material target, string prefix)
        {
            if (!target || string.IsNullOrWhiteSpace(prefix)) return false;
            const string folder = "Assets/EnglishStrike/ArtSource/WuhanRoofPBR/";
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + prefix + "_BaseColor.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + prefix + "_Normal.png");
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + prefix + "_MetallicSmoothness.png");
            if (!albedo || !normal || !mask)
            {
                Debug.LogWarning("ES_WUHAN_PBR: missing imported photo-derived maps for " + prefix +
                    "; using existing procedural material instead.");
                return false;
            }

            if (target.HasProperty("_BaseMap"))
            {
                target.SetTexture("_BaseMap", albedo);
                target.SetTextureScale("_BaseMap", Vector2.one);
                target.SetColor("_BaseColor", Color.white); // source is already artistically graded
            }
            if (target.HasProperty("_MainTex"))
            {
                target.SetTexture("_MainTex", albedo);
                target.SetTextureScale("_MainTex", Vector2.one);
            }
            if (target.HasProperty("_BumpMap"))
            {
                target.SetTexture("_BumpMap", normal);
                target.EnableKeyword("_NORMALMAP");
                if (target.HasProperty("_BumpScale")) target.SetFloat("_BumpScale", .26f);
            }
            if (target.HasProperty("_MetallicGlossMap"))
            {
                target.SetTexture("_MetallicGlossMap", mask);
                // URP Lit uses _METALLICSPECGLOSSMAP; Built-in Standard uses
                // _METALLICGLOSSMAP. An incorrect variant keyword silently
                // loses the source's packed metallic + alpha smoothness map.
                if (target.shader && target.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                    target.EnableKeyword("_METALLICSPECGLOSSMAP");
                else
                    target.EnableKeyword("_METALLICGLOSSMAP");
                if (target.HasProperty("_WorkflowMode")) target.SetFloat("_WorkflowMode", 1f);
                if (target.HasProperty("_Smoothness")) target.SetFloat("_Smoothness", 1f);
                if (target.HasProperty("_SmoothnessTextureChannel"))
                    target.SetFloat("_SmoothnessTextureChannel", 0f);
                if (target.HasProperty("_Metallic")) target.SetFloat("_Metallic", 1f);
            }
            EditorUtility.SetDirty(target);
            return true;
        }

        static Material Mat(string name, Color colour, float metallic, float smoothness, string texture)
        {
            string path = MaterialDirectory + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (!shader) shader = Shader.Find("Standard");
                if (!shader) throw new InvalidOperationException("No URP/Standard shader found.");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
            else if (material.HasProperty("_Color")) material.SetColor("_Color", colour);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (!string.IsNullOrEmpty(texture))
            {
                var map = TileTexture(texture);
                if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", map);
                if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", map);
                if (material.HasProperty("_BaseMap")) material.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
                else if (material.HasProperty("_MainTex")) material.SetTextureScale("_MainTex", new Vector2(3f, 3f));
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D TileTexture(string kind)
        {
            string path = MaterialDirectory + "/" + kind + "_tile.asset";
            var result = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (result) return result;
            const int size = 128;
            result = new Texture2D(size, size, TextureFormat.RGB24, true, false)
            {
                name = kind + "_tile", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                uint h = Hash(x, y, kind.Length);
                float grain = ((h & 255) / 255f - .5f) * .27f;
                float modulation = .92f + grain;
                if (kind == "Asphalt")
                    modulation = .53f + grain * .58f + (((h >> 8) & 31) == 1 ? .17f : 0);
                else if (kind == "Stone")
                    modulation = (x % 32 == 0 || y % 32 == 0) ? .58f : .93f + grain * .4f;
                else if (kind == "Brick")
                {
                    int offset = ((y / 16) % 2) * 20;
                    bool grout = y % 16 < 2 || (x + offset) % 40 < 2;
                    modulation = grout ? .40f : .87f + grain * .55f;
                }
                else if (kind == "Gold")
                    modulation = (x % 8 == 0 ? .53f : .86f + grain * .24f);
                else if (kind == "Leaves")
                    modulation = .74f + grain * .95f;
                pixels[y * size + x] = new Color(modulation, modulation, modulation, 1);
            }
            result.SetPixels(pixels);
            result.Apply(true, false);
            AssetDatabase.CreateAsset(result, path);
            return result;
        }

        static uint Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + salt * 21474819);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var collider = go.GetComponent<Collider>();
            if (collider) UnityEngine.Object.DestroyImmediate(collider);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true; // Eligible for static material batching in a player build.
            return go;
        }

        static GameObject Cylinder(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            var collider = go.GetComponent<Collider>();
            if (collider) UnityEngine.Object.DestroyImmediate(collider);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true; // Eligible for static material batching in a player build.
            return go;
        }

        static Transform Group(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return go.transform;
        }

        static void BuildRoad(Transform root)
        {
            var road = Group("Wuhan_EastRoad_TrainingStreet", root, Vector3.zero);
            // Existing graybox meshes/colliders remain for reversibility;
            // road/sidewalk materials are placed just above the existing floor.
            Cube("Asphalt_Paving", road, new Vector3(0, .026f, 0), new Vector3(27.0f, .05f, 44), asphalt);
            for (int side = -1; side <= 1; side += 2)
            {
                Cube("Sidewalk_" + side, road, new Vector3(side * 14.7f, .058f, 0),
                    new Vector3(4.15f, .08f, 44), stone);
                Cube("Curb_" + side, road, new Vector3(side * 12.64f, .105f, 0),
                    new Vector3(.22f, .2f, 44), stoneDark);
                for (int i = 0; i < 9; i++)
                {
                    float z = -20 + i * 5;
                    Cube("StreetEdgeTile_" + side + "_" + i, road,
                        new Vector3(side * 12.91f, .11f, z), new Vector3(.08f, .014f, 2.1f), stoneDark);
                }
            }
            for (int i = 0; i < 8; i++)
            {
                float z = -20 + i * 5.8f;
                Cube("LaneMark_" + i, road, new Vector3(0, .067f, z),
                    new Vector3(.12f, .008f, 2.5f), roadMark);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = -15 + i * 14;
                Cylinder("RoadDrain_" + i, road, new Vector3(5.6f, .063f, z),
                    new Vector3(.58f, .014f, .58f), darkMetal);
            }
        }

        static void BuildWallFacades(Transform root)
        {
            var block = Group("Wuhan_Facade_StreetLevel", root, Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 8; i++)
            {
                float z = -19.7f + i * 5.35f;
                float x = side * 16.35f;
                var bay = Group("Facade_" + side + "_" + i, block, new Vector3(x, 0, z));
                Material masonry = i % 3 == 0 ? plaster : brick;
                Cube("Wall", bay, new Vector3(0, 2.4f, 0), new Vector3(.22f, 4.78f, 5.25f), masonry);
                // Shop glazing is parallel to the old collision wall, but not collidable.
                Cube("ShopFront", bay, new Vector3(-side * .13f, 1.3f, 0),
                    new Vector3(.045f, 2.0f, 4.3f), glass);
                Cube("ShopHeader", bay, new Vector3(-side * .2f, 2.55f, 0),
                    new Vector3(.16f, .62f, 4.55f), i % 2 == 0 ? darkMetal : trim);
                Cube("Cornice", bay, new Vector3(-side * .18f, 4.54f, 0),
                    new Vector3(.25f, .21f, 5.1f), stoneDark);
                for (int window = -1; window <= 1; window++)
                {
                    float wz = window * 1.4f;
                    Cube("Mullion_" + window, bay, new Vector3(-side * .18f, 1.3f, wz),
                        new Vector3(.08f, 2.0f, .065f), darkMetal);
                    Cube("UpperWindow_" + window, bay, new Vector3(-side * .17f, 3.55f, wz),
                        new Vector3(.055f, .96f, 1.03f), glass);
                    Cube("Sill_" + window, bay, new Vector3(-side * .2f, 3.02f, wz),
                        new Vector3(.24f, .07f, 1.1f), stone);
                }
                // Protruding metal canopy and drainage detail reinforce Wuhan street scale.
                Cube("Awning", bay, new Vector3(-side * .65f, 2.82f, 0),
                    new Vector3(.84f, .10f, 4.5f), i % 2 == 0 ? trim : darkMetal);
                Cube("SignageBand", bay, new Vector3(-side * .27f, 3.05f, 0),
                    new Vector3(.13f, .17f, 4.4f), light);
            }
        }

        static void BuildBackdropCity(Transform root)
        {
            var city = Group("Wuhan_Distant_Urban_Canyon", root, Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 10; i++)
            {
                float z = -23f + i * 7.5f;
                float height = 8f + ((i * 11 + 3) % 8) * 1.75f;
                float x = side * (23f + (i % 3) * 2.8f);
                var building = Group("CityBlock_" + side + "_" + i, city, new Vector3(x, 0, z));
                Cube("Masonry", building, new Vector3(0, height * .5f, 0),
                    new Vector3(7f, height, 6.4f), i % 3 == 0 ? brick : plaster);
                Cube("RoofCoping", building, new Vector3(0, height, 0),
                    new Vector3(7.4f, .37f, 6.7f), stoneDark);
                for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                {
                    float wy = 5f + row * (height - 5) / 3.2f;
                    float wz = -2.05f + col * 2.05f;
                    Cube("Window_" + row + "_" + col, building,
                        new Vector3(-side * 3.535f, wy, wz),
                        new Vector3(.055f, 1.15f, 1.1f), glass);
                    Cube("Lintel_" + row + "_" + col, building,
                        new Vector3(-side * 3.57f, wy + .68f, wz),
                        new Vector3(.095f, .12f, 1.23f), stoneDark);
                }
            }
        }

        static void BuildHillAndTrees(Transform root)
        {
            var landscape = Group("SnakeHill_Landmark_Horizon", root, new Vector3(0, 0, 66));
            for (int i = 0; i < 9; i++)
            {
                float x = -32 + i * 8f;
                var mound = Group("Slope_" + i, landscape, new Vector3(x, 2.1f, 0));
                var geometry = Cube("Hillside", mound, Vector3.zero,
                    new Vector3(11f, 4.5f + (i % 3) * 1.4f, 23f), leaves);
                geometry.transform.localRotation = Quaternion.Euler(0, i * 9, (i % 3 - 1) * 11);
            }
            var greenery = Group("Urban_Trees", root, Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 6; i++)
            {
                float z = -19 + i * 7.7f;
                float x = side * 14.0f;
                var tree = Group("StreetTree_" + side + "_" + i, greenery, new Vector3(x, 0, z));
                Cylinder("Trunk", tree, new Vector3(0, 2.05f, 0),
                    new Vector3(.24f, 2.05f, .24f), bark);
                var canopy = Cube("Canopy", tree, new Vector3(0, 4.25f, 0),
                    new Vector3(2.2f, 2.55f, 2.4f), leaves);
                canopy.transform.localRotation = Quaternion.Euler(12, i * 17, 8);
                Cube("Understory", tree, new Vector3(.62f, 3.6f, .21f),
                    new Vector3(1.15f, 1.6f, 1.5f), leaves);
                // Lamps are non-collidable to keep touch and NavMesh intact.
                if (i % 2 == 0)
                {
                    Cylinder("StreetPole", tree, new Vector3(-side * 1.1f, 3f, .8f),
                        new Vector3(.06f, 3f, .06f), darkMetal);
                    Cube("LampArm", tree, new Vector3(-side * 1.55f, 5.9f, .8f),
                        new Vector3(1.0f, .12f, .12f), darkMetal);
                    Cube("LampHead", tree, new Vector3(-side * 2f, 5.83f, .8f),
                        new Vector3(.34f, .13f, .28f), light);
                }
            }
        }

        static GameObject MovingDetail(string name, Transform root, Vector3 pos,
            Vector3 size, Material material, int layer)
        {
            var go = Cube(name, root, pos, size, material);
            go.isStatic = false;
            go.layer = layer;
            return go;
        }

        static void BuildCombatModelAccents()
        {
            // Non-collidable visual children only. These do not move the old
            // functional models or their hit-boxes, muzzle, answer tags or sockets.
            var robotSignal = Mat("Robot_Visor_Red", new Color(.77f, .12f, .09f), .16f, .55f, null);
            if (robotSignal.HasProperty("_EmissionColor"))
            {
                robotSignal.EnableKeyword("_EMISSION");
                robotSignal.SetColor("_EmissionColor", new Color(.72f, .02f, .008f));
            }
            var robots = UnityEngine.Object.FindObjectsByType<EnglishStrike.EnemyBrain>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var robot in robots)
            {
                if (!robot || !robot.visual) continue;
                var previous = robot.visual.Find("Wuhan_Robot_Armor_Detail");
                if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                var detail = Group("Wuhan_Robot_Armor_Detail", robot.visual, Vector3.zero);
                detail.gameObject.layer = 10;
                if (robot.kind == EnglishStrike.EnemyBrain.Kind.Sentry)
                {
                    MovingDetail("Chest_Ceramic_Plate", detail, new Vector3(0, 1.52f, .26f),
                        new Vector3(.53f, .33f, .13f), darkMetal, 10);
                    MovingDetail("Chest_Signal", detail, new Vector3(0, 1.54f, .335f),
                        new Vector3(.17f, .07f, .024f), robotSignal, 10);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        MovingDetail("Shoulder_Guard_" + side, detail,
                            new Vector3(side * .43f, 1.71f, .065f),
                            new Vector3(.3f, .23f, .4f), stoneDark, 10);
                        MovingDetail("Forearm_Shell_" + side, detail,
                            new Vector3(side * .43f, 1.37f, .12f),
                            new Vector3(.18f, .43f, .14f), darkMetal, 10);
                        MovingDetail("Shin_Guard_" + side, detail,
                            new Vector3(side * .18f, .4f, .12f),
                            new Vector3(.19f, .38f, .095f), darkMetal, 10);
                        MovingDetail("Knee_Glow_" + side, detail,
                            new Vector3(side * .18f, .7f, .135f),
                            new Vector3(.13f, .055f, .025f), robotSignal, 10);
                    }
                    MovingDetail("Face_Visor", detail, new Vector3(0, 2.015f, .19f),
                        new Vector3(.29f, .08f, .06f), robotSignal, 10);
                }
                else
                {
                    MovingDetail("Drone_Armor_Back", detail,
                        new Vector3(0, 2.055f, -.10f),
                        new Vector3(.45f, .1f, .52f), darkMetal, 10);
                    MovingDetail("Drone_Sensor_Eye", detail,
                        new Vector3(0, 1.93f, .41f),
                        new Vector3(.25f, .105f, .055f), robotSignal, 10);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        MovingDetail("Drone_Winglet_" + side, detail,
                            new Vector3(side * .42f, 1.93f, 0),
                            new Vector3(.33f, .085f, .53f), stoneDark, 10);
                    }
                }
            }

            var weapons = UnityEngine.Object.FindObjectsByType<EnglishStrike.Weapon>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var weapon in weapons)
            {
                if (!weapon || !weapon.model) continue;
                var previous = weapon.model.Find("Wuhan_XR24_Visual_Detail");
                if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                var detail = Group("Wuhan_XR24_Visual_Detail", weapon.model, Vector3.zero);
                detail.gameObject.layer = 9;
                MovingDetail("Receiver_SidePlate_R", detail,
                    new Vector3(.066f, .005f, .00f), new Vector3(.022f, .13f, .36f), darkMetal, 9);
                MovingDetail("Receiver_SidePlate_L", detail,
                    new Vector3(-.066f, .005f, .00f), new Vector3(.022f, .13f, .36f), darkMetal, 9);
                MovingDetail("TopRail", detail,
                    new Vector3(0, .105f, .08f), new Vector3(.084f, .025f, .32f), stoneDark, 9);
                MovingDetail("HoloSight_Base", detail,
                    new Vector3(0, .144f, -.04f), new Vector3(.08f, .07f, .09f), darkMetal, 9);
                MovingDetail("HoloSight_Frame_Left", detail,
                    new Vector3(-.047f, .195f, -.03f), new Vector3(.015f, .09f, .018f), darkMetal, 9);
                MovingDetail("HoloSight_Frame_Right", detail,
                    new Vector3(.047f, .195f, -.03f), new Vector3(.015f, .09f, .018f), darkMetal, 9);
                MovingDetail("HoloSight_Reticle", detail,
                    new Vector3(0, .200f, -.028f), new Vector3(.012f, .012f, .006f), gold, 9);
                MovingDetail("Magazine_Accent", detail,
                    new Vector3(0, -.13f, .106f), new Vector3(.055f, .108f, .018f), darkMetal, 9);
                MovingDetail("VentSlots", detail,
                    new Vector3(.063f, -.014f, .27f), new Vector3(.025f, .054f, .13f), trim, 9);
            }
        }

        static void BuildTower(Transform root)
        {
            // Reference proportions: five stacked levels, broad gold glazed upturned
            // roofs, octagonal/square outlook from Snake Hill. NOT a survey-accurate model.
            var tower = Group("Huanghelou_FiveTier_Landmark_Proxy", root, new Vector3(0, 0, 84));
            Cube("Stone_Terrace", tower, new Vector3(0, 1.12f, 0),
                new Vector3(39, 2.24f, 39), stone);
            Cube("Red_Platform", tower, new Vector3(0, 2.45f, 0),
                new Vector3(32, .52f, 32), pillarRed);
            float[] widths = { 29.0f, 26.2f, 23.5f, 21f, 18.2f };
            for (int level = 0; level < widths.Length; level++)
            {
                float width = widths[level];
                float y = 2.65f + level * 8.65f;
                var floor = Group("Tower_Level_" + (level + 1), tower, new Vector3(0, y, 0));
                Cube("Plinth", floor, new Vector3(0, .3f, 0),
                    new Vector3(width + 1.1f, .62f, width + 1.1f), stoneDark);
                Cube("DarkWall", floor, new Vector3(0, 3.4f, 0),
                    new Vector3(width - 2.6f, 5.5f, width - 2.6f), roofDark);
                for (int side = 0; side < 4; side++)
                {
                    float angle = side * 90f;
                    var face = Group("Face_" + side, floor, Vector3.zero);
                    face.localRotation = Quaternion.Euler(0, angle, 0);
                    for (int col = -2; col <= 2; col++)
                    {
                        float x = col * (width - 4.2f) / 5f;
                        Cylinder("Vermilion_Column_" + col, face,
                            new Vector3(x, 3.44f, width * .5f - .75f),
                            new Vector3(.21f, 3.06f, .21f), pillarRed);
                        Cube("Balcony_Baluster_" + col, face,
                            new Vector3(x, 1.21f, width * .5f + .42f),
                            new Vector3(.22f, 1.28f, .22f), pillarRed);
                    }
                    Cube("BalconyHandrail", face,
                        new Vector3(0, 1.86f, width * .5f + .45f),
                        new Vector3(width - 1.15f, .22f, .24f), pillarRed);
                    Cube("MidRail", face,
                        new Vector3(0, 1.08f, width * .5f + .45f),
                        new Vector3(width - 1.15f, .12f, .22f), pillarRed);
                    Cube("DarkWindowStrip", face,
                        new Vector3(0, 3.58f, width * .5f - 1.1f),
                        new Vector3(width - 4.0f, 2.3f, .10f), glass);
                    Cube("Beam", face,
                        new Vector3(0, 5.7f, width * .5f - .75f),
                        new Vector3(width - 1.2f, .36f, .42f), pillarRed);
                }
                CreateCurvedEaves("Gold_Upturned_Eaves", floor,
                    width * .5f - .45f, width * .5f + 2.15f, 6.75f, gold, roofDark);
                Cube("RoofDarkFrieze", floor,
                    new Vector3(0, 6.33f, 0), new Vector3(width + .4f, .32f, width + .4f), roofDark);
            }
            Cylinder("RoofFinial", tower, new Vector3(0, 48.3f, 0),
                new Vector3(.55f, 2.3f, .55f), gold);
            Cube("FinialCap", tower, new Vector3(0, 50.9f, 0), new Vector3(1.8f, .35f, 1.8f), gold);
            // Only a distant landmark: no collider, no AI navigation, no learning tags.
        }

        static void CreateCurvedEaves(string name, Transform parent,
            float inner, float outer, float bottomY, Material roofMat, Material underside)
        {
            const int rings = 3;
            int count = 4 * RoofSegmentsPerSide;
            int frontCount = (rings + 1) * count;
            var vertices = new Vector3[frontCount * 2];
            var uvs = new Vector2[vertices.Length];
            float[] distances = { inner * .42f, inner, outer, outer };
            float[] heights = { bottomY + 2.5f, bottomY + 1.0f, bottomY, bottomY + .4f };
            for (int ring = 0; ring <= rings; ring++)
            for (int k = 0; k < count; k++)
            {
                int side = k / RoofSegmentsPerSide;
                float t = (k % RoofSegmentsPerSide) / (float)RoofSegmentsPerSide;
                float r = distances[ring];
                Vector3 at;
                switch (side)
                {
                    case 0: at = new Vector3(Mathf.Lerp(-r, r, t), 0, -r); break;
                    case 1: at = new Vector3(r, 0, Mathf.Lerp(-r, r, t)); break;
                    case 2: at = new Vector3(Mathf.Lerp(r, -r, t), 0, r); break;
                    default: at = new Vector3(-r, 0, Mathf.Lerp(r, -r, t)); break;
                }
                float corner = Mathf.Pow(Mathf.Abs(t - .5f) * 2f, 6);
                at.y = heights[ring] + (ring == rings ? 1.6f * corner : 0);
                int ix = ring * count + k;
                vertices[ix] = vertices[ix + frontCount] = at;
                uvs[ix] = uvs[ix + frontCount] = new Vector2(k / (float)count * 6, ring * 1.1f);
            }
            // Dedicated backface vertices avoid zero/undefined normals caused by
            // sharing vertices between opposite-facing triangles.
            var top = new int[rings * count * 6];
            var bottom = new int[top.Length];
            int offset = 0;
            for (int ring = 0; ring < rings; ring++)
            for (int k = 0; k < count; k++)
            {
                int next = (k + 1) % count;
                int a = ring * count + k, b = ring * count + next;
                int c = (ring + 1) * count + k, d = (ring + 1) * count + next;
                top[offset] = a; top[offset + 1] = b; top[offset + 2] = c;
                top[offset + 3] = b; top[offset + 4] = d; top[offset + 5] = c;
                bottom[offset] = b + frontCount; bottom[offset + 1] = c + frontCount; bottom[offset + 2] = a + frontCount;
                bottom[offset + 3] = c + frontCount; bottom[offset + 4] = d + frontCount; bottom[offset + 5] = b + frontCount;
                offset += 6;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(top, 0);
            mesh.SetTriangles(bottom, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var meshPath = MaterialDirectory + "/" + name + "_" + (outer * 100).ToString("F0") + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (old)
            {
                EditorUtility.CopySerialized(mesh, old);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = old;
                EditorUtility.SetDirty(mesh);
            }
            else AssetDatabase.CreateAsset(mesh, meshPath);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = new[] { roofMat, underside };
            go.isStatic = true;
        }
    }
}
