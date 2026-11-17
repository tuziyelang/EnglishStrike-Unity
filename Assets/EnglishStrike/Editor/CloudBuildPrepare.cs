using System;
using System.Collections.Generic;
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

        /// <summary>
        /// Refuse an APK that can boot but cannot ask its five required listening
        /// questions. AssetDatabase sees imported assets without running the game.
        /// This is an Editor import/resource gate, not an audible-device test.
        /// </summary>
        public static void ValidateListeningAssets()
        {
            const string root = "Assets/EnglishStrike/Resources/";
            var phrasesFile = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "welcome-unit1.json");
            var deckFile = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "listening-rounds.json");
            if (!phrasesFile || !deckFile)
                throw new BuildFailedException("Listening Resources JSON is missing or failed Unity import.");

            EnglishStrike.DialogueContent phrases;
            EnglishStrike.ListeningDeck deck;
            try
            {
                phrases = JsonUtility.FromJson<EnglishStrike.DialogueContent>(phrasesFile.text);
                deck = JsonUtility.FromJson<EnglishStrike.ListeningDeck>(deckFile.text);
            }
            catch (Exception e)
            {
                throw new BuildFailedException("Listening Resources JSON could not be parsed: " + e.Message);
            }
            if (phrases == null || phrases.schemaVersion != 1 || phrases.phrases == null || deck == null)
                throw new BuildFailedException("Listening Resources JSON has an invalid schema.");

            var byId = new Dictionary<string, EnglishStrike.Phrase>(StringComparer.Ordinal);
            var labels = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var phrase in phrases.phrases)
            {
                if (phrase == null || string.IsNullOrEmpty(phrase.id) || byId.ContainsKey(phrase.id))
                    throw new BuildFailedException("Duplicate or missing phrase ID in learning content.");
                byId.Add(phrase.id, phrase);
                labels.Add(phrase.id, phrase.english);
            }
            try { deck.Validate(labels); }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException)
            { throw new BuildFailedException("Listening deck validation failed: " + e.Message); }

            foreach (var round in deck.rounds)
            {
                var phrase = byId[round.voicePhraseId];
                string relative = phrase.audioPath?.Replace('\\', '/');
                if (phrase.audioStatus == "NOT_RECORDED" || string.IsNullOrEmpty(relative) ||
                    !relative.StartsWith("Voice/", StringComparison.Ordinal) ||
                    !relative.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ||
                    relative.Contains(".."))
                    throw new BuildFailedException("Required recorded listening voice has no valid Resources/Voice WAV path: " + round.voicePhraseId);

                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(root + relative);
                if (!clip || clip.length <= .1f)
                    throw new BuildFailedException("Missing/unimported/empty listening WAV: " + relative);
            }
            Debug.Log("ENGLISH_STRIKE_RESOURCES_READY: validated deck, answers and imported listening voice clips");
        }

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
            ValidateListeningAssets();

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
