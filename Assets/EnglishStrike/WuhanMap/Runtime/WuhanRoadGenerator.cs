using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EnglishStrike.WuhanMap
{
    public static class WuhanRoadGenerator
    {
        public static GameObject Generate(OsmRoad road, Transform parent,
            double originLon, double originLat, IWuhanTerrain terrain, Material roadMat, Rect? clipBounds = null)
        {
            if (road == null || road.points == null || road.points.Count < 2 || !WuhanPolygon.Finite(road.widthMeters) || road.widthMeters <= 0) return null;
            var verts = new List<Vector3>(); var tris = new List<int>(); var uv = new List<Vector2>();
            float half = road.widthMeters * 0.5f;
            for (int i = 1; i < road.points.Count; i++)
            {
                var na = road.points[i - 1]; var nb = road.points[i];
                if (na == null || nb == null) return null;
                GeoConverter.ToLocal(na.lon, na.lat, originLon, originLat, out float ax, out float az);
                GeoConverter.ToLocal(nb.lon, nb.lat, originLon, originLat, out float bx, out float bz);
                var a = new Vector2(ax, az); var b = new Vector2(bx, bz);
                if (!WuhanPolygon.Finite(ax) || !WuhanPolygon.Finite(az) || !WuhanPolygon.Finite(bx) || !WuhanPolygon.Finite(bz)) return null;
                if (clipBounds.HasValue)
                {
                    var r = clipBounds.Value;
                    r = Rect.MinMaxRect(r.xMin + half, r.yMin + half, r.xMax - half, r.yMax - half);
                    if (!WuhanMapBounds.ClipSegment(r, ref a, ref b)) continue;
                }
                if ((b - a).sqrMagnitude < 0.000001f) continue;
                var dir = (b - a).normalized; var side = new Vector2(-dir.y, dir.x) * half;
                // Separate segment quads avoid inverted faces at U-turns / folded averaged joins.
                var corners = new[] { a - side, a + side, b - side, b + side };
                int s = verts.Count;
                foreach (var p in corners)
                {
                    float y = terrain != null ? terrain.GetHeight(p.x, p.y) : 0;
                    if (!WuhanPolygon.Finite(y)) return null;
                    verts.Add(new Vector3(p.x, y + 0.05f, p.y));
                }
                var n0 = Vector3.Cross(verts[s + 1] - verts[s], verts[s + 2] - verts[s]);
                var n1 = Vector3.Cross(verts[s + 3] - verts[s + 1], verts[s + 2] - verts[s + 1]);
                if (!WuhanPolygon.Finite(n0.sqrMagnitude) || !WuhanPolygon.Finite(n1.sqrMagnitude) || n0.y <= 0 || n1.y <= 0 ||
                    n0.sqrMagnitude <= 0.0000000001f || n1.sqrMagnitude <= 0.0000000001f)
                { verts.RemoveRange(s, 4); continue; }
                float length = Vector2.Distance(a, b);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(new Vector2(0, length)); uv.Add(new Vector2(1, length));
                // XZ left turn has negative Y cross product: reverse the old winding.
                tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                tris.Add(s + 1); tris.Add(s + 3); tris.Add(s + 2);
            }
            if (tris.Count == 0) return null;
            var mesh = new Mesh { name = $"RoadMesh_{road.osmId}", indexFormat = verts.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uv); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(string.IsNullOrEmpty(road.name) ? $"Road_{road.osmId}" : road.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = roadMat;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }
    }
    public interface IWuhanTerrain
    {
        float GetHeight(float x, float z);
        bool IsVerified(float x, float z);
    }
    public sealed class WuhanFlatTerrain : IWuhanTerrain
    {
        public float GetHeight(float x, float z) => 0;
        public bool IsVerified(float x, float z) => false;
    }
}
