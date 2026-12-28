using MMF.Combat;
using System.Reflection;
using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class WorldZonesTests
    {
        private WorldTuning _world;
        private MapBounds _map;
        private WorldZones _zones;
        private WorldLayout _layout;

        internal static WorldLayout Layout(params (WorldLayout.Kind kind, Vector2 center, Vector2 radius)[] patches)
        {
            var layout = ScriptableObject.CreateInstance<WorldLayout>();
            var data = new SerializedObject(layout);
            var regions = data.FindProperty("_regions");
            regions.arraySize = patches.Length;
            for (int i = 0; i < patches.Length; i++)
            {
                var region = regions.GetArrayElementAtIndex(i);
                var (kind, center, radius) = patches[i];
                region.FindPropertyRelative("_kind").enumValueIndex = (int)kind;
                var points = region.FindPropertyRelative("_points");
                points.arraySize = 4;
                int j = 0;
                foreach (var direction in new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down })
                    points.GetArrayElementAtIndex(j++).vector2Value = center + Vector2.Scale(direction, radius);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return layout;
        }

        [SetUp]
        public void SetUp()
        {
            _world = ScriptableObject.CreateInstance<WorldTuning>();
            _map = new GameObject("Test map").AddComponent<MapBounds>();
            var data = new SerializedObject(_map);
            data.FindProperty("_world").objectReferenceValue = _world;
            data.ApplyModifiedPropertiesWithoutUndo();
            Resize(120, 50);

            // The test assembly references only Runtime. Exercise the generator without building a scene.
            var builder = System.Type.GetType("MMF.Editor.PrototypeWorld, MMF.Editor", true);
            var create = builder.GetMethod("CreateZones", BindingFlags.Static | BindingFlags.NonPublic);
            var ground = _map.gameObject.AddComponent<SpriteRenderer>();
            _layout = Layout((WorldLayout.Kind.Forest, Vector2.zero, Vector2.one * 2),
                (WorldLayout.Kind.Grassland, Vector2.zero, Vector2.one * 10),
                (WorldLayout.Kind.Grassland, Vector2.right * 30, Vector2.one * 5));
            _zones = (WorldZones)create.Invoke(null, new object[] { _map, ground, _layout });
        }

        [TearDown]
        public void TearDown()
        {
            if (_zones != null) Object.DestroyImmediate(_zones.gameObject);
            Object.DestroyImmediate(_map.gameObject);
            Object.DestroyImmediate(_world);
            Object.DestroyImmediate(_layout);
        }

        private void Resize(float width, float height)
        {
            var data = new SerializedObject(_world);
            data.FindProperty("_width").floatValue = width;
            data.FindProperty("_height").floatValue = height;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void ForestOverridesGrass()
        {
            Assert.IsTrue(_zones.Grasslands[0].Contains(Vector2.zero));
            Assert.IsFalse(_zones.IsGrassland(Vector2.zero));
            Assert.IsTrue(_zones.IsGrassland(Vector2.right * 5));
        }

        [Test]
        public void ResizeClipsWithoutScalingAndCenterTranslatesOutlines()
        {
            var shape = _zones.Grasslands[0];
            Resize(12, 12);
            Assert.IsFalse(_zones.IsGrassland(Vector2.right * 7));
            Assert.AreEqual(0, _zones.PickByArea(_zones.Grasslands, 1f));
            Resize(240, 100);
            Assert.AreSame(shape, _zones.Grasslands[0]);
            Assert.IsTrue(_zones.IsGrassland(Vector2.right * 7));
            _map.transform.position = new Vector3(3, -2);
            Assert.AreEqual(new Vector2(33, -2), _zones.Grasslands[1].Bounds.center);
        }

        [Test]
        public void WeightedSelectionUsesClippedArea()
        {
            var grass = _zones.Grasslands;
            Assert.AreEqual(0, _zones.PickByArea(grass, 0.799f));
            Assert.AreEqual(1, _zones.PickByArea(grass, 0.801f));
            Resize(60, 50); // Only half of the smaller patch remains.
            Assert.AreEqual(0, _zones.PickByArea(grass, 0.88f));
            Assert.AreEqual(1, _zones.PickByArea(grass, 0.89f));
        }

        [TestCase(6, true, true)]
        [TestCase(5, false, false)]
        [TestCase(12, false, true)]
        [TestCase(0, false, true)]
        [TestCase(61, false, false)]
        public void InnerEdgeAndDirt(int x, bool home, bool roaming)
        {
            Vector2 point = Vector2.right * x;
            Assert.AreEqual(home, CustomerSpawner.IsNearEdge(point, _zones.Grasslands[0], _zones, 4f));
            Assert.AreEqual(roaming, CustomerSpawner.IsNearEdge(point, null, _zones, 4f));
        }
    }
}
