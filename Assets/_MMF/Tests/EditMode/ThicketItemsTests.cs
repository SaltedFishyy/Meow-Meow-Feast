using MMF.Player;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class ThicketItemsTests
    {
        private static readonly Rect Map = new(-10, -10, 20, 20);
        private static readonly Rect Truck = new(6, 6, 2, 2);
        private static readonly Rect Box = new(-2, -2, 4, 4);

        [TestCase(-1, 0, -2.3f, 0)]
        [TestCase(1, 0, 2.3f, 0)]
        [TestCase(0, -1, 0, -2.3f)]
        [TestCase(0, 1, 0, 2.3f)]
        public void ClosestSide(float x, float y, float expectedX, float expectedY)
        {
            Check(new Vector2(x, y), new[] { Box }, Map, Truck, new Vector2(expectedX, expectedY));
        }

        [Test]
        public void MapEdgeForcesNextSide()
        {
            Check(new Vector2(-1.9f, 1), new[] { Box }, new Rect(-2, -10, 12, 20), Truck,
                new Vector2(-1.9f, 2.3f));
        }

        [Test]
        public void NarrowGapUsesNearestOpenPartOfSide()
        {
            Rect neighbour = new(2.1f, -3, 3, 3);
            Check(new Vector2(1.9f, 0), new[] { Box, neighbour }, Map, Truck, new Vector2(2.3f, 0.3f));
        }

        [Test]
        public void TruckBlocksNearestSide()
        {
            Check(new Vector2(1.9f, 1), new[] { Box }, Map, new Rect(2, -3, 3, 6),
                new Vector2(1.7f, 2.3f));
        }

        [Test]
        public void OutsideCenterStaysPutEvenNearEdge()
        {
            Vector2 point = new(2.1f, 0);
            Assert.IsFalse(ThicketItems.TryFindExit(point, new[] { Box }, Map, Truck, out var target));
            Assert.AreEqual(point, target);
        }

        private static void Check(Vector2 point, Rect[] boxes, Rect map, Rect truck, Vector2 expected)
        {
            Assert.IsTrue(ThicketItems.TryFindExit(point, boxes, map, truck, out var target));
            Assert.That(Vector2.Distance(target, expected), Is.LessThan(0.0001f));
        }
    }
}
