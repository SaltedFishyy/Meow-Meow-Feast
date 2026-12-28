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
                var forests = new[] { new Rect(-59, 6, 28, 17), new Rect(-13, -22, 26, 15), new Rect(32, 7, 24, 14) };
                var shapes = System.Array.ConvertAll(forests, ForestTreesTests.Outline);
                int inner = 0;
                float innerArea = 0f, outerArea = 0f;
                for (int seed = 1; seed <= 20; seed++)
                {
                    var boxes = ForestLayout.Build(shapes, ForestTreesTests.Map, trees, seed);
                    var layout = MushroomPatches.Layout(forests, boxes, tuning, seed);
                    var repeat = MushroomPatches.Layout(forests, boxes, tuning, seed);
                    int total = 0;
                    for (int i = 0; i < forests.Length; i++)
                    {
                        Rect forest = forests[i];
                        var points = layout[i];
                        CollectionAssert.AreEqual(points, repeat[i]);
                        Assert.GreaterOrEqual(points.Count, 3);
                        total += points.Count;
                        float inset = forest.height / 4f;
                        var core = Rect.MinMaxRect(forest.xMin + inset, forest.yMin + inset,
                            forest.xMax - inset, forest.yMax - inset);
                        innerArea += core.width * core.height;
                        outerArea += forest.width * forest.height - core.width * core.height;
                        for (int j = 0; j < points.Count; j++)
                        {
                            Vector2 p = points[j];
                            Assert.IsTrue(forest.Contains(p));
                            if (core.Contains(p)) inner++;
                            foreach (Rect box in boxes) Assert.GreaterOrEqual(Gap(p, box), 0.99999f);
                            for (int k = 0; k < j; k++)
                                Assert.GreaterOrEqual(Vector2.Distance(p, points[k]), tuning.MushroomSpacing);
                        }
                    }
                    Assert.AreEqual(24, total, $"seed {seed}");
                }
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
                var points = MushroomPatches.Layout(new[] { new Rect(-10, -10, 3, 3) },
                    System.Array.Empty<Rect>(), tuning, 1);
                Assert.AreEqual(1, points[0].Count);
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
