using UnityEngine;

namespace EnglishStrike.WuhanMap
{
    public static class WuhanMapBounds
    {
        public const double OriginLon = 114.2976, OriginLat = 30.5470;
        public static Rect Playable => new Rect(-150, -150, 300, 300);
        public static Rect FromGeo(double minLon, double minLat, double maxLon, double maxLat)
        {
            GeoConverter.ToLocal(minLon, maxLat, OriginLon, OriginLat, out float x0, out float z0);
            GeoConverter.ToLocal(maxLon, minLat, OriginLon, OriginLat, out float x1, out float z1);
            return Rect.MinMaxRect(x0, z0, x1, z1);
        }
        public static bool Contains(Rect r, Vector2 p) => p.x >= r.xMin && p.x <= r.xMax && p.y >= r.yMin && p.y <= r.yMax;
        // Liang-Barsky; caller may shrink by road half-width first to contain the whole ribbon.
        public static bool ClipSegment(Rect r, ref Vector2 a, ref Vector2 b)
        {
            if (r.width <= 0 || r.height <= 0) return false;
            var start = a; var d = b - a;
            float t0 = 0, t1 = 1;
            if (!Clip(-d.x, a.x - r.xMin, ref t0, ref t1) || !Clip(d.x, r.xMax - a.x, ref t0, ref t1) ||
                !Clip(-d.y, a.y - r.yMin, ref t0, ref t1) || !Clip(d.y, r.yMax - a.y, ref t0, ref t1)) return false;
            a = start + t0 * d; b = start + t1 * d;
            return (a - b).sqrMagnitude > 0.000001f;
        }
        static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < 0.000001f) return q >= 0;
            float t = q / p;
            if (p < 0) { if (t > t1) return false; t0 = Mathf.Max(t0, t); }
            else { if (t < t0) return false; t1 = Mathf.Min(t1, t); }
            return true;
        }
    }
}
