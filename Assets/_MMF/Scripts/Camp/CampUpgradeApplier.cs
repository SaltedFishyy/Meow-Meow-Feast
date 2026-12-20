using MMF.Combat;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using UnityEngine;

namespace MMF.Camp
{
    /// <summary>Samples upgrades before the truck and player initialize their health.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class CampUpgradeApplier : MonoBehaviour
    {
        [SerializeField] private CampTuning _tuning = null;
        [SerializeField] private PlayerHealth _playerHealth = null;
        [SerializeField] private TruckHealth _truckHealth = null;
        [SerializeField] private PlayerMovement _movement = null;
        [SerializeField] private WorkshopWeaponController _weapon = null;

        private void Awake()
        {
            CampSave save = CampSaveStore.Load(CampSaveStore.DefaultPath);
            var bonuses = new CampBonuses(save, _tuning.PlayerHealthPerLevel, _tuning.MoveSpeedPerLevel,
                _tuning.TruckHealthPerLevel, _tuning.WeaponDamagePerLevel);
            _playerHealth.SetBonusMaxHealth(bonuses.ExtraPlayerHealth);
            _truckHealth.SetBonusMaxHealth(bonuses.ExtraTruckHealth);
            _movement.SetUpgradeSpeedMultiplier(bonuses.MoveSpeedMultiplier);
            _weapon.DamageMultiplier = bonuses.WeaponDamageMultiplier;
        }
    }
}
