using System.IO;
using EnglishStrike.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace EnglishStrike.Tests
{
    // Runs before Test Runner enters Play Mode or builds a test player.
    public sealed class CombatSceneBuildSetup : IPrebuildSetup
    {
        public void Setup()
        {
            if (!File.Exists(ProjectBuilder.ScenePath))
                ProjectBuilder.Generate();
            if (!File.Exists(ProjectBuilder.ScenePath))
                throw new FileNotFoundException("CombatLab generation failed", ProjectBuilder.ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ProjectBuilder.ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            if (IsBatchPlayModeRun())
            {
                // Generate() leaves CombatLab open. Starting that scene before the
                // runner reaches UnitySetUp pauses time and can stall runner startup.
                // Keep the saved scene in build settings, but bootstrap tests empty.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Time.timeScale = 1;
                Debug.Log("ES_TEST_STAGE: empty bootstrap scene ready");
            }
            ArmCloudWatchdog();
            Debug.Log("ENGLISH_STRIKE_TEST_READY: " + ProjectBuilder.ScenePath);
        }

        const string DeadlineKey = "EnglishStrike.CloudPlayModeDeadline";
        static double nextReport;

        static bool IsBatchPlayModeRun()
        {
            if (!Application.isBatchMode) return false;
            var args = System.Environment.GetCommandLineArgs();
            bool runTests = false, playMode = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-runTests", System.StringComparison.OrdinalIgnoreCase))
                    runTests = true;
                if (string.Equals(args[i], "-testPlatform", System.StringComparison.OrdinalIgnoreCase) &&
                    i + 1 < args.Length &&
                    string.Equals(args[i + 1], "playmode", System.StringComparison.OrdinalIgnoreCase))
                    playMode = true;
            }
            return runTests && playMode;
        }

        static void ArmCloudWatchdog()
        {
            if (!IsBatchPlayModeRun()) return;
            SessionState.SetFloat(DeadlineKey, (float)EditorApplication.timeSinceStartup + 300);
            InstallWatchdog();
            Debug.Log("ES_TEST_WATCHDOG: armed for 300 real seconds");
        }

        [InitializeOnLoadMethod]
        static void InstallWatchdog()
        {
            if (!IsBatchPlayModeRun() || SessionState.GetFloat(DeadlineKey, 0) <= 0) return;
            EditorApplication.update -= CheckDeadline;
            EditorApplication.update += CheckDeadline;
            EditorApplication.playModeStateChanged -= ReportPlayMode;
            EditorApplication.playModeStateChanged += ReportPlayMode;
        }

        static void ReportPlayMode(PlayModeStateChange state)
        {
            Debug.Log("ES_TEST_STAGE: editor " + state);
            if (state != PlayModeStateChange.ExitingPlayMode) return;
            SessionState.EraseFloat(DeadlineKey);
            EditorApplication.update -= CheckDeadline;
            EditorApplication.playModeStateChanged -= ReportPlayMode;
        }

        static void CheckDeadline()
        {
            float deadline = SessionState.GetFloat(DeadlineKey, 0);
            if (deadline <= 0) return;
            double now = EditorApplication.timeSinceStartup;
            if (now >= nextReport)
            {
                nextReport = now + 30;
                Debug.Log("ES_TEST_WATCHDOG: playing=" + EditorApplication.isPlaying +
                    ", changing=" + EditorApplication.isPlayingOrWillChangePlaymode +
                    ", compiling=" + EditorApplication.isCompiling +
                    ", updating=" + EditorApplication.isUpdating +
                    ", timeScale=" + Time.timeScale);
            }
            if (now < deadline) return;
            SessionState.EraseFloat(DeadlineKey);
            Debug.LogError("ES_TEST_TIMEOUT: PlayMode initialization or execution exceeded 300 real seconds. " +
                "Failing this batch test process; this is not a passing test result.");
            EditorApplication.Exit(2);
        }
    }
}
