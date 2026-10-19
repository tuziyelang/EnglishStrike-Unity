// Wuhan map: building footprint -> 3D block mesh.
// Handles concave polygons via ear clipping. Generates: top, bottom, sides.
// Each building gets a MeshCollider + a WuhanBuildingInfo marker (for later
// replacement with detailed FBX/GLB models).
using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike.WuhanMap
{
    /// <summary>
    /// Marker on every generated building. Priority landmarks can be swapped
    /// for detailed models later without touching the generator.
    /// </summary>
    public sealed class WuhanBuildingInfo : MonoBehaviour
    {
        public long osmId;
        public string buildingName;
        public float heightMeters;
        public HeightSource heightSource;
        public bool isLandmark; // Yellow Crane Tower, pavilions, etc.
        public string HeightLabel => heightSource == HeightSource.Surveyed ? "surveyed"
            : heightSource == HeightSource.EstimatedFromLevels ? "estimated(levels)"
            : "unknown(default)";
    }

    public static class WuhanBuildingGenerator
    {
        /// <summary>
        /// Extrude a building footprint to a 3D block. Returns the GameObject.
        /// parent: container. yBase: terrain height at building location.
        /// </summary>
        public static GameObject Generate(OsmBuilding b, Transform parent,
            double originLon, double originLat, float yBase, Material wallMat, Material roofMat)
        {
            // Convert outline to local XZ
            var pts2d = new List<Vector2>();
            foreach (var n in b.outline)
            {
                GeoConverter.ToLocal(n.lon, n.lat, originLon, originLat, out float x, out float z);
                pts2d.Add(new Vector2(x, z));
            }
            // Remove closing duplicate for triangulation
            if (pts2d.Count > 1 && (pts2d[0] - pts2d[pts2d.Count - 1]).sqrMagnitude < 1e-8f)
                pts2d.RemoveAt(pts2d.Count - 1);
            if (pts2d.Count < 3) return null;

            var triangles = Triangulate(pts2d);
            if (triangles == null || triangles.Count == 0) return null;

            var go = new GameObject(string.IsNullOrEmpty(b.name) ? $"Building_{b.osmId}" : b.name);
            go.transform.SetParent(parent, false);

            var mesh = new Mesh { name = $"Mesh_{b.osmId}" };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            float h = b.heightMeters;

            // Top face (y = yBase + h)
            int topStart = verts.Count;
            foreach (var p in pts2d) { verts.Add(new Vector3(p.x, yBase + h, p.y)); uvs.Add(p * 0.1f); }
            foreach (var t in triangles) { tris.Add(topStart + t); }

            // Bottom face (y = yBase), reversed winding
            int botStart = verts.Count;
            foreach (var p in pts2d) { verts.Add(new Vector3(p.x, yBase - 0.1f, p.y)); uvs.Add(p * 0.1f); }
            for (int i = triangles.Count - 1; i >= 0; i--) tris.Add(botStart + triangles[i]);

            // Sides
            for (int i = 0; i < pts2d.Count; i++)
            {
                int j = (i + 1) % pts2d.Count;
                var a = pts2d[i]; var c = pts2d[j];
                int s = verts.Count;
                verts.Add(new Vector3(a.x, yBase, a.y));
                verts.Add(new Vector3(c.x, yBase, c.y));
                verts.Add(new Vector3(c.x, yBase + h, c.y));
                verts.Add(new Vector3(a.x, yBase + h, a.y));
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0));
                uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                tris.Add(s); tris.Add(s + 2); tris.Add(s + 1);
                tris.Add(s); tris.Add(s + 3); tris.Add(s + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // Two submeshes would need material split; use wall mat for all in Phase 2.
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = wallMat;

            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;

            var info = go.AddComponent<WuhanBuildingInfo>();
            info.osmId = b.osmId;
            info.buildingName = b.name;
            info.heightMeters = h;
            info.heightSource = b.heightSource;
            info.isLandmark = IsLandmark(b);

            return go;
        }

        static bool IsLandmark(OsmBuilding b)
        {
            if (string.IsNullOrEmpty(b.name)) return false;
            return b.name.Contains("黄鹤楼") || b.name.Contains("白云阁") || b.name.Contains("千禧钟");
        }

        /// <summary>Ear clipping triangulation. Handles concave polygons. Returns triangle indices.</summary>
        static List<int> Triangulate(List<Vector2> pts)
        {
            int n = pts.Count;
            if (n < 3) return null;
            // Ensure counterclockwise
            if (SignedArea(pts) < 0) pts.Reverse();

            var indices = new List<int>();
            for (int i = 0; i < n; i++) indices.Add(i);
            var tris = new List<int>();
            int guard = 0;

            while (indices.Count > 3 && guard < n * n)
            {
                guard++;
                bool earFound = false;
                for (int i = 0; i < indices.Count; i++)
                {
                    int prev = indices[(i - 1 + indices.Count) % indices.Count];
                    int curr = indices[i];
                    int next = indices[(i + 1) % indices.Count];
                    if (IsEar(pts, prev, curr, next, indices))
                    {
                        tris.Add(prev); tris.Add(curr); tris.Add(next);
                        indices.RemoveAt(i);
                        earFound = true;
                        break;
                    }
                }
                if (!earFound) break; // degenerate, bail out
            }
            if (indices.Count == 3) { tris.Add(indices[0]); tris.Add(indices[1]); tris.Add(indices[2]); }
            return tris;
        }

        static float SignedArea(List<Vector2> pts)
        {
            float a = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                int j = (i + 1) % pts.Count;
                a += pts[i].x * pts[j].y - pts[j].x * pts[i].y;
            }
            return a * 0.5f;
        }

        static bool IsEar(List<Vector2> pts, int a, int b, int c, List<int> indices)
        {
            var pa = pts[a]; var pb = pts[b]; var pc = pts[c];
            // Must be convex (CCW turn)
            float cross = (pb.x - pa.x) * (pc.y - pa.y) - (pb.y - pa.y) * (pc.x - pa.x);
            if (cross <= 1e-6f) return false;
            // No other point inside triangle
            foreach (int idx in indices)
            {
                if (idx == a || idx == b || idx == c) continue;
                if (PointInTriangle(pts[idx], pa, pb, pc)) return false;
            }
            return true;
        }

        static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b), d2 = Sign(p, b, c), d3 = Sign(p, c, a);
            bool neg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool pos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(neg && pos);
        }

        static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
            => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }
}
