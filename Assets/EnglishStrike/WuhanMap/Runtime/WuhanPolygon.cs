using System;
using System.Collections.Generic;
using UnityEngine;

namespace EnglishStrike.WuhanMap
{
    // Simple rings only. Holes must be handled explicitly by the caller, never filled silently.
    public static class WuhanPolygon
    {
        const float Epsilon = 0.00001f;
        public static float Cross(Vector2 a, Vector2 b, Vector2 c)
            => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        public static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        public static bool TryTriangulate(IList<Vector2> input, out List<Vector2> points,
            out List<int> upwardTriangles, out string error)
        {
            points = new List<Vector2>();
            upwardTriangles = new List<int>();
            error = null;
            if (input == null) { error = "null ring"; return false; }
            foreach (var p in input)
            {
                if (!Finite(p.x) || !Finite(p.y)) { error = "non-finite point"; return false; }
                if (points.Count == 0 || (points[points.Count - 1] - p).sqrMagnitude > Epsilon * Epsilon)
                    points.Add(p);
            }
            if (points.Count > 1 && (points[0] - points[points.Count - 1]).sqrMagnitude <= Epsilon * Epsilon)
                points.RemoveAt(points.Count - 1);
            bool changed = true;
            while (changed && points.Count >= 3)
            {
                changed = false;
                for (int i = 0; i < points.Count; i++)
                {
                    var a = points[(i + points.Count - 1) % points.Count];
                    var b = points[i]; var c = points[(i + 1) % points.Count];
                    if (Mathf.Abs(Cross(a, b, c)) <= Epsilon && Vector2.Dot(b - a, b - c) <= 0)
                    { points.RemoveAt(i); changed = true; break; }
                }
            }
            if (points.Count < 3) { error = "fewer than three distinct non-collinear points"; return false; }
            int n = points.Count;
            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                if (j == (i + 1) % n || i == (j + 1) % n) continue;
                if (Intersects(points[i], points[(i + 1) % n], points[j], points[(j + 1) % n]))
                { error = "self-intersection, repeated vertex or overlapping edges"; return false; }
            }
            double area = 0;
            for (int i = 0; i < n; i++)
                area += (double)points[i].x * points[(i + 1) % n].y - (double)points[(i + 1) % n].x * points[i].y;
            if (Math.Abs(area) <= Epsilon) { error = "zero area"; return false; }
            if (area < 0) points.Reverse(); // CCW in (X,Z), whose cross product points DOWN in Unity.
            var remaining = new List<int>();
            for (int i = 0; i < n; i++) remaining.Add(i);
            while (remaining.Count > 3)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count];
                    int b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                    if (Cross(points[a], points[b], points[c]) <= Epsilon) continue;
                    bool occupied = false;
                    foreach (int p in remaining)
                    {
                        if (p == a || p == b || p == c) continue;
                        if (Cross(points[a], points[b], points[p]) >= -Epsilon &&
                            Cross(points[b], points[c], points[p]) >= -Epsilon &&
                            Cross(points[c], points[a], points[p]) >= -Epsilon)
                        { occupied = true; break; }
                    }
                    if (occupied) continue;
                    upwardTriangles.Add(a); upwardTriangles.Add(c); upwardTriangles.Add(b);
                    remaining.RemoveAt(i); found = true; break;
                }
                if (!found) { upwardTriangles.Clear(); error = "ear clipping could not complete"; return false; }
            }
            if (Cross(points[remaining[0]], points[remaining[1]], points[remaining[2]]) <= Epsilon)
            { upwardTriangles.Clear(); error = "degenerate final triangle"; return false; }
            upwardTriangles.Add(remaining[0]); upwardTriangles.Add(remaining[2]); upwardTriangles.Add(remaining[1]);
            return upwardTriangles.Count == (n - 2) * 3;
        }

        static bool OnSegment(Vector2 a, Vector2 b, Vector2 p) =>
            Mathf.Abs(Cross(a, b, p)) <= Epsilon && Vector2.Dot(p - a, p - b) <= Epsilon;
        static bool Intersects(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float abC = Cross(a, b, c), abD = Cross(a, b, d), cdA = Cross(c, d, a), cdB = Cross(c, d, b);
            return ((abC > Epsilon && abD < -Epsilon || abC < -Epsilon && abD > Epsilon) &&
                    (cdA > Epsilon && cdB < -Epsilon || cdA < -Epsilon && cdB > Epsilon)) ||
                OnSegment(a, b, c) || OnSegment(a, b, d) || OnSegment(c, d, a) || OnSegment(c, d, b);
        }
    }
}
