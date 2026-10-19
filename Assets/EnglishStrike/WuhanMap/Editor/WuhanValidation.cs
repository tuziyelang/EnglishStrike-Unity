using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EnglishStrike.WuhanMap.Editor
{
    // Explicit Editor validation only. No APK build, cloud request, or build-settings mutation.
    public static class WuhanValidation
    {
        [Serializable] sealed class Report
        {
            public string unityVersion, scene, status, error;
            public int buildings, roads, inputBuildings, inputRoadCentrelines, meshTriangles, missingScripts, warnings, errors;
            public List<string> console = new List<string>();
        }
        public static void CompileGate()
        {
            if (Application.unityVersion != "6000.3.22f1") throw new InvalidOperationException("Use Unity 6000.3.22f1");
            if (Shader.Find("Universal Render Pipeline/Simple Lit") == null) throw new InvalidOperationException("URP shader/package not resolved");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/WuhanCompileGate.txt", "Editor executeMethod reached after script compilation: " + Application.unityVersion + "\n");
            Debug.Log("[WuhanMap] Compile gate reached; rendering, tests and Android are separate checks");
        }
        [MenuItem("EnglishStrike/Wuhan/Validate Saved Sample")]
        public static void ValidateSavedSample()
        {
            var scene = SceneManager.GetSceneByPath(WuhanSceneBuilder.ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) throw new InvalidOperationException("Open WuhanSample before validating");
            var report = new Report(); Inspect(scene, report);
            Debug.Log($"[WuhanMap] Validated saved sample: {report.buildings} buildings, {report.roads} roads, {report.meshTriangles} triangles");
        }
        // CLI: -batchmode -quit -projectPath <repo> -executeMethod EnglishStrike.WuhanMap.Editor.WuhanValidation.RunBatch -logFile <path>
        // No -nographics when a separate interactive screenshot session is planned.
        public static void RunBatch()
        {
            var report = new Report { unityVersion = Application.unityVersion, scene = WuhanSceneBuilder.ScenePath, status = "failed" };
            Application.LogCallback capture = (message, stack, type) =>
            {
                if (type == LogType.Warning) report.warnings++;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) report.errors++;
                report.console.Add(type + ": " + message + (type == LogType.Exception ? "\n" + stack : ""));
            };
            Application.logMessageReceived += capture;
            var previous = SceneManager.GetActiveScene();
            Scene sample = default;
            try
            {
                if (Application.unityVersion != "6000.3.22f1") throw new InvalidOperationException("Use Unity 6000.3.22f1");
                WuhanSceneBuilder.BuildSampleScene();
                sample = SceneManager.GetSceneByPath(WuhanSceneBuilder.ScenePath);
                EditorSceneManager.CloseScene(sample, true);
                // Reload from disk to detect unsaved Mesh / Material references.
                sample = EditorSceneManager.OpenScene(WuhanSceneBuilder.ScenePath, OpenSceneMode.Additive);
                Inspect(sample, report);
                if (report.errors > 0) throw new InvalidDataException("Console errors during generation/validation");
                report.status = "passed";
                Debug.Log("[WuhanMap] Save/reload validation passed (not an Android or gameplay test)");
            }
            catch (Exception e) { report.error = e.ToString(); throw; }
            finally
            {
                Application.logMessageReceived -= capture;
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/WuhanValidation.json", JsonUtility.ToJson(report, true));
                if (sample.IsValid() && sample.isLoaded) EditorSceneManager.CloseScene(sample, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
        static void Require(bool ok, string error) { if (!ok) throw new InvalidDataException(error); }
        static void Inspect(Scene scene, Report report)
        {
            var roots = scene.GetRootGameObjects();
            var root = Array.Find(roots, go => go.name == "WuhanMapRoot");
            Require(root != null, "Missing WuhanMapRoot");
            Require(roots.Length == 1, "Unexpected sample scene roots");
            var buildings = root.transform.Find("Buildings"); var roads = root.transform.Find("Roads");
            Require(buildings != null && roads != null, "Missing building/road containers");
            report.buildings = buildings.childCount; report.roads = roads.childCount;
            var input = OsmParser.Parse(File.ReadAllText(WuhanSceneBuilder.OsmPath));
            report.inputBuildings = input.buildings.Count; report.inputRoadCentrelines = input.roads.Count;
            Require(report.buildings == report.inputBuildings, "A sample building failed to generate; inspect warnings");
            Require(report.buildings > 0 && report.roads > 0, "Empty sample geometry");
            Require(root.GetComponentInChildren<OsmAttribution>() != null, "Missing runtime OSM attribution");
            var limits = root.transform.Find("PlayableBounds_300m");
            Require(limits != null && limits.GetComponentsInChildren<BoxCollider>().Length == 4, "Missing playable-area limits");
            foreach (var t in root.GetComponentsInChildren<Transform>())
                report.missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            Require(report.missingScripts == 0, "Missing serialized scripts");
            foreach (var container in new[] { buildings, roads })
            foreach (Transform t in container)
            {
                var mesh = t.GetComponent<MeshFilter>()?.sharedMesh;
                Require(mesh != null && EditorUtility.IsPersistent(mesh), "Mesh not saved as an asset: " + t.name);
                Require(t.GetComponent<MeshCollider>()?.sharedMesh == mesh, "Collider mesh mismatch: " + t.name);
                var renderer = t.GetComponent<MeshRenderer>();
                Require(renderer != null, "Missing renderer: " + t.name);
                foreach (var mat in renderer.sharedMaterials) Require(mat != null && EditorUtility.IsPersistent(mat), "Material not persistent: " + t.name);
                var vertices = mesh.vertices; var triangles = mesh.triangles;
                var normals = mesh.normals;
                Require(normals.Length == vertices.Length, "Missing normals: " + t.name);
                foreach (var normal in normals) Require(WuhanPolygon.Finite(normal.x) && WuhanPolygon.Finite(normal.y) && WuhanPolygon.Finite(normal.z) && normal.sqrMagnitude > .9f, "Invalid vertex normal: " + t.name);
                report.meshTriangles += triangles.Length / 3;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var normal = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]);
                    Require(WuhanPolygon.Finite(normal.sqrMagnitude) && normal.sqrMagnitude > .0000000001f, "Degenerate/non-finite triangle: " + t.name);
                    if (container == roads) Require(normal.y > 0, "Downward road triangle: " + t.name);
                }
                if (container == buildings)
                {
                    Require(t.GetComponent<WuhanBuildingInfo>() != null, "Missing building provenance: " + t.name);
                    var caps = mesh.GetTriangles(1); int half = caps.Length / 2;
                    for (int i = 0; i < caps.Length; i += 3)
                    {
                        float y = Vector3.Cross(vertices[caps[i + 1]] - vertices[caps[i]], vertices[caps[i + 2]] - vertices[caps[i]]).y;
                        Require(i < half ? y > 0 : y < 0, "Reversed building cap: " + t.name);
                    }
                    var walls = mesh.GetTriangles(0);
                    for (int i = 0; i < walls.Length; i += 6)
                    {
                        var edge = vertices[walls[i + 2]] - vertices[walls[i]];
                        var outward = new Vector3(edge.z, 0, -edge.x);
                        for (int j = 0; j < 6; j += 3)
                        {
                            var normal = Vector3.Cross(vertices[walls[i + j + 1]] - vertices[walls[i + j]], vertices[walls[i + j + 2]] - vertices[walls[i + j]]);
                            Require(Vector3.Dot(normal, outward) > 0, "Inward building wall: " + t.name);
                        }
                    }
                }
            }
        }
    }
}
