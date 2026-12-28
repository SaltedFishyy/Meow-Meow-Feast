using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Deterministic world-space obstacles shared by Play and map previews.</summary>
    public static class ForestLayout
    {
        internal const int Limit = 80;
        private const float Tolerance = 0.0001f;

        private sealed class Site
        {
            public RegionShape Shape;
            public Rect Box;
            public float Depth;
            public float Gap = float.PositiveInfinity;
        }

        /// <summary>Places the deepest seed per forest, then fills gaps with a bias toward the interior.</summary>
        public static List<Rect> Build(IReadOnlyList<RegionShape> forests, Rect map, ForestTuning tuning, int seed)
        {
            var boxes = new List<Rect>(Limit);
            var sites = new List<Site>();
            var random = new System.Random(seed);
            Vector2 size = tuning.SingleSize;
            if (size.x <= 0 || size.y <= 0) return boxes;
            Rect clearing = new Rect(-tuning.ClearingSize / 2, tuning.ClearingSize);
            var seeds = new Queue<Site>();
            foreach (var shape in forests)
            {
                if (!shape.IsValid) continue;
                Vector2 min = Vector2.Max(map.min, shape.Bounds.min) + size / 2;
                Vector2 max = Vector2.Min(map.max, shape.Bounds.max) - size / 2;
                if (min.x > max.x || min.y > max.y || (clearing.Contains(min) && clearing.Contains(max))) continue;
                int first = sites.Count;
                Sample(shape, min, max, size, clearing, random, sites, 1f);
                if (sites.Count == first)
                    Sample(shape, min, max, size, clearing, random, sites, 0.125f);
                if (sites.Count == first) continue;
                Site deepest = sites[first];
                for (int i = first + 1; i < sites.Count; i++)
                    if (sites[i].Depth > deepest.Depth) deepest = sites[i];
                seeds.Enqueue(deepest);
            }

            // Increase interior coverage before spending the fixed routing budget.
            float scale = Mathf.Max(1f, Mathf.Sqrt((float)sites.Count / Limit) / (2 * tuning.ThicketSize));
            float path = tuning.PathWidth + Tolerance;
            while (boxes.Count < Limit)
            {
                Site best = null;
                while (seeds.Count > 0 && best == null)
                {
                    Site candidate = seeds.Dequeue();
                    if (candidate.Gap >= path) best = candidate;
                }
                best ??= NextSite(sites, tuning, path, tuning.ThicketSize * scale);
                if (best == null) break;

                Rect box = best.Box;
                float depth = best.Depth - tuning.EdgeWidth;
                if (depth > 0)
                {
                    float growth = Mathf.Min(depth * tuning.Density, tuning.ThicketSize) * scale;
                    for (int axis = 0; axis < 2; axis++)
                    {
                        float span = growth * Mathf.Lerp(0.8f, 1.2f, (float)random.NextDouble());
                        // Each side can keep growing when the opposite side hits a path.
                        box = Grow(best.Shape, box, axis, -span, map, clearing, boxes, path);
                        box = Grow(best.Shape, box, axis, span, map, clearing, boxes, path);
                    }
                }
                boxes.Add(box);
                foreach (var site in sites)
                    site.Gap = Mathf.Min(site.Gap, Gap(site.Box, box));
            }
            return boxes;
        }

        private static Site NextSite(List<Site> sites, ForestTuning tuning, float path, float reach)
        {
            Site best = null;
            float score = -1f;
            foreach (var site in sites)
            {
                if (site.Gap < path) continue;
                if (site.Depth <= tuning.EdgeWidth && site.Gap + site.Box.width < tuning.EdgeSpacing) continue;
                // Beyond one growth span, prefer depth over distant edge sites.
                float priority = Mathf.Min(site.Gap - path, reach) + site.Depth;
                if (priority <= score) continue;
                score = priority;
                best = site;
            }
            return best;
        }

        private static void Sample(RegionShape shape, Vector2 min, Vector2 max, Vector2 size, Rect clearing,
            System.Random random, List<Site> sites, float step)
        {
            float radius = size.magnitude / 2 + Tolerance;
            int nx = Mathf.Max(1, Mathf.CeilToInt((max.x - min.x) / step));
            int ny = Mathf.Max(1, Mathf.CeilToInt((max.y - min.y) / step));
            for (int x = 0; x < nx; x++)
                for (int y = 0; y < ny; y++)
                {
                    Vector2 p = new Vector2(Mathf.Lerp(min.x, max.x, (x + (float)random.NextDouble()) / nx),
                        Mathf.Lerp(min.y, max.y, (y + (float)random.NextDouble()) / ny));
                    Rect box = new Rect(p - size / 2, size);
                    if (clearing.Overlaps(box) || !shape.Contains(p)) continue;
                    float depth = shape.DistanceToEdge(p);
                    // Only seeds whose enclosing circle reaches the outline need the full box test.
                    if (depth <= radius && !shape.Contains(box)) continue;
                    sites.Add(new Site { Shape = shape, Box = box, Depth = depth });
                }
        }

        private static Rect Grow(RegionShape shape, Rect box, int axis, float span, Rect map, Rect clearing,
            List<Rect> boxes, float path)
        {
            float low = 0, high = span;
            Rect result = box;
            for (int i = 0; i < 8; i++)
            {
                float length = i == 0 ? high : (low + high) / 2;
                Vector2 extra = (axis == 0 ? Vector2.right : Vector2.up) * length;
                Rect test = box;
                if (span < 0) test.min += extra;
                else test.max += extra;
                if (test.min[axis] < map.min[axis] || test.max[axis] > map.max[axis] ||
                    clearing.Overlaps(test) || !Separated(test, boxes, path) || !shape.Contains(test))
                {
                    high = length;
                    continue;
                }
                result = test;
                if (length == span) break;
                low = length;
            }
            return result;
        }

        private static bool Separated(Rect test, List<Rect> boxes, float path)
        {
            foreach (Rect box in boxes)
                if (Gap(test, box) < path) return false;
            return true;
        }

        private static float Gap(Rect a, Rect b) =>
            Mathf.Max(Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax),
                Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
    }
}
