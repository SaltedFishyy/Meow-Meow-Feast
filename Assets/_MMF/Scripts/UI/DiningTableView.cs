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
        [SerializeField] private Transform[] _slots = null;
        [SerializeField] private SpriteRenderer[] _dishes = null;
        [SerializeField] private Transform _bar = null;
        [SerializeField] private Transform _fill = null;

        private void OnDisable()
        {
            if (_meal != null) _meal.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            // Move toward the camera without shifting the projected surface center.
            _meal.position = _surface.position - _camera.forward * 3f;
            int current = _table.CurrentSlot;
            bool occupied = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                var dish = _table.DishAt(i);
                bool visible = dish != null;
                var slot = _slots[i].gameObject;
                if (slot.activeSelf != visible) slot.SetActive(visible);
                if (!visible) continue;

                occupied = true;
                _dishes[i].color = i == current ? dish.Color : dish.Color * new Color(0.55f, 0.55f, 0.55f, 1f);
            }

            if (_meal.gameObject.activeSelf != occupied) _meal.gameObject.SetActive(occupied);
            bool eating = current >= 0;
            if (_bar.gameObject.activeSelf != eating) _bar.gameObject.SetActive(eating);
            if (!eating) return;

            _bar.SetPositionAndRotation(_slots[current].position + _camera.up * 0.48f, _camera.rotation);
            float width = _table.Progress;
            _fill.localScale = new Vector3(width, 0.12f, 1f);
            _fill.localPosition = Vector3.right * ((width - 1f) * 0.5f);
        }
    }
}
