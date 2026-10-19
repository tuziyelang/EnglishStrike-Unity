using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EnglishStrike.WuhanMap.Editor
{
    public static class WuhanSceneBuilder
    {
        public const string ScenePath = "Assets/EnglishStrike/WuhanMap/WuhanSample.unity";
        public const string OsmPath = "Assets/EnglishStrike/WuhanMap/Data/wuhan-sample-300m.osm";
        public const string GeneratedPath = "Assets/EnglishStrike/WuhanMap/Generated";

        [MenuItem("EnglishStrike/Wuhan/Build Sample Scene")]
        public static void BuildSampleScene()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Build WuhanSample outside Play Mode");
            if (SceneManager.GetSceneByPath(ScenePath).IsValid())
                throw new InvalidOperationException("Save and close the existing WuhanSample scene before regenerating it");
            var data = OsmParser.Parse(File.ReadAllText(OsmPath));
            var bounds = WuhanMapBounds.FromGeo(data.minLon, data.minLat, data.maxLon, data.maxLat);
            if (bounds.width <= 0 || bounds.height <= 0) throw new InvalidDataException("Invalid OSM bounds");
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) throw new InvalidOperationException("URP Simple Lit shader not available; restore project packages first");
            EnsureFolder(GeneratedPath); EnsureFolder(GeneratedPath + "/Meshes");
            EnsureRenderPipeline();
            var wall = MaterialAsset("Wall", shader, new Color(.75f, .72f, .68f));
            var roof = MaterialAsset("Roof", shader, new Color(.55f, .5f, .45f));
            var road = MaterialAsset("Road", shader, new Color(.25f, .25f, .28f));
            var groundMat = MaterialAsset("Ground", shader, new Color(.4f, .45f, .4f));
            var previous = SceneManager.GetActiveScene();
            // Additive creation preserves CombatLab and any unsaved gameplay scene.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            bool saved = false;
            try
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.45f, .45f, .45f);
                var root = new GameObject("WuhanMapRoot");
                var buildings = Child("Buildings", root.transform);
                var roads = Child("Roads", root.transform);
                IWuhanTerrain terrain = new WuhanFlatTerrain();
                int buildingCount = 0, roadCount = 0, boundaryCrossings = 0, landmarks = 0;
                foreach (var b in data.buildings)
                {
                    bool inside = true;
                    foreach (var n in b.outline)
                    {
                        GeoConverter.ToLocal(n.lon, n.lat, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, out float x, out float z);
                        inside &= WuhanMapBounds.Contains(bounds, new Vector2(x, z));
                    }
                    // OSM returns complete ways beyond the requested bbox. Preserve these footprints
                    // as exterior context; cutting a concave ring can create disconnected solids.
                    if (!inside) boundaryCrossings++;
                    var go = WuhanBuildingGenerator.Generate(b, buildings.transform, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, terrain, wall, roof);
                    if (go == null) continue;
                    PersistMesh(go, "Building_" + b.osmId); buildingCount++;
                    if (go.GetComponent<WuhanBuildingInfo>().isLandmark) landmarks++;
                }
                foreach (var r in data.roads)
                {
                    var go = WuhanRoadGenerator.Generate(r, roads.transform, WuhanMapBounds.OriginLon, WuhanMapBounds.OriginLat, terrain, road, bounds);
                    if (go == null) continue;
                    PersistMesh(go, "Road_" + r.osmId); roadCount++;
                }
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.name = "Ground_FlatUnverified"; ground.transform.SetParent(root.transform, false);
                ground.transform.localScale = new Vector3(bounds.width, .2f, bounds.height);
                ground.transform.localPosition = new Vector3(bounds.center.x, -.1f, bounds.center.y);
                ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;
                // Preserve the outer context; restrict player collision to exactly central 300 x 300 m.
                var limits = Child("PlayableBounds_300m", root.transform);
                Boundary(limits.transform, "West", new Vector3(-150.5f, 100, 0), new Vector3(1, 200, 302));
                Boundary(limits.transform, "East", new Vector3(150.5f, 100, 0), new Vector3(1, 200, 302));
                Boundary(limits.transform, "North", new Vector3(0, 100, -150.5f), new Vector3(300, 200, 1));
                Boundary(limits.transform, "South", new Vector3(0, 100, 150.5f), new Vector3(300, 200, 1));
                Child("OSM_Attribution", root.transform).AddComponent<OsmAttribution>();
                var sun = Child("Sun", root.transform); var light = sun.AddComponent<Light>();
                light.type = LightType.Directional; light.intensity = 1.2f; sun.transform.rotation = Quaternion.Euler(50, -30, 0);
                // Reference cameras only; no substitute player/controller or gameplay changes.
                CameraView(root.transform, "TopView", new Vector3(0, 700, 0), new Vector3(90, 0, 0), true, true);
                CameraView(root.transform, "PlayerReferenceView", new Vector3(100, 1.7f, 100), new Vector3(0, 225, 0), false, false);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("WuhanSample scene save failed");
                saved = true;
                Debug.Log($"[WuhanMap] Saved {ScenePath}: buildings={buildingCount}, landmarks={landmarks}, roads={roadCount}, completeFootprintsCrossingDownloadBounds={boundaryCrossings}, multipolygonsUnsupported={data.multipolygonCount}, highwayAreasUnsupported={data.skippedAreaRoads}. Flat unverified terrain; footprint extrusions only.");
                foreach (var warning in data.warnings) Debug.LogWarning("[WuhanMap] " + warning);
            }
            finally
            {
                if (!saved) EditorSceneManager.CloseScene(scene, true);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            }
        }
        static GameObject Child(string name, Transform parent)
        { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
        static void Boundary(Transform parent, string name, Vector3 position, Vector3 size)
        { var go = Child(name, parent); go.transform.localPosition = position; go.AddComponent<BoxCollider>().size = size; }
        static void CameraView(Transform parent, string name, Vector3 position, Vector3 angles, bool orthographic, bool enabled)
        {
            var go = Child(name, parent); go.transform.localPosition = position; go.transform.localRotation = Quaternion.Euler(angles);
            var camera = go.AddComponent<Camera>(); camera.orthographic = orthographic; camera.orthographicSize = 340;
            camera.nearClipPlane = .1f; camera.farClipPlane = 2000; camera.enabled = enabled;
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
        }
        static void EnsureRenderPipeline()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset) return;
            if (GraphicsSettings.currentRenderPipeline != null)
                throw new InvalidOperationException("Active render pipeline is not URP; select the project URP profile before building WuhanSample");
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/EnglishStrike/Generated/MobileURP.asset");
            if (pipeline == null)
            {
                pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(GeneratedPath + "/SampleURP.asset");
                if (pipeline == null)
                {
                    var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(GeneratedPath + "/SampleRenderer.asset");
                    if (renderer == null)
                    {
                        renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                        AssetDatabase.CreateAsset(renderer, GeneratedPath + "/SampleRenderer.asset");
                    }
                    pipeline = UniversalRenderPipelineAsset.Create(renderer);
                    pipeline.supportsHDR = false; pipeline.msaaSampleCount = 2; pipeline.renderScale = .85f;
                    pipeline.shadowDistance = 22; pipeline.mainLightShadowmapResolution = 1024;
                    AssetDatabase.CreateAsset(pipeline, GeneratedPath + "/SampleURP.asset");
                }
            }
            // Only when there is no active pipeline. Never edit the CombatLab profile or regenerate CombatLab.
            GraphicsSettings.defaultRenderPipeline = pipeline;
            Debug.Log("[WuhanMap] No active pipeline: assigned existing MobileURP or isolated sample URP fallback");
        }
        static Material MaterialAsset(string name, Shader shader, Color color)
        {
            string path = GeneratedPath + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader) { name = name }; AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader; mat.color = color; EditorUtility.SetDirty(mat); return mat;
        }
        static void PersistMesh(GameObject go, string name)
        {
            var mf = go.GetComponent<MeshFilter>(); var mesh = mf.sharedMesh;
            string path = GeneratedPath + "/Meshes/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); existing = mesh; }
            else { EditorUtility.CopySerialized(mesh, existing); UnityEngine.Object.DestroyImmediate(mesh); EditorUtility.SetDirty(existing); }
            mf.sharedMesh = existing; go.GetComponent<MeshCollider>().sharedMesh = existing;
        }
    }
}
