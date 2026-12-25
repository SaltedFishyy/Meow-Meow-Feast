using MMF.Cooking;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Player
{
    /// <summary>Handles the table interactions before and after ordinary E actions.</summary>
    public sealed class PlayerServe : MonoBehaviour
    {
        [SerializeField] private DiningTable _table = null;
        [SerializeField] private FryingStation _station = null;
        private PlayerBackpack _backpack;
        private PlayerInteractor _interactor;
        private PlayerHealth _health;

        private void Awake()
        {
            _backpack = GetComponent<PlayerBackpack>();
            _interactor = GetComponent<PlayerInteractor>();
            _health = GetComponent<PlayerHealth>();
        }

        // CanDrop excludes both carried customers and lifted stations.
        private bool AtTable => isActiveAndEnabled && !_health.IsDown && _interactor.CanDrop &&
            _table.InRange(transform.position);

        /// <summary>Whether E can serve the selected item now.</summary>
        public bool CanServe => AtTable && _table.CanServe(_backpack.ItemAt(_backpack.Model.SelectedSlot));

        /// <summary>World position of the serving target.</summary>
        public Vector3 TablePosition => _table.transform.position;

        internal bool TryServeSelected()
        {
            if (!AtTable) return false;
            int slot = _backpack.Model.SelectedSlot;
            var item = _backpack.ItemAt(slot);
            if (item == null || item.Food == ItemDefinition.FoodKind.None) return false;

            if (_table.TryServe(item)) _backpack.Model.TryTakeOne(slot, out _);
            else _backpack.ShowFailure();
            return true;
        }

        internal bool TryHandleTableFallback()
        {
            if (!AtTable) return false;
            var item = _backpack.ItemAt(_backpack.Model.SelectedSlot);
            // The pan would otherwise show a failure for these slots in overlapping ranges.
            if (item == null || item.WorkshopWeapon != null) return true;
            if (_station.InRange(transform.position)) return false;
            if (item.FryingResult == null && item != _station.BurntItem) return false;

            _backpack.ShowFailure();
            return true;
        }
    }
}
