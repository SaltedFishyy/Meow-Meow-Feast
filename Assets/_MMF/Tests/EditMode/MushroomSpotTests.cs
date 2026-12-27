using MMF.Cooking;
using NUnit.Framework;

namespace MMF.Tests
{
    public sealed class MushroomSpotTests
    {
        [Test]
        public void UnpickedMushroomNeverStartsTimer()
        {
            float? pickedAt = null;
            Assert.IsFalse(MushroomSpot.TryRegrow(ref pickedAt, 70f, 30f));
            Assert.IsNull(pickedAt);
        }

        [Test]
        public void PickupRegrowsExactlyOnceAtDeadline()
        {
            float? pickedAt = 10f;
            Assert.IsFalse(MushroomSpot.TryRegrow(ref pickedAt, 39f, 30f));
            Assert.IsTrue(MushroomSpot.TryRegrow(ref pickedAt, 40f, 30f));
            Assert.IsFalse(MushroomSpot.TryRegrow(ref pickedAt, 70f, 30f));
        }

        [Test]
        public void ChangingDelayKeepsOriginalPickupTime()
        {
            float? pickedAt = 10f;
            Assert.IsFalse(MushroomSpot.TryRegrow(ref pickedAt, 20f, 30f));
            Assert.IsFalse(MushroomSpot.TryRegrow(ref pickedAt, 40f, 60f));
            Assert.IsTrue(MushroomSpot.TryRegrow(ref pickedAt, 41f, 20f));
        }
    }
}
