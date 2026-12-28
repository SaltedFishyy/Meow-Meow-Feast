using MMF.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Builds the inventory once and refreshes slots only on model changes.</summary>
    public sealed class BackpackGrid : InventorySlots
    {
        [SerializeField] private PlayerBackpack _backpack = null;
        [SerializeField] private Font _font = null;
        [SerializeField] private RectTransform _row = null;
        private const int Columns = 3;
        private const float Size = 84f;
        private const float Gap = 8f;
        private RectTransform _board;
        private SlotDisplay[] _slots;

        private void Start()
        {
            int count = _backpack.Model.SlotCount;
            int rows = (count + Columns - 1) / Columns;
            _board = new GameObject("Backpack Grid", typeof(RectTransform)).GetComponent<RectTransform>();
            _board.SetParent(transform, false);
            _board.anchorMin = _board.anchorMax = _board.pivot = Vector2.zero;
            _board.anchoredPosition = new Vector2(20f, 104f);
            _board.sizeDelta = new Vector2(Columns * (Size + Gap) + Gap, rows * (Size + Gap) + Gap);
            _board.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.07f, 0.1f, 0.96f);
            _slots = new SlotDisplay[count];
            for (int i = 0; i < count; i++)
            {
                var slot = new GameObject("Slot " + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
                slot.SetParent(_board, false);
                slot.anchorMin = slot.anchorMax = Vector2.up;
                slot.sizeDelta = Vector2.one * Size;
                slot.anchoredPosition = new Vector2(Gap + Size / 2 + i % Columns * (Size + Gap),
                    -Gap - Size / 2 - i / Columns * (Size + Gap));
                _slots[i] = new SlotDisplay(slot, _font);
            }
            _backpack.ContentsChanged += Refresh;
            _backpack.SelectionChanged += Refresh;
            Refresh();
            SetOpen(false);
        }

        internal void SetOpen(bool open)
        {
            if (_board != null && _board.gameObject.activeSelf != open) _board.gameObject.SetActive(open);
        }

        internal override bool OverHeld(Vector2 point) =>
            RectTransformUtility.RectangleContainsScreenPoint(_row, point);

        internal bool Contains(Vector2 point) => OverHeld(point) ||
            (_board != null && _board.gameObject.activeInHierarchy &&
             RectTransformUtility.RectangleContainsScreenPoint(_board, point));

        /// <summary>Returns -1 for a closed grid, padding or an outside point.</summary>
        public override int SlotAtScreenPoint(Vector2 point)
        {
            if (_board == null || !_board.gameObject.activeInHierarchy) return -1;
            for (int i = 0; i < _slots.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(_slots[i].Rect, point)) return i;
            return -1;
        }

        private void Refresh()
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].Show(_backpack.ItemAt(i), _backpack.Model.CountAt(i), i == _backpack.Model.SelectedSlot, "");
        }

        private void OnDestroy()
        {
            if (_backpack == null) return;
            _backpack.ContentsChanged -= Refresh;
            _backpack.SelectionChanged -= Refresh;
        }
    }
}
