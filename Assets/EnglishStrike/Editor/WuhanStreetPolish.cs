using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Optional geometry polish for the generated Wuhan training street.
    /// Explicitly avoids colliders, NavMesh rebakes and gameplay component edits.
    /// Assets are authored as persistent meshes so Unity may batch static renderers.
    /// </summary>
    public static class WuhanStreetPolish
    {
        const string Output = "Assets/EnglishStrike/Generated/WuhanLookDev/";
        static Material Get(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Output + name + ".mat");
            if (!material) throw new InvalidOperationException("Generate Wuhan material first: " + name);
            return material;
        }

        public static void Build(Transform root)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            var polish = new GameObject("Wuhan_Visual_Polish").transform;
            polish.SetParent(root, false);
            ReworkSnakeHill(root, polish);
            ReworkTreeCrowns(root, polish);
            AddStreetFurniture(polish);
            AddRoofBracketMeshes(root, polish);
        }

        public static Mesh BuildHillMesh(int xSegments = 44, int zSegments = 26)
        {
            if (xSegments < 2 || zSegments < 2) throw new ArgumentOutOfRangeException();
            var vertices = new Vector3[(xSegments + 1) * (zSegments + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[xSegments * zSegments * 6];
            for (int zi = 0; zi <= zSegments; zi++)
            for (int xi = 0; xi <= xSegments; xi++)
            {
                float u = xi / (float)xSegments, v = zi / (float)zSegments;
                float x = Mathf.Lerp(-47f, 47f, u);
                float z = Mathf.Lerp(-15f, 21f, v);
                float rise = Mathf.Sin(Mathf.PI * v);
                float height = Mathf.Pow(Mathf.Max(0, rise), 1.25f) *
                    (3.7f + 1.6f * Mathf.Cos(x * .093f) + .62f * Mathf.Sin(x * .33f + z * .16f));
                int index = zi * (xSegments + 1) + xi;
                vertices[index] = new Vector3(x, Mathf.Max(.04f, height), z);
                uv[index] = new Vector2(u * 8f, v * 4f);
            }
            int t = 0;
            for (int z = 0; z < zSegments; z++)
            for (int x = 0; x < xSegments; x++)
            {
                int a = z * (xSegments + 1) + x;
                int b = a + 1, c = a + xSegments + 1, d = c + 1;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
            }
            var mesh = new Mesh { name = "SnakeHill_Organic_Surface" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh SaveMesh(string name, Mesh generated)
        {
            string path = Output + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!old)
            {
                AssetDatabase.CreateAsset(generated, path);
                return generated;
            }
            EditorUtility.CopySerialized(generated, old);
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(old);
            return old;
        }

        static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material mat, Vector3 offset)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        static void ReworkSnakeHill(Transform root, Transform polish)
        {
            var old = root.Find("SnakeHill_Landmark_Horizon");
            if (old)
            {
                foreach (var renderer in old.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.enabled = false; // only visualization; no hill collision ever existed.
            }
            var mesh = SaveMesh("SnakeHill_Organic_Surface", BuildHillMesh());
            MeshObject("SnakeHill_Mesh_Surface", polish, mesh,
                Get("Hill_Foliage"), new Vector3(0, 0, 66));
            // The landmark must read from a street-level camera; add notional
            // low-profile shrubs, not billboard art or a claimed real DEM.
            var leaves = Get("Hill_Foliage");
            for (int i = 0; i < 18; i++)
            {
                float x = -43 + (i * 59 % 89);
                float z = 56 + (i * 17 % 22);
                float y = 1.35f + Mathf.Abs(Mathf.Sin(i * 1.73f)) * .65f;
                Primitive("FarShrub_" + i, polish, PrimitiveType.Sphere,
                    new Vector3(x, y, z), new Vector3(3.0f, 2.1f, 3.1f), leaves);
            }
        }

        static GameObject Primitive(string name, Transform parent, PrimitiveType shape,
            Vector3 center, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = scale;
            var collider = go.GetComponent<Collider>();
            if (collider) UnityEngine.Object.DestroyImmediate(collider);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.isStatic = true;
            return go;
        }

        static void ReworkTreeCrowns(Transform root, Transform polish)
        {
            var trees = root.Find("Urban_Trees");
            if (!trees) return;
            var foliage = Get("Hill_Foliage");
            foreach (Transform tree in trees)
            {
                foreach (Transform child in tree)
                    if (child.name == "Canopy" || child.name == "Understory")
                    {
                        var renderer = child.GetComponent<MeshRenderer>();
                        if (renderer) renderer.enabled = false;
                    }
                // Clusters of overlapping rounded crowns avoid rectangular hedges;
                // safe noninteractive renderers, with a reproducible distribution.
                for (int cluster = 0; cluster < 4; cluster++)
                {
                    float theta = cluster * Mathf.PI * .5f;
                    var offset = new Vector3(Mathf.Sin(theta) * .68f,
                        4.1f + (cluster % 2) * .4f,
                        Mathf.Cos(theta) * .58f);
                    var sphere = Primitive("RoundCrown_" + cluster, polish,
                        PrimitiveType.Sphere, tree.position + offset,
                        new Vector3(1.5f, 1.72f, 1.35f), foliage);
                    sphere.transform.rotation = Quaternion.Euler(0, cluster * 51, cluster * 11);
                }
            }
        }

        static void AddStreetFurniture(Transform polish)
        {
            var white = Get("Road_White_Mark");
            var metal = Get("Metal_Dark");
            var stone = Get("Stone_Edge");
            var shrub = Get("Hill_Foliage");

            // Real street language: a pedestrian crossing, alternating bollards,
            // planted tree bases, and traffic signal masts; all nonblocking.
            for (int stripe = 0; stripe < 12; stripe++)
            {
                Primitive("Zebra_" + stripe, polish, PrimitiveType.Cube,
                    new Vector3(-10.7f + stripe * 1.95f, .081f, 1.0f),
                    new Vector3(1.12f, .006f, 2.45f), white);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -18f + i * 10.2f;
                    Primitive("Bollard_" + side + "_" + i, polish, PrimitiveType.Cylinder,
                        new Vector3(side * 12.55f, .55f, z),
                        new Vector3(.15f, .52f, .15f), metal);
                    Primitive("Reflector_" + side + "_" + i, polish, PrimitiveType.Cylinder,
                        new Vector3(side * 12.55f, 1.05f, z),
                        new Vector3(.157f, .038f, .157f), white);
                    Primitive("Planter_" + side + "_" + i, polish, PrimitiveType.Cube,
                        new Vector3(side * 15.1f, .39f, z + 3.0f),
                        new Vector3(1.4f, .42f, 1.35f), stone);
                    Primitive("PlanterGreen_" + side + "_" + i, polish, PrimitiveType.Sphere,
                        new Vector3(side * 15.1f, .89f, z + 3f),
                        new Vector3(1.2f, .86f, 1.10f), shrub);
                }
            }
        }

        static void AddRoofBracketMeshes(Transform root, Transform polish)
        {
            var tower = root.Find("Huanghelou_FiveTier_Landmark_Proxy");
            if (!tower) return;
            var red = Get("Tower_Red_Lacquer");
            var gold = Get("Tower_GlazedGold");
            for (int level = 0; level < 5; level++)
            {
                var floor = tower.Find("Tower_Level_" + (level + 1));
                if (!floor) continue;
                float width = new[] { 29f, 26.2f, 23.5f, 21f, 18.2f }[level];
                var batch = new BoxMeshBatch();
                for (int face = 0; face < 4; face++)
                for (int tooth = -7; tooth <= 7; tooth++)
                {
                    float dist = tooth * width / 16f;
                    var point = new Vector3(dist, 6.09f, width * .5f - .35f);
                    // Procedural corner/side eave brackets are authored as one
                    // mesh per floor, not 60 individual renderers.
                    Quaternion rotation = Quaternion.Euler(0, face * 90f, 0);
                    batch.AddBox(rotation * point, new Vector3(.29f, .35f, .80f), rotation);
                    batch.AddBox(rotation * (point + new Vector3(0, -.28f, -.16f)),
                        new Vector3(.46f, .19f, .39f), rotation);
                }
                var mesh = SaveMesh("Huanghelou_EaveBrackets_L" + (level + 1), batch.Finish());
                MeshObject("DetailedRoof_EaveBrackets", floor, mesh, red, Vector3.zero);
                var crest = new BoxMeshBatch();
                crest.AddBox(new Vector3(0, 9.32f, 0), new Vector3(width * .18f, .19f, .23f),
                    Quaternion.identity);
                var ridge = SaveMesh("Huanghelou_Ridge_L" + (level + 1), crest.Finish());
                MeshObject("Gold_Ridge_Cap", floor, ridge, gold, Vector3.zero);
            }
        }

        /// <summary>Combines boxes with face normals into one static decoration mesh.</summary>
        public sealed class BoxMeshBatch
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector3> normals = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            static readonly Vector3[] Normal = {
                Vector3.forward, Vector3.back, Vector3.right,
                Vector3.left, Vector3.up, Vector3.down
            };

            public void AddBox(Vector3 center, Vector3 size, Quaternion rotation)
            {
                for (int face = 0; face < 6; face++)
                {
                    var normal = Normal[face];
                    Vector3 axisA = face < 2 ? Vector3.right :
                        face < 4 ? Vector3.forward : Vector3.right;
                    Vector3 axisB = face < 4 ? Vector3.up : Vector3.forward;
                    var extent = Vector3.Scale(size, new Vector3(
                        Mathf.Abs(axisA.x) + Mathf.Abs(axisB.x) + Mathf.Abs(normal.x),
                        Mathf.Abs(axisA.y) + Mathf.Abs(axisB.y) + Mathf.Abs(normal.y),
                        Mathf.Abs(axisA.z) + Mathf.Abs(axisB.z) + Mathf.Abs(normal.z)));
                    Vector3 front = Vector3.Scale(normal, extent) * .5f;
                    Vector3 right = Vector3.Scale(axisA, extent) * .5f;
                    Vector3 up = Vector3.Scale(axisB, extent) * .5f;
                    int start = vertices.Count;
                    vertices.Add(center + rotation * (front - right - up));
                    vertices.Add(center + rotation * (front + right - up));
                    vertices.Add(center + rotation * (front + right + up));
                    vertices.Add(center + rotation * (front - right + up));
                    for (int i = 0; i < 4; i++) normals.Add(rotation * normal);
                    uvs.Add(Vector2.zero); uvs.Add(Vector2.right);
                    uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                    // Both side orientations would otherwise be wrong for +/-Z,
                    // +/-X and +/-Y if all faces shared a winding.
                    bool reverse = face == 1 || face == 2 || face == 5;
                    if (reverse)
                    {
                        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
                        triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
                    }
                    else
                    {
                        triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                        triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
                    }
                }
            }

            public Mesh Finish()
            {
                var mesh = new Mesh { name = "WuhanVisual_BatchedDecoration" };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
