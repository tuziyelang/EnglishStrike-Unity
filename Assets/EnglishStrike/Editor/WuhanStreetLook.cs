using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EnglishStrike.Editor
{
    public static partial class WuhanStreetLook
    {
        const string Baseline = "Assets/EnglishStrike/Generated/WindowsWuhanGrade3.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWuhanStreetLook.unity";
        const string Art = "Assets/EnglishStrike/ArtSource/WuhanStreetLook/";
        const string Product = "English Strike First Person Review";

        [MenuItem("English Strike/Windows Local/Prepare Wuhan Street Visual Slice")]
        public static void Prepare()
        {
            var scene = EditorSceneManager.OpenScene(Baseline);
            var street = GameObject.Find("Street Art - 100m").transform;
            var root = new GameObject("武汉街区 · 写实改造").transform;
            BuildStreetscape(street, root);
            BuildImportedProps(root);
            ConfigureLight(UnityEngine.Object.FindFirstObjectByType<FpsMotor>().viewCamera);
            AddDroneModels();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException(Scene);
            AssetDatabase.SaveAssets();
            EditorUtility.UnloadUnusedAssetsImmediate();
            Debug.Log("ES_VISUAL_SCENE: " + Scene);
        }

        public static void BuildBefore() => LocalWindowsWorkflow.BuildWindows(Baseline,
            "Builds/WindowsWuhanVisualBaseline", Product, buildOptions: BuildOptions.None);

        public static void PrepareAndBuild() { Prepare(); Build(); }

        [MenuItem("English Strike/Windows Local/Build Wuhan Street Visual Slice")]
        public static void Build()
        {
            var lighting = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Art + "Wuhan Daylight.asset");
            string original = AssetDatabase.GetAssetPath(GraphicsSettings.defaultRenderPipeline);
            var oldQuality = Enumerable.Range(0, QualitySettings.names.Length)
                .Select(i => AssetDatabase.GetAssetPath(QualitySettings.GetRenderPipelineAssetAt(i))).ToArray();
            int previousLevel = QualitySettings.GetQualityLevel();
            try
            {
                GraphicsSettings.defaultRenderPipeline = lighting;
                for (int i = 0; i < oldQuality.Length; i++) SetQuality(i, lighting);
                LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanVisualSlice", Product,
                    FirstPersonRifleReview.Notices +
                    "Road Damaged Clean and Island Tree 02, Poly Haven, CC0: https://polyhaven.com/a/road_damaged_clean and https://polyhaven.com/a/island_tree_02\n" +
                    "White four-door sedan, Innerscene, CC0: https://www.innerscene.com/tools/library/3d-parts/white-four-door-sedan-1f271353\n" +
                    "Gatling / Mini Gun, Tech Knight, CC0: https://opengameart.org/content/gatlingmini-gun\n" +
                    "Kloppenheim 05 (Pure Sky), Poly Haven, CC0: https://polyhaven.com/a/kloppenheim_05_puresky\n" +
                    "Existing urban facade, street lamp, shrubs and paving, Poly Haven: https://polyhaven.com/\n",
                    BuildOptions.None);
            }
            finally
            {
                for (int i = 0; i < oldQuality.Length; i++)
                    SetQuality(i, string.IsNullOrEmpty(oldQuality[i]) ? null : AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(oldQuality[i]));
                QualitySettings.SetQualityLevel(previousLevel, false);
                GraphicsSettings.defaultRenderPipeline = string.IsNullOrEmpty(original) ? null : AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(original);
                AssetDatabase.SaveAssets();
            }
        }

        static void SetQuality(int level, RenderPipelineAsset asset)
        {
            QualitySettings.SetQualityLevel(level, false);
            QualitySettings.renderPipeline = asset;
        }

        static void ConfigureLight(Camera camera)
        {
            var original = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            var lighting = SaveAsset(UnityEngine.Object.Instantiate(original), Art + "Wuhan Daylight.asset");
            var list = new SerializedObject(original).FindProperty("m_RendererDataList");
            var oldRenderer = (UniversalRendererData)list.GetArrayElementAtIndex(0).objectReferenceValue;
            var mobile = SaveAsset(UnityEngine.Object.Instantiate(oldRenderer), Art + "Wuhan Mobile Renderer.asset");
            var desktop = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Art + "Wuhan Desktop Renderer.asset");
            if (!desktop)
            {
                desktop = UnityEngine.Object.Instantiate(oldRenderer);
                AssetDatabase.CreateAsset(desktop, Art + "Wuhan Desktop Renderer.asset");
                var ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ao.name = "Contact occlusion";
                AssetDatabase.AddObjectToAsset(ao, desktop);
                var config = new SerializedObject(ao);
                var settings = config.FindProperty("m_Settings");
                settings.FindPropertyRelative("Downsample").boolValue = true;
                settings.FindPropertyRelative("Intensity").floatValue = 1.35f;
                settings.FindPropertyRelative("Radius").floatValue = .26f;
                settings.FindPropertyRelative("Falloff").floatValue = 48f;
                settings.FindPropertyRelative("DirectLightingStrength").floatValue = .16f;
                config.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ao, out string _, out long id);
                var serial = new SerializedObject(desktop);
                var features = serial.FindProperty("m_RendererFeatures");
                var ids = serial.FindProperty("m_RendererFeatureMap");
                int index = features.arraySize++;
                ids.arraySize = features.arraySize;
                features.GetArrayElementAtIndex(index).objectReferenceValue = ao;
                ids.GetArrayElementAtIndex(index).longValue = id;
                serial.ApplyModifiedPropertiesWithoutUndo();
            }
            var pipe = new SerializedObject(lighting);
            var renderers = pipe.FindProperty("m_RendererDataList");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = mobile;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = desktop;
            pipe.FindProperty("m_SoftShadowsSupported").boolValue = true;
            pipe.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            pipe.ApplyModifiedPropertiesWithoutUndo();
            lighting.supportsHDR = true;
            lighting.shadowCascadeCount = 4;
            lighting.mainLightShadowmapResolution = 2048;
            EditorUtility.SetDirty(lighting);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.43f, .47f, .55f);
            RenderSettings.ambientEquatorColor = new Color(.33f, .35f, .37f);
            RenderSettings.ambientGroundColor = new Color(.19f, .18f, .16f);
            RenderSettings.reflectionIntensity = .64f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .0060f;
            RenderSettings.fogColor = new Color(.59f, .66f, .71f);
            if (RenderSettings.sun)
            {
                var sun = RenderSettings.sun;
                sun.transform.rotation = Quaternion.Euler(30, -53, 0);
                sun.intensity = 1.48f;
                sun.color = new Color(1, .94f, .83f);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .87f;
                sun.shadowBias = .055f;
                sun.shadowNormalBias = .22f;
            }
            var fill = new GameObject("Open sky bounce").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.rotation = Quaternion.Euler(49, 126, 0);
            fill.color = new Color(.78f, .86f, 1f);
            fill.intensity = .33f;
            fill.shadows = LightShadows.None;
            var sky = Material("Late afternoon sky", RenderSettings.skybox);
            sky.SetFloat("_Exposure", .86f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            camera.allowHDR = true;
            camera.fieldOfView = 63;
            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Art + "Afternoon grading.asset");
            if (!volumeProfile)
            {
                volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(volumeProfile, Art + "Afternoon grading.asset");
                var tone = volumeProfile.Add<Tonemapping>(true);
                tone.mode.value = TonemappingMode.ACES;
                AssetDatabase.AddObjectToAsset(tone, volumeProfile);
                var color = volumeProfile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(color, volumeProfile);
            }
            if (volumeProfile.TryGet<ColorAdjustments>(out var grading))
            {
                grading.contrast.value = 3;
                grading.saturation.value = -9;
                grading.postExposure.value = .14f;
                EditorUtility.SetDirty(grading);
            }
            var volume = new GameObject("Afternoon grading").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 5;
            volume.sharedProfile = volumeProfile;
            var probe = new GameObject("Street reflection").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0, 4.2f, 11);
            probe.size = new Vector3(41, 27, 103);
            probe.boxProjection = true;
            probe.resolution = 128;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.intensity = .63f;
            probe.cullingMask = 1 << 0;
            probe.enabled = false;
            var profile = camera.gameObject.AddComponent<StreetLightingProfile>();
            profile.pipeline = lighting;
            profile.view = camera;
            profile.streetReflection = probe;
        }

        static Material Material(string name, Material source = null)
        {
            var path = Art + name + ".mat";
            var result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (result) return result;
            result = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            result.enableInstancing = true;
            AssetDatabase.CreateAsset(result, path);
            return result;
        }

        static Texture2D Texture(string name, bool normal = false, bool linear = false)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var path = Art + name;
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                var kind = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != kind || importer.sRGBTexture == linear || importer.maxTextureSize > 2048 || importer.anisoLevel != 8)
                {
                    importer.textureType = kind;
                    importer.sRGBTexture = !linear;
                    importer.maxTextureSize = 2048;
                    importer.anisoLevel = 8;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static T SaveAsset<T>(T asset, string path) where T : UnityEngine.Object
        {
            var previous = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!previous) { AssetDatabase.CreateAsset(asset, path); return asset; }
            EditorUtility.CopySerialized(asset, previous);
            EditorUtility.SetDirty(previous);
            UnityEngine.Object.DestroyImmediate(asset);
            return previous;
        }
    }
}
