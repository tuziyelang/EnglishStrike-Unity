// Wuhan map: Editor scene builder for the WuhanSample scene.
// Generates buildings + roads from OSM XML into a dedicated scene.
// Does NOT touch CombatLab. Run via menu: EnglishStrike > Wuhan > Build Sample Scene.
//
// OSM attribution (ODbL): game must credit "© OpenStreetMap contributors"
// on splash screen / settings / about page. See Docs/WuhanMap/PHASE1_AUDIT.md.
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EnglishStrike.WuhanMap.Editor
{
    public static class WuhanSceneBuilder
    {
        public const string ScenePath = "Assets/EnglishStrike/WuhanMap/WuhanSample.unity";

        // Sample area: Yellow Crane Tower, Wuchang, Wuhan.
        // Raw download bbox: 114.2949E-114.3003E, 30.5443N-30.5497N (~518m x 597m).
        // Playable area: central 300m x 300m around the tower.
        const double OriginLon = 114.2976;
        const double OriginLat = 30.5470;

        [MenuItem("EnglishStrike/Wuhan/Build Sample Scene")]
        public static void BuildSampleScene()
        {
            string osmPath = "Assets/EnglishStrike/WuhanMap/Data/wuhan-sample-300m.osm";
            string xml = File.ReadAllText(osmPath);
            var data = OsmParser.Parse(xml);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "WuhanSample";

            var root = new GameObject("WuhanMapRoot");
            var buildingsRoot = new GameObject("Buildings");
            buildingsRoot.transform.SetParent(root.transform, false);
            var roadsRoot = new GameObject("Roads");
            roadsRoot.transform.SetParent(root.transform, false);

            // Simple URP-compatible materials
            var wallMat = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            wallMat.color = new Color(0.75f, 0.72f, 0.68f);
            var roofMat = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            roofMat.color = new Color(0.55f, 0.5f, 0.45f);
            var roadMat = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            roadMat.color = new Color(0.25f, 0.25f, 0.28f);

            IWuhanTerrain terrain = new WuhanFlatTerrain();

            int buildingCount = 0, landmarkCount = 0;
            foreach (var b in data.buildings)
            {
                var go = WuhanBuildingGenerator.Generate(b, buildingsRoot.transform,
                    OriginLon, OriginLat, 0f, wallMat, roofMat);
                if (go != null)
                {
                    buildingCount++;
                    if (go.GetComponent<WuhanBuildingInfo>().isLandmark) landmarkCount++;
                }
            }

            int roadCount = 0;
            foreach (var r in data.roads)
            {
                if (WuhanRoadGenerator.Generate(r, roadsRoot.transform, OriginLon, OriginLat, terrain, roadMat) != null)
                    roadCount++;
            }

            // Ground plane (flat placeholder; replaced by DEM terrain later)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground_Placeholder";
            ground.transform.SetParent(root.transform, false);
            ground.transform.localScale = new Vector3(60, 1, 60);
            var groundMat = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
            groundMat.color = new Color(0.4f, 0.45f, 0.4f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

            // OSM attribution object (wired to UI in a later phase)
            var attr = new GameObject("OSM_Attribution");
            attr.transform.SetParent(root.transform, false);
            attr.AddComponent<OsmAttribution>().text = "© OpenStreetMap contributors (ODbL)";

            // Lighting: single directional + ambient (mobile-friendly)
            var sun = new GameObject("Sun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[WuhanMap] Scene built: {buildingCount} buildings ({landmarkCount} landmarks), {roadCount} roads.");
            foreach (var w in data.warnings) Debug.LogWarning("[WuhanMap] " + w);
        }
    }

    /// <summary>Carries the OSM attribution text. UI wiring comes later.</summary>
    public sealed class OsmAttribution : MonoBehaviour
    {
        public string text = "© OpenStreetMap contributors";
    }
}
