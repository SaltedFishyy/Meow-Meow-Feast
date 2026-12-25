using System.Collections.Generic;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Prices and upgrade bonuses sampled at run start.</summary>
    [TuningGroup("营地", 14)]
    [CreateAssetMenu(menuName = "MMF/Camp Tuning", fileName = "CampTuning")]
    public sealed class CampTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("营地宽（重新生成营地场景生效）"), Min(1)] private float _campWidth = 16f;
        [SerializeField, TuningLabel("营地高（重新生成营地场景生效）"), Min(1)] private float _campHeight = 12f;
        [SerializeField, TuningLabel("营地互动距离（格）"), Min(0)] private float _interactRange = 1f;
        [SerializeField, TuningLabel("升级价格（每一级，几个就是几级）"), Min(0)] private int[] _upgradeCosts = { 5, 10, 20 };
        [SerializeField, TuningLabel("玩家血量每级 +几格"), Min(0)] private int _playerHealthPerLevel = 1;
        [SerializeField, TuningLabel("移动速度每级 +几成（0.1 = 10%）"), Min(0)] private float _moveSpeedPerLevel = 0.1f;
        [SerializeField, TuningLabel("餐车血量每级 +几滴"), Min(0)] private int _truckHealthPerLevel = 20;
        [SerializeField, TuningLabel("武器伤害每级 +几成（0.1 = 10%）"), Min(0)] private float _weaponDamagePerLevel = 0.1f;

        public float CampWidth => _campWidth;
        public float CampHeight => _campHeight;
        public float InteractRange => _interactRange;
        public IReadOnlyList<int> UpgradeCosts => _upgradeCosts;
        public int PlayerHealthPerLevel => _playerHealthPerLevel;
        public float MoveSpeedPerLevel => _moveSpeedPerLevel;
        public int TruckHealthPerLevel => _truckHealthPerLevel;
        public float WeaponDamagePerLevel => _weaponDamagePerLevel;
    }
}
