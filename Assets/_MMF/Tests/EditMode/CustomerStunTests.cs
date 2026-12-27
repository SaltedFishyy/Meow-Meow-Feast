using MMF.Combat;
using NUnit.Framework;

namespace MMF.Tests
{
    public sealed class CustomerStunTests
    {
        [Test]
        public void ThirdHitEndsRetaliation()
        {
            var counter = new CustomerStun.Counter();
            Assert.IsFalse(counter.Provoked);
            Assert.IsFalse(counter.Hit(0f, 3, 0.2f));
            Assert.IsTrue(counter.Provoked);
            Assert.IsFalse(counter.Hit(1f, 3, 0.2f));
            Assert.IsTrue(counter.Hit(2f, 3, 0.2f));
            Assert.IsTrue(counter.Stunned);
            Assert.IsFalse(counter.Provoked);
        }

        [Test]
        public void RepeatedHitsDoNotExtendSpacing()
        {
            var counter = new CustomerStun.Counter();
            counter.Hit(0f, 3, 0.2f);
            counter.Hit(0.19f, 3, 0.2f);
            Assert.AreEqual(1, counter.Hits);
            counter.Hit(0.2f, 3, 0.2f);
            Assert.AreEqual(2, counter.Hits);
        }

        [Test]
        public void StunTransitionOccursOnceAndFreezesCount()
        {
            var counter = new CustomerStun.Counter();
            int transitions = 0;
            for (int i = 0; i < 6; i++)
                if (counter.Hit(i, 3, 0.2f)) transitions++;
            Assert.AreEqual(1, transitions);
            Assert.AreEqual(3, counter.Hits);
            Assert.IsTrue(counter.Stunned);
        }
    }
}
