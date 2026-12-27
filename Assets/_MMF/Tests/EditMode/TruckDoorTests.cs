using MMF.Data;
using MMF.Truck;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class TruckDoorTests
    {
        private TruckArea _truck;
        private TruckTuning _tuning;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<TruckTuning>();
            var root = new GameObject("Truck");
            root.SetActive(false);
            _truck = root.AddComponent<TruckArea>();
            var layout = new SerializedObject(_truck);
            layout.FindProperty("_tuning").objectReferenceValue = _tuning;
            layout.FindProperty("_floor").objectReferenceValue = Part("Floor");
            var walls = layout.FindProperty("_walls");
            for (int i = 0; i < walls.arraySize; i++)
                walls.GetArrayElementAtIndex(i).objectReferenceValue = Part("Wall");
            layout.ApplyModifiedPropertiesWithoutUndo();
            _truck.RefreshLayout();
        }

        private Transform Part(string name)
        {
            var part = new GameObject(name).transform;
            part.SetParent(_truck.transform, false);
            return part;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_truck.gameObject);
            Object.DestroyImmediate(_tuning);
        }

        [TestCase(-2.5f)]
        [TestCase(2.5f)]
        public void DefaultDoorsBlockFullAndPartialOverlapButAllowContact(float y)
        {
            for (int x = -1; x <= 1; x++)
                Assert.IsTrue(_truck.BlocksDoor(new Vector2(x, y), Vector2.one));
            Assert.IsFalse(_truck.BlocksDoor(new Vector2(-1.5f, y), Vector2.one));
            Assert.IsFalse(_truck.BlocksDoor(new Vector2(1.5f, y), Vector2.one));
        }

        [Test]
        public void AllMiddleCellsRemainClear()
        {
            for (float y = -1.5f; y <= 1.5f; y++)
                for (int x = -5; x <= 5; x++)
                    Assert.IsFalse(_truck.BlocksDoor(new Vector2(x, y), Vector2.one));
        }

        [Test]
        public void BothStartingCellsRemainAvailable()
        {
            var layout = new TruckLayoutSolver(_truck.InteriorRect, _truck.DoorWidth,
                new Vector2Int(8, 2), Vector2Int.zero, new Vector2Int(0, 5), new Vector2Int(10, 0));
            Assert.IsFalse(_truck.BlocksDoor(layout.CellCenter(layout.Frying), Vector2.one));
            Assert.IsFalse(_truck.BlocksDoor(layout.CellCenter(layout.Soup), Vector2.one));
        }

        [TestCase(-2.5f)]
        [TestCase(2.5f)]
        public void RefreshUsesActualOpeningAndAllowsAdjacentCells(float y)
        {
            var tuning = new SerializedObject(_tuning);
            var width = tuning.FindProperty("_doorWidth");
            width.floatValue = 3f;
            tuning.ApplyModifiedPropertiesWithoutUndo();
            _truck.RefreshLayout();
            Assert.IsFalse(_truck.BlocksDoor(new Vector2(-2f, y), Vector2.one));
            Assert.IsFalse(_truck.BlocksDoor(new Vector2(2f, y), Vector2.one));

            width.floatValue = 4f;
            tuning.ApplyModifiedPropertiesWithoutUndo();
            _truck.RefreshLayout();
            Assert.IsTrue(_truck.BlocksDoor(new Vector2(-2f, y), Vector2.one));
            Assert.IsTrue(_truck.BlocksDoor(new Vector2(2f, y), Vector2.one));
        }
    }
}
