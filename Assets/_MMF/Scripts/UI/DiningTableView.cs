using MMF.Truck;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Tracks the tabletop after FurnitureVisual faces the camera.</summary>
    [DefaultExecutionOrder(101)]
    public sealed class DiningTableView : MonoBehaviour
    {
        [SerializeField] private DiningTable _table = null;
        [SerializeField] private Transform _surface = null;
        [SerializeField] private Transform _camera = null;
        [SerializeField] private Transform _meal = null;
        [SerializeField] private SpriteRenderer _dish = null;
        [SerializeField] private Transform _bar = null;
        [SerializeField] private Transform _fill = null;

        private void OnDisable()
        {
            if (_meal != null) _meal.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            var dish = _table.CurrentDish;
            bool visible = dish != null;
            if (_meal.gameObject.activeSelf != visible) _meal.gameObject.SetActive(visible);
            if (!visible) return;

            // Move toward the camera without shifting the projected surface center.
            _meal.position = _surface.position - _camera.forward * 3f;
            _dish.color = dish.Color;
            _bar.SetPositionAndRotation(_meal.position + _camera.up * 0.72f, _camera.rotation);
            float width = _table.Progress;
            _fill.localScale = new Vector3(width, 0.12f, 1f);
            _fill.localPosition = Vector3.right * ((width - 1f) * 0.5f);
        }
    }
}
