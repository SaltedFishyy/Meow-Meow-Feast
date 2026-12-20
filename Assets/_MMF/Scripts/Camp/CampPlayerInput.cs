using MMF.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MMF.Camp
{
    /// <summary>Enables only walking and dashing in camp.</summary>
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class CampPlayerInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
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
        }

        private void OnEnable()
        {
            _move.performed += OnMove;
            _move.canceled += OnMove;
            _dash.performed += OnDash;
            _move.Enable();
            _dash.Enable();
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            _movement.SetMoveDirection(context.ReadValue<Vector2>());
        }

        private void OnDash(InputAction.CallbackContext context)
        {
            Vector2 direction = _move.ReadValue<Vector2>();
            _movement.TryDash(direction == Vector2.zero ? _movement.LastMoveDirection : direction);
        }

        private void OnDisable()
        {
            _move.performed -= OnMove;
            _move.canceled -= OnMove;
            _dash.performed -= OnDash;
            _move.Disable();
            _dash.Disable();
            _movement.CancelDash();
            _movement.SetMoveDirection(Vector2.zero);
        }

        private void OnDestroy() => Destroy(_instance);
    }
}
