using System.Collections.Generic;
using MMF.Data;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class TruckLayoutTests
    {
        private static readonly Rect Interior = new Rect(-5.5f, -3f, 11f, 6f);
        private static readonly Rect Cab = new Rect(5.5f, -2f, 3f, 4f);
        private static readonly Vector2Int Table = new Vector2Int(8, 2);

        [Test]
        public void DefaultTruckPreservesAllStartingCenters()
        {
            var tuning = ScriptableObject.CreateInstance<TruckLayoutTuning>();
            try
            {
                var layout = new TruckLayoutSolver(Interior, 2f, tuning.Table, tuning.Frying, tuning.Soup, tuning.Driver, Cab);
                Assert.AreEqual(new Vector2Int(1, 1), layout.Driver);
                Assert.AreEqual(new Vector2(7f, 0.5f), layout.DriverCenter(layout.Driver.Value));
                Assert.AreEqual(tuning.Table, layout.Table);
                Assert.AreEqual(tuning.Frying, layout.Frying);
                Assert.AreEqual(tuning.Soup, layout.Soup);
                Assert.AreEqual(new Vector2(-5f, 2.5f), layout.CellCenter(layout.Frying));
                Assert.AreEqual(new Vector2(-5f, -2.5f), layout.CellCenter(layout.Soup));
                Assert.AreEqual(new Vector2(3.5f, 0f), layout.TableCenter);
                var seats = new[] { new Vector2(3.5f, 1.5f), new Vector2(3.5f, -1.5f),
                    new Vector2(2f, 0f), new Vector2(5f, 0f) };
                for (int i = 0; i < seats.Length; i++)
                    Assert.AreEqual(seats[i], TruckSeats.SeatPosition(layout.TableCenter, i));
            }
            finally { Object.DestroyImmediate(tuning); }
        }

        [TestCase(10, 0, 10, 0)]
        [TestCase(8, 2, 7, 1)]
        [TestCase(5, 0, 5, 1)]
        public void DriverUsesNearestFreeCell(int x, int y, int expectedX, int expectedY)
        {
            var layout = new TruckLayoutSolver(Interior, 2f, Table, Vector2Int.zero,
                new Vector2Int(0, 5), new Vector2Int(x, y));
            Assert.AreEqual(new Vector2Int(expectedX, expectedY), layout.Driver);
        }

        [TestCase(0, 0, 0, 0)]
        [TestCase(1, 3, 1, 3)]
        [TestCase(10, 0, 1, 0)]
        [TestCase(2, 9, 1, 3)]
        public void CabKeepsDriverOffDashboardAndOutOfKitchen(int x, int y, int expectedX, int expectedY)
        {
            var corner = new Vector2Int(10, 0);
            var layout = new TruckLayoutSolver(Interior, 2f, Table, corner, Vector2Int.zero, new Vector2Int(x, y), Cab);
            Assert.AreEqual(new Vector2Int(expectedX, expectedY), layout.Driver);
            Assert.AreEqual(corner, layout.Frying);
        }

        [Test]
        public void DriverMovesAfterBothStationsReserveTheirCells()
        {
            var cell = new Vector2Int(10, 0);
            var layout = new TruckLayoutSolver(Interior, 2f, Table, cell, cell, cell);
            Assert.AreEqual(cell, layout.Frying);
            Assert.AreEqual(new Vector2Int(9, 0), layout.Soup);
            Assert.AreEqual(new Vector2Int(10, 1), layout.Driver);
        }

        [TestCase(99, 99, 10, 5)]
        [TestCase(5, 0, 5, 1)]
        [TestCase(8, 2, 7, 1)]
        [TestCase(5, 2, 5, 1)]
        [TestCase(4, 0, 3, 0)]
        public void StationUsesNearestFreeCell(int x, int y, int expectedX, int expectedY)
        {
            var layout = new TruckLayoutSolver(Interior, 2f, Table, new Vector2Int(x, y), Vector2Int.zero, new Vector2Int(10, 0));
            Assert.AreEqual(Table, layout.Table);
            Assert.AreEqual(new Vector2Int(expectedX, expectedY), layout.Frying);
        }

        [TestCase(7, 1)]
        [TestCase(10, 1)]
        [TestCase(7, 4)]
        [TestCase(10, 4)]
        public void DiningCornersRemainFree(int x, int y)
        {
            var corner = new Vector2Int(x, y);
            var layout = new TruckLayoutSolver(Interior, 2f, Table, corner, Vector2Int.zero, new Vector2Int(10, 0));
            Assert.AreEqual(Table, layout.Table);
            Assert.AreEqual(corner, layout.Frying);
        }

        [Test]
        public void SharedRequestMovesSoupUpFirst()
        {
            var cell = new Vector2Int(2, 3);
            var layout = new TruckLayoutSolver(Interior, 2f, Table, cell, cell, new Vector2Int(10, 0));
            Assert.AreEqual(cell, layout.Frying);
            Assert.AreEqual(new Vector2Int(2, 2), layout.Soup);
        }

        [Test]
        public void TableMovesInwardFromRightWall()
        {
            var layout = new TruckLayoutSolver(Interior, 2f, new Vector2Int(10, 2), Table, Table, new Vector2Int(10, 0));
            Assert.AreEqual(Table, layout.Table);
        }

        [Test]
        public void FullWidthDoorsStillLeaveTwoStationsInMinimumTruck()
        {
            var layout = new TruckLayoutSolver(new Rect(0, 0, 3, 2), 3f, Table, Vector2Int.zero, Vector2Int.zero, new Vector2Int(10, 0));
            Assert.IsNull(layout.Table);
            Assert.AreEqual(Vector2Int.zero, layout.Frying);
            Assert.AreEqual(new Vector2Int(0, 1), layout.Soup);
        }

        [TestCase(4f, 3f)]
        [TestCase(8f, 6f)]
        [TestCase(18f, 12f)]
        [TestCase(12.3f, 7.6f)]
        [TestCase(4.5f, 3.7f)]
        public void ResizedTruckKeepsFootprintsInsideAndSeparate(float length, float width)
        {
            var interior = new Rect(0f, 0f, length - 1f, width - 1f);
            var layout = new TruckLayoutSolver(interior, 2f, Table, Vector2Int.zero, new Vector2Int(0, 5), new Vector2Int(10, 0));
            Assert.AreEqual(Mathf.Floor(interior.height) - 0.5f, layout.CellCenter(Vector2Int.zero).y);
            var boxes = new List<Rect> { new Rect(interior.center - Vector2.one * 0.5f, Vector2.one) };
            Check(layout.CellCenter(layout.Frying), 1f);
            Check(layout.CellCenter(layout.Soup), 1f);
            if (layout.Driver.HasValue) Check(layout.CellCenter(layout.Driver.Value), 1f);
            if (!layout.Table.HasValue) return;
            Check(layout.TableCenter, 2f);
            for (int i = 0; i < 4; i++) Check(TruckSeats.SeatPosition(layout.TableCenter, i), 1f);

            void Check(Vector2 center, float size)
            {
                var box = new Rect(center - Vector2.one * (size / 2f), Vector2.one * size);
                Assert.GreaterOrEqual(box.xMin, interior.xMin);
                Assert.GreaterOrEqual(box.yMin, interior.yMin);
                Assert.LessOrEqual(box.xMax, interior.xMax);
                Assert.LessOrEqual(box.yMax, interior.yMax);
                foreach (Rect other in boxes) Assert.IsFalse(box.Overlaps(other));
                boxes.Add(box);
            }
        }
    }
}
