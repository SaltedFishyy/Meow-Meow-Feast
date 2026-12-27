using MMF.Truck;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Follows the seated guest's condition bar after the upright visual turns.</summary>
    [DefaultExecutionOrder(101)]
    public sealed class SeatMealView : MonoBehaviour
    {
        [SerializeField] private DiningTable _table = null;
        [SerializeField] private TruckSeat _seat = null;
        [SerializeField] private int _index;
        [SerializeField] private Transform _row = null;
        [SerializeField] private SpriteRenderer _marker = null;
        [SerializeField] private Transform _fill = null;
        private Transform _bar;

        private void OnDisable() => _row.gameObject.SetActive(false);

        private void LateUpdate()
        {
            var dish = _table.EatingAt(_index);
            bool visible = dish != null && _seat.Occupied;
            if (_row.gameObject.activeSelf != visible) _row.gameObject.SetActive(visible);
            if (!visible) return;

            // A seat keeps its guest until destruction. Resolve the anchor once per guest.
            if (_bar == null) _bar = _seat.Occupant.GetComponentInChildren<CustomerConditionBar>().transform;
            _row.SetPositionAndRotation(_bar.TransformPoint(0f, -0.15f, 0f), _bar.rotation);
            _marker.color = dish.Color;
            float progress = _table.ProgressAt(_index);
            _fill.localScale = new Vector3(progress, 1f, 1f);
            _fill.localPosition = Vector3.right * ((progress - 1f) * 0.5f);
        }
    }
}
