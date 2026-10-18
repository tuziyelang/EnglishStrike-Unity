using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Unity Build Automation pre-export hook. Use the fully qualified method name
    /// EnglishStrike.Editor.CloudBuildPrepare.PrepareAndroid in the UBA dashboard.
    /// This prepares an existing Unity project for UBA's own build pipeline;
    /// it does not run a second BuildPipeline.BuildPlayer operation.
    /// </summary>
    public static class CloudBuildPrepare
    {
        public static void PrepareAndroid()
        {
            // Refuse a cloud fallback patch version: this milestone has one pinned toolchain.
            if (!string.Equals(Application.unityVersion, "6000.3.22f1", StringComparison.Ordinal))
                throw new BuildFailedException("Expected Unity 6000.3.22f1, got " + Application.unityVersion);

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Android Build Support is missing on the cloud builder.");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new BuildFailedException("English Strike cloud target must be Android.");

            Directory.SetCurrentDirectory(Path.GetFullPath(Path.Combine(Application.dataPath, "..")));

            // The milestone A combat scene is generated on first import in GUI mode,
            // but Build Automation runs Unity in batch mode. Generate it explicitly.
            if (!File.Exists(ProjectBuilder.ScenePath))
            {
                Debug.Log("ENGLISH_STRIKE_CLOUD: generating missing CombatLab scene and NavMesh");
                ProjectBuilder.Generate();
            }

            if (!File.Exists(ProjectBuilder.ScenePath))
                throw new BuildFailedException("CombatLab scene was not generated: " + ProjectBuilder.ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ProjectBuilder.ScenePath, true)
            };

            // Development APK only. Use an auto-generated debug keystore in UBA.
            // Release signing credentials should be managed in Unity Cloud, never in Git.
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.Android.useAPKExpansionFiles = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.englishstrike.training");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            AssetDatabase.SaveAssets();
            Debug.Log("ENGLISH_STRIKE_CLOUD_READY: Android/ARM64/IL2CPP/APK, scene=" + ProjectBuilder.ScenePath);
        }
    }
}
