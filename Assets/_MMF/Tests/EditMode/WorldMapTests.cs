using MMF.Core;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class WorldMapTests
    {
        [TestCase(true, 120f, 50f)]
        [TestCase(false, 37f, 19f)]
        public void WorldRectUsesWorldDimensionsWhenAssigned(bool useWorld, float width, float height)
        {
            var root = new GameObject("Bounds");
            var map = ScriptableObject.CreateInstance<MapTuning>();
            var world = ScriptableObject.CreateInstance<WorldTuning>();
            try
            {
                using var tuning = new SerializedObject(map);
                tuning.FindProperty("_width").floatValue = 37f;
                tuning.FindProperty("_height").floatValue = 19f;
                tuning.ApplyModifiedPropertiesWithoutUndo();

                var bounds = root.AddComponent<MapBounds>();
                using var data = new SerializedObject(bounds);
                data.FindProperty("_tuning").objectReferenceValue = map;
                data.FindProperty("_world").objectReferenceValue = useWorld ? world : null;
                data.ApplyModifiedPropertiesWithoutUndo();

                Assert.AreEqual(new Rect(-width / 2f, -height / 2f, width, height), bounds.WorldRect);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(map);
                Object.DestroyImmediate(world);
            }
        }
    }
}
