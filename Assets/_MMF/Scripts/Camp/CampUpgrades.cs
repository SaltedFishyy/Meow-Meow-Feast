using System;
using System.Collections.Generic;

namespace MMF.Camp
{
    public enum UpgradeKind { PlayerHealth, MoveSpeed, TruckHealth, WeaponDamage }

    /// <summary>Upgrade rules independent of disk and scene state.</summary>
    public static class CampUpgrades
    {
        private static ref int Level(CampSave save, UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.PlayerHealth: return ref save.PlayerHealthLevel;
                case UpgradeKind.MoveSpeed: return ref save.MoveSpeedLevel;
                case UpgradeKind.TruckHealth: return ref save.TruckHealthLevel;
                case UpgradeKind.WeaponDamage: return ref save.WeaponDamageLevel;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static int GetLevel(CampSave save, UpgradeKind kind) => Level(save, kind);

        public static int MaxLevel(IReadOnlyList<int> costs) => costs.Count;

        /// <summary>Returns -1 when no further level is available.</summary>
        public static int NextCost(CampSave save, UpgradeKind kind, IReadOnlyList<int> costs)
        {
            int level = GetLevel(save, kind);
            return level >= 0 && level < MaxLevel(costs) ? costs[level] : -1;
        }

        public static bool CanBuy(CampSave save, UpgradeKind kind, IReadOnlyList<int> costs)
        {
            int cost = NextCost(save, kind, costs);
            return cost >= 0 && save.Coins >= cost;
        }

        /// <summary>Applies a purchase in memory. The caller persists successful changes.</summary>
        public static bool TryBuy(CampSave save, UpgradeKind kind, IReadOnlyList<int> costs)
        {
            if (!CanBuy(save, kind, costs)) return false;
            ref int level = ref Level(save, kind);
            save.Coins -= costs[level];
            level++;
            return true;
        }
    }
}
