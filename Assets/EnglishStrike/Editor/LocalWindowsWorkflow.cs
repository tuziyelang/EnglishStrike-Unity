using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EnglishStrike.Editor
{
    public static class LocalWindowsWorkflow
    {
        public const string ReviewScene = "Assets/EnglishStrike/Generated/WindowsVisualReview.unity";

        [MenuItem("English Strike/Windows Local/Preview Textured Maul Candidate")]
        public static void PrepareMaul()
        {
            EditorSceneManager.OpenScene(ReviewScene);
            MaulPbrArtImporter.Install();
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (enemy.kind == EnemyBrain.Kind.Sentry && !MaulPbrVisualPreview.Preview(enemy))
                    throw new InvalidOperationException("Maul preview failed");
            // The existing director selects the first three stable IDs. Keep its
            // gameplay intact, while making this separate review scene show both kinds.
            var enemies = new List<EnemyBrain>(UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None));
            enemies.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var sentries = enemies.FindAll(e => e.kind == EnemyBrain.Kind.Sentry);
            var drones = enemies.FindAll(e => e.kind == EnemyBrain.Kind.Drone);
            var order = new List<EnemyBrain>();
            if (sentries.Count > 0) order.Add(sentries[0]);
            if (drones.Count > 0) order.Add(drones[0]);
            if (sentries.Count > 1) order.Add(sentries[1]);
            foreach (var enemy in enemies) if (!order.Contains(enemy)) order.Add(enemy);
            for (int i = 0; i < order.Count; i++) order[i].stableId = "local-review-" + i.ToString("00");
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Capture();
        }

        [MenuItem("English Strike/Windows Local/Prepare Offline Visual Review")]
        public static void Prepare()
        {
            AssetDatabase.ImportAsset("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ArnoldStandardSurface/ArnoldStandardSurfaceTransparent.shadergraph", ImportAssetOptions.ForceUpdate);
            EditorSceneManager.OpenScene(ProjectBuilder.ScenePath);
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!EditorSceneManager.SaveScene(scene, ReviewScene)) throw new IOException("Cannot create separate review scene");
            LaserNativeArtImporter.Prepare();
            var weapon = UnityEngine.Object.FindFirstObjectByType<Weapon>();
            if (!weapon || !LaserNativeVisualPreview.Preview(weapon)) throw new InvalidOperationException("Native rifle preview failed");
            int robots = 0;
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (enemy.kind == EnemyBrain.Kind.Sentry && SentryG03VisualPreview.Preview(enemy)) robots++;
            if (robots == 0) throw new InvalidOperationException("No detailed Sentry preview installed");

            const string pipelinePath = "Assets/EnglishStrike/Generated/WindowsReviewURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (!pipeline)
            {
                pipeline = UnityEngine.Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.renderScale = 1f;
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 100;
            pipeline.mainLightShadowmapResolution = 2048;
            var serializedPipeline = new SerializedObject(pipeline);
            serializedPipeline.FindProperty("m_MainLightShadowsSupported").boolValue = true;
            serializedPipeline.FindProperty("m_SoftShadowsSupported").boolValue = true;
            serializedPipeline.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipeline; }
            EditorUtility.SetDirty(pipeline);
            if (RenderSettings.sun)
            {
                RenderSettings.sun.shadows = LightShadows.Soft;
                RenderSettings.sun.shadowStrength = .85f;
            }
            if (RenderSettings.skybox && RenderSettings.skybox.HasProperty("_GroundColor"))
            {
                var sky = UnityEngine.Object.Instantiate(RenderSettings.skybox);
                sky.SetColor("_GroundColor", new Color(.32f, .34f, .36f));
                sky.SetFloat("_AtmosphereThickness", 1f);
                const string skyPath = "Assets/EnglishStrike/Generated/WindowsReviewSky.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (existing) { EditorUtility.CopySerialized(sky, existing); UnityEngine.Object.DestroyImmediate(sky); sky = existing; }
                else AssetDatabase.CreateAsset(sky, skyPath);
                RenderSettings.skybox = sky;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Capture();
            Debug.Log("ES_LOCAL_REVIEW_PREPARED: gun and " + robots + " detailed static Sentries; quality not approved");
        }

        [MenuItem("English Strike/Windows Local/Capture Review Camera")]
        public static void Capture()
        {
            var scene = EditorSceneManager.OpenScene(ReviewScene);
            var camera = Camera.main;
            if (!camera) throw new InvalidOperationException("No camera");
            string folder = Path.GetFullPath("BuildArtifacts/WindowsReview");
            Directory.CreateDirectory(folder);
            var old = camera.targetTexture;
            var active = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(1280, 720, 24);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(folder, "review-editor.png"), image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(image);
            }
        }

        [MenuItem("English Strike/Windows Local/Build Windows Review")]
        public static void Build()
        {
            BuildWindows(ReviewScene, "Builds/WindowsReview", "English Strike Local Review");
        }

        internal static void BuildWindows(string scenePath, string buildDirectory, string productName, string additionalNotices = "",
            BuildOptions buildOptions = BuildOptions.Development)
        {
            if (!File.Exists(scenePath)) throw new FileNotFoundException(scenePath);
            PlayerSettings.productName = productName;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { scenePath },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = Path.Combine(buildDirectory, "EnglishStrike.exe"),
                options = buildOptions
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed: " + result.summary.result);
            File.WriteAllText(Path.Combine(buildDirectory, "ThirdPartyNotices.txt"),
                "Laser Rifle / FPS Weapons Pack and Maul / Humanoid Robot Pack by Sotudios.\n" +
                "Licensed under CC BY 4.0: https://creativecommons.org/licenses/by/4.0/\n" +
                "https://sotudios.com/Assets/FPS-WeaponsPack/\nhttps://sotudios.com/Assets/Humanoid-RobotPack/\n" +
                "Changes: Unity URP import, metallic/smoothness channel conversion, texture resizing and gameplay placement.\n" +
                "Local review build; static model candidates are not a final visual or animation acceptance.\n" + additionalNotices);
            Debug.Log("ES_LOCAL_WINDOWS_BUILD: " + result.summary.totalSize + " bytes");
        }
    }
}
