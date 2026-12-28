using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class GrassTuftsTests
    {
        private WorldTuning _world;
        private ForestTuning _tuning;
        private WorldLayout _layout;
        private WorldZones _zones;
        private MapBounds _map;
        private GrassTufts _tufts;

        private static void Assign(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [SetUp]
        public void SetUp()
        {
            _world = ScriptableObject.CreateInstance<WorldTuning>();
            _tuning = ScriptableObject.CreateInstance<ForestTuning>();
            _layout = WorldZonesTests.Layout(
                (WorldLayout.Kind.Grassland, new Vector2(32, 0), new Vector2(32, 15)),
                (WorldLayout.Kind.Forest, new Vector2(32, 15), Vector2.one * 6));
            _map = new GameObject("Map").AddComponent<MapBounds>();
            Assign(_map, "_world", _world);
            _zones = new GameObject("Zones").AddComponent<WorldZones>();
            Assign(_zones, "_map", _map);
            Assign(_zones, "_layout", _layout);
            _tufts = _zones.gameObject.AddComponent<GrassTufts>();
            Assign(_tufts, "_tuning", _tuning);
            Assign(_tufts, "_texture", Texture2D.whiteTexture);
            _tufts.ReloadLayout();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_zones.gameObject);
            Object.DestroyImmediate(_map.gameObject);
            Object.DestroyImmediate(_layout);
            Object.DestroyImmediate(_tuning);
            Object.DestroyImmediate(_world);
        }

        [Test]
        public void QuadsFollowEdgeAndAvoidExcludedAreas()
        {
            var filters = _zones.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(1, filters.Length);
            var vertices = filters[0].sharedMesh.vertices;
            Assert.IsNotEmpty(vertices);
            var clearing = new Rect(-14, -9, 28, 18);
            for (int i = 0; i < vertices.Length; i += 4)
            {
                Vector2 min = vertices[i], max = vertices[i + 2];
                Vector2 center = (min + max) / 2;
                Assert.LessOrEqual(_zones.Grasslands[0].DistanceToEdge(center), 0.6001f);
                Assert.IsFalse(clearing.Overlaps(new Rect(min, max - min)));
                Assert.IsFalse(_zones.Forests[0].Contains(center));
                for (int j = i; j < i + 4; j++)
                {
                    Assert.IsTrue(_map.WorldRect.Contains(vertices[j]));
                    Assert.IsFalse(_zones.Forests[0].Contains(vertices[j]));
                }
            }
        }

        [Test]
        public void ReloadRepeatsGeometryAndReleasesOldResources()
        {
            var mesh = _tufts.GetComponentInChildren<MeshFilter>().sharedMesh;
            var material = _tufts.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            var vertices = mesh.vertices;
            var uv = mesh.uv;
            _tufts.ReloadLayout();
            Assert.IsTrue(mesh == null && material == null);
            var rebuilt = _tufts.GetComponentInChildren<MeshFilter>().sharedMesh;
            CollectionAssert.AreEqual(vertices, rebuilt.vertices);
            CollectionAssert.AreEqual(uv, rebuilt.uv);
        }

        [Test]
        public void ZeroSpacingRemovesMesh()
        {
            var data = new SerializedObject(_tuning);
            data.FindProperty("_tuftSpacing").floatValue = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
            _tufts.ReloadLayout();
            Assert.IsNull(_tufts.GetComponentInChildren<MeshFilter>());
        }

        [Test]
        public void GroundReloadWithNoGrasslandsRemovesTufts()
        {
            var ground = _zones.gameObject.AddComponent<RegionGround>();
            var data = new SerializedObject(_layout);
            data.FindProperty("_regions").arraySize = 0;
            data.ApplyModifiedPropertiesWithoutUndo();
            ground.ReloadLayout();
            Assert.IsEmpty(_zones.GetComponentsInChildren<MeshFilter>());
        }
    }
}
