using MMF.Combat;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;
using Pan = MMF.Cooking.PanCookingModel.CookingState;
using Soup = MMF.Cooking.SoupPotModel.CookingState;

namespace MMF.Tests
{
    public sealed class ScentTests
    {
        [TestCase(Pan.Empty, false)]
        [TestCase(Pan.Holding, false)]
        [TestCase(Pan.Burnt, false)]
        [TestCase(Pan.CookingFirst, true)]
        [TestCase(Pan.ReadyFirst, true)]
        [TestCase(Pan.CookingSecond, true)]
        [TestCase(Pan.ReadySecond, true)]
        public void PanStates(Pan state, bool expected) =>
            Assert.AreEqual(expected, TruckScent.Emits(state, Soup.Burnt));

        [TestCase(Soup.Empty, false)]
        [TestCase(Soup.Cooking, true)]
        [TestCase(Soup.Ready, true)]
        [TestCase(Soup.Burnt, false)]
        public void SoupStates(Soup state, bool expected) =>
            Assert.AreEqual(expected, TruckScent.Emits(Pan.Holding, state));

        [Test]
        public void RadiusIncludesBoundary()
        {
            Assert.IsTrue(TruckScent.InRange(Vector2.zero, 18f));
            Assert.IsTrue(TruckScent.InRange(new Vector2(-18f, 0f), 18f));
            Assert.IsFalse(TruckScent.InRange(new Vector2(18f, 0.1f), 18f));
        }

        [Test]
        public void WaitingSpotsNeedExtraSpacingOnlyVertically()
        {
            Assert.IsFalse(CustomerScent.HasSpacing(new Vector2(0f, 1.59f), 1f, 1f));
            Assert.IsTrue(CustomerScent.HasSpacing(new Vector2(0f, -1.6f), 1f, 1f));
            Assert.IsFalse(CustomerScent.HasSpacing(new Vector2(1.04f, 0f), 1f, 1f));
            Assert.IsTrue(CustomerScent.HasSpacing(new Vector2(1.05f, 0f), 1f, 1f));
        }

        [TestCase(0, 6, 2.4f, 6)]
        [TestCase(10, 6, 7.6f, 6)]
        [TestCase(5, 0, 5, 4.4f)]
        [TestCase(5, 9, 5, 7.6f)]
        [TestCase(9, 9, 7.6f, 7.6f)]
        public void NearestPointLeavesRoomForBody(float x, float y, float expectedX, float expectedY)
        {
            var truck = new Rect(3, 5, 4, 2);
            Vector2 point = CustomerScent.NearestPoint(new Vector2(x, y), truck, 1f);
            Assert.IsFalse(truck.Overlaps(new Rect(point - Vector2.one * 0.5f, Vector2.one)));
            Assert.AreEqual(expectedX, point.x, 0.0001f);
            Assert.AreEqual(expectedY, point.y, 0.0001f);
        }
    }
}
