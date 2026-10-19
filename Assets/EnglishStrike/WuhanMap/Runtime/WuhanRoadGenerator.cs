// Wuhan map: road centerline -> flat ribbon mesh.
// Width from OSM highway tag. Generates quads along the polyline.
// Y set by terrain interface (flat 0 in Phase 2 until DEM is available).
using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike.WuhanMap
{
    public static class WuhanRoadGenerator
    {
        public static GameObject Generate(OsmRoad road, Transform parent,
            double originLon, double originLat, IWuhanTerrain terrain, Material roadMat)
        {
            if (road.points.Count < 2) return null;

            var pts = new List<Vector3>();
            foreach (var n in road.points)
            {
                GeoConverter.ToLocal(n.lon, n.lat, originLon, originLat, out float x, out float z);
                float y = terrain != null ? terrain.GetHeight(x, z) : 0f;
                pts.Add(new Vector3(x, y + 0.05f, z)); // slight lift to avoid z-fighting
            }

            float halfW = road.widthMeters * 0.5f;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();

            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 dir;
                if (i == 0) dir = (pts[1] - pts[0]).normalized;
                else if (i == pts.Count - 1) dir = (pts[i] - pts[i - 1]).normalized;
                else dir = (pts[i + 1] - pts[i - 1]).normalized;
                dir.y = 0; dir.Normalize();
                Vector3 side = new Vector3(-dir.z, 0, dir.x) * halfW;

                int s = verts.Count;
                verts.Add(pts[i] - side);
                verts.Add(pts[i] + side);
                uvs.Add(new Vector2(0, i * 0.5f));
                uvs.Add(new Vector2(1, i * 0.5f));
                if (i > 0)
                {
                    int p = s - 2;
                    tris.Add(p); tris.Add(s); tris.Add(p + 1);
                    tris.Add(p + 1); tris.Add(s); tris.Add(s + 1);
                }
            }

            var mesh = new Mesh { name = $"Road_{road.osmId}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetUVs(0, uvs);
            mesh.RecalculateNormals();

            var go = new GameObject(string.IsNullOrEmpty(road.name) ? $"Road_{road.osmId}" : road.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = roadMat;
            // Roads are walkable; no collider needed (terrain handles it).
            return go;
        }
    }

    /// <summary>
    /// Terrain height interface. Phase 2 ships a flat implementation;
    /// a DEM-backed implementation can replace it without touching generators.
    /// Areas without verified elevation data MUST report IsVerified=false.
    /// </summary>
    public interface IWuhanTerrain
    {
        float GetHeight(float x, float z);
        bool IsVerified(float x, float z);
    }

    /// <summary>
    /// Flat terrain placeholder. Marks everything as unverified.
    /// Snake Hill (蛇山) elevation is NOT fabricated here.
    /// </summary>
    public sealed class WuhanFlatTerrain : IWuhanTerrain
    {
        public float GetHeight(float x, float z) => 0f;
        public bool IsVerified(float x, float z) => false;
    }
}
