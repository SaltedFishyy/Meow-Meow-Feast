using System;
using System.Collections.Generic;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Immutable sampled outline. The last vertex connects back to the first.</summary>
    public sealed class RegionShape
    {
        private const int SamplesPerSpan = 12;
        private readonly Vector2[] _points = Array.Empty<Vector2>();
        // Rect reconstructs max from min + size, which can round inward.
        private readonly Vector2 _max;

        public IReadOnlyList<Vector2> Points => _points;
        public Rect Bounds { get; }
        public float Area { get; }
        public bool IsValid { get; }
        public IReadOnlyList<int> Triangles { get; } = Array.Empty<int>();

        /// <summary>Samples a periodic Catmull-Rom spline, then validates and triangulates it.</summary>
        public RegionShape(IReadOnlyList<Vector2> controls)
        {
            if (controls == null || controls.Count < 3) return;
            int n = controls.Count;
            _points = new Vector2[n * SamplesPerSpan];
            Vector2 min = controls[0], max = min;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = controls[(i + n - 1) % n], b = controls[i];
                Vector2 c = controls[(i + 1) % n], d = controls[(i + 2) % n];
                for (int j = 0; j < SamplesPerSpan; j++)
                {
                    float t = (float)j / SamplesPerSpan;
                    Vector2 p = b + 0.5f * t * (c - a + t * (2 * a - 5 * b + 4 * c - d
                        + t * (3 * (b - c) + d - a)));
                    if (!float.IsFinite(p.x) || !float.IsFinite(p.y)) return;
                    _points[i * SamplesPerSpan + j] = p;
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
            }

            Bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            _max = max;
            double twiceArea = 0;
            for (int i = 0; i < _points.Length; i++)
                twiceArea += Cross(_points[0], _points[i], Next(i));
            Area = (float)(Math.Abs(twiceArea) * 0.5);
            if (Area == 0 || !IsSimple()) return;
            Triangles = Triangulate(twiceArea > 0);
            IsValid = Triangles.Count > 0;
        }

        private Vector2 Next(int i) => _points[(i + 1) % _points.Length];

        private static double Cross(Vector2 a, Vector2 b, Vector2 p) =>
            ((double)b.x - a.x) * ((double)p.y - a.y) - ((double)b.y - a.y) * ((double)p.x - a.x);

        private static bool Between(float x, float a, float b) => x >= Math.Min(a, b) && x <= Math.Max(a, b);

        private bool IsSimple()
        {
            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 a = _points[i], b = Next(i), next = Next(i + 1);
                if (a.Equals(b) || (Cross(a, b, next) == 0 && Vector2.Dot(b - a, next - b) < 0))
                    return false;
                for (int j = i + 2; j < _points.Length; j++)
                {
                    if (i == 0 && j == _points.Length - 1) continue;
                    Vector2 c = _points[j], d = Next(j);
                    if (Math.Max(a.x, b.x) < Math.Min(c.x, d.x) || Math.Max(c.x, d.x) < Math.Min(a.x, b.x) ||
                        Math.Max(a.y, b.y) < Math.Min(c.y, d.y) || Math.Max(c.y, d.y) < Math.Min(a.y, b.y))
                        continue;
                    if (Cross(a, b, c) * Cross(a, b, d) <= 0 && Cross(c, d, a) * Cross(c, d, b) <= 0)
                        return false;
                }
            }
            return true;
        }

        /// <summary>Includes points on the boundary.</summary>
        public bool Contains(Vector2 p)
        {
            if (!IsValid || p.x < Bounds.xMin || p.x > _max.x || p.y < Bounds.yMin || p.y > _max.y)
                return false;
            bool inside = false;
            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 a = _points[i], b = Next(i);
                if (!Between(p.y, a.y, b.y)) continue;
                double side = Cross(a, b, p);
                if (side == 0 && Between(p.x, a.x, b.x)) return true;
                if ((a.y > p.y) != (b.y > p.y) && (side > 0) == (b.y > a.y)) inside = !inside;
            }
            return inside;
        }

        /// <summary>Unsigned distance to the closest segment, on either side.</summary>
        public float DistanceToEdge(Vector2 p)
        {
            if (!IsValid) return float.PositiveInfinity;
            float best = float.PositiveInfinity;
            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 a = _points[i], b = Next(i);
                float dx = p.x - Mathf.Clamp(p.x, Math.Min(a.x, b.x), Math.Max(a.x, b.x));
                float dy = p.y - Mathf.Clamp(p.y, Math.Min(a.y, b.y), Math.Max(a.y, b.y));
                if (dx * dx + dy * dy >= best) continue;
                Vector2 edge = b - a, offset = p - a;
                float t = Mathf.Clamp01(Vector2.Dot(offset, edge) / edge.sqrMagnitude);
                best = Math.Min(best, (offset - t * edge).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Allows boundary contact but rejects indentations crossing the interior.</summary>
        public bool Contains(Rect rect)
        {
            if (!IsValid || rect.xMin < Bounds.xMin || rect.xMax > _max.x ||
                rect.yMin < Bounds.yMin || rect.yMax > _max.y ||
                !Contains(rect.min) || !Contains(rect.max) ||
                !Contains(new Vector2(rect.xMin, rect.yMax)) || !Contains(new Vector2(rect.xMax, rect.yMin)))
                return false;

            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 a = _points[i], b = Next(i);
                double start = 0, end = 1;
                if (Clip(a.x, b.x, rect.xMin, rect.xMax, ref start, ref end) &&
                    Clip(a.y, b.y, rect.yMin, rect.yMax, ref start, ref end))
                    return false;
            }
            return true;
        }

        // Intersect the segment's parameter interval with an open slab.
        private static bool Clip(double a, double b, double min, double max, ref double start, ref double end)
        {
            if (a == b) return min < a && a < max;
            double u = (min - a) / (b - a), v = (max - a) / (b - a);
            start = Math.Max(start, Math.Min(u, v));
            end = Math.Min(end, Math.Max(u, v));
            return start < end;
        }

        private int[] Triangulate(bool counterClockwise)
        {
            int n = _points.Length;
            var ring = new List<int>(n);
            for (int i = 0; i < n; i++) ring.Add(counterClockwise ? i : n - 1 - i);
            var indices = new int[3 * (n - 2)];
            int written = 0;
            while (ring.Count >= 3)
            {
                int count = ring.Count;
                for (int i = 0; i < count; i++)
                {
                    int a = ring[(i + count - 1) % count], b = ring[i], c = ring[(i + 1) % count];
                    // A straight run can also appear after clipping an adjacent ear.
                    if (Cross(_points[a], _points[b], _points[c]) == 0 &&
                        Between(_points[b].x, _points[a].x, _points[c].x) &&
                        Between(_points[b].y, _points[a].y, _points[c].y))
                    {
                        ring.RemoveAt(i);
                        break;
                    }
                    if (!IsEar(ring, a, b, c)) continue;
                    indices[written++] = a;
                    indices[written++] = b;
                    indices[written++] = c;
                    ring.RemoveAt(i);
                    break;
                }
                if (count == ring.Count) return Array.Empty<int>();
            }
            if (written != indices.Length) Array.Resize(ref indices, written);
            return indices;
        }

        private bool IsEar(List<int> ring, int a, int b, int c)
        {
            Vector2 x = _points[a], y = _points[b], z = _points[c];
            if (Cross(x, y, z) <= 0) return false;
            foreach (int index in ring)
            {
                if (index == a || index == b || index == c) continue;
                Vector2 p = _points[index];
                if (Cross(x, y, p) >= 0 && Cross(y, z, p) >= 0 && Cross(z, x, p) >= 0)
                    return false;
            }
            return true;
        }
    }
}
