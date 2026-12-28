using MMF.Data;
using MMF.Truck;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class TruckCabTests
    {
        private static readonly Vector2 Center = new Vector2(4f, -3f);
        private TruckArea _truck;
        private TruckTuning _tuning;

        private void Build(bool cab, float length = 12f, float width = 7f, float cabLength = 3f, float cabWidth = 4f)
        {
            _tuning = ScriptableObject.CreateInstance<TruckTuning>();
            var values = new SerializedObject(_tuning);
            values.FindProperty("_length").floatValue = length;
            values.FindProperty("_width").floatValue = width;
            values.FindProperty("_cabLength").floatValue = cabLength;
            values.FindProperty("_cabWidth").floatValue = cabWidth;
            values.ApplyModifiedPropertiesWithoutUndo();
            var root = new GameObject("Truck");
            root.SetActive(false);
            root.transform.position = Center;
            _truck = root.AddComponent<TruckArea>();
            var data = new SerializedObject(_truck);
            data.FindProperty("_tuning").objectReferenceValue = _tuning;
            data.FindProperty("_floor").objectReferenceValue = Part("Floor");
            var walls = data.FindProperty("_walls");
            for (int i = 0; i < walls.arraySize; i++)
                walls.GetArrayElementAtIndex(i).objectReferenceValue = Part("Wall");
            var parts = data.FindProperty("_cab");
            parts.arraySize = cab ? 3 : 0;
            for (int i = 0; i < parts.arraySize; i++)
                parts.GetArrayElementAtIndex(i).objectReferenceValue = Part("Cab");
            data.ApplyModifiedPropertiesWithoutUndo();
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

        private static void Same(Rect expected, Rect actual)
        {
            Assert.That(Vector2.Distance(expected.min + Center, actual.min), Is.LessThan(0.0001f));
            Assert.That(Vector2.Distance(expected.max + Center, actual.max), Is.LessThan(0.0001f));
        }

        private static Rect Footprint(Transform part) => new Rect(
            (Vector2)part.position - (Vector2)part.localScale * 0.5f, part.localScale);

        [Test]
        public void DefaultCabExtendsOnlyForward()
        {
            Build(true);
            Same(Rect.MinMaxRect(-6f, -3.5f, 9f, 3.5f), _truck.ExteriorRect);
            Same(Rect.MinMaxRect(-5.5f, -3f, 5.5f, 3f), _truck.InteriorRect);
            Same(Rect.MinMaxRect(5.5f, -2f, 8.5f, 2f), _truck.CabRect);
            Same(Rect.MinMaxRect(8.5f, -3.5f, 9f, 3.5f), Footprint(_truck.Wall(1)));
            Same(Rect.MinMaxRect(5.5f, 2f, 8.5f, 3.5f), Footprint(_truck.Cab(0)));
            Same(Rect.MinMaxRect(5.5f, -3.5f, 8.5f, -2f), Footprint(_truck.Cab(1)));
            Same(Rect.MinMaxRect(7.5f, -2f, 8.5f, 2f), Footprint(_truck.Cab(2)));
            Same(Rect.MinMaxRect(-6f, -3.5f, 9f, 3.5f), Footprint(_truck.Floor));
            Assert.AreEqual(Center + Vector2.right * 9f, _truck.EndPoint(true));
            Assert.AreEqual(Center + Vector2.left * 6f, _truck.EndPoint(false));
        }

        [TestCase(12f, 7f, 3f, 4f)]
        [TestCase(16f, 9f, 5f, 3f)]
        [TestCase(8f, 5f, 3f, 20f)]
        public void WalkableAreaAndCombatWallsFillTheShell(float length, float width, float cabLength, float cabWidth)
        {
            Build(true, length, width, cabLength, cabWidth);
            Rect outer = _truck.ExteriorRect;
            for (float x = outer.xMin + 0.13f; x < outer.xMax; x += 0.25f)
            for (float y = outer.yMin + 0.13f; y < outer.yMax; y += 0.25f)
            {
                var point = new Vector2(x, y);
                bool solid = false;
                foreach (Rect wall in _truck.CombatWalls) solid |= wall.Contains(point);
                Assert.AreNotEqual(_truck.Contains(point), solid, point.ToString());
            }
            Assert.IsFalse(_truck.Contains(outer.max + Vector2.one));
        }

        [Test]
        public void MissingCabKeepsTheOldTruck()
        {
            Build(false);
            Same(Rect.MinMaxRect(-6f, -3.5f, 6f, 3.5f), _truck.ExteriorRect);
            Same(Rect.MinMaxRect(5.5f, -3.5f, 6f, 3.5f), Footprint(_truck.Wall(1)));
            Assert.IsFalse(_truck.HasCab);
            Assert.AreEqual(default(Rect), _truck.CabRect);
            Assert.AreEqual(4, _truck.CombatWalls.Count);
            Assert.IsFalse(_truck.Contains(Center + Vector2.right * 7f));
            Assert.AreEqual(Center + Vector2.right * 6f, _truck.EndPoint(true));
        }
    }
}
