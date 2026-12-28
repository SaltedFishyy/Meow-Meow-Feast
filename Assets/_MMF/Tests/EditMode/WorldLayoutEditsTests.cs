using MMF.Core;
using MMF.Data;
using MMF.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class WorldLayoutEditsTests
    {
        private WorldLayout _layout;

        [SetUp]
        public void Create() => _layout = ScriptableObject.CreateInstance<WorldLayout>();

        [TearDown]
        public void Dispose()
        {
            Undo.ClearUndo(_layout);
            Object.DestroyImmediate(_layout);
        }

        [Test]
        public void EachOperationRestoresTheExactLayout()
        {
            int index = _layout.Regions.Count;
            CheckHistory(() => Assert.AreEqual(index,
                WorldLayoutEdits.Add(_layout, WorldLayout.Kind.Grassland, Vector2.zero)));
            Assert.AreEqual(index + 1, _layout.Regions.Count);
            Assert.AreEqual(6, _layout.Regions[index].ControlPoints.Count);
            Assert.AreEqual(WorldLayout.Kind.Grassland, _layout.Regions[index].Type);

            var original = new RegionShape(_layout.Regions[index].ControlPoints);
            Assert.IsTrue(original.IsValid);
            Vector2 hit = original.Points[original.Points.Count - original.Points.Count / 12];
            CheckHistory(() => Assert.IsTrue(WorldLayoutEdits.Insert(_layout, index, 5, hit)));
            Assert.AreEqual(hit, _layout.Regions[index].ControlPoints[6]);
            CheckHistory(() => Assert.IsTrue(WorldLayoutEdits.DeletePoint(_layout, index, 6)));
            Assert.AreEqual(6, _layout.Regions[index].ControlPoints.Count);

            CheckHistory(() => WorldLayoutEdits.Toggle(_layout, index));
            Assert.AreEqual(WorldLayout.Kind.Forest, _layout.Regions[index].Type);
            var triangle = new[] { Vector2.zero, Vector2.up, Vector2.right };
            CheckHistory(() => Assert.IsTrue(WorldLayoutEdits.SetPoints(_layout, index, triangle)));
            CollectionAssert.AreEqual(triangle, _layout.Regions[index].ControlPoints);
            CheckHistory(() => WorldLayoutEdits.Remove(_layout, index));
            Assert.AreEqual(index, _layout.Regions.Count);
        }

        [Test]
        public void RejectsInvalidEditsWithoutChangingDataOrAddingUndoSteps()
        {
            string initial = JsonUtility.ToJson(_layout);
            var triangle = new[] { Vector2.zero, Vector2.up, Vector2.right };
            Assert.IsTrue(WorldLayoutEdits.SetPoints(_layout, 0, triangle));
            string before = JsonUtility.ToJson(_layout);
            Assert.IsFalse(WorldLayoutEdits.DeletePoint(_layout, 0, 1));
            Assert.IsFalse(WorldLayoutEdits.Insert(_layout, 0, 0, Vector2.zero));
            Assert.IsFalse(WorldLayoutEdits.SetPoints(_layout, 0,
                new[] { Vector2.zero, Vector2.one, Vector2.up, Vector2.right * 2 }));
            Assert.IsFalse(WorldLayoutEdits.SetPoints(_layout, 0,
                new[] { Vector2.left, Vector2.zero, Vector2.right }));
            Assert.AreEqual(before, JsonUtility.ToJson(_layout));
            Undo.PerformUndo();
            Assert.AreEqual(initial, JsonUtility.ToJson(_layout));
        }

        private void CheckHistory(System.Action edit)
        {
            string before = JsonUtility.ToJson(_layout);
            edit();
            string after = JsonUtility.ToJson(_layout);
            Assert.AreNotEqual(before, after);
            Undo.PerformUndo();
            Assert.AreEqual(before, JsonUtility.ToJson(_layout));
            Undo.PerformRedo();
            Assert.AreEqual(after, JsonUtility.ToJson(_layout));
        }
    }
}
