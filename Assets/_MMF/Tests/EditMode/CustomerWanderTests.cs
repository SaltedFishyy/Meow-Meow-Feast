using MMF.Combat;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class CustomerWanderTests
    {
        [TestCase(0f)]
        [TestCase(3f)]
        public void PointsStayInsideMapAndClearOfTruck(float minimumDistance)
        {
            Rect map = new Rect(-12f, -9f, 30f, 20f);
            Rect truck = new Rect(-3f, -2f, 10f, 6f);
            var random = new System.Random(31);
            float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

            for (int i = 0; i < 1000; i++)
            {
                Assert.IsTrue(CustomerWander.TryPickPoint(map, truck, minimumDistance, Range, out Vector2 point));
                Assert.IsTrue(map.Contains(point));
                Assert.IsFalse(truck.Contains(point));
                float dx = Mathf.Max(0f, Mathf.Abs(point.x - truck.center.x) - truck.width * 0.5f);
                float dy = Mathf.Max(0f, Mathf.Abs(point.y - truck.center.y) - truck.height * 0.5f);
                Assert.GreaterOrEqual(Mathf.Sqrt(dx * dx + dy * dy), minimumDistance);
            }
        }

        [TestCase(0f, 0f)]
        [TestCase(1f, 3f)]
        public void InsufficientSpaceReturnsFalse(float margin, float minimumDistance)
        {
            Rect truck = new Rect(0f, 0f, 4f, 4f);
            Rect map = Rect.MinMaxRect(-margin, -margin, 4f + margin, 4f + margin);
            Assert.IsFalse(CustomerWander.TryPickPoint(map, truck, minimumDistance, (min, max) => min, out _));
        }
    }
}
