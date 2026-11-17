using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Real Unity Editor camera renders, not design mockups. Saves screenshots
    /// alongside a validation report without Android APK or cloud jobs.
    /// Requires an installed Unity 6000.3.22f1 Editor with graphics support.
    /// </summary>
    public static class WuhanScenePreviewCapture
    {
        public const int Width = 1280;
        public const int Height = 720;
        public const string OutputFolder = "BuildArtifacts/WuhanCaptures";

        [Serializable]
        public sealed class Report
        {
            public string unityVersion;
            public string scenePath;
            public string createdUtc;
            public bool importedHuanghelou;
            public int visualMeshRenderers;
            public int enemies;
            public string[] pngFiles;
            public string note;
        }

        [MenuItem("English Strike/Art/Generate Scene and Capture 3 Unity PNGs (No APK)")]
        public static void GenerateAndCapture()
        {
            // Builds a local editor scene and takes screenshots. No Android
            // player build, cloud job, external connection or paid service.
            ProjectBuilder.Generate();
            Capture();
        }

        [MenuItem("English Strike/Art/Capture Real Unity Wuhan Previews (No APK)")]
        public static void Capture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before capturing editor previews.");
            string projectPath = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string scenePath = Path.Combine(projectPath, ProjectBuilder.ScenePath);
            if (!File.Exists(scenePath))
                throw new FileNotFoundException("CombatLab.unity is not yet generated. " +
                    "Run English Strike > 1. Generate Milestone A Scene, then capture.", scenePath);

            var scene = EditorSceneManager.OpenScene(ProjectBuilder.ScenePath,
                OpenSceneMode.Single);
            var player = Camera.main;
            if (!player) player = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (!player) throw new InvalidOperationException("Generated scene has no camera.");

            var look = GameObject.Find(WuhanStreetVisualPass.RootName);
            if (!look)
            {
                WuhanStreetVisualPass.BuildVisuals(player);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ProjectBuilder.ScenePath);
                look = GameObject.Find(WuhanStreetVisualPass.RootName);
            }
            if (!look) throw new InvalidOperationException("Wuhan visual scene root missing.");
            var tower = look.transform.Find(WuhanHuanghelouModelPass.VisualRoot);
            if (!tower) throw new InvalidOperationException("Huanghelou model root missing.");

            var enemies = UnityEngine.Object.FindObjectsByType<EnglishStrike.EnemyBrain>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            EnglishStrike.EnemyBrain sentry = null;
            foreach (var enemy in enemies)
                if (enemy && enemy.kind == EnglishStrike.EnemyBrain.Kind.Sentry)
                { sentry = enemy; break; }

            string output = Path.Combine(projectPath, OutputFolder);
            Directory.CreateDirectory(output);
            var result = new Report
            {
                unityVersion = Application.unityVersion,
                scenePath = ProjectBuilder.ScenePath,
                createdUtc = DateTime.UtcNow.ToString("O"),
                importedHuanghelou = tower.Find(WuhanHuanghelouModelPass.ImportedObject),
                visualMeshRenderers = look.GetComponentsInChildren<MeshRenderer>(true).Length,
                enemies = enemies.Length,
                pngFiles = new[] { "01_PlayerStart.png", "02_HuanghelouApproach.png", "03_SentryCloseup.png" },
                note = "Genuine Unity Editor RenderTexture captures; not proof of Android FPS or PlayMode. " +
                    "Scene may contain editor-generated preview geometry."
            };

            // Render each view with a temporary camera. No Player input, health,
            // NavMesh, project build settings, or the player's transform are changed.
            var previewObject = new GameObject("__WUHAN_PREVIEW_CAMERA_TEMP__");
            var preview = previewObject.AddComponent<Camera>();
            preview.CopyFrom(player);
            preview.enabled = false;
            preview.aspect = Width / (float)Height;
            preview.farClipPlane = Mathf.Max(190f, player.farClipPlane);
            try
            {
                CaptureView(preview, player.transform.position, player.transform.rotation,
                    Path.Combine(output, result.pngFiles[0]));

                var towerAim = tower.position + Vector3.up * 25f;
                var towerVantage = tower.position + new Vector3(6f, 7.0f, -58f);
                CaptureView(preview, towerVantage, Quaternion.LookRotation(towerAim - towerVantage),
                    Path.Combine(output, result.pngFiles[1]));

                Vector3 closePosition = sentry
                    ? sentry.transform.position + new Vector3(1.4f, 1.7f, -4f)
                    : player.transform.position + new Vector3(0, 0, 4f);
                Vector3 closeTarget = sentry
                    ? sentry.transform.position + Vector3.up * 1.5f
                    : tower.position + Vector3.up * 18f;
                CaptureView(preview, closePosition,
                    Quaternion.LookRotation(closeTarget - closePosition),
                    Path.Combine(output, result.pngFiles[2]));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(previewObject);
            }
            File.WriteAllText(Path.Combine(output, "render-report.json"),
                JsonUtility.ToJson(result, true));
            Debug.Log("ES_WUHAN_CAPTURE: Three real Unity Editor PNGs and render-report.json saved to " +
                output + " (not an Android build).");
        }

        static void CaptureView(Camera camera, Vector3 position,
            Quaternion direction, string path)
        {
            var previousActive = RenderTexture.active;
            var previousTarget = camera.targetTexture;
            var rt = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
            var png = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                camera.transform.SetPositionAndRotation(position, direction);
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                png.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                png.Apply(false, false);
                byte[] bytes = png.EncodeToPNG();
                if (bytes == null || bytes.Length < 1024)
                    throw new IOException("Unity camera returned empty or suspicious PNG " + path);
                File.WriteAllBytes(path, bytes);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(png);
            }
        }
    }
}
