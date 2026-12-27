using System.Collections.Generic;
using System.Reflection;
using MMF.Cooking;
using MMF.Data;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class CookStationTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<CookStation> _stations = new List<CookStation>();
        private CookingTuning _tuning;

        [SetUp]
        public void SetUp() => _tuning = ScriptableObject.CreateInstance<CookingTuning>();

        [TearDown]
        public void TearDown()
        {
            foreach (var station in _stations)
            {
                if (station.enabled) Disable(station);
                Object.DestroyImmediate(station.gameObject);
            }
            _stations.Clear();
            Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void NoStationsReturnsNull() =>
            Assert.IsNull(CookStation.NearestInRange(Vector2.zero));

        [Test]
        public void IncludesBoxEdgeAtReachLimit()
        {
            var station = Create(0.5f + _tuning.InteractionDistance);
            Assert.AreSame(station, CookStation.NearestInRange(Vector2.zero));
        }

        [Test]
        public void OutsideReachReturnsNull()
        {
            Create(1f + _tuning.InteractionDistance);
            Assert.IsNull(CookStation.NearestInRange(Vector2.zero));
        }

        [Test]
        public void ChoosesNearestBoxEvenWhenItsCenterIsFarther()
        {
            Create(1f);
            var nearer = Create(1.25f);
            nearer.GetComponent<BoxCollider2D>().size = new Vector2(2f, 1f);
            Assert.AreSame(nearer, CookStation.NearestInRange(Vector2.zero));
        }

        [Test]
        public void DisabledStationIsExcluded()
        {
            var station = Create(0f);
            Assert.AreSame(station, CookStation.NearestInRange(Vector2.zero));
            Disable(station);
            Assert.IsNull(CookStation.NearestInRange(Vector2.zero));
        }

        // EditMode does not run normal MonoBehaviour lifecycle callbacks.
        private CookStation Create(float x)
        {
            var station = new GameObject("Station").AddComponent<CookStation>();
            _stations.Add(station);
            station.transform.position = Vector3.right * x;
            typeof(CookStation).GetField("_tuning", Flags).SetValue(station, _tuning);
            typeof(CookStation).GetMethod("OnEnable", Flags).Invoke(station, null);
            return station;
        }

        private static void Disable(CookStation station)
        {
            station.enabled = false;
            typeof(CookStation).GetMethod("OnDisable", Flags).Invoke(station, null);
        }
    }
}
