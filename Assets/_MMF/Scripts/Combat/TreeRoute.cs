using System;
using System.Collections.Generic;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Routes a square body along visible corners of expanded obstacles.</summary>
    public static class TreeRoute
    {
        private const float Epsilon = 0.0001f;

        private struct Node
        {
            public Vector2 Point;
            public Vector2 First;
            public float Cost;
            public float Remaining;
            public bool Closed;
        }

        /// <summary>Keep the caller's chosen corner until reached, blocked or no longer needed.</summary>
        public static Vector2 NextWaypoint(Vector2 start, Vector2 target, float halfSize,
            IReadOnlyList<Rect> trees, Rect map, Rect truck, ref Vector2? corner)
        {
            Vector2? previous = corner;
            corner = null;
            if (trees.Count == 0 || start == target) return target;

            float padding = halfSize + MonsterTargeting.WallClearance;
            Span<Rect> boxes = stackalloc Rect[trees.Count + 1];
            for (int i = 0; i < trees.Count; i++) boxes[i] = Expand(trees[i], padding);
            if (Clear(start, target, boxes.Slice(0, trees.Count))) return target;

            Rect inside = Expand(map, -halfSize);
            boxes[trees.Count] = Expand(truck, padding);
            // A shove can leave the body inside the clearance band.
            if (!Free(start, boxes)) return NearestFree(start, inside, boxes);
            target = Clamp(target, inside);
            if (!Free(target, boxes)) target = NearestFree(target, inside, boxes);
            if (Clear(start, target, boxes)) return target;
            if (previous is Vector2 next && (start - next).sqrMagnitude > Epsilon * Epsilon &&
                InMap(next, inside) && Clear(start, next, boxes))
            {
                corner = next;
                return next;
            }

            corner = Search(start, target, inside, boxes);
            return corner ?? start;
        }

        // A* on the visibility graph. Only expand nodes that can improve the route.
        private static Vector2? Search(Vector2 start, Vector2 target, Rect map, ReadOnlySpan<Rect> boxes)
        {
            Span<Node> nodes = stackalloc Node[boxes.Length * 4 + 1];
            nodes[0] = new Node { Point = target, Cost = float.PositiveInfinity };
            int count = 1;
            foreach (Rect box in boxes)
                for (int i = 0; i < 4; i++)
                {
                    Vector2 point = new Vector2(i < 2 ? box.xMin : box.xMax,
                        (i & 1) == 0 ? box.yMin : box.yMax);
                    if (!InMap(point, map) || !Free(point, boxes) ||
                        (point - start).sqrMagnitude <= Epsilon * Epsilon) continue;
                    nodes[count++] = new Node { Point = point, Cost = float.PositiveInfinity,
                        Remaining = Vector2.Distance(point, target) };
                }

            Node current = new Node { Point = start };
            while (true)
            {
                int best = -1;
                float shortest = float.PositiveInfinity;
                for (int i = 0; i < count; i++)
                {
                    ref Node node = ref nodes[i];
                    if (node.Closed) continue;
                    float cost = current.Cost + Vector2.Distance(current.Point, node.Point);
                    if (cost < node.Cost && Clear(current.Point, node.Point, boxes))
                    {
                        node.Cost = cost;
                        node.First = current.Cost == 0f ? node.Point : current.First;
                    }
                    if (node.Cost + node.Remaining < shortest)
                    {
                        shortest = node.Cost + node.Remaining;
                        best = i;
                    }
                }
                if (best < 0) return null;
                if (best == 0) return nodes[0].First;
                nodes[best].Closed = true;
                current = nodes[best];
            }
        }

        private static Rect Expand(Rect box, float amount) =>
            Rect.MinMaxRect(box.xMin - amount, box.yMin - amount, box.xMax + amount, box.yMax + amount);

        private static bool InMap(Vector2 point, Rect map) =>
            point.x >= map.xMin && point.x <= map.xMax && point.y >= map.yMin && point.y <= map.yMax;

        private static Vector2 NearestFree(Vector2 point, Rect map, ReadOnlySpan<Rect> boxes)
        {
            Vector2 best = point;
            float distance = float.PositiveInfinity;
            foreach (Rect box in boxes)
            {
                Vector2 p = Clamp(point, box);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 candidate = i < 2 ? new Vector2(i == 0 ? box.xMin : box.xMax, p.y)
                        : new Vector2(p.x, i == 2 ? box.yMin : box.yMax);
                    float d = (point - candidate).sqrMagnitude;
                    if (d >= distance || !InMap(candidate, map) || !Free(candidate, boxes)) continue;
                    distance = d;
                    best = candidate;
                }
            }
            return best;
        }

        private static Vector2 Clamp(Vector2 point, Rect box) =>
            new Vector2(Mathf.Clamp(point.x, box.xMin, box.xMax), Mathf.Clamp(point.y, box.yMin, box.yMax));

        private static bool Free(Vector2 point, ReadOnlySpan<Rect> boxes) => Clear(point, point, boxes);

        private static bool Clear(Vector2 a, Vector2 b, ReadOnlySpan<Rect> boxes)
        {
            Vector2 delta = b - a;
            Vector2 min = Vector2.Min(a, b), max = Vector2.Max(a, b);
            foreach (Rect box in boxes)
            {
                // Most forest boxes are far outside this visibility segment.
                if (max.x < box.xMin || min.x > box.xMax || max.y < box.yMin || min.y > box.yMax) continue;
                float enter = 0f, leave = 1f;
                if (Clip(a.x, delta.x, box.xMin + Epsilon, box.xMax - Epsilon, ref enter, ref leave) &&
                    Clip(a.y, delta.y, box.yMin + Epsilon, box.yMax - Epsilon, ref enter, ref leave))
                    return false;
            }
            return true;
        }

        private static bool Clip(float start, float delta, float min, float max, ref float enter, ref float leave)
        {
            if (delta == 0f) return start > min && start < max;
            float a = (min - start) / delta, b = (max - start) / delta;
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            leave = Mathf.Min(leave, Mathf.Max(a, b));
            return enter < leave;
        }
    }
}
