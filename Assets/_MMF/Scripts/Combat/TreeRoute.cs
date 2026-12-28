using System;
using System.Collections.Generic;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Routes a square body along visible corners of expanded obstacles.</summary>
    public static class TreeRoute
    {
        private const float Epsilon = 0.0001f;

        // Store all four limits once instead of rebuilding Rect maxima for each line test.
        private readonly struct Box
        {
            public readonly float xMin, xMax, yMin, yMax;
            public readonly float Left, Right, Bottom, Top;

            public Box(Rect rect)
            {
                xMin = rect.xMin;
                xMax = rect.xMax;
                yMin = rect.yMin;
                yMax = rect.yMax;
                Left = xMin + Epsilon;
                Right = xMax - Epsilon;
                Bottom = yMin + Epsilon;
                Top = yMax - Epsilon;
            }
        }

        private struct Node
        {
            public Vector2 Point;
            public Vector2 First;
            public float Cost;
            public float Remaining;
            public bool Closed;
            public int Position;
        }

        /// <summary>Keep the caller's chosen corner until reached, blocked or no longer needed.</summary>
        public static Vector2 NextWaypoint(Vector2 start, Vector2 target, float halfSize,
            IReadOnlyList<Rect> trees, Rect map, Rect truck, ref Vector2? corner)
        {
            Vector2? previous = corner;
            corner = null;
            if (trees.Count == 0 || start == target) return target;

            float padding = halfSize + MonsterTargeting.WallClearance;
            Span<Box> boxes = stackalloc Box[trees.Count + 1];
            for (int i = 0; i < trees.Count; i++) boxes[i] = new Box(Expand(trees[i], padding));
            if (Clear(start, target, boxes.Slice(0, trees.Count))) return target;

            Rect inside = Expand(map, -halfSize);
            boxes[trees.Count] = new Box(Expand(truck, padding));
            // A shove can leave the body inside the clearance band.
            if (!Free(start, boxes)) return NearestFree(start, inside, boxes);
            target = Clamp(target, new Box(inside));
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

        // Tree corner visibility is static for each body size. The truck is tested separately.
        private sealed class Visibility
        {
            private const int Capacity = MMF.Core.ForestLayout.Limit * 4;
            private readonly Box[] _trees = new Box[Capacity / 4];
            private readonly int[] _counts = new int[Capacity];
            private readonly ushort[] _links = new ushort[Capacity * Capacity];
            public readonly Vector2[] Points = new Vector2[Capacity];
            public int Width { get; private set; }

            public void Reset(ReadOnlySpan<Box> trees)
            {
                trees.CopyTo(_trees);
                Width = trees.Length * 4;
                for (int i = 0; i < Width; i++)
                {
                    Points[i] = Corner(trees[i / 4], i);
                    _counts[i] = -1;
                }
            }

            public ReadOnlySpan<ushort> Neighbors(int index)
            {
                var visible = _links.AsSpan(index * Capacity, Width);
                if (_counts[index] >= 0) return visible.Slice(0, _counts[index]);
                int count = 0;
                Vector2 p = Points[index];
                ReadOnlySpan<Box> obstacles = _trees.AsSpan(0, Width / 4);
                // For a non-axis-aligned tangent both corners must support the same line slope.
                bool positive = (index & 3) == 1 || (index & 3) == 2;
                for (int i = 0; i < Width; i++)
                {
                    if (i == index) continue;
                    Vector2 q = Points[i];
                    float dx = p.x - q.x, dy = p.y - q.y;
                    if ((dx > Epsilon || dx < -Epsilon) && (dy > Epsilon || dy < -Epsilon))
                    {
                        if (((dx > 0) == (dy > 0)) != positive) continue;
                        if (((i & 3) == 1 || (i & 3) == 2) != positive) continue;
                    }
                    if (Clear(p, q, obstacles)) visible[count++] = (ushort)(i + 1);
                }
                _counts[index] = count;
                return visible.Slice(0, count);
            }

            public bool Matches(ReadOnlySpan<Box> trees)
            {
                if (Width != trees.Length * 4) return false;
                for (int i = 0; i < trees.Length; i++)
                    if (_trees[i].xMin != trees[i].xMin || _trees[i].xMax != trees[i].xMax ||
                        _trees[i].yMin != trees[i].yMin || _trees[i].yMax != trees[i].yMax) return false;
                return true;
            }
        }

        private static readonly Visibility[] _cache = { new(), new(), new(), new() };
        private static int _replace;

        private static Visibility LinksFor(ReadOnlySpan<Box> trees)
        {
            foreach (var entry in _cache)
                if (entry.Matches(trees)) return entry;
            var slot = _cache[_replace];
            _replace = (_replace + 1) % _cache.Length;
            slot.Reset(trees);
            return slot;
        }

        private static Vector2 Corner(Box box, int i) =>
            new Vector2((i & 2) == 0 ? box.xMin : box.xMax, (i & 1) == 0 ? box.yMin : box.yMax);

        // A* on the visibility graph. Only expand nodes that can improve the route.
        private static Vector2? Search(Vector2 start, Vector2 target, Rect map, ReadOnlySpan<Box> boxes)
        {
            var graph = LinksFor(boxes.Slice(0, boxes.Length - 1));
            int width = graph.Width;
            var truck = boxes.Slice(boxes.Length - 1);
            Span<Node> nodes = stackalloc Node[width + 5];
            nodes[0] = new Node { Point = target, Cost = float.PositiveInfinity };
            for (int i = 1; i < nodes.Length; i++)
            {
                Vector2 p = i <= width ? graph.Points[i - 1] : Corner(truck[0], i - 1);
                nodes[i] = new Node { Point = p, Cost = float.PositiveInfinity,
                    Remaining = Vector2.Distance(p, target),
                    Closed = !InMap(p, map) || !Free(p, boxes) || (p - start).sqrMagnitude <= Epsilon * Epsilon };
            }

            Span<int> heap = stackalloc int[nodes.Length + 1];
            var open = new Frontier(nodes, heap);
            Node current = new Node { Point = start };
            int index = -1;
            while (true)
            {
                if (index > 0 && index <= width)
                {
                    foreach (int i in graph.Neighbors(index - 1)) open.Relax(current, i, truck);
                    open.Relax(current, 0, boxes);
                    for (int i = width + 1; i < nodes.Length; i++) open.Relax(current, i, boxes);
                }
                else
                    for (int i = 0; i < nodes.Length; i++) open.Relax(current, i, boxes);

                index = open.Pop();
                if (index < 0) return null;
                if (index == 0) return nodes[0].First;
                nodes[index].Closed = true;
                current = nodes[index];
            }
        }

        // Indexed min-heap. Equal estimates retain the original corner order.
        private ref struct Frontier
        {
            private readonly Span<Node> _nodes;
            private readonly Span<int> _heap;
            private int _count;

            public Frontier(Span<Node> nodes, Span<int> heap)
            {
                _nodes = nodes;
                _heap = heap;
                _count = 0;
            }

            private bool Before(int a, int b)
            {
                float x = _nodes[a].Cost + _nodes[a].Remaining;
                float y = _nodes[b].Cost + _nodes[b].Remaining;
                return x < y || (x == y && a < b);
            }

            private void Put(int position, int index)
            {
                _heap[position] = index;
                _nodes[index].Position = position;
            }

            public void Relax(Node current, int index, ReadOnlySpan<Box> obstacles)
            {
                ref Node node = ref _nodes[index];
                if (node.Closed) return;
                float cost = current.Cost + Vector2.Distance(current.Point, node.Point);
                if (cost >= node.Cost || !Clear(current.Point, node.Point, obstacles)) return;
                node.Cost = cost;
                node.First = current.Cost == 0f ? node.Point : current.First;
                int pos = node.Position == 0 ? ++_count : node.Position;
                while (pos > 1 && Before(index, _heap[pos / 2]))
                {
                    Put(pos, _heap[pos / 2]);
                    pos /= 2;
                }
                Put(pos, index);
            }

            public int Pop()
            {
                if (_count == 0) return -1;
                int first = _heap[1], last = _heap[_count--];
                int pos = 1;
                while (pos * 2 <= _count)
                {
                    int child = pos * 2;
                    if (child < _count && Before(_heap[child + 1], _heap[child])) child++;
                    if (!Before(_heap[child], last)) break;
                    Put(pos, _heap[child]);
                    pos = child;
                }
                Put(pos, last);
                return first;
            }
        }

        private static Rect Expand(Rect box, float amount) =>
            Rect.MinMaxRect(box.xMin - amount, box.yMin - amount, box.xMax + amount, box.yMax + amount);

        private static bool InMap(Vector2 point, Rect map) =>
            point.x >= map.xMin && point.x <= map.xMax && point.y >= map.yMin && point.y <= map.yMax;

        private static Vector2 NearestFree(Vector2 point, Rect map, ReadOnlySpan<Box> boxes)
        {
            Vector2 best = point;
            float distance = float.PositiveInfinity;
            foreach (Box box in boxes)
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

        private static Vector2 Clamp(Vector2 point, Box box) =>
            new Vector2(Mathf.Clamp(point.x, box.xMin, box.xMax), Mathf.Clamp(point.y, box.yMin, box.yMax));

        private static bool Free(Vector2 point, ReadOnlySpan<Box> boxes)
        {
            foreach (Box box in boxes)
                if (point.x > box.Left && point.x < box.Right &&
                    point.y > box.Bottom && point.y < box.Top) return false;
            return true;
        }

        private static bool Clear(Vector2 a, Vector2 b, ReadOnlySpan<Box> boxes)
        {
            float dx = b.x - a.x, dy = b.y - a.y;
            float minX = dx < 0 ? b.x : a.x, maxX = dx < 0 ? a.x : b.x;
            float minY = dy < 0 ? b.y : a.y, maxY = dy < 0 ? a.y : b.y;
            for (int i = 0; i < boxes.Length; i++)
            {
                ref readonly Box box = ref boxes[i];
                if (maxX <= box.Left || minX >= box.Right ||
                    maxY <= box.Bottom || minY >= box.Top) continue;
                // The remaining separating axis is the normal to the segment.
                double x0 = (double)box.Left - a.x, x1 = (double)box.Right - a.x;
                double y0 = (double)box.Bottom - a.y, y1 = (double)box.Top - a.y;
                if (dy * (dy < 0 ? x1 : x0) < dx * (dx < 0 ? y0 : y1) &&
                    dy * (dy < 0 ? x0 : x1) > dx * (dx < 0 ? y1 : y0)) return false;
            }
            return true;
        }
    }
}
