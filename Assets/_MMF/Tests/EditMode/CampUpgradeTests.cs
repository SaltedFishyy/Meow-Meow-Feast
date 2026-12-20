using MMF.Camp;
using NUnit.Framework;

namespace MMF.Tests
{
    public sealed class CampUpgradeTests
    {
        private static readonly int[] Costs = { 5, 10, 20 };

        [Test]
        public void ExactBalanceBuysNextLevelAtItsOwnPrice()
        {
            var save = new CampSave { Coins = 10, PlayerHealthLevel = 1 };
            Assert.IsTrue(CampUpgrades.TryBuy(save, UpgradeKind.PlayerHealth, Costs));
            Assert.AreEqual(0, save.Coins);
            Assert.AreEqual(2, save.PlayerHealthLevel);
            Assert.AreEqual(20, CampUpgrades.NextCost(save, UpgradeKind.PlayerHealth, Costs));
        }

        [Test]
        public void InsufficientBalanceLeavesSaveUnchanged()
        {
            var save = new CampSave { Coins = 4 };
            Assert.IsFalse(CampUpgrades.CanBuy(save, UpgradeKind.MoveSpeed, Costs));
            Assert.IsFalse(CampUpgrades.TryBuy(save, UpgradeKind.MoveSpeed, Costs));
            Assert.AreEqual(4, save.Coins);
            Assert.AreEqual(0, save.MoveSpeedLevel);
        }

        [Test]
        public void CostCountCapsLevelEvenWithCoinsRemaining()
        {
            var save = new CampSave { Coins = 50, TruckHealthLevel = 2 };
            int[] costs = { 5, 10 };
            Assert.AreEqual(-1, CampUpgrades.NextCost(save, UpgradeKind.TruckHealth, costs));
            Assert.IsFalse(CampUpgrades.TryBuy(save, UpgradeKind.TruckHealth, costs));
            Assert.AreEqual(50, save.Coins);
            Assert.AreEqual(2, save.TruckHealthLevel);
        }

        [TestCase(UpgradeKind.PlayerHealth, 1, 0, 0, 0)]
        [TestCase(UpgradeKind.MoveSpeed, 0, 1, 0, 0)]
        [TestCase(UpgradeKind.TruckHealth, 0, 0, 1, 0)]
        [TestCase(UpgradeKind.WeaponDamage, 0, 0, 0, 1)]
        public void OnlySelectedLevelChanges(UpgradeKind kind, int health, int speed, int truck, int damage)
        {
            var save = new CampSave { Coins = 12 };
            Assert.IsTrue(CampUpgrades.TryBuy(save, kind, Costs));
            Assert.AreEqual(7, save.Coins);
            Assert.AreEqual(health, save.PlayerHealthLevel);
            Assert.AreEqual(speed, save.MoveSpeedLevel);
            Assert.AreEqual(truck, save.TruckHealthLevel);
            Assert.AreEqual(damage, save.WeaponDamageLevel);
        }
    }
}
