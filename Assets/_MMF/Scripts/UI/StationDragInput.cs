using MMF.Data;
using MMF.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Routes inventory drags and gestures for a visible station.</summary>
    public abstract class StationDragInput : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input = null;
        [SerializeField] private PlayerBackpack _backpack = null;
        [SerializeField] private InventorySlots _bar = null;
        [SerializeField] private StationView _worldView = null;
        [SerializeField] private StationView _rightView = null;
        [SerializeField] private Image _icon = null;

        private readonly Vector3[] _corners = new Vector3[4];
        private StationView _dragView;
        private RectTransform _foodRect;
        private RectTransform _iconRect;
        private RectTransform _iconParent;
        private Mouse _mouse;
        private ItemDefinition _sourceItem;
        private int _sourceSlot;
        private bool _startedOnFood;

        /// <summary>Raised after a successful transfer from a station.</summary>
        public static event System.Action<ItemDefinition> Collected;

        protected PlayerBackpack Backpack => _backpack;
        protected abstract ItemDefinition StationItem { get; }
        protected abstract bool TryPlace(ItemDefinition item);
        protected abstract bool TryTakeBack(out ItemDefinition item);
        protected abstract void OnStationPress(Vector2 point, bool startedOnFood);
        protected abstract void OnStationMove(Vector2 point);
        protected abstract void OnStationRelease(Vector2 point);

        private bool CanDrag => isActiveAndEnabled && _input.isActiveAndEnabled && Application.isFocused;

        private StationView VisibleView => _rightView != null && _rightView.IsVisible
            ? _rightView
            : _worldView != null && _worldView.IsVisible ? _worldView : null;

        /// <summary>Whether this station has a visible view for the player.</summary>
        public bool IsVisible => VisibleView != null;

        private RectTransform HitRect => _dragView.HitRect;
        protected RectTransform PanRect => _dragView.PanRect;
        protected Image Food => _dragView.Food;
        private Camera EventCamera => _dragView.EventCamera;

        protected void Awake()
        {
            _iconRect = _icon.rectTransform;
            _iconParent = (RectTransform)_iconRect.parent;
        }

        /// <summary>Consumes a press over the pan or a backpack slot while the pan is visible.</summary>
        public bool TryHandlePress(Mouse mouse)
        {
            StationView view = VisibleView;
            if (!CanDrag || view == null) return false;

            Vector2 point = mouse.position.ReadValue();
            int slot = _input.HasPanel ? -1 : _bar.SlotAtScreenPoint(point);
            bool onPan = (view != _rightView || slot < 0) && !_input.OverPanel(point) &&
                RectTransformUtility.RectangleContainsScreenPoint(view.HitRect, point, view.EventCamera);
            if (!onPan && slot < 0) return false;

            CancelDrag();
            _dragView = view;
            _foodRect = Food.rectTransform;
            if (onPan)
            {
                slot = -1;
                _startedOnFood = Food.enabled && RectTransformUtility.RectangleContainsScreenPoint(
                    _foodRect, point, EventCamera);
                OnStationPress(point, _startedOnFood);
            }

            ItemDefinition item = slot < 0 ? StationItem : _backpack.ItemAt(slot);
            if (item == null) return true;

            _mouse = mouse;
            _sourceSlot = slot;
            _sourceItem = item;
            _iconRect.SetAsLastSibling();
            UpdateIcon(point, slot < 0 ? Food.color : item.Color);
            _icon.enabled = !onPan;
            return true;
        }

        /// <summary>Attempts to place one item from the selected slot for the visible station.</summary>
        public void TryPlaceSelected() => PlaceOne(_backpack.Model.SelectedSlot);

        internal bool Contains(Vector2 point)
        {
            StationView view = VisibleView;
            return view != null && RectTransformUtility.RectangleContainsScreenPoint(view.HitRect, point, view.EventCamera);
        }

        internal void PlaceOne(int slot)
        {
            if (!CanDrag) return;

            ItemDefinition item = _backpack.ItemAt(slot);
            if (item != null && TryPlace(item))
                _backpack.Model.TryTakeOne(slot, out _);
            else
                _backpack.ShowFailure();
        }

        protected void LateUpdate()
        {
            if (_mouse == null) return;

            ItemDefinition item = _sourceSlot < 0 ? StationItem : _backpack.ItemAt(_sourceSlot);
            StationView view = VisibleView;
            if (!CanDrag || view == null || view != _dragView || !_mouse.added || item == null || (_sourceSlot >= 0 && item != _sourceItem))
            {
                CancelDrag();
                return;
            }

            Vector2 point = _mouse.position.ReadValue();
            bool fromPan = _sourceSlot < 0;
            if (fromPan)
                OnStationMove(point);

            if (_mouse.leftButton.isPressed)
            {
                bool overBackpack = _dragView != null && _dragView == _rightView && OverInventory(point);
                _icon.enabled = !fromPan || (_startedOnFood && (overBackpack || !IsOverPan(point)));
                if (_icon.enabled)
                    UpdateIcon(point, fromPan ? Food.color : item.Color);
                return;
            }

            int slot = _sourceSlot;
            bool onPan = IsOverPan(point);
            CancelDrag();
            if (slot >= 0 && onPan)
            {
                PlaceOne(slot);
            }
            else if (slot < 0 && OverInventory(point))
            {
                if (!_startedOnFood) return;

                if (_backpack.CanAdd(item) && TryTakeBack(out ItemDefinition taken))
                {
                    if (_backpack.TryAdd(taken)) Collected?.Invoke(taken);
                }
                else
                    _backpack.ShowFailure();
            }
            else if (fromPan)
            {
                OnStationRelease(point);
                // A final flip empties the pan only if the backpack accepted the result.
                if (item.FryingResult != null && StationItem == null)
                    Collected?.Invoke(item.FryingResult);
            }
        }

        protected Rect GetScreenRect(RectTransform rect)
        {
            rect.GetWorldCorners(_corners);
            Camera camera = EventCamera;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, _corners[0]);
            Vector2 max = min;
            for (int i = 1; i < _corners.Length; i++)
            {
                Vector2 corner = RectTransformUtility.WorldToScreenPoint(camera, _corners[i]);
                min = Vector2.Min(min, corner);
                max = Vector2.Max(max, corner);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private bool OverInventory(Vector2 point) => _bar.OverHeld(point) || _bar.SlotAtScreenPoint(point) >= 0;

        private bool IsOverPan(Vector2 point) => !_input.OverPanel(point) &&
            RectTransformUtility.RectangleContainsScreenPoint(HitRect, point, EventCamera);

        private void UpdateIcon(Vector2 point, Color color)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_iconParent, point, null, out Vector2 position);
            _iconRect.localPosition = position;
            color.a = 0.6f;
            _icon.color = color;
        }

        protected void OnDisable() => CancelDrag();

        protected virtual void OnDragEnded() { }

        private void CancelDrag()
        {
            if (_mouse != null) OnDragEnded();
            _mouse = null;
            _sourceItem = null;
            _dragView = null;
            // Scene teardown can destroy the icon before this component is disabled.
            if (_icon != null) _icon.enabled = false;
        }
    }
}
