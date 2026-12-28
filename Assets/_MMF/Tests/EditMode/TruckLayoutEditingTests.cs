using MMF.Data;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;
using Furniture = MMF.Truck.TruckLayoutSolver.Furniture;

namespace MMF.Tests.EditMode
{
    public sealed class TruckLayoutEditingTests
    {
        private TruckLayoutTuning _tuning;
        private TruckLayoutSolver _layout;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<TruckLayoutTuning>();
            // These cases cover a kitchen without a cab.
            var driver = new UnityEditor.SerializedObject(_tuning);
            driver.FindProperty("_driverX").intValue = 10;
            driver.FindProperty("_driverY").intValue = 0;
            driver.ApplyModifiedPropertiesWithoutUndo();
            _layout = new TruckLayoutSolver(new Rect(-5.5f, -3f, 11f, 6f), 2f,
                _tuning.Table, _tuning.Frying, _tuning.Soup, _tuning.Driver);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_tuning);

        [Test]
        public void DriverHandleStaysInsideCab()
        {
            var layout = new TruckLayoutSolver(new Rect(-5.5f, -3f, 11f, 6f), 2f, _tuning.Table, _tuning.Frying,
                _tuning.Soup, _tuning.Driver, new Rect(5.5f, -2f, 3f, 4f));
            Assert.AreEqual(new Vector2Int(1, 1), layout.WorldCell(new Vector2(7.2f, 0.3f), Furniture.Driver));
            Assert.IsTrue(layout.CanMove(Furniture.Driver, new Vector2Int(0, 3), _tuning));
            Assert.IsFalse(layout.CanMove(Furniture.Driver, new Vector2Int(2, 0), _tuning));
            Assert.IsFalse(layout.CanMove(Furniture.Driver, new Vector2Int(-1, 0), _tuning));
            Assert.AreEqual(Vector2Int.zero, layout.NearestMove(Furniture.Driver, new Vector2Int(-6, -2), _tuning));
            Assert.IsTrue(layout.CanMove(Furniture.Frying, new Vector2Int(10, 0), _tuning));
        }

        [TestCase(Furniture.Frying, -5.2f, 2.2f, 0, 0)]
        [TestCase(Furniture.Soup, -5f, -2.5f, 0, 5)]
        [TestCase(Furniture.Table, 3.4f, 0.4f, 8, 2)]
        [TestCase(Furniture.Driver, 6f, 3.5f, 11, -1)]
        public void WorldPositionRoundsRelativeToPivot(Furniture item, float x, float y, int column, int row)
        {
            Assert.AreEqual(new Vector2Int(column, row), _layout.WorldCell(new Vector2(x, y), item));
        }

        [TestCase(1, 1, true)]
        [TestCase(-1, 0, false)]
        [TestCase(5, 0, false)]
        [TestCase(5, 2, false)]
        [TestCase(8, 2, false)]
        [TestCase(7, 2, false)]
        public void ChecksBoundsDoorsSpawnTableAndSeats(int x, int y, bool valid)
        {
            Assert.AreEqual(valid, _layout.CanMove(Furniture.Driver, new Vector2Int(x, y), _tuning));
        }

        [Test]
        public void NearestMoveUsesNormalTieOrder()
        {
            Assert.AreEqual(new Vector2Int(5, 1),
                _layout.NearestMove(Furniture.Frying, new Vector2Int(5, 0), _tuning));
            Assert.AreEqual(new Vector2Int(0, 4),
                _layout.NearestMove(Furniture.Frying, _tuning.Soup, _tuning));
        }

        [Test]
        public void EarlierFurnitureCannotDisplaceLaterFurniture()
        {
            Assert.IsFalse(_layout.CanMove(Furniture.Frying, _tuning.Driver, _tuning));
            Assert.IsFalse(_layout.CanMove(Furniture.Frying, _tuning.Soup, _tuning));
            Assert.AreEqual(new Vector2Int(9, 0),
                _layout.NearestMove(Furniture.Frying, _tuning.Driver, _tuning));
        }
    }
}
