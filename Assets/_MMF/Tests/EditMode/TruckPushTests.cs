using System.Reflection;
using MMF.Player;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class TruckPushTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private GameObject _root;
        private TruckPush _push;
        private TruckRiders _riders;
        private Rect _truck;
        private Rect _map;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Push test");
            _push = _root.AddComponent<TruckPush>();
            _riders = _root.AddComponent<TruckRiders>();
            _truck = new Rect(-3, -2, 6, 4);
            _map = new Rect(-30, -20, 60, 40);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _root.GetComponentsInChildren<WorldItem>())
                Invoke(item, "OnDisable");
            Object.DestroyImmediate(_root);
        }

        private static void Invoke(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, Private).Invoke(owner, args);

        private Transform Drop(float x, float y)
        {
            var obj = new GameObject("Drop");
            obj.transform.SetParent(_root.transform);
            var item = obj.AddComponent<WorldItem>();
            if (!System.Linq.Enumerable.Contains(WorldItem.ActiveItems, item)) Invoke(item, "OnEnable");
            obj.transform.position = new Vector2(x, y);
            return obj.transform;
        }

        private void Step(Vector2 delta, int mask = 0)
        {
            Rect before = _truck;
            _truck.position += delta;
            Invoke(_push, "Collect", before, _truck);
            Invoke(_riders, "Translate", before, delta);
            Invoke(_push, "Apply", _truck, delta, _map, (LayerMask)mask, 0.35f);
        }

        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 1)]
        [TestCase(0, -1)]
        [TestCase(1, 1)]
        [TestCase(-1, -1)]
        [TestCase(1, -1)]
        [TestCase(-1, 1)]
        public void ClearsLeadingFace(int x, int y)
        {
            var item = Drop(x * 3.25f, y * 2.25f);
            Vector2 start = item.position;
            Vector2 delta = new Vector2(x, y);
            Step(delta);
            Assert.That(_truck.Contains(item.position), Is.False);
            Assert.That(Vector2.Dot((Vector2)item.position - start, delta), Is.GreaterThan(0f));
        }

        [TestCase(10f, 1)]
        [TestCase(2f, -1)]
        public void SlidesAlongBoundaryToAvailableSide(float top, int sign)
        {
            _map = Rect.MinMaxRect(-10, -10, 4, top);
            var item = Drop(3.5f, 1.5f);
            Step(Vector2.right);
            Assert.That(_map.Contains(item.position), Is.True);
            Assert.That(item.position.y * sign, Is.GreaterThan(2f));
        }

        [Test]
        public void SlidesPastFixedObstacle()
        {
            var wall = new GameObject("Wall");
            wall.transform.SetParent(_root.transform);
            wall.layer = 30;
            wall.transform.position = new Vector2(4.6f, 0);
            wall.AddComponent<BoxCollider2D>();
            Physics2D.SyncTransforms();
            var item = Drop(3.5f, 0.1f);
            Step(Vector2.right, 1 << wall.layer);
            Assert.That(item.position.x, Is.GreaterThan(4f));
            Assert.That(item.position.y, Is.GreaterThan(0.69f));
            Assert.That(Physics2D.OverlapCircle(item.position, 0.2f, 1 << wall.layer), Is.Null);
        }

        [Test]
        public void PushesSeveralButTranslatesRiderOnlyOnce()
        {
            var upper = Drop(3.5f, 0.5f);
            var lower = Drop(3.5f, -0.5f);
            var inside = Drop(2.5f, 0);
            Step(Vector2.right);
            Assert.That(inside.position, Is.EqualTo(new Vector3(3.5f, 0, 0)));
            Assert.That(upper.position.x, Is.GreaterThan(4f));
            Assert.That(lower.position.x, Is.GreaterThan(4f));
            Assert.That(upper.position.y, Is.GreaterThan(0.5f));
            Assert.That(lower.position.y, Is.LessThan(-0.5f));
        }

        [TestCase(20f, 0f)]
        [TestCase(2f, 1.5f)]
        public void RepeatedPushLetsTruckPass(float top, float startY)
        {
            _map.yMax = top;
            var item = Drop(3.25f, startY);
            for (int i = 0; i < 80; i++)
            {
                Step(Vector2.right * 0.25f);
                Assert.That(_truck.Contains(item.position), Is.False);
                Assert.That(_map.Contains(item.position), Is.True);
            }
            Assert.That(item.position.x, Is.LessThan(_truck.xMin));
        }
    }
}
