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
            condition.Cured += () => Assert.Fail("Turned customer cured");
            condition.EatMain(100f, 0f);
            condition.Tick(2f, 1f);
            Assert.AreEqual(0f, condition.Progress);
            Assert.AreEqual(1, turned);
        }

        [Test]
        public void SnackPausesForTwentySeconds()
        {
            var condition = new CustomerCondition(50f);
            condition.EatSnack(20f, 0f, 0.5f);
            Assert.IsTrue(condition.IsPaused);
            condition.Tick(20f, 1f);
            Assert.IsFalse(condition.IsPaused);
            Assert.AreEqual(50f, condition.Progress);
        }

        [Test]
        public void SuccessiveSnacksHalveEvenAfterPauseEnds()
        {
            var condition = new CustomerCondition(50f);
            foreach (float seconds in new[] { 20f, 10f, 5f })
            {
                condition.EatSnack(20f, 0f, 0.5f);
                condition.Tick(seconds, 1f);
                Assert.IsFalse(condition.IsPaused);
                Assert.AreEqual(50f, condition.Progress);
            }
        }

        [Test]
        public void SnackAddsToRemainingPause()
        {
            var condition = new CustomerCondition(50f);
            condition.EatSnack(20f, 0f, 0.5f);
            condition.Tick(8f, 1f);
            condition.EatSnack(20f, 0f, 0.5f);
            condition.Tick(22f, 1f);
            Assert.IsFalse(condition.IsPaused);
            Assert.AreEqual(50f, condition.Progress);
        }

        [Test]
        public void MainAddsProgressAndRestoresFullSnackWithoutClearingPause()
        {
            var condition = new CustomerCondition(50f);
            condition.EatSnack(20f, 0f, 0.5f);
            condition.Tick(15f, 1f);
            condition.EatMain(25f, 0f);
            Assert.AreEqual(75f, condition.Progress);
            condition.EatSnack(20f, 0f, 0.5f);
            condition.Tick(25f, 1f);
            Assert.IsFalse(condition.IsPaused);
            Assert.AreEqual(75f, condition.Progress);
        }

        [Test]
        public void OnlyTimeBeyondPauseDecays()
        {
            var condition = new CustomerCondition(50f);
            condition.EatSnack(20f, 0f, 0.5f);
            condition.Tick(19.5f, 2f);
            condition.Tick(1.5f, 2f);
            Assert.AreEqual(48f, condition.Progress);
        }

        [TestCase(75f)]
        [TestCase(90f)]
        public void FullProgressCuresOnceAndNeverTurns(float start)
        {
            var condition = new CustomerCondition(start);
            int cured = 0;
            condition.Cured += () => cured++;
            condition.Turned += () => Assert.Fail("Cured customer turned");
            condition.EatMain(25f, 0f);
            Assert.AreEqual(1, cured);
            condition.EatMain(25f, 0f);
            condition.Tick(200f, 1f);
            Assert.AreEqual(100f, condition.Progress);
            Assert.AreEqual(1, cured);
        }
    }
}
