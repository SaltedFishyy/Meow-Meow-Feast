using System;
using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class RegionShapeTests
    {
        private static Vector2[] Notched() => new[]
        {
            new Vector2(-5,-5), new Vector2(5,-5), new Vector2(5,5), new Vector2(2,5),
            new Vector2(0,0), new Vector2(-2,5), new Vector2(-5,5)
        };

        [Test]
        public void ConcaveOutlineIncludesControlsAndExcludesNotch()
        {
            var controls = Notched();
            var shape = new RegionShape(controls);
            Assert.IsTrue(shape.IsValid);
            foreach (var p in controls)
            {
                CollectionAssert.Contains(shape.Points, p);
                Assert.IsTrue(shape.Contains(p));
                Assert.AreEqual(0, shape.DistanceToEdge(p));
            }
            Assert.IsFalse(shape.Contains(new Vector2(0, 3)));
            Assert.IsTrue(shape.Contains(Vector2.down));
            Assert.AreEqual(1, shape.DistanceToEdge(Vector2.down), 0.0001);
            Assert.IsTrue(shape.Contains(new Rect(-2, -4, 4, 2)));
            Assert.IsFalse(shape.Contains(new Rect(-6, -4, 4, 2)));
            var bridge = new Rect(-3, 2, 6, 1);
            foreach (var p in Corners(bridge)) Assert.IsTrue(shape.Contains(p));
            Assert.IsFalse(shape.Contains(bridge));
        }

        [Test]
        public void AreaAndTrianglesWorkInBothDirections()
        {
            var controls = Notched();
            var forward = new RegionShape(controls);
            Array.Reverse(controls);
            var reverse = new RegionShape(controls);
            Assert.AreEqual(forward.Area, reverse.Area, 0.0001);
            CheckTriangles(forward);
            CheckTriangles(reverse);
        }

        [TestCase(2, 4f)]
        [TestCase(16, 4f)]
        [TestCase(1, 0.00001f)]
        public void RectangleWithStraightRunsOrNarrowSides(int divisions, float height)
        {
            var controls = new List<Vector2>();
            for (int i = 0; i <= divisions; i++) controls.Add(new Vector2(i, 0));
            for (int i = divisions; i >= 0; i--) controls.Add(new Vector2(i, height));
            CheckTriangles(new RegionShape(controls), true);
            controls.Reverse();
            CheckTriangles(new RegionShape(controls), true);
        }

        private static void CheckTriangles(RegionShape shape, bool allowStraightRuns = false)
        {
            Assert.IsTrue(shape.IsValid);
            foreach (var vertex in shape.Points) Assert.IsTrue(shape.Contains(vertex));
            double sum = 0;
            var indices = shape.Triangles;
            Assert.AreEqual(0, indices.Count % 3);
            if (!allowStraightRuns) Assert.AreEqual(3 * (shape.Points.Count - 2), indices.Count);
            for (int i = 0; i < indices.Count; i += 3)
            {
                Vector2 a = shape.Points[indices[i]], b = shape.Points[indices[i + 1]];
                Vector2 c = shape.Points[indices[i + 2]];
                double area = Cross(a, b, c) / 2;
                Assert.Greater(area, 0);
                sum += area;
                Assert.IsTrue(shape.Contains((a + b + c) / 3));
            }
            Assert.AreEqual(shape.Area, sum, Math.Min(0.0001, shape.Area * 0.00001));
        }

        [Test]
        public void RejectsInsufficientCollinearAndCrossedOutlines()
        {
            Assert.IsFalse(new RegionShape(new[] { Vector2.zero, Vector2.up }).IsValid);
            Assert.IsFalse(new RegionShape(new[] { Vector2.left, Vector2.zero, Vector2.right }).IsValid);
            var crossed = new RegionShape(new[] { Vector2.zero, new Vector2(4, 4),
                new Vector2(0, 4), new Vector2(3, 0) });
            Assert.Greater(crossed.Area, 0);
            Assert.IsFalse(crossed.IsValid);
        }

        [Test]
        public void DefaultRegionsAreSeparateAndClearOfTruck()
        {
            var regions = WorldLayout.CreateDefaultRegions();
            Assert.AreEqual(7, regions.Length);
            var shapes = new List<RegionShape>();
            var clearing = new Rect(-14, -9, 28, 18);
            var corners = Corners(clearing);
            foreach (var region in regions)
            {
                Assert.AreEqual(shapes.Count < 4 ? WorldLayout.Kind.Forest : WorldLayout.Kind.Grassland, region.Type);
                var shape = new RegionShape(region.ControlPoints);
                CheckTriangles(shape);
                Assert.IsFalse(clearing.Contains(shape.Points[0]));
                Assert.IsFalse(shape.Contains(corners[0]));
                AssertDisjointEdges(shape.Points, corners);
                foreach (var other in shapes)
                {
                    Assert.IsFalse(other.Contains(shape.Points[0]));
                    Assert.IsFalse(shape.Contains(other.Points[0]));
                    AssertDisjointEdges(shape.Points, other.Points);
                }
                shapes.Add(shape);
            }
        }

        private static Vector2[] Corners(Rect r) => new[]
        {
            r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax)
        };

        private static double Cross(Vector2 a, Vector2 b, Vector2 c) =>
            ((double)b.x - a.x) * ((double)c.y - a.y) - ((double)b.y - a.y) * ((double)c.x - a.x);

        private static void AssertDisjointEdges(IReadOnlyList<Vector2> first, IReadOnlyList<Vector2> second)
        {
            for (int i = 0; i < first.Count; i++)
            for (int j = 0; j < second.Count; j++)
            {
                Vector2 a = first[i], b = first[(i + 1) % first.Count];
                Vector2 c = second[j], d = second[(j + 1) % second.Count];
                if (Cross(a, b, c) * Cross(a, b, d) > 0 || Cross(c, d, a) * Cross(c, d, b) > 0)
                    continue;
                Assert.IsTrue(Math.Max(a.x, b.x) < Math.Min(c.x, d.x) || Math.Max(c.x, d.x) < Math.Min(a.x, b.x) ||
                    Math.Max(a.y, b.y) < Math.Min(c.y, d.y) || Math.Max(c.y, d.y) < Math.Min(a.y, b.y));
            }
        }

        [Test]
        public void WarmQueriesAllocateNothing()
        {
            var shape = new RegionShape(Notched());
            var rect = new Rect(-2, -4, 4, 2);
            bool Query() => shape.Contains(rect) && shape.Contains(Vector2.down) && shape.DistanceToEdge(Vector2.down) > 0;
            Assert.IsTrue(Query());
            long before = GC.GetAllocatedBytesForCurrentThread();
            bool result = true;
            for (int i = 0; i < 100; i++) result &= Query();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.IsTrue(result);
            Assert.AreEqual(0, allocated);
        }
    }
}
