using System.Collections.Generic;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Coin rewards for the current run.</summary>
    [TuningGroup("营地", 14)]
    [CreateAssetMenu(menuName = "MMF/Camp Tuning", fileName = "CampTuning")]
    public sealed class CampTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("净化 1 个顾客得猫币"), Min(0)] private int _coinsPerPurify = 1;
        [SerializeField, TuningLabel("过 1 站得猫币"), Min(0)] private int _coinsPerStation = 3;
        [SerializeField, TuningLabel("难站多得猫币"), Min(0)] private int _hardStationBonus = 2;
        [SerializeField, TuningLabel("升级价格（每一级，几个就是几级）"), Min(0)] private int[] _upgradeCosts = { 5, 10, 20 };

        public int CoinsPerPurify => _coinsPerPurify;
        public int CoinsPerStation => _coinsPerStation;
        public int HardStationBonus => _hardStationBonus;
        public IReadOnlyList<int> UpgradeCosts => _upgradeCosts;
    }
}
