using MMF.Combat;
using MMF.UI;
using AbilityStudio.Model;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MMF.Player
{
    /// <summary>Reads local movement and inventory input and forwards it to player components.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls = null;

        public event System.Action BackpackToggled;

        internal BackpackPanel Panel { private get; set; }
        internal bool HasPanel => Panel != null;
        internal bool CanUseBackpack => isActiveAndEnabled && !Driving &&
            (_health == null || !_health.IsDown) && (_carry == null || !_carry.Carrying);
        internal bool OverPanel(Vector2 point) => Panel != null && Panel.Contains(point);

        private InputAction _togglePanel;
        private PlayerHealth _health;
        private StationDragInput[] _stationDrags;
        private BackpackDragInput _backpackDrag;
        private InputActionAsset _controlsInstance;
        private InputAction _moveAction;
        private PlayerMovement _movement;
        private PlayerDriving _driving;
        private bool Driving => _driving != null && _driving.Driving;
        private PlayerCarry _carry;
        private PlayerServe _serve;
        private PlayerBackpack _backpack;
        private PlayerInteractor _interactor;
        private PlayerHarvest _harvest;
        private PlayerAttack _attack;
        private WorkshopWeaponController _weapon;
        private Vector2 _walkDirection;
        private float _attackSpeed = 1f;
        private bool _rightAttack;
        private bool _panelRightPress;
        private bool _panelLeftPress;
        private PlayerThrow _throw;
        private Camera _camera;
        private InputActionMap _gameplay;

        private void Awake()
        {
            _stationDrags = GetComponents<StationDragInput>();
            _backpackDrag = GetComponent<BackpackDragInput>();
            _movement = GetComponent<PlayerMovement>();
            _driving = GetComponent<PlayerDriving>();
            _carry = GetComponent<PlayerCarry>();
            _serve = GetComponent<PlayerServe>();
            _backpack = GetComponent<PlayerBackpack>();
            _interactor = GetComponent<PlayerInteractor>();
            _harvest = GetComponent<PlayerHarvest>();
            _attack = GetComponent<PlayerAttack>();
            _throw = GetComponent<PlayerThrow>();
            _camera = Camera.main;
            if (_controls == null)
            {
                Debug.LogError("PlayerInputReader requires the MMFControls input asset.", this);
                enabled = false;
                return;
            }

            // Each reader owns its action state; disabling one cannot disable another.
            _controlsInstance = Instantiate(_controls);
            _moveAction = _controlsInstance.FindAction("Gameplay/Move", true);
            _gameplay = _controlsInstance.FindActionMap("Gameplay", true);
            for (int i = 0; i < 9; i++)
            {
                int slot = i;
                _gameplay.FindAction("SelectSlot" + (i + 1), true).performed += context => _backpack?.SelectSlot(slot);
            }
            _gameplay.FindAction("ScrollSlot", true).performed += context => _backpack?.ScrollSlot(context.ReadValue<float>());
            _gameplay.FindAction("Dash", true).performed += context =>
                _movement.TryDash(_moveAction.ReadValue<Vector2>());
            _health = GetComponent<PlayerHealth>();
            _togglePanel = _gameplay.FindAction("ToggleRecipeBook", true);
            _togglePanel.performed += context => BackpackToggled?.Invoke();
            var interact = _gameplay.FindAction("PlaceInPan", true);
            interact.performed += context =>
            {
                if (Driving)
                {
                    _driving.Exit();
                    return;
                }
                if (_serve != null && _serve.TryServeSelected()) return;
                if (_carry != null && _carry.TryInteract())
                {
                    if (_carry.Carrying) CancelSlotInput();
                    return;
                }
                if (_driving != null && _driving.CanEnter)
                {
                    CancelSlotInput();
                    _walkDirection = Vector2.zero;
                    _driving.Enter(_moveAction.ReadValue<Vector2>());
                    return;
                }
                if (_harvest != null && _harvest.TryBegin()) return;
                if (_serve != null && _serve.TryHandleTableFallback()) return;
                foreach (StationDragInput drag in _stationDrags)
                {
                    if (!drag.IsVisible) continue;
                    drag.TryPlaceSelected();
                    return;
                }
            };
            interact.canceled += context => _harvest?.Cancel();
            _gameplay.FindAction("Drop", true).performed += context =>
            {
                if (_backpack != null) DropSlot(_backpack.Model.SelectedSlot);
            };
            _gameplay.FindAction("Throw", true).performed += context =>
            {
                if (Driving) return;
                _panelRightPress = context.control.device is Mouse mouse && OverPanel(mouse.position.ReadValue());
                if (_panelRightPress) return;
                _rightAttack = _attack != null && _attack.HasWorkshopWeapon;
                if (!_rightAttack) _throw?.TryStartCharge();
                else if (TryGetMouseWorldPosition(out var aim))
                    _attack.PressWorkshopInput(SkillInputKey.MouseRight, aim);
            };
            _gameplay.FindAction("Throw", true).canceled += context =>
            {
                if (Driving || _panelRightPress) return;
                if (_rightAttack)
                {
                    _rightAttack = false;
                    if (isActiveAndEnabled && TryGetMouseWorldPosition(out var aim))
                        _attack.ReleaseWorkshopInput(SkillInputKey.MouseRight, aim);
                    else _attack.CancelWorkshop();
                }
                else if (isActiveAndEnabled && (_attack == null || !_attack.HasWorkshopWeapon)) _throw?.Release();
                else _throw?.Cancel();
            };
            _gameplay.FindAction("Lift", true).performed += context =>
            {
                if (Driving) return;
                _panelLeftPress = false;
                if (context.control.device is Mouse mouse)
                {
                    _panelLeftPress = OverPanel(mouse.position.ReadValue());
                    if (_panelLeftPress)
                    {
                        if (_throw != null && _throw.Charging) _throw.Cancel();
                        _weapon?.CancelBufferedAttack();
                        _backpackDrag?.Begin(mouse);
                        return;
                    }
                    foreach (StationDragInput drag in _stationDrags)
                    {
                        if (!drag.TryHandlePress(mouse)) continue;
                        _weapon?.CancelBufferedAttack();
                        return;
                    }
                }
                if (_throw != null && _throw.Charging) { _throw.Cancel(); return; }
                if (_interactor == null || _interactor.Lift()) return;
                if (_attack != null && TryGetMouseWorldPosition(out Vector2 worldPosition))
                {
                    if (_attack.HasWorkshopWeapon) _attack.PressWorkshopInput(SkillInputKey.MouseLeft, worldPosition);
                }
            };
            _gameplay.FindAction("Lift", true).canceled += context =>
            {
                if (Driving || _panelLeftPress) return;
                if (isActiveAndEnabled && TryGetMouseWorldPosition(out Vector2 aim)) _attack?.ReleaseWorkshopInput(SkillInputKey.MouseLeft, aim);
                else _attack?.CancelWorkshop();
            };
            _moveAction.performed += OnMove;
            _moveAction.canceled += OnMove;
        }

        internal void DropSlot(int slot)
        {
            if (!Driving && (_interactor == null || _interactor.CanDrop)) _backpack.Drop(slot);
        }

        private void Start()
        {
            // PlayerAttack adds the controller during Awake.
            _weapon = GetComponent<WorkshopWeaponController>();
            if (_backpack?.Model != null) _backpack.Model.SelectionChanged += CancelSlotInput;
        }

        private void CancelSlotInput()
        {
            _rightAttack = false;
            _attack?.CancelWorkshop();
            _throw?.Cancel();
        }

        private void Update()
        {
            if (Driving) return;
            float speed = _weapon != null ? _weapon.MovementScale : 1f;
            if (_attackSpeed != speed)
            {
                _attackSpeed = speed;
                _movement.SetMoveDirection(_walkDirection * speed);
            }
            if (_throw != null && _throw.Charging && TryGetMouseWorldPosition(out Vector2 worldPosition))
                _throw.SetAim(worldPosition);
        }

        public bool TryGetMouseWorldPosition(out Vector2 worldPosition)
        {
            worldPosition = default;
            if (Driving || Mouse.current == null || _camera == null) return false;
            Vector2 screenPosition = Mouse.current.position.ReadValue();
            return MMF.Core.GroundPicker.TryPick(_camera, screenPosition, out worldPosition);
        }

        private void OnEnable()
        {
            _gameplay?.Enable();
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            if (Driving)
            {
                _driving.Steer(context.canceled ? Vector2.zero : context.ReadValue<Vector2>());
                return;
            }
            _walkDirection = context.canceled ? Vector2.zero : Vector2.ClampMagnitude(context.ReadValue<Vector2>(), 1f);
            _movement.SetMoveDirection(_walkDirection * _attackSpeed);
        }

        private void OnDisable()
        {
            _backpackDrag?.Cancel();
            _driving?.Exit();
            _harvest?.Cancel();
            CancelSlotInput();
            _walkDirection = Vector2.zero;
            _attackSpeed = 1f;
            _gameplay?.Disable();
            // Downing disables gameplay but leaves the inventory readable.
            if (_health != null && _health.IsDown && gameObject.activeInHierarchy) _togglePanel?.Enable();
            _movement.CancelDash();
            _movement.SetMoveDirection(Vector2.zero);
        }

        private void OnDestroy()
        {
            if (_backpack?.Model != null) _backpack.Model.SelectionChanged -= CancelSlotInput;
            if (_moveAction != null)
            {
                _moveAction.performed -= OnMove;
                _moveAction.canceled -= OnMove;
            }

            _togglePanel?.Disable();
            if (_controlsInstance != null)
                Destroy(_controlsInstance);
        }
    }
}
