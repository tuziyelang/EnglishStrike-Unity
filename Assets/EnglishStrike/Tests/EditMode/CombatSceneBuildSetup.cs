using System.IO;
using EnglishStrike.Editor;
using UnityEditor;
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
            Debug.Log("ENGLISH_STRIKE_TEST_READY: " + ProjectBuilder.ScenePath);
        }
    }
}
