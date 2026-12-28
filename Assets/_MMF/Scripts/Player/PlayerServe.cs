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
        private PlayerBackpack _backpack;
        private PlayerInteractor _interactor;
        private PlayerHealth _health;
        private SpriteRenderer _tableCard;
        private Camera _camera;

        private void Awake()
        {
            _backpack = GetComponent<PlayerBackpack>();
            _interactor = GetComponent<PlayerInteractor>();
            _health = GetComponent<PlayerHealth>();
            _camera = Camera.main;
            _tableCard = _table.GetComponent<MMF.Core.FurnitureVisual>().Surface.parent.GetComponentInChildren<SpriteRenderer>();
        }

        // CanDrop excludes both carried customers and lifted stations.
        private bool AtTable => isActiveAndEnabled && !_health.IsDown && _interactor.CanDrop &&
            _table.InRange(transform.position);

        /// <summary>Whether E can serve the selected item now.</summary>
        public bool CanServe => AtTable && _table.CanServe(_backpack.ItemAt(_backpack.Model.SelectedSlot));

        /// <summary>World position of the serving target.</summary>
        public Vector3 TablePosition => _table.transform.position;

        internal bool OverTable(Vector2 point)
        {
            if (!_tableCard.isVisible || !_tableCard.enabled) return false;
            Transform card = _tableCard.transform;
            Vector3 screen = _camera.WorldToScreenPoint(card.position);
            Vector2 local = card.InverseTransformPoint(_camera.ScreenToWorldPoint(new Vector3(point.x, point.y, screen.z)));
            return _tableCard.sprite.bounds.Contains(local);
        }

        internal bool TryServeSelected() => TryServe(_backpack.Model.SelectedSlot);

        internal bool TryServe(int slot)
        {
            if (!AtTable) return false;
            var item = _backpack.ItemAt(slot);
            if (item == null || item.Dish == null) return false;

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
            if (CookStation.NearestInRange(transform.position) != null) return false;
            if (item.FryingResult == null && !CookStation.IsBurnt(item)) return false;

            _backpack.ShowFailure();
            return true;
        }
    }
}
