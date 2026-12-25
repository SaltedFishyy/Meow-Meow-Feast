using MMF.Combat;
using NUnit.Framework;

namespace MMF.Tests
{
    public sealed class CustomerConditionTests
    {
        [Test]
        public void DecayUsesElapsedTimeAndCurrentRate()
        {
            var condition = new CustomerCondition(50f);
            condition.Tick(2.5f, 0.4f);
            Assert.AreEqual(49f, condition.Progress, 0.0001f);
            condition.Tick(0.5f, 2f);
            Assert.AreEqual(48f, condition.Progress, 0.0001f);
        }

        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(2f)]
        public void ReachingOrPassingZeroTurnsOnlyOnce(float start)
        {
            var condition = new CustomerCondition(start);
            int turned = 0;
            condition.Turned += () => turned++;
            condition.Tick(2f, 1f);
            Assert.AreEqual(0f, condition.Progress);
            Assert.AreEqual(1, turned);
            condition.Tick(2f, 1f);
            Assert.AreEqual(0f, condition.Progress);
            Assert.AreEqual(1, turned);
        }

        [Test]
        public void FeedingStopsDecayBeforeDisappearance()
        {
            var condition = new CustomerCondition(1f);
            condition.Tick(0.5f, 1f);
            condition.Stop();
            condition.Turned += () => Assert.Fail("Fed customer turned");
            condition.Tick(2f, 1f);
            Assert.AreEqual(0.5f, condition.Progress);
        }
    }
}
