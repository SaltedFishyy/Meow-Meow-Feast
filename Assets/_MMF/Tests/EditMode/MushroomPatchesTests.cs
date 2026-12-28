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
        public void DefaultForestPathsAllowMushroomsWithClearance()
        {
            var vehicle = ScriptableObject.CreateInstance<TruckTuning>();
            var trees = ScriptableObject.CreateInstance<ForestTuning>();
            var tuning = ScriptableObject.CreateInstance<ForageTuning>();
            try
            {
                Assert.AreEqual(8, tuning.MushroomCount);
                Assert.AreEqual(8f, tuning.MushroomSpacing);
                Assert.AreEqual(1, tuning.MushroomSeed);
                Assert.AreEqual(6, tuning.AnimalCount);
                Rect truck = new Rect(-vehicle.Length / 2, -vehicle.Width / 2, vehicle.Length, vehicle.Width);
                var forests = ForestTreesTests.Forests;
                var boxes = ForestTrees.BuildThickets(forests, trees.PathWidth, trees.ThicketSize, trees.Seed);
                int total = 0;
                for (int i = 0; i < forests.Length; i++)
                {
                    Rect forest = forests[i];
                    int count = tuning.MushroomCount / forests.Length + (i < tuning.MushroomCount % forests.Length ? 1 : 0);
                    List<Vector2> Place() => MushroomPatches.Layout(forest, truck, boxes,
                        count, tuning.MushroomSpacing, tuning.MushroomSeed + i);
                    var points = Place();
                    CollectionAssert.AreEqual(points, Place());
                    total += points.Count;
                    for (int j = 0; j < points.Count; j++)
                    {
                        Vector2 p = points[j];
                        Assert.IsTrue(forest.Contains(p));
                        Assert.GreaterOrEqual(Gap(p, truck), 3f);
                        foreach (Rect box in boxes) Assert.GreaterOrEqual(Gap(p, box), 1f);
                        for (int k = 0; k < j; k++)
                            Assert.GreaterOrEqual(Vector2.Distance(p, points[k]), tuning.MushroomSpacing);
                    }
                }
                Assert.Greater(total, 0);
            }
            finally
            {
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
