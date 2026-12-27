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
        [SerializeField] private TextMesh[] _portions = null;
        private int[] _shown;

        private void Awake() => _shown = new int[_portions.Length];

        private void OnDisable()
        {
            if (_meal != null) _meal.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            // Move toward the camera without shifting the projected surface center.
            _meal.position = _surface.position - _camera.forward * 3f;
            bool occupied = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                var dish = _table.DishAt(i);
                bool visible = dish != null;
                var slot = _slots[i].gameObject;
                if (slot.activeSelf != visible) slot.SetActive(visible);
                if (!visible) continue;

                occupied = true;
                int remaining = _table.RemainingAt(i);
                if (_shown[i] != remaining)
                {
                    _shown[i] = remaining;
                    _portions[i].text = remaining.ToString();
                }
                _dishes[i].color = _table.IsEating(i) ? dish.Color : dish.Color * new Color(0.55f, 0.55f, 0.55f, 1f);
            }

            if (_meal.gameObject.activeSelf != occupied) _meal.gameObject.SetActive(occupied);
        }
    }
}
