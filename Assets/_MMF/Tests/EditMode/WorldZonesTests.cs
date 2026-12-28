using System.Collections.Generic;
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
            _zones = (WorldZones)create.Invoke(null, new object[] { _map, ground });
        }

        [TearDown]
        public void TearDown()
        {
            if (_zones != null) Object.DestroyImmediate(_zones.gameObject);
            Object.DestroyImmediate(_map.gameObject);
            Object.DestroyImmediate(_world);
        }

        private void Resize(float width, float height)
        {
            var data = new SerializedObject(_world);
            data.FindProperty("_width").floatValue = width;
            data.FindProperty("_height").floatValue = height;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [Test]
        public void PatchesAreSeparateAndClearOfRoads()
        {
            Assert.AreEqual(3, _zones.Forests.Count);
            Assert.AreEqual(3, _zones.Grasslands.Count);
            Assert.AreEqual(3, _zones.Roads.Count);
            var patches = new List<Rect>(_zones.Forests);
            patches.AddRange(_zones.Grasslands);
            for (int i = 0; i < patches.Count; i++)
            {
                for (int j = 0; j < i; j++) Assert.IsFalse(patches[i].Overlaps(patches[j]));
                foreach (Rect road in _zones.Roads) Assert.IsFalse(patches[i].Overlaps(road));
            }
            patches.AddRange(_zones.Roads);
            Rect map = _map.WorldRect;
            foreach (Rect rect in patches)
            {
                Assert.Greater(rect.width, 0);
                Assert.Greater(rect.height, 0);
                Assert.GreaterOrEqual(rect.xMin, map.xMin);
                Assert.GreaterOrEqual(rect.yMin, map.yMin);
                Assert.LessOrEqual(rect.xMax, map.xMax);
                Assert.LessOrEqual(rect.yMax, map.yMax);
            }
        }

        [TestCase(0, 0, true)]
        [TestCase(0, -4.5f, true)]
        [TestCase(0, 4.5f, false)]
        [TestCase(0, -4.51f, false)]
        [TestCase(-29, 10, true)]
        [TestCase(-15, 10, false)]
        [TestCase(22, 4.5f, true)]
        [TestCase(29, 10, false)]
        public void RoadEdgesFollowRectContains(float x, float y, bool expected)
        {
            Assert.AreEqual(expected, _zones.IsOnRoad(new Vector2(x, y)));
        }

        [Test]
        public void LiveResizePreservesPatchIndicesAndTracksMapCenter()
        {
            var forests = _zones.Forests;
            _map.transform.position = new Vector3(3, -2);
            Resize(240, 25);
            Assert.AreEqual(new Rect(3 - 120, -4.25f, 240, 4.5f), _zones.Roads[0]);
            Assert.AreEqual(new Vector2(-87, 5.25f), forests[0].center);
            Assert.AreEqual(new Vector2(56, 8.5f), forests[0].size);
            Assert.AreEqual(new Vector2(93, -9.5f), _zones.Grasslands[2].center);
            Assert.IsTrue(_zones.IsOnRoad(new Vector2(47, 6)));
        }

        [Test]
        public void UniformSamplesGiveEachPatchItsAreaInHits()
        {
            var forests = _zones.Forests;
            var hits = new int[3];
            const int total = 476 + 390 + 336;
            for (int i = 0; i < total; i++)
                hits[WorldZones.PickByArea(forests, (i + 0.5f) / total)]++;
            CollectionAssert.AreEqual(new[] { 476, 390, 336 }, hits);
            Assert.AreEqual(2, WorldZones.PickByArea(forests, 1f));
        }
    }
}
