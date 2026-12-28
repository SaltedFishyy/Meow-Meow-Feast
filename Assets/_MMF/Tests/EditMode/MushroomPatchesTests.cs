using System.Collections.Generic;
using System.Linq;
using MMF.Combat;
using MMF.Cooking;
using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class MushroomPatchesTests
    {
        [Test]
        public void DefaultForestPathsAllowMushroomsWithClearance()
        {
            var trees = ScriptableObject.CreateInstance<ForestTuning>();
            var tuning = ScriptableObject.CreateInstance<ForageTuning>();
            try
            {
                Assert.AreEqual(8, tuning.MushroomCount);
                Assert.AreEqual(24, tuning.MushroomSpotCount);
                Assert.AreEqual(3f, tuning.MushroomSpacing);
                Assert.AreEqual(2f, tuning.MushroomDepth);
                Assert.AreEqual(30f, tuning.MushroomRegrow);
                Assert.AreEqual(1, tuning.MushroomSeed);
                Assert.AreEqual(6, tuning.AnimalCount);
                var regions = WorldLayout.CreateDefaultRegions();
                Assert.AreEqual(7, regions.Length);
                var forests = regions.Where(r => r.Type == WorldLayout.Kind.Forest)
                    .Select(r => new RegionShape(r.ControlPoints)).OrderByDescending(r => r.Area).ToArray();
                Assert.AreEqual(4, forests.Length);
                var map = ForestTreesTests.Map;
                const float gap = 1f;
                int inner = 0;
                float innerArea = 0f, outerArea = 0f;
                for (int seed = 1; seed <= 20; seed++)
                {
                    var boxes = ForestLayout.Build(forests, map, trees, seed);
                    var layout = MushroomPatches.Layout(forests, map, boxes, tuning, seed);
                    var repeat = MushroomPatches.Layout(forests, map, boxes, tuning, seed);
                    var all = new List<Vector2>();
                    for (int i = 0; i < forests.Length; i++)
                    {
                        var forest = forests[i];
                        var points = layout[i];
                        CollectionAssert.AreEqual(points, repeat[i]);
                        Assert.GreaterOrEqual(points.Count, 3);
                        if (i > 0) Assert.GreaterOrEqual(layout[0].Count, 2 * points.Count);
                        foreach (Vector2 p in points)
                        {
                            Assert.IsTrue(map.Contains(p) && forest.Contains(p));
                            Assert.GreaterOrEqual(forest.DistanceToEdge(p), gap);
                            if (forest.DistanceToEdge(p) > trees.EdgeWidth) inner++;
                            foreach (Rect box in boxes) Assert.GreaterOrEqual(Gap(p, box), gap - 0.00001f);
                            foreach (Vector2 other in all)
                                Assert.GreaterOrEqual(Vector2.Distance(p, other), tuning.MushroomSpacing);
                            all.Add(p);
                        }

                        // Estimate usable area independently of the layout's candidate grid.
                        var bounds = forest.Bounds;
                        for (float x = bounds.xMin; x < bounds.xMax; x += 0.5f)
                            for (float y = bounds.yMin; y < bounds.yMax; y += 0.5f)
                            {
                                var p = new Vector2(x, y);
                                if (!map.Contains(p) || !forest.Contains(p)) continue;
                                float depth = forest.DistanceToEdge(p);
                                if (depth < gap || boxes.Exists(b => Gap(p, b) < gap)) continue;
                                if (depth > trees.EdgeWidth) innerArea += 0.25f;
                                else outerArea += 0.25f;
                            }
                    }
                    Assert.AreEqual(24, all.Count, $"seed {seed}");
                }
                Assert.Greater(innerArea, 0f);
                Assert.Greater(outerArea, 0f);
                Assert.Greater(inner / innerArea, (20 * 24 - inner) / outerArea);
            }
            finally
            {
                Object.DestroyImmediate(trees);
                Object.DestroyImmediate(tuning);
            }
        }

        private static float Gap(Vector2 p, Rect box) => Vector2.Distance(p,
            new Vector2(Mathf.Clamp(p.x, box.xMin, box.xMax), Mathf.Clamp(p.y, box.yMin, box.yMax)));

        [Test]
        public void CrowdedForestStopsAfterOneSpot()
        {
            var tuning = ScriptableObject.CreateInstance<ForageTuning>();
            try
            {
                var small = ForestTreesTests.Outline(new Rect(-40, -10, 3, 3));
                var large = ForestTreesTests.Outline(new Rect(0, -12, 30, 24));
                var map = ForestTreesTests.Map;
                var empty = System.Array.Empty<Rect>();
                Assert.IsEmpty(MushroomPatches.Layout(System.Array.Empty<RegionShape>(), map, empty, tuning, 1));
                var points = MushroomPatches.Layout(new[] { small }, map, empty, tuning, 1);
                Assert.AreEqual(1, points[0].Count);
                points = MushroomPatches.Layout(new[] { small, large }, map, empty, tuning, 1);
                Assert.AreEqual(1, points[0].Count);
                Assert.AreEqual(23, points[1].Count);
            }
            finally
            {
                Object.DestroyImmediate(tuning);
            }
        }

        [Test]
        public void OverlappingForestsShareSpacingAndUseClippedArea()
        {
            var tuning = ScriptableObject.CreateInstance<ForageTuning>();
            try
            {
                var large = ForestTreesTests.Outline(new Rect(-30, -12, 60, 24));
                var small = ForestTreesTests.Outline(new Rect(0, -12, 30, 24));
                var map = new Rect(0, -20, 40, 40);
                var points = MushroomPatches.Layout(new[] { large, small }, map, System.Array.Empty<Rect>(), tuning, 1);
                Assert.AreEqual(12, points[0].Count);
                Assert.AreEqual(12, points[1].Count);
                foreach (var p in points.SelectMany(group => group)) Assert.IsTrue(map.Contains(p));
                foreach (var a in points[0])
                    foreach (var b in points[1])
                        Assert.GreaterOrEqual(Vector2.Distance(a, b), tuning.MushroomSpacing);
            }
            finally
            {
                Object.DestroyImmediate(tuning);
            }
        }

        [Test]
        public void FleeFromBoundaryOrOutsideStaysInAssignedArea()
        {
            var area = new Rect(0, -25, 60, 50);
            var truck = new Rect(-6, -3, 12, 6);
            var samples = new[] { new Vector2(-12, 10), new Vector2(61, 0), new Vector2(5, 26) };
            for (int y = -24; y <= 24; y++)
                foreach (float x in new[] { -10f, 0.45f, 59.55f })
                {
                    var start = new Vector2(x, y);
                    var point = AnimalRoaming.PickFleePoint(start, start + Vector2.right,
                        area, truck, 0.35f, samples);
                    Assert.IsTrue(area.Contains(point));
                    Assert.IsFalse(truck.Contains(point));
                    Assert.AreNotEqual(start, point);
                }
        }
    }
}
