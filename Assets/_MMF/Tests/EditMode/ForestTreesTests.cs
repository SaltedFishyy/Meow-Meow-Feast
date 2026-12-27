using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class ForestTreesTests
    {
        [Test]
        public void DefaultSeedsFillForestAndKeepAllLanesOpen()
        {
            var world = ScriptableObject.CreateInstance<WorldTuning>();
            var vehicle = ScriptableObject.CreateInstance<TruckTuning>();
            var trees = ScriptableObject.CreateInstance<ForestTuning>();
            try
            {
                Rect forest = new Rect(-world.Width / 2, -world.Height / 2, world.Width / 2, world.Height);
                Rect truck = new Rect(-vehicle.Length / 2, -vehicle.Width / 2, vehicle.Length, vehicle.Width);
                for (int seed = 1; seed <= 50; seed++)
                    CheckLayout(forest, truck, trees.Count, trees.MaxGroup, trees.TrunkSize, seed);
            }
            finally
            {
                Object.DestroyImmediate(trees);
                Object.DestroyImmediate(vehicle);
                Object.DestroyImmediate(world);
            }
        }

        private static void CheckLayout(Rect forest, Rect truck, int count, int maxGroup, float trunk, int seed)
        {
            var groups = ForestTrees.Layout(forest, truck, count, maxGroup, trunk, seed);
            var repeat = ForestTrees.Layout(forest, truck, count, maxGroup, trunk, seed);
            Assert.AreEqual(groups.Count, repeat.Count);
            int total = 0;
            for (int i = 0; i < groups.Count; i++)
            {
                Vector2[] group = groups[i];
                CollectionAssert.AreEqual(group, repeat[i]);
                Assert.That(group.Length, Is.InRange(2, 3));
                total += group.Length;
                for (int j = 0; j < group.Length; j++)
                {
                    var box = new Rect(group[j] - Vector2.one * (trunk / 2), Vector2.one * trunk);
                    Assert.GreaterOrEqual(box.xMin - forest.xMin, truck.width + 1);
                    Assert.LessOrEqual(box.xMax, forest.xMax);
                    Assert.GreaterOrEqual(box.yMin - forest.yMin, truck.height + 1);
                    Assert.GreaterOrEqual(forest.yMax - box.yMax, truck.height + 1);
                    Assert.IsTrue(Separated(box, truck, truck.size + Vector2.one * 3));
                    for (int k = 0; k < j; k++)
                    {
                        Vector2 delta = group[j] - group[k];
                        Assert.GreaterOrEqual(Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) - trunk, 1.6f);
                    }
                }

                Rect bounds = BoundsOf(group, trunk);
                for (int k = 0; k < i; k++)
                    Assert.IsTrue(Separated(bounds, BoundsOf(groups[k], trunk), truck.size + Vector2.one));
            }
            Assert.AreEqual(22, total, $"seed {seed}");
        }

        private static Rect BoundsOf(Vector2[] points, float trunk)
        {
            Vector2 min = points[0], max = points[0];
            foreach (var point in points)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return new Rect(min - Vector2.one * (trunk / 2), max - min + Vector2.one * trunk);
        }

        private static bool Separated(Rect a, Rect b, Vector2 gap) =>
            a.xMin - b.xMax >= gap.x || b.xMin - a.xMax >= gap.x ||
            a.yMin - b.yMax >= gap.y || b.yMin - a.yMax >= gap.y;

        [Test, Timeout(1000)]
        public void TinyForestReturnsWithoutRetrying()
        {
            Assert.IsEmpty(ForestTrees.Layout(new Rect(-1, -1, 1, 2), new Rect(-6, -3.5f, 12, 7),
                22, 3, 0.8f, 1));
        }
    }
}
