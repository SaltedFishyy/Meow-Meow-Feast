using MMF.Combat;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class TruckExitRouteTests
    {
        [Test]
        public void CabKeepsTheDoorInTheKitchenAndMakesTheFrontLonger()
        {
            var exterior = Rect.MinMaxRect(-6f, -3.5f, 9f, 3.5f);
            var interior = Rect.MinMaxRect(-5.5f, -3f, 5.5f, 3f);
            Assert.AreEqual(0f, TruckExitRoute.OuterDoor(exterior, interior.center.x, true, 0.4f).x);
            // Below the truck, just right of the door: the top route would have to walk around the cab.
            var next = TruckExitRoute.NextWaypoint(new Vector2(0f, 2f), new Vector2(1f, -8f), exterior, interior, 0.4f);
            Assert.AreEqual(0f, next.x);
            Assert.Less(next.y, 0f);
            // Beside the cab nose, above the middle.
            next = TruckExitRoute.NextWaypoint(Vector2.zero, new Vector2(11f, 1f), exterior, interior, 0.4f);
            Assert.AreEqual(0f, next.x);
            Assert.Greater(next.y, 0f);
        }

        [TestCase(4, -2, 0, 7, 1)]
        [TestCase(-4, -2, 3, 6, 1)]
        [TestCase(4, 2, 0, -7, -1)]
        [TestCase(4, 0, -2, -6, -1)]
        [TestCase(0, 0, -8, 2, 1)]
        [TestCase(0, 0, 8, -2, -1)]
        [TestCase(-3, -2, -8, 0.2f, -1)]
        [TestCase(3, 2, 8, -0.2f, 1)]
        [TestCase(0, 2.8f, 0, 3.1f, 1)]
        public void WalksThroughShorterDoorWithoutCrossingWalls(float x, float y, float px, float py, int side)
        {
            var center = new Vector2(8, -3);
            var exterior = new Rect(center - new Vector2(5, 3), new Vector2(10, 6));
            var interior = new Rect(center - new Vector2(4.5f, 2.5f), new Vector2(9, 5));
            var position = center + new Vector2(x, y);
            var player = center + new Vector2(px, py);
            const float halfSize = 0.4f;
            for (int i = 0; i < 500; i++)
            {
                var next = TruckExitRoute.NextWaypoint(position, player, exterior, interior, halfSize);
                position = Vector2.MoveTowards(position, next, 0.03f);
                Vector2 local = position - center;
                Assert.That(Mathf.Abs(local.x) + halfSize, Is.LessThanOrEqualTo(4.5f));
                if (Mathf.Abs(local.y) + halfSize > 2.5f)
                    Assert.That(local.x, Is.EqualTo(0f).Within(0.0001f));
                if (side * local.y >= 3.5f) return;
            }
            Assert.Fail($"Did not clear the expected door. Last position {position}");
        }
    }
}
