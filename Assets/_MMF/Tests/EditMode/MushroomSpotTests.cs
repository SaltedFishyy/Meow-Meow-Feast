using System.Linq;
using MMF.Cooking;
using NUnit.Framework;

namespace MMF.Tests
{
    public sealed class MushroomSpotTests
    {
        private static MushroomPatches.Population Create() =>
            new MushroomPatches.Population(new[] { 9, 8, 7 }, 8, new System.Random(1));

        private static int[] Growing(MushroomPatches.Population population) =>
            Enumerable.Range(0, 24).Where(population.Occupied).ToArray();

        [Test]
        public void AllForestsStartOccupiedAndThirtyPickupsMoveToEmptySpots()
        {
            var population = Create();
            Assert.IsTrue(Enumerable.Range(0, 9).Any(population.Occupied));
            Assert.IsTrue(Enumerable.Range(9, 8).Any(population.Occupied));
            Assert.IsTrue(Enumerable.Range(17, 7).Any(population.Occupied));
            Assert.AreEqual(-1, population.Regrow(70f, 30f));
            for (int i = 0; i < 30; i++)
            {
                var before = Growing(population);
                Assert.AreEqual(8, before.Length);
                float now = 100f + i * 31f;
                population.Pick(before[i % 8], now);
                Assert.AreEqual(7, Growing(population).Length);
                Assert.AreEqual(-1, population.Regrow(now + 29f, 30f));
                int next = population.Regrow(now + 30f, 30f);
                Assert.That(next, Is.InRange(0, 23));
                CollectionAssert.DoesNotContain(before, next);
                Assert.AreEqual(8, Growing(population).Length);
                Assert.AreEqual(-1, population.Regrow(now + 30f, 30f));
            }
        }

        [Test]
        public void PickingEverythingAtOnceRestoresAllEight()
        {
            var population = Create();
            var before = Growing(population);
            foreach (int index in before) population.Pick(index, 10f);
            Assert.IsEmpty(Growing(population));
            for (int i = 0; i < before.Length; i++)
            {
                Assert.AreNotEqual(before[i], population.Regrow(40f, 30f));
                Assert.AreEqual(i + 1, Growing(population).Length);
            }
            Assert.AreEqual(-1, population.Regrow(80f, 30f));
        }

        [Test]
        public void ChangingDelayKeepsIndependentPickupTimes()
        {
            var population = Create();
            var before = Growing(population);
            population.Pick(before[0], 10f);
            population.Pick(before[1], 25f);
            Assert.AreEqual(-1, population.Regrow(40f, 60f));
            Assert.GreaterOrEqual(population.Regrow(41f, 20f), 0);
            Assert.AreEqual(-1, population.Regrow(41f, 20f));
            Assert.GreaterOrEqual(population.Regrow(45f, 20f), 0);
        }
    }
}
