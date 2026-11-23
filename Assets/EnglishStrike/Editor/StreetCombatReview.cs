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
    public static class StreetCombatReview
    {
        const string Source = "Assets/EnglishStrike/Generated/WindowsWalkableWuhan.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsStreetCombat.unity";
        const string NavPath = "Assets/EnglishStrike/Generated/WuhanStreetCombatNavMesh.asset";

        [MenuItem("English Strike/Windows Local/Prepare and Build Street Patrols")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            var surface = UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();
            if (!surface) throw new InvalidOperationException("Street navigation surface is missing");
            surface.BuildNavMesh();
            if (!surface.navMeshData) throw new InvalidOperationException("Street navigation bake failed");
            var previous = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);
            if (previous)
            {
                EditorUtility.CopySerialized(surface.navMeshData, previous);
                surface.RemoveData();
                surface.navMeshData = previous;
                surface.AddData();
                EditorUtility.SetDirty(previous);
            }
            else AssetDatabase.CreateAsset(surface.navMeshData, NavPath);

            var sourceRobots = UnityEngine.Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var sentry = sourceRobots.Single(enemy => enemy.stableId == "local-review-00");
            var drone = sourceRobots.Single(enemy => enemy.stableId == "local-review-01");
            var spawnRoot = new GameObject("Street patrols").transform;
            float[] sites = { 12, 34, 58 };
            for (int i = 0; i < sites.Length; i++)
            {
                float z = sites[i];
                float side = i % 2 == 0 ? -1 : 1;
                Spawn(sentry, spawnRoot, i + 1, new Vector3(side * 3.1f, 0, z), new Vector3(side * 6.1f, 0, z + 3));
                Spawn(drone, spawnRoot, i + 1, new Vector3(-side * 4.25f, 0, z + 4), new Vector3(-side * 6.1f, 0, z + 1));
            }
            Spawn(sentry, spawnRoot, 4, new Vector3(-3.5f, 3.4f, 89), new Vector3(-5f, 3.4f, 90.5f));
            Spawn(drone, spawnRoot, 4, new Vector3(3.6f, 3.4f, 91), new Vector3(5.1f, 3.4f, 89));
            var game = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<GameSession>());
            game.FindProperty("routeEnemyCount").intValue = spawnRoot.childCount;
            game.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException("Could not save the street combat scene");
            AssetDatabase.SaveAssets();
            Build();
        }

        [MenuItem("English Strike/Windows Local/Build Street Patrols")]
        public static void Build() => LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanPatrols",
            "English Strike First Person Review", FirstPersonRifleReview.Notices +
            "Poly Haven CC0 interior materials: https://polyhaven.com/a/wood_floor_worn and https://polyhaven.com/a/wood_table\n",
            BuildOptions.None);

        static void Spawn(EnemyBrain template, Transform parent, int patrol, Vector3 start, Vector3 end)
        {
            if (!NavMesh.SamplePosition(start, out var entry, 1f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(end, out var turn, 1f, NavMesh.AllAreas))
                throw new InvalidOperationException($"Patrol {patrol} {template.kind} has no navigable road");
            var enemy = UnityEngine.Object.Instantiate(template, entry.position, Quaternion.Euler(0, 180, 0), parent);
            enemy.name = $"{patrol}. {enemy.kind}";
            enemy.routeCombatant = true;
            enemy.stableId = $"wuhan-patrol-{patrol}-{enemy.kind}";
            enemy.patrol = new[] { entry.position, turn.position };
            enemy.detectionRange = 18;
            enemy.attackRange = 11;
            enemy.shotDamage = 3f;
            enemy.GetComponent<Health>().maximum = enemy.kind == EnemyBrain.Kind.Sentry ? 66 : 44;
            enemy.gameObject.SetActive(true);
        }
    }
}
