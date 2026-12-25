using MMF.Combat;
using MMF.Data;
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

        [TestCase(3f, 2f)]
        [TestCase(-13f, -8f)]
        [TestCase(19f, 12f)]
        public void EdgePointKeepsBodyInsideAndAwayFromPlayer(float x, float y)
        {
            var map = new Rect(-13f, -8f, 32f, 20f);
            var player = new Vector2(x, y);
            const float half = 0.5f;
            Random.State state = Random.state;
            try
            {
                Random.InitState(31);
                for (int i = 0; i < 256; i++)
                {
                    Vector2 p = ZombieWaves.EdgePoint(map, half, player, 6f);
                    float gap = Mathf.Min(p.x - map.xMin, map.xMax - p.x, p.y - map.yMin, map.yMax - p.y);
                    Assert.AreEqual(half, gap, 0.00001f);
                    Assert.GreaterOrEqual(Vector2.Distance(p, player), 6f);
                }
            }
            finally
            {
                Random.state = state;
            }
        }

        [Test]
        public void ImpossibleDistanceKeepsFarthestSample()
        {
            var map = new Rect(0f, 0f, 4f, 4f);
            Random.State state = Random.state;
            try
            {
                Random.InitState(31);
                Vector2 fallback = ZombieWaves.EdgePoint(map, 0.5f, Vector2.zero, 10f);
                Random.InitState(31);
                float best = 0f;
                for (int i = 0; i < 16; i++)
                    best = Mathf.Max(best, ZombieWaves.EdgePoint(map, 0.5f, Vector2.zero, 0f).sqrMagnitude);
                Assert.AreEqual(best, fallback.sqrMagnitude);
            }
            finally
            {
                Random.state = state;
            }
        }
    }
}
