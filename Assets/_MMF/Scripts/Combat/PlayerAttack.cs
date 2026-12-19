using MMF.Player;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Forwards attacks to the equipped workshop weapon.</summary>
    [RequireComponent(typeof(PlayerBackpack))]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField] private TruckArea _truck = null;
        private WorkshopWeaponController _workshop;
        internal TruckArea Truck => _truck;
        public bool HasWorkshopWeapon => _workshop != null && _workshop.HasWeapon;
        public bool PressWorkshopInput(AbilityStudio.Model.SkillInputKey key, Vector2 aim) => _workshop != null && _workshop.PressInput(key, aim);
        public void ReleaseWorkshopInput(AbilityStudio.Model.SkillInputKey key, Vector2 aim) => _workshop?.ReleaseInput(key, aim);

        private void Awake()
        {
            _workshop = GetComponent<WorkshopWeaponController>();
            if (_workshop == null) _workshop = gameObject.AddComponent<WorkshopWeaponController>();
        }

        /// <summary>Cancels pending workshop input without firing.</summary>
        public void CancelWorkshop() => _workshop?.Cancel();

        /// <summary>Returns whether the workshop accepted the attack.</summary>
        public bool TryAttack(Vector2 aimWorldPosition)
        {
            return HasWorkshopWeapon && _workshop.Press(aimWorldPosition);
        }
    }
}
