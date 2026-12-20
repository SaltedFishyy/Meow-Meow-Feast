using MMF.Camp;
using NUnit.Framework;

namespace MMF.Tests
{
    public sealed class CampBonusesTests
    {
        [TestCase(0, 0, 0, 0, 0, 1f, 0, 1f)]
        [TestCase(2, 0, 0, 0, 2, 1f, 0, 1f)]
        [TestCase(0, 3, 0, 0, 0, 1.3f, 0, 1f)]
        [TestCase(0, 0, 2, 0, 0, 1f, 40, 1f)]
        [TestCase(0, 0, 0, 1, 0, 1f, 0, 1.1f)]
        [TestCase(2, 1, 1, 3, 2, 1.1f, 20, 1.3f)]
        public void LevelsApplyIndependently(int player, int speed, int truck, int damage,
            int extraPlayer, float speedMultiplier, int extraTruck, float damageMultiplier)
        {
            var save = new CampSave
            {
                PlayerHealthLevel = player,
                MoveSpeedLevel = speed,
                TruckHealthLevel = truck,
                WeaponDamageLevel = damage
            };
            var bonuses = new CampBonuses(save, 1, 0.1f, 20, 0.1f);

            Assert.AreEqual(extraPlayer, bonuses.ExtraPlayerHealth);
            Assert.AreEqual(speedMultiplier, bonuses.MoveSpeedMultiplier, 0.00001f);
            Assert.AreEqual(extraTruck, bonuses.ExtraTruckHealth);
            Assert.AreEqual(damageMultiplier, bonuses.WeaponDamageMultiplier, 0.00001f);
        }
    }
}
