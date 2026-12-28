using MMF.Truck;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests.EditMode
{
    public sealed class TruckMotionTests
    {
        [Test]
        public void WheelsFollowDistanceAndDirection()
        {
            float right = TruckMotion.WheelTurn(Vector2.right * 8f, 0.1f);
            Assert.That(right, Is.EqualTo(0.8f / 0.65f * Mathf.Rad2Deg).Within(0.001f));
            Assert.AreEqual(-right, TruckMotion.WheelTurn(Vector2.left * 8f, 0.1f));
            Assert.AreEqual(right, TruckMotion.WheelTurn(Vector2.up * 8f, 0.1f));
            Assert.AreEqual(0f, TruckMotion.WheelTurn(Vector2.zero, 0.1f));
        }

        [TestCase(0f, 8f, 0f)]
        [TestCase(0.5f, 8f, 0.05f)]
        [TestCase(0.5f, 4f, 0.025f)]
        [TestCase(0.5f, 20f, 0.05f)]
        [TestCase(0.5f, 0f, 0f)]
        [TestCase(1f, 8f, 0f)]
        public void BobScalesWithSpeed(float phase, float speed, float expected)
        {
            Assert.That(TruckMotion.Bob(phase, 0.05f, speed, 8f), Is.EqualTo(expected).Within(0.0001f));
            Assert.AreEqual(0f, TruckMotion.Bob(phase, 0.05f, speed, 0f));
        }
    }
}
