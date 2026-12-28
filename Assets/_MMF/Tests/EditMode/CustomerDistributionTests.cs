using System.Reflection;
using MMF.Combat;
using MMF.Core;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class CustomerDistributionTests
    {
        [TestCase(CustomerWander.Area.Forest)]
        [TestCase(CustomerWander.Area.Grass)]
        public void ThirtyPercentRoamEverywhere(CustomerWander.Area home)
        {
            int away = 0;
            for (int i = 0; i < 1000; i++)
            {
                var area = CustomerSpawner.PickArea(home, 0.3f, (i + 0.5f) / 1000f);
                if (area == CustomerWander.Area.Everywhere) away++;
                else Assert.AreEqual(home, area);
            }
            Assert.AreEqual(300, away);
            Assert.AreEqual(home, CustomerSpawner.PickArea(home, 0f, 0f));
            Assert.AreEqual(CustomerWander.Area.Everywhere, CustomerSpawner.PickArea(home, 1f, 1f));
        }

        [Test]
        public void EdgeChanceIncludesBothRandomEndpoints()
        {
            Assert.IsFalse(CustomerSpawner.PreferEdge(0f, 0f));
            Assert.IsTrue(CustomerSpawner.PreferEdge(1f, 1f));
            Assert.IsTrue(CustomerSpawner.PreferEdge(0.7f, 0.69f));
            Assert.IsFalse(CustomerSpawner.PreferEdge(0.7f, 0.7f));
        }

        [TestCase(4f, 10f, true)]
        [TestCase(10f, 16f, true)]
        [TestCase(5f, 10f, false)]
        [TestCase(-1f, 10f, false)]
        public void HomeEdgeMustBeInsideSelectedPatch(float x, float y, bool expected)
        {
            Assert.AreEqual(expected, CustomerSpawner.IsNearEdge(new Vector2(x, y),
                new Rect(0, 0, 20, 20), System.Array.Empty<Rect>(), 4f));
        }

        [TestCase(7f, 6f, true)]
        [TestCase(7f, 6.1f, false)]
        [TestCase(1f, 3f, false)]
        [TestCase(13f, 5f, false)]
        public void RoadsideExcludesEveryRoadAndUsesCornerDistance(float x, float y, bool expected)
        {
            var roads = new[] { new Rect(0, 0, 10, 2), new Rect(0, 0, 2, 10) };
            Assert.AreEqual(expected, CustomerSpawner.IsNearEdge(new Vector2(x, y), null, roads, 4f));
        }

        [TestCase(-60f)]
        [TestCase(0f)]
        public void OpeningBatchClearsTruckAndNeighbours(float left)
        {
            var zone = new Rect(left, -25, 60, 50);
            var truck = new Rect(-5, -3, 10, 6);
            var points = new Vector2[6];
            var random = new System.Random(48);
            float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (int i = 0; i < points.Length; i++)
            {
                Assert.IsTrue(CustomerWander.TryPickPoint(zone, truck, 15f, Range, out points[i],
                    accept: p => CustomerSpawner.IsSpaced(p, points, i)));
                Vector2 p = points[i];
                Assert.IsTrue(zone.Contains(p));
                Vector2 closest = new Vector2(Mathf.Clamp(p.x, -5, 5), Mathf.Clamp(p.y, -3, 3));
                Assert.GreaterOrEqual(Vector2.Distance(p, closest), 15f);
                for (int j = 0; j < i; j++)
                    Assert.GreaterOrEqual(Vector2.Distance(p, points[j]), 8f);
            }
            Assert.IsFalse(CustomerSpawner.IsSpaced(points[5], points, 6));
        }

        [Test]
        public void RejectedCandidatesStopAfterThirtyTwoAttempts()
        {
            int attempts = 0;
            Assert.IsFalse(CustomerWander.TryPickPoint(new Rect(20, 20, 10, 10), new Rect(0, 0, 1, 1),
                15f, (a, b) => a, out _, accept: p => { attempts++; return false; }));
            Assert.AreEqual(32, attempts);
        }

        [Test]
        public void UnseenTimeIsDiscardedAndLeavingDoesNotPauseDecay()
        {
            var condition = new CustomerCondition(80f);
            var encounter = new CustomerEncounter(condition);
            encounter.Tick(false, 180f, 2f);
            Assert.AreEqual(80f, condition.Progress);
            encounter.Tick(true, 3f, 2f);
            Assert.AreEqual(74f, condition.Progress);
            encounter.Tick(false, 4f, 2f);
            Assert.AreEqual(66f, condition.Progress);
        }

        [Test]
        public void CustomerWithoutEncounterCountsAsMet()
        {
            var root = new GameObject("Customer");
            try
            {
                Assert.IsTrue(root.AddComponent<Customer>().HasMet);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void CustomerStaysMetAfterLeavingView()
        {
            var root = new GameObject("Customer");
            try
            {
                var customer = root.AddComponent<Customer>();
                var encounter = new CustomerEncounter(new CustomerCondition(80f));
                typeof(Customer).GetField("_encounter", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(customer, encounter);
                Assert.IsFalse(customer.HasMet);
                encounter.Tick(true, 1f, 2f);
                Assert.IsTrue(customer.HasMet);
                encounter.Tick(false, 1f, 2f);
                Assert.IsTrue(customer.HasMet);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void TiltedViewIncludesEdgesAndPartialBodies()
        {
            var root = new GameObject("View");
            try
            {
                var camera = root.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                camera.aspect = 2f;
                root.transform.rotation = Quaternion.Euler(-45f, 0f, 0f);
                root.transform.position = -root.transform.forward * 100f;
                Assert.IsTrue(CameraView.Contains(camera, new Vector2(10f, 0f)));
                Assert.IsFalse(CameraView.Contains(camera, new Vector2(-10.1f, 0f)));
                Assert.IsTrue(CameraView.Contains(camera, new Vector2(-10.1f, 0f), 0.2f));
                Assert.IsTrue(CameraView.Contains(camera, new Vector2(0f, 7f)));
                Assert.IsFalse(CameraView.Contains(camera, new Vector2(0f, 7.2f), body: Vector2.one));
                Assert.IsTrue(CameraView.Contains(camera, new Vector2(0f, -8f), body: Vector2.one));
                Assert.IsFalse(CameraView.Contains(camera, new Vector2(0f, -9f), body: Vector2.one));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
