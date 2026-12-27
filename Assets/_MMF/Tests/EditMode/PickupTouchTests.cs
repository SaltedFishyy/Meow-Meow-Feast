using MMF.Player;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class PickupTouchTests
    {
        private static bool Touches(float x, float y, float scale = 0.5f, float margin = 0f)
        {
            return PickupTouch.Overlaps(new Vector2(x, y), Vector2.one, Vector2.one * 0.4f, scale, margin);
        }

        [TestCase(0f, 2f, true)]
        [TestCase(0f, 2.001f, false)]
        [TestCase(0f, -0.8f, true)]
        [TestCase(0f, -0.801f, false)]
        [TestCase(0.7f, 0f, true)]
        [TestCase(0.701f, 0f, false)]
        [TestCase(-0.7f, 0f, true)]
        [TestCase(-0.701f, 0f, false)]
        [TestCase(0.7f, 2f, true)]
        [TestCase(0.7f, 2.001f, false)]
        [TestCase(-0.7f, -0.8f, true)]
        [TestCase(-0.701f, -0.8f, false)]
        public void IncludesTouchingEdgesAndCorners(float x, float y, bool expected)
        {
            Assert.AreEqual(expected, Touches(x, y));
        }

        [Test]
        public void MarginExtendsEachProjectedEdgeOnce()
        {
            Assert.IsTrue(Touches(0.8f, 2.2f, margin: 0.1f));
            Assert.IsTrue(Touches(-0.8f, -1f, margin: 0.1f));
            Assert.IsFalse(Touches(0.801f, 0f, margin: 0.1f));
            Assert.IsFalse(Touches(0f, -1.001f, margin: 0.1f));
        }

        [Test]
        public void CameraPitchChangesGroundReach()
        {
            float scale = Mathf.Sqrt(0.5f);
            Assert.IsTrue(Touches(0f, 1.2f, scale));
            Assert.IsFalse(Touches(0f, 1.6f, scale));
            Assert.IsFalse(Touches(0f, 1.2f, 1f));
            Assert.IsTrue(Touches(0f, 1.6f, 0.5f));
        }
    }
}
