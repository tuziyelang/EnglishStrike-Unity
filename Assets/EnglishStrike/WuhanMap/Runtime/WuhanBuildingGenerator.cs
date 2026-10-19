using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.WuhanMap
{
    public static class WuhanBuildingGenerator
    {
        // Legacy flat-base overload retained for existing callers.
        public static GameObject Generate(OsmBuilding b, Transform parent,
            double originLon, double originLat, float yBase, Material wallMat, Material roofMat)
            => Generate(b, parent, originLon, originLat, new FixedTerrain(yBase), wallMat, roofMat);

        public static GameObject Generate(OsmBuilding b, Transform parent,
            double originLon, double originLat, IWuhanTerrain terrain, Material wallMat, Material roofMat)
        {
            if (b == null || b.outline == null || !WuhanPolygon.Finite(b.heightMeters) || b.heightMeters <= 0) return null;
            if (b.holes != null && b.holes.Count > 0)
            { Debug.LogWarning($"[WuhanMap] Building {b.osmId}: holes unsupported, skipped rather than filled"); return null; }
            var raw = new List<Vector2>();
            foreach (var n in b.outline)
            {
                if (n == null) return null;
                GeoConverter.ToLocal(n.lon, n.lat, originLon, originLat, out float x, out float z);
                raw.Add(new Vector2(x, z));
            }
            if (!WuhanPolygon.TryTriangulate(raw, out var pts, out var caps, out var error))
            { Debug.LogWarning($"[WuhanMap] Building {b.osmId}: {error}, skipped"); return null; }

            // Level roof above the highest footprint sample, foundations follow the terrain.
            // This is a blockout foundation policy, not a DEM or a surveyed building base.
            var bases = new List<float>();
            float highest = float.NegativeInfinity;
            bool verified = terrain != null;
            foreach (var p in pts)
            {
                float y = terrain != null ? terrain.GetHeight(p.x, p.y) : 0;
                if (!WuhanPolygon.Finite(y)) return null;
                bases.Add(y - 0.1f); highest = Mathf.Max(highest, y);
                verified &= terrain != null && terrain.IsVerified(p.x, p.y);
            }
            float roofY = highest + b.heightMeters;
            var verts = new List<Vector3>(); var uv = new List<Vector2>();
            var faces = new List<int>(); var walls = new List<int>();
            for (int i = 0; i < pts.Count; i++) { verts.Add(new Vector3(pts[i].x, roofY, pts[i].y)); uv.Add(pts[i] * 0.1f); }
            faces.AddRange(caps); // upward roof
            int bottom = verts.Count;
            for (int i = 0; i < pts.Count; i++) { verts.Add(new Vector3(pts[i].x, bases[i], pts[i].y)); uv.Add(pts[i] * 0.1f); }
            for (int i = 0; i < caps.Count; i += 3)
            { faces.Add(bottom + caps[i]); faces.Add(bottom + caps[i + 2]); faces.Add(bottom + caps[i + 1]); }
            for (int i = 0; i < pts.Count; i++)
            {
                int j = (i + 1) % pts.Count, s = verts.Count;
                verts.Add(new Vector3(pts[i].x, bases[i], pts[i].y));
                verts.Add(new Vector3(pts[j].x, bases[j], pts[j].y));
                verts.Add(new Vector3(pts[j].x, roofY, pts[j].y));
                verts.Add(new Vector3(pts[i].x, roofY, pts[i].y));
                float length = Vector2.Distance(pts[i], pts[j]);
                uv.Add(Vector2.zero); uv.Add(new Vector2(length, 0));
                uv.Add(new Vector2(length, roofY - bases[j])); uv.Add(new Vector2(0, roofY - bases[i]));
                // CCW footprint: these normals face away from the polygon interior.
                walls.Add(s); walls.Add(s + 2); walls.Add(s + 1);
                walls.Add(s); walls.Add(s + 3); walls.Add(s + 2);
            }
            if (!ValidTriangles(verts, walls) || !ValidTriangles(verts, faces))
            { Debug.LogWarning($"[WuhanMap] Building {b.osmId}: degenerate/non-finite 3D geometry, skipped"); return null; }
            var mesh = new Mesh { name = $"BuildingMesh_{b.osmId}", indexFormat = verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uv); mesh.subMeshCount = 2;
            mesh.SetTriangles(walls, 0); mesh.SetTriangles(faces, 1);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(string.IsNullOrEmpty(b.name) ? $"Building_{b.osmId}" : b.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { wallMat, roofMat != null ? roofMat : wallMat };
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            var info = go.AddComponent<WuhanBuildingInfo>();
            info.osmId = b.osmId; info.buildingName = b.name; info.heightMeters = b.heightMeters;
            info.heightSource = b.heightSource; info.terrainVerified = verified;
            info.isLandmark = !string.IsNullOrEmpty(b.name) && (b.name.Contains("黄鹤楼") || b.name.Contains("白云阁") || b.name.Contains("千禧钟"));
            return go;
        }
        static bool ValidTriangles(List<Vector3> vertices, List<int> triangles)
        {
            for (int i = 0; i < triangles.Count; i += 3)
            {
                var n = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]);
                if (!WuhanPolygon.Finite(n.sqrMagnitude) || n.sqrMagnitude <= 0.0000000001f) return false;
            }
            return true;
        }
        sealed class FixedTerrain : IWuhanTerrain
        {
            readonly float height;
            public FixedTerrain(float height) { this.height = height; }
            public float GetHeight(float x, float z) => height;
            public bool IsVerified(float x, float z) => false;
        }
    }
}
