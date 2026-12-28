using System.Collections.Generic;
using System.Linq;
using MMF.Combat;
using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class ForestTreesTests
    {
        internal static readonly Rect[] Forests =
        {
            new Rect(-59, 6, 28, 17), new Rect(-13, -22, 26, 15), new Rect(32, 7, 24, 14)
        };

        [Test]
        public void AllPathsConnectToThroughLanesAndReachTruck()
        {
            var tuning = ScriptableObject.CreateInstance<ForestTuning>();
            try
            {
                Assert.AreEqual(2f, tuning.PathWidth);
                Assert.AreEqual(4.5f, tuning.ThicketSize);
                Assert.AreEqual(1.5f, tuning.Spacing);
                for (int seed = 1; seed <= 20; seed++)
                {
                    var boxes = ForestTrees.BuildThickets(Forests, tuning.PathWidth, tuning.ThicketSize, seed);
                    Assert.LessOrEqual(boxes.Count, 40);
                    CollectionAssert.AreEqual(boxes, ForestTrees.BuildThickets(Forests, 2, 4.5f, seed));
                    foreach (Rect forest in Forests) CheckPaths(forest, boxes);
                }
            }
            finally
            {
                Object.DestroyImmediate(tuning);
            }
        }

        private static void CheckPaths(Rect forest, List<Rect> boxes)
        {
            var strips = boxes.Where(b => forest.Contains(b.center)).GroupBy(b => b.xMin)
                .OrderBy(g => g.Key).ToArray();
            Assert.GreaterOrEqual(strips.Length - 1, 3);
            float right = forest.xMin;
            for (int i = 0; i < strips.Length; i++)
            {
                var rows = strips[i].OrderBy(b => b.yMin).ToArray();
                if (i == 0 || i == strips.Length - 1) Assert.GreaterOrEqual(rows.Length - 1, 3);
                if (i == 0) Assert.AreEqual(right, rows[0].xMin);
                else
                {
                    Assert.That(rows[0].xMin - right, Is.EqualTo(2f).Within(0.00001f));
                    Walk(new Vector2(right + 1, forest.center.y), boxes);
                }
                right = rows[0].xMax;
                Assert.AreEqual(forest.yMin, rows[0].yMin);
                Assert.That(rows.Last().yMax, Is.EqualTo(forest.yMax).Within(0.00001f));
                for (int j = 0; j < rows.Length; j++)
                {
                    Rect box = rows[j];
                    Assert.Greater(box.width, 0);
                    Assert.Greater(box.height, 0);
                    Assert.AreEqual(right, box.xMax);
                    if (j == 0) continue;
                    // Every horizontal gap spans the strip and meets a full-height lane.
                    Assert.That(box.yMin - rows[j - 1].yMax, Is.EqualTo(2f).Within(0.00001f));
                    Walk(new Vector2(box.center.x, box.yMin - 1), boxes);
                }
            }
            Assert.That(right, Is.EqualTo(forest.xMax).Within(0.00001f));
        }

        private static void Walk(Vector2 point, List<Rect> boxes)
        {
            var map = new Rect(-60, -25, 120, 50);
            var truck = new Rect(-6, -3.5f, 12, 7);
            var target = new Vector2(0, point.y > 0 ? 4.5f : -4.5f);
            Vector2? corner = null;
            for (int step = 0; step <= boxes.Count * 4; step++)
            {
                Vector2 next = TreeRoute.NextWaypoint(point, target, 0.5f, boxes, map, truck, ref corner);
                Assert.AreNotEqual(point, next);
                if (next == target) return;
                point = next;
            }
            Assert.Fail("Route did not reach the truck.");
        }
    }
}
