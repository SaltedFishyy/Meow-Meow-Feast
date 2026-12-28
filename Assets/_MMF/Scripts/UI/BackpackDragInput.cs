using MMF.Data;
using MMF.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Handles gestures starting in the open backpack after station views update.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class BackpackDragInput : MonoBehaviour
    {
        [SerializeField] private BackpackGrid _grid = null;
        [SerializeField] private Image _icon = null;
        private PlayerInputReader _input;
        private PlayerBackpack _backpack;
        private PlayerServe _serve;
        private StationDragInput[] _stations;
        private System.Func<int, bool> _tryServe;
        private System.Action<int> _placeVisible;
        private RectTransform _canvas;
        private Mouse _mouse;
        private ItemDefinition _item;
        private int _slot;
        private Vector2 _origin;
        private bool _dragging;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _backpack = GetComponent<PlayerBackpack>();
            _serve = GetComponent<PlayerServe>();
            _stations = GetComponents<StationDragInput>();
            _tryServe = _serve.TryServe;
            _placeVisible = PlaceVisible;
            _canvas = (RectTransform)_grid.transform;
        }

        private void OnEnable()
        {
            _backpack.ContentsChanged += CheckSource;
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private void OnDisable()
        {
            _backpack.ContentsChanged -= CheckSource;
            SceneManager.activeSceneChanged -= OnSceneChanged;
            Cancel();
        }

        private void OnSceneChanged(Scene previous, Scene next) => Cancel();

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Cancel();
        }

        private void CheckSource()
        {
            if (_mouse != null && _backpack.ItemAt(_slot) != _item) Cancel();
        }

        internal void Cancel()
        {
            _mouse = null;
            _item = null;
            if (_icon != null) _icon.enabled = false;
        }

        internal void Begin(Mouse mouse)
        {
            Cancel();
            if (!isActiveAndEnabled || !_input.CanUseBackpack || !Application.isFocused) return;
            _origin = CanvasPoint(mouse.position.ReadValue());
            _slot = _grid.SlotAtScreenPoint(mouse.position.ReadValue());
            if (_slot < 0) return;
            _item = _backpack.ItemAt(_slot);
            if (_item == null) return;
            if (Keyboard.current != null && Keyboard.current.shiftKey.isPressed)
            {
                BackpackDragRules.QuickSend(_slot, _tryServe, _placeVisible);
                _item = null;
                return;
            }
            _mouse = mouse;
            _dragging = false;
        }

        private void PlaceVisible(int slot)
        {
            // Match the first visible station in PlayerInputReader's E handler.
            foreach (var station in _stations)
            {
                if (!station.IsVisible) continue;
                station.PlaceOne(slot);
                return;
            }
        }

        private Vector2 CanvasPoint(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, screen, null, out Vector2 local);
            return local;
        }

        private void LateUpdate()
        {
            if (_mouse == null) return;
            // A closed grid stops reporting the source slot, even when the held slot remains visible.
            Vector2 start = RectTransformUtility.WorldToScreenPoint(null, _canvas.TransformPoint(_origin));
            if (!_mouse.added || !_input.CanUseBackpack || !Application.isFocused ||
                _grid.SlotAtScreenPoint(start) != _slot || _item == null)
            {
                Cancel();
                return;
            }

            Vector2 point = _mouse.position.ReadValue();
            Vector2 local = CanvasPoint(point);
            Vector2 delta = local - _origin;
            _dragging = BackpackDragRules.IsDrag(_dragging, delta.x, delta.y);
            if (!_mouse.leftButton.isPressed)
            {
                Cancel();
                Release(point);
                return;
            }

            if (!_dragging) return;
            if (!_icon.enabled)
            {
                _icon.rectTransform.SetAsLastSibling();
                Color color = _item.Color;
                color.a = 0.6f;
                _icon.color = color;
                _icon.enabled = true;
            }
            _icon.rectTransform.localPosition = local;
        }

        private void Release(Vector2 point)
        {
            StationDragInput target = null;
            foreach (var station in _stations)
            {
                if (!station.Contains(point)) continue;
                target = station;
                break;
            }

            switch (BackpackDragRules.Resolve(_dragging, _grid.SlotAtScreenPoint(point) == _slot,
                target != null, _input.OverPanel(point), _serve.OverTable(point)))
            {
                case BackpackDragRules.Action.Select:
                    _backpack.SelectSlot(_slot);
                    break;
                case BackpackDragRules.Action.Place:
                    target.PlaceOne(_slot);
                    break;
                case BackpackDragRules.Action.Serve:
                    if (!_serve.TryServe(_slot)) _backpack.ShowFailure();
                    break;
                case BackpackDragRules.Action.Drop:
                    _input.DropSlot(_slot);
                    break;
            }
        }
    }
}
