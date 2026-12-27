using MMF.Combat;
using MMF.Data;
using MMF.Core;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class ZombieWavesTests
    {
        [TestCase(1, 0, 2)]
        [TestCase(2, 0, 3)]
        [TestCase(5, 0, 6)]
        [TestCase(5, 6, 2)]
        [TestCase(5, 8, 0)]
        [TestCase(5, 9, 0)]
        public void SpawnCountLimitsEachWaveIndependently(int wave, int alive, int expected)
        {
            var tuning = ScriptableObject.CreateInstance<WaveTuning>();
            try
            {
                Assert.AreEqual(expected, ZombieWaves.SpawnCount(wave, alive, tuning));
            }
            finally
            {
                Object.DestroyImmediate(tuning);
            }
        }

        [TestCase(0f, 0f, 12f, false)]
        [TestCase(-46f, -47f, 12f, false)]
        [TestCase(46f, 47f, 29f, true)]
        [TestCase(0f, 0f, 29f, true)]
        public void SamplesRespectBodyPlayerTruckViewAndObstacles(float x, float y, float zoom, bool driving)
        {
            var map = new Rect(-50f, -50f, 100f, 100f);
            var truck = new Rect(x - 4f, y - 3f, 8f, 6f);
            var player = truck.center + Vector2.right * 20f;
            var obstacle = new Rect(x - 5f, y + 17f, 10f, 7f);
            var body = new Vector2(1f, 2f);
            var view = new GameObject("Wave test").AddComponent<Camera>();
            try
            {
                view.orthographic = true;
                view.orthographicSize = zoom;
                view.aspect = 1f;
                view.transform.position = truck.center;
                bool Available(Vector2 p) => !CameraView.Contains(view, p, body: body) &&
                    !obstacle.Overlaps(new Rect(p - Vector2.one * 0.5f, Vector2.one));
                var random = new System.Random(31);
                var directions = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < 256; i++)
                {
                    Assert.IsTrue(ZombieWaves.TryPoint(map, truck, 0.5f, player, 6f, 15f, driving,
                        (float)random.NextDouble(), (float)random.NextDouble(), Available, out Vector2 p));
                    Assert.That(p.x, Is.InRange(-49.5f, 49.5f));
                    Assert.That(p.y, Is.InRange(-49.5f, 49.5f));
                    Assert.GreaterOrEqual(Vector2.Distance(p, player), 6f);
                    Assert.IsTrue(Available(p));
                    Vector2 nearest = new Vector2(Mathf.Clamp(p.x, truck.xMin, truck.xMax),
                        Mathf.Clamp(p.y, truck.yMin, truck.yMax));
                    float distance = Vector2.Distance(p, nearest);
                    if (driving) Assert.Greater(distance, 20f);
                    else Assert.That(distance, Is.InRange(14.9999f, 20.0001f));
                    directions.Add(Mathf.RoundToInt(Mathf.Atan2(p.y - y, p.x - x) * Mathf.Rad2Deg));
                }
                Assert.Greater(directions.Count, 1);
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void BlockedBandRequiresRetryUnlessDriving()
        {
            var map = new Rect(-50f, -50f, 100f, 100f);
            var truck = new Rect(-4f, -3f, 8f, 6f);
            bool Try(bool driving, System.Func<Vector2, bool> available, out Vector2 point) =>
                ZombieWaves.TryPoint(map, truck, 0.5f, Vector2.zero, 6f, 15f, driving, 0f, 0f, available, out point);
            Assert.IsFalse(Try(false, p => p.x > 26f, out _));
            Assert.IsFalse(Try(true, p => false, out _));
            Assert.IsTrue(Try(true, p => p.x > 26f, out Vector2 outside));
            Assert.That(outside.x, Is.InRange(26f, 26.5f));
            Assert.IsTrue(Try(false, p => true, out _));
        }
    }
}
