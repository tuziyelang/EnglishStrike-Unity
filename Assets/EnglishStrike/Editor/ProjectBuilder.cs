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
        [MenuItem("English Strike/1. Generate Milestone A Scene")]
        public static void Generate() => GenerateScene(NewSceneMode.Single);

        // Preserve the Test Runner bootstrap scene and its controller.
        public static void GenerateForTests()
        {
            var previous = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.Scene generated = default;
            try
            {
                GenerateScene(NewSceneMode.Additive);
                generated = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded)
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(previous);
                if (generated.IsValid() && generated.isLoaded && generated.path == ScenePath)
                    EditorSceneManager.CloseScene(generated, true);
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
            var model = new GameObject("ViewModel_TEMP").transform; model.SetParent(weaponRoot.transform, false);
            model.localPosition = new Vector3(.22f, -.24f, .55f);
            Box("Receiver_TEMP", model, Vector3.zero, new Vector3(.12f, .13f, .4f), dark, false, 9);
            Box("Barrel_TEMP", model, new Vector3(0, .015f, .3f), new Vector3(.07f, .07f, .28f), metal, false, 9);
            Box("Cell_TEMP", model, new Vector3(0, -.105f, -.045f), new Vector3(.075f, .16f, .12f), metal, false, 9);
            Box("EnergyStrip_TEMP", model, new Vector3(.065f, .025f, .04f), new Vector3(.01f, .025f, .27f), cyan, false, 9);
            Box("RearSight_TEMP", model, new Vector3(0, .085f, -.1f), new Vector3(.04f, .035f, .03f), cyan, false, 9);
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
            var visual = new GameObject("TEMP_RobotVisual").transform; visual.SetParent(root.transform, false);
            float bodyHeight = kind == EnemyBrain.Kind.Drone ? 1.9f : 1.1f;
            Box("Body_TEMP", visual, new Vector3(0, bodyHeight, 0), kind == EnemyBrain.Kind.Drone ? new Vector3(1, .35f, .65f) : new Vector3(.6f, .85f, .4f), dark, true, 10);
            Box("Sensor_TEMP", visual, new Vector3(0, bodyHeight + .15f, .35f), new Vector3(.36f, .09f, .08f), red, true, 10);
            if (kind == EnemyBrain.Kind.Sentry)
            {
                Box("LegL_TEMP", visual, new Vector3(-.2f, .35f, 0), new Vector3(.2f, .7f, .23f), metal, true, 10);
                Box("LegR_TEMP", visual, new Vector3(.2f, .35f, 0), new Vector3(.2f, .7f, .23f), metal, true, 10);
            }
            var muzzle = new GameObject("EnemyMuzzle").transform; muzzle.SetParent(root.transform, false); muzzle.localPosition = new Vector3(0, bodyHeight, .42f);
            var brain = root.AddComponent<EnemyBrain>(); brain.stableId = id; brain.kind = kind; brain.visual = visual; brain.muzzle = muzzle;
            brain.patrol = new[] { start, alternate }; brain.sound = root.AddComponent<AudioSource>();
            brain.sound.playOnAwake = false; brain.sound.spatialBlend = 1; brain.sound.maxDistance = 35;
            brain.shotClip = Clip("shot");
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
