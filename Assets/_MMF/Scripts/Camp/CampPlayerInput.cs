using MMF.Player;
using MMF.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MMF.Camp
{
    /// <summary>Routes camp movement and station interactions.</summary>
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class CampPlayerInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
        [SerializeField] private CampStation[] _stations;
        [SerializeField] private CampMenu _menu;
        private InputAction _use;
        private InputAction _escape;
        private InputActionAsset _instance;
        private InputAction _move;
        private InputAction _dash;
        private PlayerMovement _movement;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _instance = Instantiate(_controls);
            _move = _instance.FindAction("Gameplay/Move", true);
            _dash = _instance.FindAction("Gameplay/Dash", true);
            _use = _instance.FindAction("Gameplay/PlaceInPan", true);
            _escape = new InputAction(binding: "<Keyboard>/escape");
        }

        private void OnEnable()
        {
            _move.performed += OnMove;
            _move.canceled += OnMove;
            _dash.performed += OnDash;
            _move.Enable();
            _dash.Enable();
            _menu.OpenChanged += OnOpenChanged;
            _use.performed += OnUse;
            _escape.performed += OnEscape;
            _use.Enable();
            _escape.Enable();
            OnOpenChanged(_menu.IsOpen);
        }

        private void OnOpenChanged(bool open)
        {
            _movement.SetBlocked(open);
            _movement.SetMoveDirection(open ? Vector2.zero : _move.ReadValue<Vector2>());
            foreach (var station in _stations) station.SetPromptHidden(open);
        }

        private void OnUse(InputAction.CallbackContext context)
        {
            if (_menu.IsOpen)
            {
                _menu.Close();
                return;
            }

            foreach (var station in _stations)
            {
                if (!station.InRange) continue;
                station.Use();
                return;
            }
        }

        private void OnEscape(InputAction.CallbackContext context) => _menu.Close();

        private void OnMove(InputAction.CallbackContext context)
        {
            if (_menu.IsOpen) return;
            _movement.SetMoveDirection(context.ReadValue<Vector2>());
        }

        private void OnDash(InputAction.CallbackContext context)
        {
            if (_menu.IsOpen) return;
            Vector2 direction = _move.ReadValue<Vector2>();
            _movement.TryDash(direction == Vector2.zero ? _movement.LastMoveDirection : direction);
        }

        private void OnDisable()
        {
            _menu.OpenChanged -= OnOpenChanged;
            _use.performed -= OnUse;
            _escape.performed -= OnEscape;
            _use.Disable();
            _escape.Disable();
            _move.performed -= OnMove;
            _move.canceled -= OnMove;
            _dash.performed -= OnDash;
            _move.Disable();
            _dash.Disable();
            _movement.CancelDash();
            _movement.SetMoveDirection(Vector2.zero);
        }

        private void OnDestroy()
        {
            _escape.Dispose();
            Destroy(_instance);
        }
    }
}
