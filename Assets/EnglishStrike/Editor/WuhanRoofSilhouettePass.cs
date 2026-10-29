using System;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Five-tier tower roof silhouette enhancement. Follows the same ring
    /// dimensions as WuhanStreetVisualPass.CreateCurvedEaves. This is an authored
    /// visual study, not a surveyed reproduction of Huanghelou's roof system.
    /// Generates two persistent meshes per tier: pitched glazed tile ribs and
    /// four curved raised hip ridges. No colliders or gameplay components.
    /// </summary>
    public static class WuhanRoofSilhouettePass
    {
        const string Path = "Assets/EnglishStrike/Generated/WuhanLookDev/";
        static readonly float[] TierWidths = { 29f, 26.2f, 23.5f, 21f, 18.2f };
        const int RibsPerSide = 17;
        const int RadialSteps = 18;

        static Material Mat(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Path + name + ".mat");
            if (!m) throw new InvalidOperationException("Missing Wuhan material: " + name);
            return m;
        }

        public static void Build(Transform visualRoot)
        {
            if (!visualRoot) throw new ArgumentNullException(nameof(visualRoot));
            var tower = visualRoot.Find("Huanghelou_FiveTier_Landmark_Proxy");
            if (!tower) throw new InvalidOperationException("Missing five-tier landmark proxy.");
            var glaze = Mat("Tower_GlazedGold");
            var dark = Mat("Tower_Roof_Underside");
            for (int level = 0; level < TierWidths.Length; level++)
            {
                var floor = tower.Find("Tower_Level_" + (level + 1));
                if (!floor) throw new InvalidOperationException("Missing roof tier " + (level + 1));
                var previous = floor.Find("Wuhan_Roof_Silhouette_Detail");
                if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                var detail = new GameObject("Wuhan_Roof_Silhouette_Detail").transform;
                detail.SetParent(floor, false);
                float half = TierWidths[level] * .5f;
                float inner = half - .45f, outer = half + 2.15f;
                var tiles = Save("Tier" + (level + 1) + "_CurvedTileRibs", BuildTileRibs(inner, outer));
                var ridges = Save("Tier" + (level + 1) + "_CurvedHipRidges", BuildHipRidges(inner, outer));
                Place("GoldRoof_TileRibs", detail, tiles, glaze);
                Place("Raised_HipRidges", detail, ridges, dark);
            }
            Debug.Log("ES_WUHAN_ROOF: generated five tile-rib meshes and five hip-ridge meshes.");
        }

        static Mesh Save(string name, Mesh generated)
        {
            string file = Path + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if (!old)
            {
                AssetDatabase.CreateAsset(generated, file);
                return generated;
            }
            EditorUtility.CopySerialized(generated, old);
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(old);
            return old;
        }

        static void Place(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.isStatic = true;
        }

        // Matches the authored four-ring roof but smooths the radial gradients.
        // The final ring at outer is a vertical upturn, so only the topmost
        // outward-facing surface (inner->outer) is sampled for visible relief.
        public static Vector3 RoofPoint(float inner, float outer,
            int face, float u, float radius01, float lift = 0)
        {
            if (inner <= 1 || outer <= inner) throw new ArgumentOutOfRangeException(nameof(inner));
            if (face < 0 || face > 3) throw new ArgumentOutOfRangeException(nameof(face));
            u = Mathf.Clamp01(u);
            radius01 = Mathf.Clamp01(radius01);
            float radius, y;
            if (radius01 < .46f)
            {
                float t = radius01 / .46f;
                radius = Mathf.Lerp(inner * .42f, inner, t);
                y = Mathf.Lerp(9.25f, 7.75f, t);
            }
            else
            {
                float t = (radius01 - .46f) / .54f;
                radius = Mathf.Lerp(inner, outer, t);
                y = Mathf.Lerp(7.75f, 6.75f, t);
            }
            // Original roof's outer corner at 7.15 with a 1.6 metre uplift.
            // A tapered rise at the edge visibly curls the roof corners.
            float corner = Mathf.Pow(Mathf.Abs(u - .5f) * 2, 6);
            float edgeRise = .40f + 1.6f * corner;
            y += Mathf.SmoothStep(0f, edgeRise, Mathf.InverseLerp(.82f, 1f, radius01));
            y += lift;
            switch (face)
            {
                case 0: return new Vector3(Mathf.Lerp(-radius, radius, u), y, -radius);
                case 1: return new Vector3(radius, y, Mathf.Lerp(-radius, radius, u));
                case 2: return new Vector3(Mathf.Lerp(radius, -radius, u), y, radius);
                default: return new Vector3(-radius, y, Mathf.Lerp(radius, -radius, u));
            }
        }

        /// <summary>
        /// Concave ceramic tile ribs appear as slim rolled roof ridges, with a
        /// height taper so the roof is not a flat uninterrupted gold surface.
        /// 4 * 17 strips per tier, 18 subdivisions per strip, single MeshRenderer.
        /// </summary>
        public static Mesh BuildTileRibs(float inner, float outer)
        {
            int strips = 4 * RibsPerSide;
            int perStrip = (RadialSteps + 1) * 3;
            var vertices = new Vector3[strips * perStrip];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[strips * RadialSteps * 12];
            int tri = 0;
            for (int side = 0; side < 4; side++)
            for (int rib = 0; rib < RibsPerSide; rib++)
            {
                int strip = side * RibsPerSide + rib;
                float u = (rib + .5f) / RibsPerSide;
                float transverse = .20f / outer;
                for (int step = 0; step <= RadialSteps; step++)
                {
                    float radial = step / (float)RadialSteps;
                    float taper = Mathf.Sin(radial * Mathf.PI) * .045f;
                    int start = strip * perStrip + step * 3;
                    vertices[start] = RoofPoint(inner, outer, side,
                        Mathf.Clamp01(u - transverse), radial, .032f + taper);
                    vertices[start + 1] = RoofPoint(inner, outer, side, u, radial, .106f + taper);
                    vertices[start + 2] = RoofPoint(inner, outer, side,
                        Mathf.Clamp01(u + transverse), radial, .032f + taper);
                    for (int j = 0; j < 3; j++)
                        uv[start + j] = new Vector2(u * 6f + j * .07f, radial * 4f);
                    if (step == RadialSteps) continue;
                    int next = start + 3;
                    // Duplicate orientation for far/corner cameras? No, the tile
                    // ribs are outside-facing top surfaces only. Geometry's
                    // winding is oriented upward using vertex position.
                    int[] stripIndices = {start, next, start + 1,
                        start + 1, next, next + 1,
                        start + 1, next + 1, start + 2,
                        start + 2, next + 1, next + 2};
                    for (int t = 0; t < stripIndices.Length; t += 3)
                    {
                        int a = stripIndices[t], b = stripIndices[t + 1], c = stripIndices[t + 2];
                        var normal = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                        // When the authored corner curves flip the order, orient
                        // every triangle toward the sky before saving.
                        if (normal.y < 0) { int x = b; b = c; c = x; }
                        triangles[tri++] = a; triangles[tri++] = b; triangles[tri++] = c;
                    }
                }
            }
            var mesh = new Mesh { name = "Huanghelou_RoofTileRibs" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Four raised hip ridges follow the roof corners, not cube beams.</summary>
        public static Mesh BuildHipRidges(float inner, float outer)
        {
            const int corners = 4, steps = 24, profileSides = 6;
            int ring = profileSides + 1;
            var vertices = new Vector3[corners * (steps + 1) * ring];
            var uv = new Vector2[vertices.Length];
            var indices = new int[corners * steps * profileSides * 6];
            int index = 0;
            for (int side = 0; side < corners; side++)
            for (int step = 0; step <= steps; step++)
            {
                float radial = step / (float)steps;
                Vector3 center = RoofPoint(inner, outer, side, 0, radial, .19f);
                float ahead = Mathf.Min(1, radial + .002f);
                Vector3 tangent = (RoofPoint(inner, outer, side, 0, ahead) -
                    RoofPoint(inner, outer, side, 0, Mathf.Max(0, radial - .002f))).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                Vector3 up = Vector3.Cross(tangent, right).normalized;
                for (int k = 0; k <= profileSides; k++)
                {
                    float theta = k / (float)profileSides * Mathf.PI * 2;
                    float w = .105f * (1 - radial * .25f);
                    var p = center + right * (Mathf.Cos(theta) * w) + up * (Mathf.Sin(theta) * w);
                    int vi = side * (steps + 1) * ring + step * ring + k;
                    vertices[vi] = p;
                    uv[vi] = new Vector2(k / (float)profileSides, radial * 3);
                    if (step == steps || k == profileSides) continue;
                    int n = vi + ring;
                    indices[index++] = vi; indices[index++] = vi + 1; indices[index++] = n;
                    indices[index++] = vi + 1; indices[index++] = n + 1; indices[index++] = n;
                }
            }
            var mesh = new Mesh { name = "Huanghelou_RaisedHipRidges" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
