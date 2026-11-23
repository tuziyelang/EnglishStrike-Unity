using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EnglishStrike
{
    // Enabled only by an explicit --es-local-smoke argument in a local player.
    public sealed class LocalRuntimeProbe : MonoBehaviour
    {
        [Serializable] sealed class Report
        {
            public string unityVersion, device, gpu, scene, note;
            public int width, height, frameSamples, errors;
            public int activeSentries, activeDrones, visibleDetailedRobotRenderers;
            public int onScreenTouchControls;
            public float meanFrameMs, p95FrameMs, p99FrameMs, movedMetres;
            public float streetWalkMetres, streetWalkEndZ;
            public long shots;
            public bool screenshotSaved, aimScreenshotSaved, pauseScreenshotSaved, pauseAndResumeWorked;
            public int visibleAnswerMarkers;
        }
        int errors;
        readonly List<float> frames = new List<float>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "--es-local-smoke") < 0) return;
            var go = new GameObject("LocalRuntimeProbe");
            go.AddComponent<LocalRuntimeProbe>();
            DontDestroyOnLoad(go);
        }
        void OnEnable() { Application.logMessageReceived += Log; }
        void OnDisable() { Application.logMessageReceived -= Log; }
        void Log(string message, string stack, LogType type)
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors++; }
        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "--es-report");
            string folder = index >= 0 && index + 1 < args.Length ? args[index + 1] : Path.Combine(Application.persistentDataPath, "LocalProbe");
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(3);
            var input = FindFirstObjectByType<InputRouter>();
            var motor = FindFirstObjectByType<FpsMotor>();
            var weapon = FindFirstObjectByType<Weapon>();
            // Keep this explicit diagnostic repeatable without altering normal boot/save behavior.
            if (motor) motor.Teleport(new Vector3(0, .1f, -16), 0);
            yield return null;
            Vector3 start = motor ? motor.transform.position : Vector3.zero;
            long initialShots = weapon ? weapon.LastShotId : 0;
            float began = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - began < 12)
            {
                float elapsed = Time.realtimeSinceStartup - began;
                if (input)
                {
                    input.SetMove(elapsed < .7f ? Vector2.up : Vector2.zero);
                    input.SetButton("Fire", elapsed > 1 && elapsed < 1.8f);
                }
                if (elapsed > 2) frames.Add(Time.unscaledDeltaTime * 1000);
                yield return null;
            }
            if (input) input.ClearTouch();
            float moved = motor ? Vector3.Distance(start, motor.transform.position) : 0;
            long shots = weapon ? weapon.LastShotId - initialShots : 0;
            string screenshot = Path.Combine(folder, "runtime.png");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(screenshot);
            float deadline = Time.realtimeSinceStartup + 5;
            while (!File.Exists(screenshot) && Time.realtimeSinceStartup < deadline) yield return null;
            var session = GameSession.Current;
            bool checkHud = Array.IndexOf(args, "--es-hud-check") >= 0;
            int answerMarkers = 0;
            if (checkHud && session)
                foreach (var label in session.hud.GetComponentsInChildren<UnityEngine.UI.Text>())
                    if (label.enabled && label.name == "DesktopAnswerMarker") answerMarkers++;
            bool captureAim = Array.IndexOf(args, "--es-fab-ads") >= 0;
            string aimScreenshot = Path.Combine(folder, "runtime-aim.png");
            if (captureAim && input)
            {
                input.SetButton("Aim", true);
                yield return new WaitForSecondsRealtime(.65f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(aimScreenshot);
                deadline = Time.realtimeSinceStartup + 5;
                while (!File.Exists(aimScreenshot) && Time.realtimeSinceStartup < deadline) yield return null;
                input.ClearTouch();
            }
            string pauseScreenshot = Path.Combine(folder, "pause.png");
            bool pauseWorked = false;
            if (checkHud && session && !session.Paused)
            {
                session.TogglePause("local-hud-probe");
                bool paused = session.Paused && session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeInHierarchy;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(pauseScreenshot);
                deadline = Time.realtimeSinceStartup + 5;
                while (!File.Exists(pauseScreenshot) && Time.realtimeSinceStartup < deadline) yield return null;
                session.Continue();
                pauseWorked = paused && !session.Paused && !session.hud.transform.Find("SafeArea/PauseMenu").gameObject.activeInHierarchy;
            }
            frames.Sort();
            float sum = 0; foreach (float frame in frames) sum += frame;
            int sentries = 0, drones = 0, visibleRobotRenderers = 0;
            foreach (var enemy in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
            {
                if (enemy.kind == EnemyBrain.Kind.Drone) { drones++; continue; }
                sentries++;
                if (!enemy.visual) continue;
                var detailed = enemy.visual.Find("ES_Maul_PBR_Experimental");
                if (detailed)
                    foreach (var renderer in detailed.GetComponentsInChildren<Renderer>())
                        if (renderer.enabled && renderer.isVisible) visibleRobotRenderers++;
            }
            var report = new Report {
                unityVersion = Application.unityVersion, device = SystemInfo.deviceModel,
                gpu = SystemInfo.graphicsDeviceName, scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                width = Screen.width, height = Screen.height, frameSamples = frames.Count, errors = errors,
                activeSentries = sentries, activeDrones = drones, visibleDetailedRobotRenderers = visibleRobotRenderers,
                onScreenTouchControls = FindObjectsByType<TouchControl>(FindObjectsSortMode.None).Length,
                meanFrameMs = frames.Count > 0 ? sum / frames.Count : 0,
                p95FrameMs = Percentile(.95f), p99FrameMs = Percentile(.99f),
                movedMetres = moved, shots = shots, screenshotSaved = File.Exists(screenshot),
                aimScreenshotSaved = captureAim && File.Exists(aimScreenshot),
                pauseScreenshotSaved = checkHud && File.Exists(pauseScreenshot),
                pauseAndResumeWorked = pauseWorked, visibleAnswerMarkers = answerMarkers,
                note = "12-second scripted local Windows smoke run. Frame intervals are sampled on this PC. Static robot candidates have no skeletal animation."
            };
            bool streetTest = Array.IndexOf(args, "--es-street-walk") >= 0;
            if (streetTest && motor && input)
            {
                motor.Teleport(new Vector3(2.5f, .1f, -32.5f), 0);
                float streetStart = motor.transform.position.z;
                float walkDeadline = Time.realtimeSinceStartup + 25;
                while (Time.realtimeSinceStartup < walkDeadline && motor.transform.position.z < 64.5f)
                {
                    input.SetMove(Vector2.up);
                    yield return null;
                }
                input.ClearTouch();
                report.streetWalkEndZ = motor.transform.position.z;
                report.streetWalkMetres = report.streetWalkEndZ - streetStart;
            }
            report.errors = errors;
            File.WriteAllText(Path.Combine(folder, "runtime-report.json"), JsonUtility.ToJson(report, true));
            Debug.Log("ES_LOCAL_RUNTIME: moved=" + moved + " shots=" + shots + " errors=" + errors);
            bool passed = errors == 0 && moved > .2f && shots > 0 && report.screenshotSaved;
            if (captureAim) passed &= report.aimScreenshotSaved;
            if (checkHud) passed &= report.pauseScreenshotSaved && report.pauseAndResumeWorked && report.visibleAnswerMarkers > 0 && report.onScreenTouchControls == 0;
            if (streetTest) passed &= report.streetWalkMetres >= 95 && report.onScreenTouchControls == 0;
            Application.Quit(passed ? 0 : 2);
        }
        float Percentile(float p) => frames.Count == 0 ? 0 : frames[Mathf.Clamp(Mathf.CeilToInt(frames.Count * p) - 1, 0, frames.Count - 1)];
    }
}
