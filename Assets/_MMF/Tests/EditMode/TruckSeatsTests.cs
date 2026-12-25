using System.Collections.Generic;
using System.Reflection;
using MMF.Combat;
using MMF.Player;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class TruckSeatsTests
    {
        [Test]
        public void NearestFreeUsesEdgesAndSkipsOccupiedOrInactiveSeats()
        {
            var near = new GameObject("Near");
            var far = new GameObject("Far");
            var guest = new GameObject("Guest");
            try
            {
                near.transform.position = Vector3.right;
                far.transform.position = Vector3.left * 1.5f;
                var seats = new[] { near.AddComponent<TruckSeat>(), far.AddComponent<TruckSeat>() };
                Assert.AreSame(seats[0], TruckSeats.NearestFree(Vector2.zero, 1f, seats));
                var customer = guest.AddComponent<Customer>();
                // Awake does not run in EditMode, so provide the physics parts that Sit restores.
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Customer).GetField("_body", flags).SetValue(customer, guest.AddComponent<Rigidbody2D>());
                typeof(Customer).GetField("_collider", flags).SetValue(customer, guest.AddComponent<BoxCollider2D>());
                seats[0].Bind(customer);
                Assert.IsTrue(customer.Seated);
                Assert.AreEqual(near.transform.position, guest.transform.position);
                Assert.IsNull(PlayerCarry.Nearest(Vector2.zero, 2f, new[] { customer }));
                Assert.AreSame(seats[1], TruckSeats.NearestFree(Vector2.zero, 1f, seats));
                Assert.IsNull(TruckSeats.NearestFree(Vector2.zero, 0.99f, seats));
                far.SetActive(false);
                Assert.IsNull(TruckSeats.NearestFree(Vector2.zero, 1f, seats));
                Object.DestroyImmediate(guest);
                Assert.AreSame(seats[0], TruckSeats.NearestFree(Vector2.zero, 0.5f, seats));
            }
            finally
            {
                if (guest != null) Object.DestroyImmediate(guest);
                Object.DestroyImmediate(near);
                Object.DestroyImmediate(far);
            }
        }

        [TestCase(4, 3, 0)]
        [TestCase(10, 3, 3)]
        [TestCase(10, 6, 4)]
        [TestCase(12, 7, 4)]
        public void LayoutKeepsDoorsAndStationClear(int length, int width, int expected)
        {
            var interior = new Rect(2f, -3f, length - 1f, width - 1f);
            const float doorWidth = 2f;
            float left = interior.center.x - doorWidth / 2f;
            var blocked = new List<Rect>
            {
                new Rect(interior.xMin, interior.yMax - 1f, 1f, 1f),
                new Rect(left, interior.yMin, doorWidth, 1f),
                new Rect(left, interior.yMax - 1f, doorWidth, 1f)
            };
            int count = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!TruckSeats.TryPosition(interior, doorWidth, i, out Vector2 center)) continue;
                var seat = new Rect(center - Vector2.one * 0.5f, Vector2.one);
                Assert.GreaterOrEqual(seat.xMin, interior.xMin);
                Assert.GreaterOrEqual(seat.yMin, interior.yMin);
                Assert.LessOrEqual(seat.xMax, interior.xMax);
                Assert.LessOrEqual(seat.yMax, interior.yMax);
                foreach (Rect obstacle in blocked) Assert.IsFalse(seat.Overlaps(obstacle));
                blocked.Add(seat);
                count++;
            }
            Assert.AreEqual(expected, count);
        }
    }
}
