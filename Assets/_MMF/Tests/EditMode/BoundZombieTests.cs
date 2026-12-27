using MMF.Combat;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class BoundZombieTests
    {
        private DiningTuning _tuning;
        private BoundZombie _zombie;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<DiningTuning>();
            _zombie = new GameObject().AddComponent<BoundZombie>();
            var data = new SerializedObject(_zombie);
            data.FindProperty("_tuning").objectReferenceValue = _tuning;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_zombie.gameObject);
            Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void StartsFree()
        {
            Assert.IsFalse(_zombie.IsBoundAt(0));
        }

        [Test]
        public void ReleasesExactlyTwoSecondsAfterBinding()
        {
            _zombie.Bind(10);
            Assert.IsTrue(_zombie.IsBoundAt(11.999));
            Assert.IsFalse(_zombie.IsBoundAt(12));
        }

        [Test]
        public void LiveDurationUsesOriginalStartUntilReleased()
        {
            _zombie.Bind(10);
            Assert.IsTrue(_zombie.IsBoundAt(11));
            SetDuration(4f);
            Assert.IsTrue(_zombie.IsBoundAt(12));
            SetDuration(1f);
            Assert.IsFalse(_zombie.IsBoundAt(12));
            SetDuration(4f);
            Assert.IsFalse(_zombie.IsBoundAt(12));
        }

        [Test]
        public void ZeroDurationSkipsStruggle()
        {
            SetDuration(0f);
            _zombie.Bind(10);
            Assert.IsFalse(_zombie.IsBoundAt(10));
        }

        private void SetDuration(float seconds)
        {
            var data = new SerializedObject(_tuning);
            data.FindProperty("_breakFreeSeconds").floatValue = seconds;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
