using MMF.Combat;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class AnimalRoamingTests
    {
        private static readonly Rect Map = new Rect(-10, -10, 20, 20);
        private static readonly Rect Truck = new Rect(-2, -2, 4, 4);

        [Test]
        public void ChoosesFarthestOutwardPointInsideMapAndClearOfTruck()
        {
            Vector2[] samples = { new(12, 5), new(9.9f, 5), new(-9, 6), new(2, 5), new(7, 5) };
            Vector2 point = AnimalRoaming.PickFleePoint(new(1, 5), new(0, 5), Map, Truck, 0.35f, samples);
            Assert.AreEqual(new Vector2(7, 5), point);
        }

        [Test]
        public void RejectsTruckAndClearanceBand()
        {
            Vector2[] samples = { new(0, 0), new(-2.2f, 0), new(-4, 0) };
            Vector2 point = AnimalRoaming.PickFleePoint(new(-5, 0), new(-6, 0), Map, Truck, 0.35f, samples);
            Assert.AreEqual(new Vector2(-4, 0), point);
        }

        [Test]
        public void RejectsRouteWhoseFirstCornerLeadsTowardPlayer()
        {
            Vector2[] samples = { new(9, 5), new(-5, -3) };
            Vector2 point = AnimalRoaming.PickFleePoint(new(-5, 0), new(-5, 1), Map, Truck, 0.35f, samples);
            Assert.AreEqual(new Vector2(-5, -3), point);
        }

        [Test]
        public void CornerFallbackKeepsMovingAlongMap()
        {
            Vector2 start = new(9.55f, 9.55f);
            Vector2 point = AnimalRoaming.PickFleePoint(start, new(8, 8), Map, Truck, 0.35f,
                new[] { start, Vector2.zero });
            Assert.IsTrue(Map.Contains(point));
            Assert.IsFalse(Truck.Contains(point));
            Assert.Greater(Vector2.Distance(start, point), 1f);
        }

        [Test]
        public void LatestHitRestartsTimerAndExpiryReturnsToWandering()
        {
            var timer = new AnimalRoaming.FleeTimer();
            Assert.IsFalse(timer.Active(0, 4));
            timer.Hit(1);
            Assert.IsTrue(timer.Active(4, 4));
            timer.Hit(4);
            Assert.IsTrue(timer.Active(5, 4));
            Assert.IsFalse(timer.Active(8, 4));
        }
    }
}
