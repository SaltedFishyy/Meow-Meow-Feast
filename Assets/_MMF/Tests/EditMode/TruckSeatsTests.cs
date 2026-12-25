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
                Vector2 origin = new Vector2(-0.25f, 2.25f);
                near.transform.position = TruckSeats.SeatPosition(Vector2.zero, 0);
                far.transform.position = TruckSeats.SeatPosition(Vector2.zero, 3);
                var seats = new[] { near.AddComponent<TruckSeat>(), far.AddComponent<TruckSeat>() };
                Assert.AreSame(seats[0], TruckSeats.NearestFree(origin, 1f, Vector2.zero, seats));
                var customer = guest.AddComponent<Customer>();
                // Awake does not run in EditMode, so provide the physics parts that Sit restores.
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Customer).GetField("_body", flags).SetValue(customer, guest.AddComponent<Rigidbody2D>());
                typeof(Customer).GetField("_collider", flags).SetValue(customer, guest.AddComponent<BoxCollider2D>());
                seats[0].Bind(customer);
                Assert.IsTrue(customer.Seated);
                Assert.AreEqual(near.transform.position, guest.transform.position);
                Assert.IsNull(PlayerCarry.Nearest(Vector2.zero, 2f, new[] { customer }));
                Assert.AreSame(seats[1], TruckSeats.NearestFree(origin, 1f, Vector2.zero, seats));
                Assert.IsNull(TruckSeats.NearestFree(origin, 0.99f, Vector2.zero, seats));
                far.SetActive(false);
                Assert.IsNull(TruckSeats.NearestFree(origin, 1f, Vector2.zero, seats));
                Object.DestroyImmediate(guest);
                Assert.AreSame(seats[0], TruckSeats.NearestFree(new Vector2(-2f, 0f), 0.5f, Vector2.zero, seats));
            }
            finally
            {
                if (guest != null) Object.DestroyImmediate(guest);
                Object.DestroyImmediate(near);
                Object.DestroyImmediate(far);
            }
        }

        [TestCase(4, 3, 0)]
        [TestCase(10, 3, 0)]
        [TestCase(8, 6, 0)]
        [TestCase(9, 6, 4)]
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
                new Rect(left, interior.yMin, doorWidth, interior.height)
            };
            bool fits = TruckSeats.TryPosition(interior, doorWidth, out Vector2 table);
            Assert.AreEqual(expected == 4, fits);
            if (!fits) return;

            Assert.AreEqual(new Vector2(interior.xMax - 1.5f, interior.center.y), table);
            CheckFootprint(new Rect(table - new Vector2(0.5f, 1.25f), new Vector2(1f, 2.5f)));
            for (int i = 0; i < expected; i++)
            {
                Vector2 center = TruckSeats.SeatPosition(table, i);
                Assert.AreEqual(table + new Vector2(i % 2 == 0 ? -1f : 1f, i < 2 ? 0.75f : -0.75f), center);
                CheckFootprint(new Rect(center - Vector2.one * 0.5f, Vector2.one));
            }

            void CheckFootprint(Rect seat)
            {
                Assert.GreaterOrEqual(seat.xMin, interior.xMin);
                Assert.GreaterOrEqual(seat.yMin, interior.yMin);
                Assert.LessOrEqual(seat.xMax, interior.xMax);
                Assert.LessOrEqual(seat.yMax, interior.yMax);
                foreach (Rect obstacle in blocked) Assert.IsFalse(seat.Overlaps(obstacle));
                blocked.Add(seat);
            }
        }
    }
}
