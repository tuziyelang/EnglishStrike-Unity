using System;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace EnglishStrike.Editor
{
    public static class WuhanGrade3Review
    {
        const string Source = "Assets/EnglishStrike/Generated/WindowsWuhanUnderBridge.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWuhanGrade3.unity";
        const string Navigation = "Assets/EnglishStrike/Generated/WuhanGrade3NavMesh.asset";

        [MenuItem("English Strike/Windows Local/Prepare and Build Grade 3")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            var deck = Grade3Deck.Load();
            if (deck == null || deck.lessons.Length != 7 ||
                deck.lessons.Any(lesson => lesson.ItemCount != 7 ||
                    Enumerable.Range(0, lesson.ItemCount).Any(i => !Grade3Deck.LoadAudio(lesson.Item(i)))))
                throw new InvalidOperationException("The Grade 3 lessons or audio are incomplete.");

            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            surface.BuildNavMesh();
            if (!surface.navMeshData) throw new InvalidOperationException("No Grade 3 navigation data.");
            var saved = AssetDatabase.LoadAssetAtPath<NavMeshData>(Navigation);
            if (saved)
            {
                EditorUtility.CopySerialized(surface.navMeshData, saved);
                surface.RemoveData();
                surface.navMeshData = saved;
                surface.AddData();
                EditorUtility.SetDirty(saved);
            }
            else AssetDatabase.CreateAsset(surface.navMeshData, Navigation);

            var patrols = GameObject.Find("Street patrols").transform;
            Spawn(patrols, 6, "1. Sentry", new Vector3(-40, .115f, 84.4f), new Vector3(-39.8f, .115f, 88));
            Spawn(patrols, 6, "1. Drone", new Vector3(-44.2f, .115f, 94), new Vector3(-44.2f, .115f, 90.5f));
            Spawn(patrols, 7, "1. Sentry", new Vector3(-50.2f, .121f, 113.4f), new Vector3(-50.2f, .121f, 111));
            Spawn(patrols, 7, "1. Drone", new Vector3(-50.3f, .121f, 119.2f), new Vector3(-50.3f, .121f, 117.1f));
            foreach (var enemy in patrols.GetComponentsInChildren<EnemyBrain>())
                enemy.shotDamage = Mathf.Min(enemy.shotDamage, 2f);

            var game = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<GameSession>());
            game.FindProperty("grade3Route").boolValue = true;
            game.FindProperty("routeEnemyCount").intValue = patrols.childCount;
            game.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException(Scene);
            AssetDatabase.SaveAssets();
            Build();
        }

        public static void Build() => LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanGrade3",
            "English Strike First Person Review", FirstPersonRifleReview.Notices +
            "Gatling / Mini Gun by Tech Knight, CC0: https://opengameart.org/content/gatlingmini-gun\n" +
            "Kloppenheim 05 (Pure Sky) by Greg Zaal and Jarod Guest, CC0: https://polyhaven.com/a/kloppenheim_05_puresky\n" +
            "Grade 3 English audio synthesized offline with Microsoft Zira Desktop.\n", BuildOptions.None);

        static void Spawn(Transform patrols, int patrol, string source, Vector3 start, Vector3 end)
        {
            if (!NavMesh.SamplePosition(start, out var from, .55f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(end, out var to, .55f, NavMesh.AllAreas))
                throw new InvalidOperationException($"No navigable ground at patrol {patrol}: {start}, {end}");
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException($"Patrol {patrol} has no connected route.");
            var enemy = UnityEngine.Object.Instantiate(patrols.Find(source).GetComponent<EnemyBrain>(),
                from.position, Quaternion.Euler(0, 180, 0), patrols);
            enemy.name = $"{patrol}. {enemy.kind}";
            enemy.stableId = $"wuhan-patrol-{patrol}-{enemy.kind}";
            enemy.patrol = new[] { from.position, to.position };
            enemy.shotDamage = 2f;
        }
    }
}
