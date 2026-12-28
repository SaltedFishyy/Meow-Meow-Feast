using System.Reflection;
using MMF.Core;
using MMF.Data;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class TruckDriveTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private GameObject _root;
        private TruckDrive _drive;
        private TruckArea _area;
        private MapBounds _map;
        private DriveTuning _settings;
        private MapTuning _bounds;
        private TruckRiders _riders;

        private static void Set(object owner, string field, object value) =>
            owner.GetType().GetField(field, Private).SetValue(owner, value);

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform, false);
            return child;
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Drive test");
            _settings = ScriptableObject.CreateInstance<DriveTuning>();
            _bounds = ScriptableObject.CreateInstance<MapTuning>();
            _map = Child("Map").AddComponent<MapBounds>();
            Set(_map, "_tuning", _bounds);
            var truck = Child("Truck");
            _area = truck.AddComponent<TruckArea>();
            Set(_area, "_size", new Vector2(6f, 4f));
            _riders = truck.AddComponent<TruckRiders>();
            _drive = truck.AddComponent<TruckDrive>();
            Set(_drive, "_map", _map);
            Set(_drive, "_tuning", _settings);
            _drive.GetType().GetMethod("Awake", Private).Invoke(_drive, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_bounds);
        }

        private void Step(float seconds) =>
            typeof(TruckDrive).GetMethod("Step", Private).Invoke(_drive, new object[] { seconds });

        [Test]
        public void AcceleratesToClampedSpeedAndBrakes()
        {
            _drive.SetDirection(Vector2.right * 2f);
            Step(0.2f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(4f).Within(0.0001f));
            Step(0.2f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(8f).Within(0.0001f));
            _drive.SetDirection(Vector2.zero);
            Step(0.15f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(4f).Within(0.0001f));
            Step(0.15f);
            Assert.That(_drive.Moving, Is.False);
        }

        [Test]
        public void SlidesAlongMapWithWholeBodyInside()
        {
            _drive.transform.position = Vector2.right * (_map.WorldRect.xMax - _area.ExteriorRect.xMax);
            _drive.SetDirection(Vector2.one);
            Step(0.4f);
            Assert.That(_area.ExteriorRect.xMax, Is.EqualTo(_map.WorldRect.xMax).Within(0.0001f));
            Assert.That(_drive.Velocity.x, Is.Zero);
            Assert.That(_drive.transform.position.y, Is.GreaterThan(0f));
        }

        private void SetRoad()
        {
            var zones = Child("Zones").AddComponent<WorldZones>();
            Set(zones, "_map", _map);
            Set(zones, "_lastMap", _map.WorldRect);
            Set(zones, "_forestRects", System.Array.Empty<Rect>());
            Set(zones, "_roadRects", new[] { new Rect(-40f, -1f, 80f, 2f) });
            Set(_drive, "_zones", zones);
            _drive.SetDirection(Vector2.right);
        }

        [TestCase(0f, 8f)]
        [TestCase(1.5f, 4f)]
        public void CenterSetsSpeedWithoutChangingStartOrStopTime(float y, float speed)
        {
            SetRoad();
            _drive.transform.position = Vector2.up * y;
            Step(0.2f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(speed / 2f).Within(0.0001f));
            Step(0.2f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(speed).Within(0.0001f));
            _drive.SetDirection(Vector2.zero);
            Step(0.15f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(speed / 2f).Within(0.0001f));
            Step(0.15f);
            Assert.IsFalse(_drive.Moving);
        }

        [Test]
        public void CrossingsAndLiveMultiplierChangesRampFromCurrentSpeed()
        {
            SetRoad();
            Step(0.4f);
            _drive.transform.position = Vector2.up * 2f;
            Step(0.02f);
            Assert.That(_drive.Velocity.x, Is.InRange(4.01f, 7.99f));
            Step(0.3f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(4f));
            Set(_settings, "_offRoadMultiplier", 0.25f);
            Step(0.02f);
            Assert.That(_drive.Velocity.x, Is.InRange(2.01f, 3.99f));
            Step(0.3f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(2f));
            _drive.transform.position = Vector2.zero;
            Step(0.02f);
            Assert.That(_drive.Velocity.x, Is.InRange(2.01f, 7.99f));
            Step(0.4f);
            Assert.That(_drive.Velocity.x, Is.EqualTo(8f));
        }

        [TestCase(0f, 8f)]
        [TestCase(2f, 4f)]
        public void EdgeJitterKeepsPreviousSpeed(float y, float speed)
        {
            SetRoad();
            _drive.transform.position = Vector2.up * y;
            Step(0.4f);
            for (int i = 0; i < 20; i++)
            {
                _drive.transform.position = Vector2.up * (i % 2 == 0 ? 0.999f : 1.001f);
                Step(0.02f);
                Assert.That(_drive.Velocity.x, Is.EqualTo(speed));
            }
        }

        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 1)]
        [TestCase(0, -1)]
        public void ForestStopsWholeTruckAndAllowsSlidingAndReversing(int x, int y)
        {
            var zones = Child("Zones").AddComponent<WorldZones>();
            Set(zones, "_map", _map);
            Set(zones, "_lastMap", _map.WorldRect);
            Vector2 direction = new Vector2(x, y);
            Vector2 tangent = Vector2.Perpendicular(direction);
            Vector2 center = direction * (x == 0 ? 5 : 6);
            Set(zones, "_forestRects", new[] { new Rect(center - Vector2.one * 2, Vector2.one * 4) });
            Set(zones, "_roadRects", new[] { _map.WorldRect });
            Set(_drive, "_zones", zones);
            _drive.SetDirection(direction);
            Step(0.4f);
            Assert.That(Vector2.Dot(_area.ExteriorRect.center, direction), Is.EqualTo(1f).Within(0.0001f));
            Assert.IsFalse(_drive.Moving);
            _drive.SetDirection(direction + tangent);
            Step(0.4f);
            Assert.That(Vector2.Dot(_area.ExteriorRect.center, direction), Is.EqualTo(1f).Within(0.0001f));
            Assert.Greater(Vector2.Dot(_area.ExteriorRect.center, tangent), 0f);
            _drive.SetDirection(-direction);
            Step(0.4f);
            Assert.Less(Vector2.Dot(_drive.Velocity, direction), 0f);
        }

        [Test]
        public void TenSecondsOfTurnsPreserveOffsetAndRestoreInterpolationOnStop()
        {
            var body = Child("Player").AddComponent<Rigidbody2D>();
            Vector2 start = new Vector2(1.25f, -0.75f);
            body.position = start;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Set(_riders, "_player", body);
            Vector2[] directions = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
            for (int i = 0; i < 500; i++)
            {
                _drive.SetDirection(directions[(i / 50) % directions.Length]);
                Step(0.02f);
                Assert.That((body.position - _area.ExteriorRect.center - start).magnitude, Is.LessThan(0.01f));
            }
            _drive.SetDirection(Vector2.zero);
            Step(0.31f);
            Assert.That(body.interpolation, Is.EqualTo(RigidbodyInterpolation2D.Interpolate));
        }

        [TestCase(-2.9f, true)]
        [TestCase(3.1f, false)]
        public void RiderUsesFootprintBeforeMotion(float x, bool inside)
        {
            var body = Child("Player").AddComponent<Rigidbody2D>();
            body.position = new Vector2(x, 0f);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Set(_riders, "_player", body);
            _drive.SetDirection(Vector2.right);
            Step(0.4f);
            float offset = inside ? _drive.transform.position.x : 0f;
            Assert.That(body.position.x, Is.EqualTo(x + offset).Within(0.001f));
        }
    }
}
