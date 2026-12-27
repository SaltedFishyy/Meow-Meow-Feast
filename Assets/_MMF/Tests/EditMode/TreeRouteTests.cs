using MMF.Combat;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class TreeRouteTests
    {
        private static readonly Rect Map = new Rect(-12, -12, 24, 24);
        private static readonly Rect Truck = new Rect(9, 9, 2, 2);
        private static readonly Rect Tree = new Rect(-0.5f, -0.5f, 1, 1);

        [Test]
        public void ClearPathPreservesTargetAndClearsOldCorner()
        {
            Vector2? corner = Vector2.one;
            Vector2 target = new Vector2(5, 3);
            foreach (var trees in new[] { System.Array.Empty<Rect>(), new[] { Tree } })
            {
                Assert.AreEqual(target, TreeRoute.NextWaypoint(new Vector2(-5, 3), target,
                    0.5f, trees, Map, Truck, ref corner));
                Assert.IsNull(corner);
            }
        }

        [Test]
        public void CrossesSingleAndGroupedTreesFromAllDirections()
        {
            for (int count = 1; count <= 3; count++)
            {
                var trees = new Rect[count];
                for (int i = 0; i < count; i++)
                    trees[i] = new Rect((i - (count - 1) * 0.5f) * 1.7f - 0.5f, i % 2 * 0.3f - 0.5f, 1, 1);
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * Mathf.PI / 8;
                    Vector2 start = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 7;
                    Walk(start, -start, -start, trees, Map, Truck, 0.5f);
                }
            }
        }

        [Test]
        public void StopsAtNearestEdgeForEmbeddedTarget()
        {
            Walk(Vector2.left * 4, new Vector2(0.35f, 0), new Vector2(1.1f, 0),
                new[] { Tree }, Map, Truck, 0.5f);
        }

        [Test]
        public void OnlySmallBodyFitsBetweenTrees()
        {
            var trees = new[] { new Rect(-1.5f, -0.5f, 1, 1), new Rect(0.5f, -0.5f, 1, 1) };
            Vector2? corner = null;
            Vector2 end = Vector2.up * 5;
            Assert.AreEqual(end, TreeRoute.NextWaypoint(-end, end, 0.2f, trees, Map, Truck, ref corner));
            Walk(-end, end, end, trees, Map, Truck, 0.7f);
        }

        [Test]
        public void AvoidsNarrowTruckAndMapGaps()
        {
            Vector2 start = new Vector2(-5, 0.4f), end = new Vector2(5, 0.4f);
            Walk(start, end, end, new[] { Tree }, Map, new Rect(-2, 1.3f, 4, 3), 0.6f);
            Walk(start, end, end, new[] { Tree }, new Rect(-12, -12, 24, 13.3f), Truck, 0.6f);
        }

        [Test]
        public void CommitsToShorterSideAsTargetMoves()
        {
            Vector2? corner = null;
            var trees = new[] { Tree };
            Vector2 first = TreeRoute.NextWaypoint(Vector2.left * 4, new Vector2(4, 0.2f),
                0.5f, trees, Map, Truck, ref corner);
            Assert.Greater(first.y, 0);
            Assert.AreEqual(first, TreeRoute.NextWaypoint(Vector2.left * 4, new Vector2(4, -0.2f),
                0.5f, trees, Map, Truck, ref corner));
        }

        private static void Walk(Vector2 position, Vector2 target, Vector2 expected,
            Rect[] trees, Rect map, Rect truck, float half)
        {
            Vector2? corner = null;
            for (int step = 0; step < 500; step++)
            {
                Vector2 next = TreeRoute.NextWaypoint(position, target, half, trees, map, truck, ref corner);
                Assert.That(next.x, Is.InRange(map.xMin + half, map.xMax - half));
                Assert.That(next.y, Is.InRange(map.yMin + half, map.yMax - half));
                if (position == expected)
                {
                    Assert.AreEqual(expected, next);
                    return;
                }
                Vector2 moved = Vector2.MoveTowards(position, next, 0.07f);
                Assert.AreNotEqual(position, moved);
                Rect body = new Rect(moved - Vector2.one * half, Vector2.one * (2 * half));
                foreach (Rect tree in trees) Assert.IsFalse(body.Overlaps(tree));
                Assert.IsFalse(body.Overlaps(truck));
                position = moved;
            }
            Assert.Fail("Route did not converge.");
        }
    }
}
