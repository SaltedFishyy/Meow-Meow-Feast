using System.Collections.Generic;
using System.Linq;
using MMF.Combat;
using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class ForestTreesTests
    {
        internal static readonly Rect Map = new Rect(-60, -25, 120, 50);

        internal static RegionShape Outline(Rect r) => new RegionShape(new[]
        {
            r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax)
        });

        [Test]
        public void PreviewPlacementsMatchEverySpawnedBody()
        {
            var root = new GameObject("Forest test");
            var layout = ScriptableObject.CreateInstance<WorldLayout>();
            var world = ScriptableObject.CreateInstance<WorldTuning>();
            var tuning = ScriptableObject.CreateInstance<ForestTuning>();
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 2, 2), Vector2.one * .5f, 2);
            try
            {
                var map = root.AddComponent<MapBounds>();
                var zones = root.AddComponent<WorldZones>();
                var trees = new GameObject("Trees").AddComponent<ForestTrees>();
                trees.transform.SetParent(root.transform, false);
                Set(map, "_world", world);
                Set(zones, "_map", map);
                Set(zones, "_layout", layout);
                Set(trees, "_zones", zones);
                Set(trees, "_tuning", tuning);
                Set(trees, "_tree", sprite);
                Set(trees, "_circle", sprite);
                typeof(ForestTrees).GetMethod("Start", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(trees, null);

                var boxes = ForestLayout.Build(zones.Forests, map.WorldRect, tuning, tuning.Seed);
                var random = new System.Random(tuning.Seed);
                int index = 0;
                foreach (var box in boxes)
                    foreach (var placement in trees.Fill(box, random))
                    {
                        var body = trees.Bodies[index++];
                        Assert.AreSame(placement.sprite, body.sprite);
                        Assert.AreEqual(Vector3.one * placement.scale, body.transform.localScale);
                        var feet = body.transform.parent.parent.position;
                        Assert.Less(Vector2.Distance(placement.position, feet), .00001f);
                    }
                Assert.Greater(index, 0);
                Assert.AreEqual(trees.Bodies.Count, index);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(tuning);
                Object.DestroyImmediate(world);
                Object.DestroyImmediate(layout);
            }

            static void Set(Component component, string field, Object value)
            {
                using var data = new SerializedObject(component);
                data.FindProperty(field).objectReferenceValue = value;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        [Test]
        public void ForestsSharePathsAndRespectOutlines()
        {
            var tuning = ScriptableObject.CreateInstance<ForestTuning>();
            try
            {
                Assert.AreEqual(2f, tuning.PathWidth);
                Assert.AreEqual(4.5f, tuning.ThicketSize);
                Assert.AreEqual(1.5f, tuning.Spacing);
                Assert.AreEqual(2.5f, tuning.EdgeWidth);
                Assert.AreEqual(3f, tuning.EdgeSpacing);
                Check(tuning);
            }
            finally
            {
                Object.DestroyImmediate(tuning);
            }
        }

        internal static void Check(ForestTuning tuning)
        {
            var regions = WorldLayout.CreateDefaultRegions();
            Assert.AreEqual(7, regions.Length);
            var forests = regions.Where(r => r.Type == WorldLayout.Kind.Forest)
                .Select(r => new RegionShape(r.ControlPoints)).ToArray();
            var largest = forests.OrderByDescending(f => f.Area).First();
            var interior = InteriorSamples(largest, tuning.EdgeWidth);
            Assert.IsNotEmpty(interior);
            for (int seed = 1; seed <= 20; seed++)
            {
                var boxes = Verify(forests, tuning, seed);
                Assert.IsTrue(boxes.Any(b => b.size == tuning.SingleSize));
                Assert.IsTrue(boxes.Any(b => b.width > 3 && b.height > 3));
                int covered = interior.Count(p => boxes.Any(b => b.Contains(p)));
                Assert.GreaterOrEqual((float)covered / interior.Count, 0.45f, $"Seed {seed}");
                foreach (var grove in forests)
                    if (grove != largest)
                        Assert.IsTrue(boxes.Any(b => b.width > tuning.SingleSize.x &&
                            b.height > tuning.SingleSize.y && grove.Contains(b)), $"Seed {seed}, grove {grove.Bounds}");
            }

            var large = Outline(new Rect(-59, -24, 118, 48));
            var dense = Verify(new[] { large }, tuning, 1);
            for (int x = -58; x <= 58; x += 2)
                for (int y = -23; y <= 23; y += 2)
                {
                    if (Mathf.Abs(x) <= 14 && Mathf.Abs(y) <= 9) continue;
                    Assert.IsTrue(dense.Any(b => x >= b.xMin - 7 && x <= b.xMax + 7 &&
                        y >= b.yMin - 7 && y <= b.yMax + 7), $"Empty near {x}, {y}");
                }
            var narrow = Outline(new Rect(23, -12, 1, 24));
            Assert.GreaterOrEqual(Verify(new[] { narrow }, tuning, 2).Count, 3);
            Verify(new[] { Outline(new Rect(34, 10, 1.5f, 1.5f)) }, tuning, 4);
            Verify(new[] { Outline(new Rect(-61, -20, 12, 12)), Outline(new Rect(-46, -20, 12, 12)) }, tuning, 5);
            Verify(new[] { Outline(new Rect(-52, 2, 23, 16)), Outline(new Rect(-39, 4, 20, 17)) }, tuning, 3);
        }

        // Sample cell centers once so boxes crossing the edge band count only inside the core.
        private static List<Vector2> InteriorSamples(RegionShape forest, float edgeWidth)
        {
            const float step = 0.125f;
            var samples = new List<Vector2>();
            Rect bounds = forest.Bounds;
            for (float x = bounds.xMin + step / 2; x < bounds.xMax; x += step)
                for (float y = bounds.yMin + step / 2; y < bounds.yMax; y += step)
                {
                    var p = new Vector2(x, y);
                    if (forest.Contains(p) && forest.DistanceToEdge(p) > edgeWidth) samples.Add(p);
                }
            return samples;
        }

        private static List<Rect> Verify(RegionShape[] forests, ForestTuning tuning, int seed)
        {
            var boxes = ForestLayout.Build(forests, Map, tuning, seed);
            CollectionAssert.AreEqual(boxes, ForestLayout.Build(forests, Map, tuning, seed));
            Assert.LessOrEqual(boxes.Count, 80);
            foreach (var forest in forests) Assert.IsTrue(boxes.Any(b => forest.Contains(b)));
            for (int i = 0; i < boxes.Count; i++)
            {
                Rect a = boxes[i];
                Assert.IsTrue(forests.Any(f => f.Contains(a)));
                Assert.IsTrue(a.xMin >= Map.xMin && a.xMax <= Map.xMax && a.yMin >= Map.yMin && a.yMax <= Map.yMax);
                Assert.IsFalse(a.Overlaps(new Rect(-14, -9, 28, 18)));
                for (int j = 0; j < i; j++)
                {
                    Rect b = boxes[j];
                    Assert.IsTrue(a.xMin - b.xMax >= tuning.PathWidth || b.xMin - a.xMax >= tuning.PathWidth ||
                        a.yMin - b.yMax >= tuning.PathWidth || b.yMin - a.yMax >= tuning.PathWidth);
                }
            }
            CheckPaths(boxes);
            return boxes;
        }

        // Flood the walkable half-unit grid with the same clearance as a one-unit body.
        private static void CheckPaths(List<Rect> boxes)
        {
            const float step = 0.5f, padding = 0.6f;
            Vector2 origin = Map.min + Vector2.one * step;
            int width = Mathf.RoundToInt(Map.width / step) - 1;
            int height = Mathf.RoundToInt(Map.height / step) - 1;
            var blocked = new bool[width, height];
            int free = width * height;
            foreach (Rect b in boxes)
            {
                Vector2 min = (b.min - Vector2.one * padding - origin) / step;
                Vector2 max = (b.max + Vector2.one * padding - origin) / step;
                for (int x = Mathf.Max(0, Mathf.CeilToInt(min.x)); x < width && x < max.x; x++)
                    for (int y = Mathf.Max(0, Mathf.CeilToInt(min.y)); y < height && y < max.y; y++)
                        if (!blocked[x, y])
                        {
                            blocked[x, y] = true;
                            free--;
                        }
            }

            var queue = new Queue<Vector2Int>();
            void Visit(int x, int y)
            {
                if (x < 0 || y < 0 || x >= width || y >= height || blocked[x, y]) return;
                blocked[x, y] = true;
                free--;
                queue.Enqueue(new Vector2Int(x, y));
            }
            Visit(width / 2, height / 2);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                Visit(p.x - 1, p.y);
                Visit(p.x + 1, p.y);
                Visit(p.x, p.y - 1);
                Visit(p.x, p.y + 1);
            }
            Assert.AreEqual(0, free);

            Vector2 point = boxes[0].center + Vector2.up * (boxes[0].height / 2 + 0.7f);
            if (point.y > Map.yMax - 0.5f) point.y -= boxes[0].height + 1.4f;
            var truck = new Rect(-6, -3.5f, 12, 7);
            var target = new Vector2(0, point.y > 0 ? 4.5f : -4.5f);
            Vector2? corner = null;
            for (int hop = 0; hop <= boxes.Count * 4; hop++)
            {
                Vector2 next = TreeRoute.NextWaypoint(point, target, 0.5f, boxes, Map, truck, ref corner);
                Assert.AreNotEqual(point, next);
                if (next == target) return;
                point = next;
            }
            Assert.Fail("Route did not reach the truck.");
        }
    }
}
