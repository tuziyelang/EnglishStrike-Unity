using System;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EnglishStrike.Editor
{
    public static class ProjectBuilder
    {
        public const string ScenePath = "Assets/EnglishStrike/Generated/CombatLab.unity";
        const string Generated = "Assets/EnglishStrike/Generated";
        static Material metal, dark, cyan, red, tracer, spark;
        static Material gunmetal, amber, eyeRed, hullBlue;
        [MenuItem("English Strike/1. Generate Milestone A Scene")]
        public static void Generate() => GenerateScene(NewSceneMode.Single);

        // Preserve Test Runner's existing bootstrap scene, even if scene generation throws
        // before SaveScene assigns a path to the newly opened additive scene.
        public static void GenerateForTests()
        {
            var manager = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var originalScenes = new System.Collections.Generic.HashSet<UnityEngine.SceneManagement.Scene>();
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                originalScenes.Add(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i));
            try
            {
                GenerateScene(NewSceneMode.Additive);
            }
            finally
            {
                if (manager.IsValid() && manager.isLoaded)
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(manager);

                // A failed GenerateScene can leave an *unsaved* additive scene with no
                // ScenePath; closing by path would miss it and lose the runner controller.
                for (int i = UnityEngine.SceneManagement.SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                    if (!originalScenes.Contains(scene) && scene.IsValid() && scene.isLoaded)
                        EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        static void GenerateScene(NewSceneMode mode)
        {
            Directory.SetCurrentDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..")));
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
            SetupLayers();
            ConfigurePlayer();
            ConfigurePipeline();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            metal = Material("Metal", new Color(.25f, .3f, .34f), .75f, .38f);
            dark = Material("DarkMetal", new Color(.08f, .12f, .16f), .7f, .25f);
            cyan = Material("CyanSignal", new Color(.08f, .68f, .8f), .6f, .45f, new Color(0, 1, 1));
            red = Material("EnemySignal", new Color(.5f, .09f, .04f), .5f, .35f, new Color(1, .15f, .03f));
            gunmetal = Material("Gunmetal", new Color(.16f, .18f, .22f), .85f, .5f);
            amber = Material("WarningAmber", new Color(.85f, .55f, .08f), .3f, .4f, new Color(.9f, .5f, .05f));
            eyeRed = Material("EyeRed", new Color(.3f, .02f, .01f), .4f, .3f, new Color(1, .08f, .02f));
            hullBlue = Material("HullBlue", new Color(.1f, .22f, .38f), .7f, .45f);
            tracer = Unlit("Tracer", Color.white);
            spark = Unlit("Spark", new Color(1, .55f, .1f));
            var environment = new GameObject("GRAYBOX_A_NotFinalArt");
            Box("Floor", environment.transform, new Vector3(0, -.25f, 0), new Vector3(34, .5f, 46), metal);
            Box("WestWall", environment.transform, new Vector3(-17, 2.5f, 0), new Vector3(.5f, 5, 46), dark);
            Box("EastWall", environment.transform, new Vector3(17, 2.5f, 0), new Vector3(.5f, 5, 46), dark);
            Box("SouthWall", environment.transform, new Vector3(0, 2.5f, -23), new Vector3(34, 5, .5f), dark);
            Box("NorthWall", environment.transform, new Vector3(0, 2.5f, 23), new Vector3(34, 5, .5f), dark);
            Box("DoorWall_Left", environment.transform, new Vector3(-10, 2.5f, 0), new Vector3(14, 5, .7f), metal);
            Box("DoorWall_Right", environment.transform, new Vector3(10, 2.5f, 0), new Vector3(14, 5, .7f), metal);
            Box("DoorLintel", environment.transform, new Vector3(0, 4.6f, 0), new Vector3(6, .8f, .7f), metal);
            for (int i = 0; i < 8; i++)
            {
                float z = -19 + i * 5.5f;
                Box("FrameWest_" + i, environment.transform, new Vector3(-16.4f, 2, z), new Vector3(.7f, 4, .5f), metal);
                Box("FrameEast_" + i, environment.transform, new Vector3(16.4f, 2, z), new Vector3(.7f, 4, .5f), metal);
                Box("CeilingBeam_" + i, environment.transform, new Vector3(0, 4.9f, z), new Vector3(34, .35f, .5f), dark);
                Box("FloorGuide_" + i, environment.transform, new Vector3(-2.7f, .015f, z), new Vector3(.08f, .02f, 3), cyan, false);
            }
            foreach (Vector3 cover in new[] { new Vector3(-7, .75f, -10), new Vector3(7, .75f, -8), new Vector3(-7, .75f, 8), new Vector3(7, .75f, 10), new Vector3(0, .65f, 15) })
            {
                Box("Cover", environment.transform, cover, new Vector3(3, cover.y * 2, 2), metal);
                Box("CoverBand", environment.transform, cover + Vector3.up * cover.y, new Vector3(3.05f, .04f, 2.05f), cyan, false);
            }
            // Supply crates and barrels for visual richness.
            var crateSpots = new[] { new Vector3(-13, 0, -18), new Vector3(-12, 0, -17), new Vector3(13, 0, -14), new Vector3(12.2f, 0, 12), new Vector3(-13, 0, 14) };
            for (int i = 0; i < crateSpots.Length; i++)
            {
                float s = i % 2 == 0 ? 1.2f : .8f;
                Box("Crate" + i, environment.transform, crateSpots[i] + Vector3.up * s * .5f, new Vector3(s, s, s), gunmetal);
                Box("CrateStripe" + i, environment.transform, crateSpots[i] + Vector3.up * s * .5f, new Vector3(s * 1.02f, s * .12f, s * 1.02f), amber, false);
            }
            foreach (Vector3 bp in new[] { new Vector3(14.5f, 0, -18), new Vector3(15.2f, 0, -17.2f), new Vector3(-14.5f, 0, 18) })
            {
                Box("Barrel" + bp.x, environment.transform, bp + Vector3.up * .55f, new Vector3(.7f, 1.1f, .7f), hullBlue);
                Box("BarrelBand" + bp.x, environment.transform, bp + Vector3.up * .55f, new Vector3(.72f, .08f, .72f), metal, false);
            }
            // Wall light strips.
            for (int i = 0; i < 6; i++)
            {
                float z = -15 + i * 6;
                Box("WallLightW" + i, environment.transform, new Vector3(-16.7f, 3.2f, z), new Vector3(.06f, .08f, 1.6f), cyan, false);
                Box("WallLightE" + i, environment.transform, new Vector3(16.7f, 3.2f, z), new Vector3(.06f, .08f, 1.6f), cyan, false);
            }
            Lighting();
            var fx = new GameObject("CombatEffects").AddComponent<CombatFx>(); fx.lineMaterial = tracer; fx.particleMaterial = spark;
            var input = new GameObject("InputRouter").AddComponent<InputRouter>();
            var playerRoot = new GameObject("Player"); playerRoot.layer = 8; playerRoot.tag = "Player";
            playerRoot.transform.position = new Vector3(0, .1f, -16);
            var controller = playerRoot.AddComponent<CharacterController>(); controller.height = 1.8f;
            controller.center = Vector3.up * .9f; controller.radius = .32f; controller.stepOffset = .3f; controller.skinWidth = .04f;
            playerRoot.AddComponent<Health>();
            var motor = playerRoot.AddComponent<FpsMotor>(); motor.input = input;
            var pivot = new GameObject("CameraPivot").transform; pivot.SetParent(playerRoot.transform, false); pivot.localPosition = Vector3.up * 1.64f;
            var camera = pivot.gameObject.AddComponent<Camera>(); camera.tag = "MainCamera";
            camera.nearClipPlane = .04f; camera.farClipPlane = 120; camera.fieldOfView = 72;
            camera.allowHDR = false; camera.backgroundColor = new Color(.025f, .04f, .065f);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            pivot.gameObject.AddComponent<AudioListener>(); motor.cameraPivot = pivot; motor.viewCamera = camera;
            motor.steps = playerRoot.AddComponent<AudioSource>(); motor.steps.playOnAwake = false;
            motor.footstep = Clip("step");
            var weaponRoot = new GameObject("XR24_Prototype"); weaponRoot.transform.SetParent(pivot, false);
            var weapon = weaponRoot.AddComponent<Weapon>(); weapon.input = input; weapon.motor = motor;
            var model = new GameObject("XR24_ViewModel").transform; model.SetParent(weaponRoot.transform, false);
            model.localPosition = new Vector3(.22f, -.24f, .55f);
            Box("Receiver", model, Vector3.zero, new Vector3(.11f, .14f, .42f), gunmetal, false, 9);
            Box("ReceiverTop", model, new Vector3(0, .085f, .02f), new Vector3(.09f, .03f, .3f), dark, false, 9);
            Box("Barrel", model, new Vector3(0, .02f, .32f), new Vector3(.06f, .06f, .3f), dark, false, 9);
            Box("MuzzleBrake", model, new Vector3(0, .02f, .48f), new Vector3(.075f, .075f, .08f), gunmetal, false, 9);
            Box("Handguard", model, new Vector3(0, -.01f, .18f), new Vector3(.1f, .1f, .22f), hullBlue, false, 9);
            Box("Grip", model, new Vector3(0, -.12f, -.08f), new Vector3(.07f, .16f, .09f), dark, false, 9);
            Box("GripBase", model, new Vector3(0, -.2f, -.09f), new Vector3(.075f, .03f, .1f), gunmetal, false, 9);
            Box("Stock", model, new Vector3(0, -.02f, -.26f), new Vector3(.09f, .11f, .16f), dark, false, 9);
            Box("StockPad", model, new Vector3(0, -.02f, -.35f), new Vector3(.1f, .13f, .03f), gunmetal, false, 9);
            Box("Magazine", model, new Vector3(0, -.13f, .04f), new Vector3(.07f, .14f, .11f), gunmetal, false, 9);
            Box("EnergyCell", model, new Vector3(-.06f, .03f, .02f), new Vector3(.012f, .05f, .24f), cyan, false, 9);
            Box("EnergyCellR", model, new Vector3(.06f, .03f, .02f), new Vector3(.012f, .05f, .24f), cyan, false, 9);
            Box("FrontSight", model, new Vector3(0, .115f, .3f), new Vector3(.015f, .04f, .015f), amber, false, 9);
            Box("RearSight", model, new Vector3(0, .115f, -.08f), new Vector3(.05f, .035f, .02f), dark, false, 9);
            Box("SightDot", model, new Vector3(0, .115f, -.07f), new Vector3(.012f, .012f, .005f), amber, false, 9);
            Box("SideRail", model, new Vector3(.065f, .05f, .1f), new Vector3(.015f, .015f, .2f), dark, false, 9);
            var muzzle = new GameObject("Muzzle").transform; muzzle.SetParent(model, false); muzzle.localPosition = new Vector3(0, .015f, .46f);
            weapon.model = model; weapon.muzzle = muzzle;
            weapon.sound = weaponRoot.AddComponent<AudioSource>(); weapon.sound.playOnAwake = false;
            weapon.shotClip = Clip("shot"); weapon.reloadClip = Clip("reload"); weapon.dryClip = Clip("dry");
            weapon.muzzleFlash = MuzzleFlash(muzzle);
            var nav = environment.AddComponent<NavMeshSurface>(); nav.collectObjects = CollectObjects.All;
            nav.layerMask = 1 << 0; nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            nav.BuildNavMesh();
            if (nav.navMeshData == null) throw new BuildFailedException("NavMesh bake produced no data");
            string navPath = Generated + "/CombatLabNavMesh.asset";
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath)) AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(nav.navMeshData, navPath);
            SpawnEnemy("sentry-01", EnemyBrain.Kind.Sentry, new Vector3(-9, 0, -5), new Vector3(-9, 0, -15));
            SpawnEnemy("drone-01", EnemyBrain.Kind.Drone, new Vector3(9, 0, -6), new Vector3(9, 0, -15));
            SpawnEnemy("sentry-02", EnemyBrain.Kind.Sentry, new Vector3(-8, 0, 5), new Vector3(-11, 0, 15));
            SpawnEnemy("drone-02", EnemyBrain.Kind.Drone, new Vector3(8, 0, 5), new Vector3(11, 0, 16));
            SpawnEnemy("sentry-03", EnemyBrain.Kind.Sentry, new Vector3(-4, 0, 18), new Vector3(-11, 0, 20));
            SpawnEnemy("drone-03", EnemyBrain.Kind.Drone, new Vector3(4, 0, 19), new Vector3(11, 0, 20));
            var extract = new GameObject("ExtractionBeacon").transform; extract.position = new Vector3(0, 0, 20.5f);
            Box("Beacon", extract, new Vector3(0, .1f, 0), new Vector3(2, .2f, 2), cyan, false);
            var session = new GameObject("GameSession").AddComponent<GameSession>();
            var hud = new GameObject("HUD", typeof(RectTransform)).AddComponent<GameHud>(); hud.session = session;
            session.player = motor; session.weapon = weapon; session.input = input; session.hud = hud; session.extraction = extract;
            // Real Wuhan-inspired 3D landmark/street look-dev is generated for the
            // normal scene and cloud export; Test Runner's additive scene remains
            // the stable original combat fixture until we validate visual performance.
            if (mode == NewSceneMode.Single)
                WuhanStreetVisualPass.BuildVisuals(camera);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("ENGLISH_STRIKE_GENERATED " + ScenePath + " / 6 enemies / NavMesh baked");
        }
        static void SpawnEnemy(string id, EnemyBrain.Kind kind, Vector3 start, Vector3 alternate)
        {
            if (!NavMesh.SamplePosition(start, out var spawn, 2, NavMesh.AllAreas)) throw new BuildFailedException("No NavMesh for " + id);
            var root = new GameObject(id); root.layer = 10; root.transform.position = spawn.position;
            var agent = root.AddComponent<NavMeshAgent>(); agent.speed = kind == EnemyBrain.Kind.Drone ? 4 : 3.2f;
            agent.angularSpeed = 240; agent.acceleration = 15; agent.radius = .45f; agent.height = 1.8f;
            var health = root.AddComponent<Health>(); health.maximum = kind == EnemyBrain.Kind.Drone ? 66 : 110;
            var visual = new GameObject("RobotVisual").transform; visual.SetParent(root.transform, false);
            float muzzleHeight;
            if (kind == EnemyBrain.Kind.Drone) { BuildDroneVisual(visual); muzzleHeight = 1.9f; }
            else { BuildSentryVisual(visual); muzzleHeight = 1.45f; }
            var muzzle = new GameObject("EnemyMuzzle").transform; muzzle.SetParent(root.transform, false); muzzle.localPosition = new Vector3(0, muzzleHeight, .42f);
            var brain = root.AddComponent<EnemyBrain>(); brain.stableId = id; brain.kind = kind; brain.visual = visual; brain.muzzle = muzzle;
            brain.patrol = new[] { start, alternate }; brain.sound = root.AddComponent<AudioSource>();
            brain.sound.playOnAwake = false; brain.sound.spatialBlend = 1; brain.sound.maxDistance = 35;
            brain.shotClip = Clip("shot");
        }
        static void BuildSentryVisual(Transform visual)
        {
            // Humanoid combat robot, ~1.9m tall. Faces +Z.
            Box("FootL", visual, new Vector3(-.18f, .06f, .02f), new Vector3(.22f, .12f, .34f), gunmetal, true, 10);
            Box("FootR", visual, new Vector3(.18f, .06f, .02f), new Vector3(.22f, .12f, .34f), gunmetal, true, 10);
            Box("ShinL", visual, new Vector3(-.18f, .38f, 0), new Vector3(.16f, .55f, .19f), dark, true, 10);
            Box("ShinR", visual, new Vector3(.18f, .38f, 0), new Vector3(.16f, .55f, .19f), dark, true, 10);
            Box("KneeL", visual, new Vector3(-.18f, .68f, .06f), new Vector3(.18f, .12f, .12f), gunmetal, true, 10);
            Box("KneeR", visual, new Vector3(.18f, .68f, .06f), new Vector3(.18f, .12f, .12f), gunmetal, true, 10);
            Box("ThighL", visual, new Vector3(-.18f, .95f, 0), new Vector3(.2f, .45f, .23f), gunmetal, true, 10);
            Box("ThighR", visual, new Vector3(.18f, .95f, 0), new Vector3(.2f, .45f, .23f), gunmetal, true, 10);
            Box("Pelvis", visual, new Vector3(0, 1.2f, 0), new Vector3(.5f, .22f, .32f), dark, true, 10);
            Box("Torso", visual, new Vector3(0, 1.5f, 0), new Vector3(.62f, .5f, .42f), gunmetal, true, 10);
            Box("ChestCore", visual, new Vector3(0, 1.52f, .22f), new Vector3(.2f, .2f, .04f), eyeRed, false, 10);
            Box("Backpack", visual, new Vector3(0, 1.55f, -.28f), new Vector3(.4f, .4f, .18f), dark, true, 10);
            Box("ShoulderL", visual, new Vector3(-.4f, 1.68f, 0), new Vector3(.2f, .18f, .3f), hullBlue, true, 10);
            Box("ShoulderR", visual, new Vector3(.4f, 1.68f, 0), new Vector3(.2f, .18f, .3f), hullBlue, true, 10);
            Box("ArmL", visual, new Vector3(-.4f, 1.35f, 0), new Vector3(.14f, .5f, .16f), dark, true, 10);
            Box("ArmR", visual, new Vector3(.4f, 1.35f, 0), new Vector3(.14f, .5f, .16f), dark, true, 10);
            Box("FistL", visual, new Vector3(-.4f, 1.05f, 0), new Vector3(.16f, .14f, .18f), gunmetal, true, 10);
            Box("FistR", visual, new Vector3(.4f, 1.05f, 0), new Vector3(.16f, .14f, .18f), gunmetal, true, 10);
            Box("Neck", visual, new Vector3(0, 1.82f, 0), new Vector3(.12f, .1f, .12f), dark, true, 10);
            Box("Head", visual, new Vector3(0, 1.98f, 0), new Vector3(.3f, .24f, .3f), gunmetal, true, 10);
            Box("EyeStrip", visual, new Vector3(0, 2.0f, .16f), new Vector3(.24f, .06f, .03f), eyeRed, false, 10);
            Box("Antenna", visual, new Vector3(.1f, 2.2f, 0), new Vector3(.02f, .18f, .02f), dark, false, 10);
            Box("AntennaTip", visual, new Vector3(.1f, 2.3f, 0), new Vector3(.04f, .04f, .04f), amber, false, 10);
        }
        static void BuildDroneVisual(Transform visual)
        {
            // Quadcopter scout drone, hovers at ~1.9m. Faces +Z.
            Box("CoreBody", visual, new Vector3(0, 1.9f, 0), new Vector3(.55f, .3f, .7f), gunmetal, true, 10);
            Box("Canopy", visual, new Vector3(0, 2.02f, .1f), new Vector3(.3f, .14f, .35f), hullBlue, true, 10);
            Box("Eye", visual, new Vector3(0, 1.92f, .36f), new Vector3(.2f, .1f, .05f), eyeRed, false, 10);
            Box("BellyLight", visual, new Vector3(0, 1.74f, 0), new Vector3(.3f, .03f, .4f), amber, false, 10);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                {
                    var ax = sx * .45f; var az = sz * .45f;
                    var arm = Box("Arm_" + sx + "_" + sz, visual, new Vector3(ax * .7f, 1.95f, az * .7f), new Vector3(.5f, .06f, .08f), dark, false, 10);
                    arm.transform.rotation = Quaternion.Euler(0, -sx * sz * 45, 0);
                    Box("Motor_" + sx + "_" + sz, visual, new Vector3(ax, 2.0f, az), new Vector3(.12f, .1f, .12f), dark, false, 10);
                    Box("Rotor_" + sx + "_" + sz, visual, new Vector3(ax, 2.08f, az), new Vector3(.55f, .015f, .09f), metal, false, 10);
                }
            Box("TailFin", visual, new Vector3(0, 2.05f, -.42f), new Vector3(.04f, .22f, .18f), dark, false, 10);
        }
        static void SetupLayers()
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers"); layers.GetArrayElementAtIndex(8).stringValue = "Player";
            layers.GetArrayElementAtIndex(9).stringValue = "ViewModel"; layers.GetArrayElementAtIndex(10).stringValue = "Enemy";
            tags.ApplyModifiedProperties();
        }
        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "EnglishStrike"; PlayerSettings.productName = "English Strike";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.englishstrike.training");
            PlayerSettings.bundleVersion = "0.1.0";
            string version = Environment.GetEnvironmentVariable("ES_VERSION_CODE");
            PlayerSettings.Android.bundleVersionCode = int.TryParse(version, out int code) && code > 0 ? code : 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        }
        static void ConfigurePipeline()
        {
            string path = Generated + "/MobileURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!pipeline)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, Generated + "/MobileRenderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, path);
            }
            pipeline.supportsHDR = false; pipeline.msaaSampleCount = 2; pipeline.renderScale = .85f;
            pipeline.shadowDistance = 22; pipeline.mainLightShadowmapResolution = 1024;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipeline;
            }
            EditorUtility.SetDirty(pipeline);
        }
        static Material Material(string name, Color color, float metallic, float smoothness, Color emission = default)
        {
            string path = Generated + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", color); material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", emission); }
            EditorUtility.SetDirty(material); return material;
        }
        static Material Unlit(string name, Color color)
        {
            string path = Generated + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", color); EditorUtility.SetDirty(material); return material;
        }
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material, bool collision = true, int layer = 0)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name; box.layer = layer;
            box.transform.SetParent(parent, false); box.transform.localPosition = position; box.transform.localScale = scale;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
            if (layer == 0 && collision) GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return box;
        }
        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EnglishStrike/Audio/" + name + ".wav");
        static ParticleSystem MuzzleFlash(Transform muzzle)
        {
            var go = new GameObject("MuzzleSpark_TEMP"); go.layer = 9; go.transform.SetParent(muzzle, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = .08f;
            main.startLifetime = .055f; main.startSpeed = 1.5f; main.startSize = .045f; main.startColor = new Color(.3f, .8f, 1); main.maxParticles = 12;
            var emission = ps.emission; emission.rateOverTime = 0; emission.SetBursts(new[] { new ParticleSystem.Burst(0, 5) });
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = spark; return ps;
        }
        static void Lighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.3f, .34f, .42f);
            var sun = new GameObject("KeyLight").AddComponent<Light>(); sun.type = LightType.Directional;
            sun.intensity = 1; sun.color = new Color(.75f, .86f, 1); sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(60, -25, 0);
            foreach (float z in new[] { -14f, -4f, 6f, 17f })
            {
                var light = new GameObject("CeilingLight").AddComponent<Light>(); light.type = LightType.Point;
                light.transform.position = new Vector3(0, 4, z); light.range = 17; light.intensity = 5;
                light.color = new Color(.35f, .65f, 1); light.shadows = LightShadows.None;
            }
        }
        [MenuItem("English Strike/2. Build Android APK (A Development)")]
        public static void BuildAndroid()
        {
            Directory.SetCurrentDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..")));
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Android Build Support missing. Install SDK/NDK/OpenJDK using Unity Hub.");
            if (!File.Exists(ScenePath)) Generate();
            else { ConfigurePlayer(); ConfigurePipeline(); }
            string output = Environment.GetEnvironmentVariable("ES_APK_PATH");
            if (string.IsNullOrWhiteSpace(output)) output = "Builds/EnglishStrike-A.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            // Development build uses the local debug signing identity; production key is deliberately not included.
            PlayerSettings.Android.useCustomKeystore = false;
            Directory.CreateDirectory("Logs");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            { scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.Android, options = BuildOptions.Development });
            File.WriteAllText("Logs/last-build-summary.json", JsonUtility.ToJson(new BuildSummaryDto
            { result = report.summary.result.ToString(), bytes = report.summary.totalSize.ToString(), seconds = report.summary.totalTime.TotalSeconds.ToString("F1"), errors = report.summary.totalErrors, output = Path.GetFullPath(output) }, true));
            if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Android build failed. Inspect Logs/build-android.log");
            Debug.Log("ENGLISH_STRIKE_APK " + Path.GetFullPath(output));
        }
        [Serializable] sealed class BuildSummaryDto { public string result, bytes, seconds, output; public int errors; }
    }
}
