using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.Editor
{
    public static class WuhanPhotoReview
    {
        const string Art = "Assets/EnglishStrike/ArtSource/WuhanArchitecture/PhotoReference/";
        const string Source = "Assets/EnglishStrike/Generated/WindowsWuhanRiver.unity";
        const string Scene = "Assets/EnglishStrike/Generated/WindowsWuhanPhotoReview.unity";

        [MenuItem("English Strike/Windows Local/Build Photo Reference Pass")]
        public static void PrepareAndBuild()
        {
            var scene = EditorSceneManager.OpenScene(Source);
            RefineTower(GameObject.Find(WuhanHuanghelouModelPass.VisualRoot).transform);
            RefineBridge(GameObject.Find("武汉长江大桥").transform);
            Daylight();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, Scene, true)) throw new IOException(Scene);
            AssetDatabase.SaveAssets();
            Build();
        }

        public static void Build() => LocalWindowsWorkflow.BuildWindows(Scene, "Builds/WindowsWuhanPhotoReview",
            "English Strike First Person Review", FirstPersonRifleReview.Notices +
            "Daylight HDRI: Kloppenheim 05 (Pure Sky), Greg Zaal and Jarod Guest, CC0 https://polyhaven.com/a/kloppenheim_05_puresky\n",
            BuildOptions.None);

        static void RefineTower(Transform tower)
        {
            var exterior = tower.Find("Huanghelou Exterior");
            var hall = tower.Find("Huanghelou_First_Floor");
            var previousRoof = exterior.GetComponentsInChildren<MeshRenderer>().First(r => r.name.Contains("CurvedGlazedRoof")).sharedMaterial;
            var glaze = Mat("暖橙色琉璃瓦", previousRoof, new Color(.86f, .64f, .43f), .34f);
            var timber = Mat("朱砂旧漆", null, new Color(.52f, .222f, .151f), .27f);
            var stone = Mat("浅色石座", null, new Color(.64f, .60f, .50f), .22f);
            var ochre = Mat("琉璃收边", null, new Color(.52f, .245f, .078f), .34f);
            var shadow = Mat("檐底深色木料", null, new Color(.152f, .102f, .071f), .24f);
            var panes = Mat("花格窗暗面", null, new Color(.103f, .132f, .114f), .29f);
            var red = Mat("灯笼朱红", null, new Color(.68f, .09f, .055f), .36f);
            foreach (var renderer in exterior.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.name.Contains("CurvedGlazedRoof")) renderer.sharedMaterial = glaze;
                else if (renderer.name.Contains("TopCrown") || renderer.name.Contains("TopSpire")) renderer.enabled = false;
                else if (renderer.name.Contains("Pillars") || renderer.name.Contains("Baluster")) renderer.sharedMaterial = timber;
                else if (renderer.name.Contains("Galleries")) renderer.sharedMaterial = panes;
            }
            var old = hall.GetComponent<MeshRenderer>();
            old.sharedMaterials = old.sharedMaterials.Select(m => m.name == "Tower_Red_Lacquer" ? timber : m).ToArray();
            var detail = new Parts(tower, "黄鹤楼照片细节");
            float[] radii = { 17.25f, 15.525f, 13.8f, 11.845f, 10.35f };
            var canopy = new CurvedRoofs();
            for (int level = 0; level < radii.Length; level++)
            {
                float radius = radii[level], y = 9.65f + level * 8.25f;
                for (int side = 0; side < 4; side++)
                {
                    var angle = Quaternion.Euler(0, side * 90f, 0);
                    for (int bay = -1; bay <= 1; bay++)
                    {
                        bool center = bay == 0;
                        float offset = bay * radius * .54f;
                        float half = radius * (center ? .36f : .25f);
                        float edge = radius * (center ? 1.03f : .89f);
                        canopy.Add(angle, offset, half, radius * .70f, edge, y + (center ? .15f : -.12f),
                            center ? 1.75f : 1.18f, detail, ochre, shadow);
                    }
                }
            }
            SaveRenderer(tower, "层叠起翘瓦檐", canopy.Finish(), glaze);
            const float spring = 44.72f;
            var cap = new CurvedRoofs();
            for (int side = 0; side < 4; side++)
                cap.Add(Quaternion.Euler(0, 90 * side, 0), 0, 3.45f, .34f, 3.82f,
                    spring, .75f, detail, ochre, shadow, 2.12f);
            SaveRenderer(tower, "攒尖屋顶", cap.Finish(), glaze);
            detail.Round(new Vector3(0, 48.12f, 0), new Vector3(2.05f, 1.82f, 2.05f), ochre);
            detail.Round(new Vector3(0, 49.44f, 0), new Vector3(1.23f, 1.16f, 1.23f), ochre);
            detail.Round(new Vector3(0, 50.26f, 0), new Vector3(.67f, .78f, .67f), red);

            foreach (float x in new[] { -9.7f, -5.4f, -2.1f, 2.1f, 5.4f, 9.7f })
            {
                detail.Beam(new Vector3(x, 7.14f, -13.41f), new Vector3(x, 6.02f, -13.41f), .075f, shadow);
                detail.Round(new Vector3(x, 5.76f, -13.41f), new Vector3(1.02f, .74f, .91f), red);
                detail.Box(new Vector3(x, 5.27f, -13.41f), new Vector3(.12f, .35f, .12f), ochre);
            }
            foreach (int sign in new[] { -1, 1 })
            {
                for (int i = 0; i < 6; i++)
                    detail.Box(new Vector3(sign * (5.5f + i * 1.79f), 4.04f, -16.25f), new Vector3(.23f, 1.39f, .33f), stone);
                detail.Box(new Vector3(sign * 10.15f, 4.34f, -16.21f), new Vector3(10.8f, .16f, .36f), stone);
                detail.Box(new Vector3(sign * 10.15f, 3.70f, -16.21f), new Vector3(10.8f, .14f, .34f), stone);
            }
            detail.Box(new Vector3(0, 40.7f, -9.58f), new Vector3(4.97f, 1.52f, .20f), timber);
            var upper = GameObject.CreatePrimitive(PrimitiveType.Quad);
            upper.name = "高层黄鹤楼主匾";
            upper.transform.SetParent(tower, false);
            upper.transform.localPosition = new Vector3(0, 40.69f, -9.69f);
            upper.transform.localScale = new Vector3(4.77f, 1.36f, 1);
            UnityEngine.Object.DestroyImmediate(upper.GetComponent<Collider>());
            upper.GetComponent<Renderer>().sharedMaterial = hall.Find("黄鹤楼").GetComponent<Renderer>().sharedMaterial;
            detail.Finish();
        }

        static void RefineBridge(Transform bridge)
        {
            var renderer = bridge.GetComponent<MeshRenderer>();
            var filter = bridge.GetComponent<MeshFilter>();
            var cleaned = UnityEngine.Object.Instantiate(filter.sharedMesh);
            var vertices = cleaned.vertices;
            for (int s = 0; s < cleaned.subMeshCount; s++)
            {
                var original = cleaned.GetTriangles(s);
                var remaining = new List<int>();
                for (int i = 0; i < original.Length; i += 3)
                {
                    bool tower = true;
                    for (int point = 0; point < 3; point++)
                    {
                        var v = vertices[original[i + point]];
                        tower &= Mathf.Abs(v.x) > 6f && (v.z < -.15f || v.z > 203.9f) && v.y > -1f;
                    }
                    if (!tower) for (int point = 0; point < 3; point++) remaining.Add(original[i + point]);
                }
                cleaned.SetTriangles(remaining, s);
            }
            filter.sharedMesh = Save("桥体保留段", cleaned);
            var steel = Mat("钢桁架灰绿涂装", null, new Color(.20f, .225f, .19f), .31f);
            var limestone = Mat("桥头堡米灰石材", null, new Color(.58f, .53f, .423f), .23f);
            var joints = Mat("石材灰缝", null, new Color(.43f, .397f, .325f), .17f);
            var dark = Mat("桥头窗洞", null, new Color(.085f, .10f, .081f), .31f);
            var lamp = Mat("桥面灯杆", null, new Color(.75f, .76f, .67f), .23f);
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m.name == "Weathered bridge steel" ? steel : m).ToArray();
            var detail = new Parts(bridge, "桥头堡与引桥细节");
            var roofs = new CurvedRoofs();
            foreach (float end in new[] { -3f, 207f })
            foreach (float x in new[] { -8.6f, 8.6f })
            {
                detail.Box(new Vector3(x, 5.85f, end), new Vector3(4.75f, 13.15f, 4.69f), limestone);
                for (int i = 1; i < 14; i++)
                    detail.Box(new Vector3(x, i * .86f, end), new Vector3(4.774f, .026f, 4.713f), joints);
                detail.Box(new Vector3(x, 12.46f, end), new Vector3(5.32f, .42f, 5.26f), limestone);
                detail.Box(new Vector3(x, 12.92f, end), new Vector3(5.83f, .42f, 5.68f), limestone);
                detail.Box(new Vector3(x, 16.4f, end), new Vector3(5.65f, .43f, 5.53f), joints);
                for (int side = 0; side < 4; side++)
                {
                    var q = Quaternion.Euler(0, side * 90, 0);
                    Vector3 origin = new Vector3(x, 0, end);
                    foreach (float s in new[] { -1.95f, 1.95f })
                        detail.Box(origin + q * new Vector3(s, 14.75f, 2.01f), new Vector3(.60f, 3.72f, .62f), limestone, q);
                    foreach (float y in new[] { 3.2f, 6.7f, 10.07f })
                    {
                        detail.Box(origin + q * new Vector3(0, y, 2.36f), new Vector3(.91f, 1.32f, .067f), dark, q);
                        detail.Box(origin + q * new Vector3(0, y - .69f, 2.42f), new Vector3(1.16f, .12f, .2f), limestone, q);
                        detail.Box(origin + q * new Vector3(0, y, 2.418f), new Vector3(.065f, 1.28f, .048f), lamp, q);
                    }
                    roofs.Add(q, 0, 2.73f, .17f, 2.76f, 16.57f, .31f, detail, limestone, joints, 1.63f, origin);
                }
                detail.Round(new Vector3(x, 18.53f, end), new Vector3(.52f, .72f, .52f), limestone);
            }
            SaveRenderer(bridge, "桥头堡四坡亭顶", roofs.Finish(), limestone);
            foreach (float x in new[] { -7.4f, 7.4f })
            {
                for (int i = 0; i < 24; i++)
                {
                    float z = 2 + i * 8.6f;
                    detail.Beam(new Vector3(x, 12.73f, z), new Vector3(x, 16.27f, z), .105f, lamp);
                    detail.Beam(new Vector3(x, 16.27f, z), new Vector3(x * .83f, 16.52f, z), .087f, lamp);
                    detail.Box(new Vector3(x * .81f, 16.49f, z), new Vector3(.44f, .10f, .20f), lamp);
                }
                detail.Box(new Vector3(x, 13.28f, 102), new Vector3(.14f, .18f, 204), lamp);
                for (int i = 1; i < 302; i++)
                    detail.Box(new Vector3(x, 12.98f, i * .675f), new Vector3(.12f, .64f, .105f), lamp);
            }
            for (int i = 0; i < 18; i++)
            foreach (float x in new[] { -6.9f, 6.9f })
            {
                float a = Mathf.PI * i / 18, b = Mathf.PI * (i + 1) / 18;
                Vector3 first = new Vector3(x, 4 + 7.3f * Mathf.Sin(a), -17 + 10 * Mathf.Cos(a));
                Vector3 last = new Vector3(x, 4 + 7.3f * Mathf.Sin(b), -17 + 10 * Mathf.Cos(b));
                detail.Beam(first, last, .76f, limestone);
            }
            SaveRenderer(bridge, "引桥拱肩连续石面", ArchSpandrels(), limestone);
            detail.Box(new Vector3(0, 12.35f, -17), new Vector3(14.7f, .73f, 23f), limestone);
            detail.Finish();
        }

        static Mesh ArchSpandrels()
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            foreach (float x in new[] { -7.37f, -6.43f, 6.43f, 7.37f })
            for (int i = 0; i < 32; i++)
            {
                float a = Mathf.PI * i / 32, b = Mathf.PI * (i + 1) / 32;
                float near = -17 + 10 * Mathf.Cos(a), far = -17 + 10 * Mathf.Cos(b);
                int at = points.Count;
                points.Add(new Vector3(x, 4.11f + 7.3f * Mathf.Sin(a), near));
                points.Add(new Vector3(x, 4.11f + 7.3f * Mathf.Sin(b), far));
                points.Add(new Vector3(x, 12.18f, far));
                points.Add(new Vector3(x, 12.18f, near));
                faces.AddRange(new[] { at, at + 1, at + 2, at, at + 2, at + 3 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        static void Daylight()
        {
            string path = Art + "Daylight.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!sky) { sky = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(sky, path); }
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Daylight.hdr"));
            sky.SetFloat("_Exposure", .76f);
            sky.SetFloat("_Rotation", 178);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientSkyColor = new Color(.62f, .69f, .78f);
            RenderSettings.ambientEquatorColor = new Color(.45f, .49f, .52f);
            RenderSettings.fogColor = new Color(.62f, .72f, .78f);
            RenderSettings.fogDensity = .0030f;
            if (RenderSettings.sun)
            {
                RenderSettings.sun.transform.rotation = Quaternion.Euler(39, -31, 0);
                RenderSettings.sun.intensity = 1.08f;
                RenderSettings.sun.color = new Color(1f, .938f, .829f);
                RenderSettings.sun.shadowStrength = .66f;
            }
        }

        static Material Mat(string name, Material basis, Color color, float smoothness)
        {
            string path = Art + name + ".mat";
            var result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!result)
            {
                result = basis ? new Material(basis) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(result, path);
            }
            result.SetColor("_BaseColor", color);
            result.SetFloat("_Smoothness", smoothness);
            result.SetFloat("_Cull", 0);
            EditorUtility.SetDirty(result);
            return result;
        }

        static Mesh Save(string name, Mesh mesh)
        {
            string path = Art + name + ".asset";
            mesh.name = name;
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, old);
            EditorUtility.SetDirty(old);
            UnityEngine.Object.DestroyImmediate(mesh);
            return old;
        }

        static void SaveRenderer(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = Save(name, mesh);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.isStatic = true;
        }

        sealed class CurvedRoofs
        {
            readonly List<Vector3> vertices = new();
            readonly List<Vector2> uv = new();
            readonly List<int> indices = new();
            public void Add(Quaternion side, float offset, float half, float inner, float outer, float y, float tip,
                Parts detail, Material ridge, Material wood, float slope = 1.14f, Vector3 origin = default)
            {
                const int across = 27, down = 7;
                int start = vertices.Count;
                Vector3 previous = Vector3.zero;
                for (int row = 0; row <= down; row++)
                for (int cell = 0; cell <= across; cell++)
                {
                    float v = row / (float)down, u = cell / (float)across, end = Mathf.Abs(2 * u - 1);
                    float h = y + (1 - Mathf.Sqrt(v)) * slope + Mathf.Pow(end, 5) * Mathf.Pow(v, 1.7f) * tip;
                    var point = origin + side * new Vector3(offset + (u * 2 - 1) * half * Mathf.Lerp(.72f, 1f, v), h,
                        Mathf.Lerp(inner, outer - .31f * end * end, v));
                    vertices.Add(point);
                    uv.Add(new Vector2(u * 1.9f, v));
                    if (row == down && cell > 0)
                    {
                        detail.Beam(previous, point, .115f, ridge);
                        detail.Beam(previous - Vector3.up * .14f, point - Vector3.up * .14f, .10f, wood);
                    }
                    previous = point;
                    if (row == 0 || cell == 0) continue;
                    int p = start + row * (across + 1) + cell;
                    indices.Add(p - across - 2); indices.Add(p - 1); indices.Add(p);
                    indices.Add(p - across - 2); indices.Add(p); indices.Add(p - across - 1);
                }
            }
            public Mesh Finish()
            {
                var result = new Mesh { indexFormat = IndexFormat.UInt32 };
                result.SetVertices(vertices); result.SetUVs(0, uv); result.SetTriangles(indices, 0);
                result.RecalculateNormals(); result.RecalculateTangents();
                return result;
            }
        }

        sealed class Parts
        {
            readonly Transform root;
            readonly string name;
            readonly Dictionary<Material, WuhanStreetPolish.BoxMeshBatch> groups = new();
            public Parts(Transform root, string name) { this.root = root; this.name = name; }
            public void Box(Vector3 pos, Vector3 size, Material mat, Quaternion rot = default)
            {
                if (!groups.TryGetValue(mat, out var batch)) groups[mat] = batch = new WuhanStreetPolish.BoxMeshBatch();
                batch.AddBox(pos, size, rot == default ? Quaternion.identity : rot);
            }
            public void Beam(Vector3 a, Vector3 b, float size, Material mat)
            {
                var dir = b - a;
                Box((a + b) / 2, new Vector3(size, size, dir.magnitude + .035f), mat,
                    Quaternion.LookRotation(dir, Mathf.Abs(dir.normalized.y) > .95f ? Vector3.right : Vector3.up));
            }
            public void Round(Vector3 p, Vector3 scale, Material material)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                obj.name = "球形装饰";
                obj.transform.SetParent(root, false);
                obj.transform.localPosition = p;
                obj.transform.localScale = scale;
                UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
                obj.GetComponent<Renderer>().sharedMaterial = material;
            }
            public void Finish()
            {
                var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                var parts = groups.Values.Select(g => new CombineInstance { mesh = g.Finish() }).ToArray();
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(parts, false, false);
                foreach (var part in parts) UnityEngine.Object.DestroyImmediate(part.mesh);
                go.GetComponent<MeshFilter>().sharedMesh = Save(name, mesh);
                go.GetComponent<MeshRenderer>().sharedMaterials = groups.Keys.ToArray();
                go.isStatic = true;
            }
        }
    }
}
