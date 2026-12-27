using System.Collections.Generic;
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
        public void DefaultLayoutsFillAllQuadrantsAndRespectClearances()
        {
            var world = ScriptableObject.CreateInstance<WorldTuning>();
            var vehicle = ScriptableObject.CreateInstance<TruckTuning>();
            var trees = ScriptableObject.CreateInstance<ForestTuning>();
            var tuning = ScriptableObject.CreateInstance<ForageTuning>();
            try
            {
                Assert.AreEqual(8, tuning.MushroomCount);
                Assert.AreEqual(8f, tuning.MushroomSpacing);
                Assert.AreEqual(1, tuning.MushroomSeed);
                Assert.AreEqual(6, tuning.AnimalCount);
                Rect forest = new Rect(-world.Width / 2, -world.Height / 2, world.Width / 2, world.Height);
                Rect truck = new Rect(-vehicle.Length / 2, -vehicle.Width / 2, vehicle.Length, vehicle.Width);
                Vector2 size = Vector2.one * trees.TrunkSize;
                for (int seed = 1; seed <= 50; seed++)
                {
                    var trunks = new List<Rect>();
                    foreach (var group in ForestTrees.Layout(forest, truck, trees.Count,
                        trees.MaxGroup, trees.TrunkSize, seed))
                        foreach (var center in group)
                            trunks.Add(new Rect(center - size / 2, size));

                    List<Vector2> Place() => MushroomPatches.Layout(forest, truck, trunks,
                        tuning.MushroomCount, tuning.MushroomSpacing, seed);
                    var points = Place();
                    Assert.AreEqual(8, points.Count, $"seed {seed}");
                    CollectionAssert.AreEqual(points, Place());
                    var quadrants = new HashSet<(bool, bool)>();
                    for (int i = 0; i < points.Count; i++)
                    {
                        Vector2 p = points[i];
                        quadrants.Add((p.x < forest.center.x, p.y < forest.center.y));
                        Assert.That(p.x, Is.InRange(forest.xMin + 1, forest.xMax - 1));
                        Assert.That(p.y, Is.InRange(forest.yMin + 1, forest.yMax - 1));
                        Assert.GreaterOrEqual(Gap(p, truck), 3f);
                        foreach (Rect trunk in trunks) Assert.GreaterOrEqual(Gap(p, trunk), 1f);
                        for (int j = 0; j < i; j++)
                            Assert.GreaterOrEqual(Vector2.Distance(p, points[j]), 8f);
                    }
                    Assert.AreEqual(4, quadrants.Count);
                }
            }
            finally
            {
                Object.DestroyImmediate(world);
                Object.DestroyImmediate(vehicle);
                Object.DestroyImmediate(trees);
                Object.DestroyImmediate(tuning);
            }
        }

        private static float Gap(Vector2 p, Rect box) => Vector2.Distance(p,
            new Vector2(Mathf.Clamp(p.x, box.xMin, box.xMax), Mathf.Clamp(p.y, box.yMin, box.yMax)));

        [Test]
        public void CrowdedForestStopsAfterOneSpot()
        {
            var points = MushroomPatches.Layout(new Rect(-10, -10, 3, 3), default,
                System.Array.Empty<Rect>(), 8, 8f, 1);
            Assert.AreEqual(1, points.Count);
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
