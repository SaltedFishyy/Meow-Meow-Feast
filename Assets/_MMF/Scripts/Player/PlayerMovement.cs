using AbilityStudio.Runtime;
using MMF.Data;
using UnityEngine;

namespace MMF.Player
{
    /// <summary>Moves a physics body using a direction supplied by any input source.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerTuning _tuning;

        private Rigidbody2D _body;
        private Rigidbody2D Body
        {
            get
            {
                if (_body == null) _body = GetComponent<Rigidbody2D>();
                return _body;
            }
        }
        private const float ContactGap = .002f;
        private readonly DashMotion _dash = new();
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[32];
        private Collider2D _collider;
        private ContactFilter2D _filter;
        private bool _dashVelocity;
        private double _dashStepTime;
        private Vector2 _moveDirection;
        private bool _blocked;
        private bool _hitReactionControlsMovement;
        private float _speedMultiplier = 1f;
        private CarryTuning _carry;

        /// <summary>Combined walking scale, including live carry tuning.</summary>
        public float WalkMultiplier => _speedMultiplier * _upgradeSpeedMultiplier * (_carry != null ? _carry.CarrySpeed : 1f);

        /// <summary>Applies carry restrictions until cleared with null.</summary>
        public void SetCarry(CarryTuning tuning)
        {
            _carry = tuning;
            if (_carry != null) CancelDash();
        }

        private float _upgradeSpeedMultiplier = 1f;

        /// <summary>Current movement intent, or zero while movement is blocked.</summary>
        public Vector2 MoveDirection => (_blocked || _hitReactionControlsMovement) ? Vector2.zero : _moveDirection;

        /// <summary>Keep immunity through the physics step that applies the final displacement.</summary>
        public bool IsDashing => _dash.Active || (_dashVelocity && _dashStepTime == Time.fixedTimeAsDouble);

        /// <summary>Start an independent dash without altering weapon or interaction input.</summary>
        public bool TryDash(Vector2 direction)
        {
            if (!isActiveAndEnabled || _carry != null || IsDashing || _blocked || _hitReactionControlsMovement || _tuning == null) return false;
            return _dash.TryStart(direction, Time.timeAsDouble, _tuning.DashDistance, _tuning.DashDuration, _tuning.DashCooldown);
        }

        internal void CancelDash()
        {
            _dash.Stop();
            if (_dashVelocity) _body.linearVelocity = Vector2.zero;
            _dashVelocity = false;
        }

        /// <summary>Unmodified maximum movement speed.</summary>
        public float MaxSpeed => _tuning.MaxSpeed;

        /// <summary>Sets the walking upgrade independently of temporary speed effects.</summary>
        public void SetUpgradeSpeedMultiplier(float multiplier) => _upgradeSpeedMultiplier = multiplier;

        /// <summary>Sets the target speed scale without changing acceleration or input.</summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            _speedMultiplier = Mathf.Max(0f, multiplier);
        }

        public Vector2 LastMoveDirection { get; private set; } = Vector2.down;
        /// <summary>Immediately stops the body while cooking owns input.</summary>
        public void SetBlocked(bool blocked)
        {
            _blocked = blocked;
            if (blocked) { CancelDash(); Body.linearVelocity = Vector2.zero; }
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _filter = new ContactFilter2D { useTriggers = false };
            _body.gravityScale = 0f;
            _body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        /// <summary>Supplies movement intent, limited to unit length.</summary>
        public void SetMoveDirection(Vector2 direction)
        {
            _moveDirection = Vector2.ClampMagnitude(direction, 1f);
            if (_blocked || _hitReactionControlsMovement) return;
            _dash.Remember(direction);
            if (direction.sqrMagnitude > 0f)
                LastMoveDirection = Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
                    ? new Vector2(Mathf.Sign(direction.x), 0f) : new Vector2(0f, Mathf.Sign(direction.y));
        }

        /// <summary>Yields the body to hit knockback independently of cooking input.</summary>
        internal void SetHitReactionControl(bool controlled)
        {
            if (controlled) CancelDash();
            _hitReactionControlsMovement = controlled;
        }

        private void FixedUpdate()
        {
            if (_hitReactionControlsMovement) return;
            if (_blocked) { _body.linearVelocity = Vector2.zero; return; }
            if (_dash.Active) { StepDash(); return; }
            // Never feed the high dash speed into ordinary deceleration.
            if (_dashVelocity) CancelDash();
            Vector2 targetVelocity = _moveDirection * (_tuning.MaxSpeed * WalkMultiplier);
            float duration = _moveDirection.sqrMagnitude > 0f
                ? _tuning.AccelerationTime : _tuning.DecelerationTime;
            _body.linearVelocity = duration <= 0f
                ? targetVelocity
                : Vector2.MoveTowards(_body.linearVelocity, targetVelocity,
                    _tuning.MaxSpeed / duration * Time.fixedDeltaTime);
        }

        private void StepDash()
        {
            float dt = Time.fixedDeltaTime;
            var step = _dash.Step(dt, _tuning.DashDistance, _tuning.DashDuration);
            if (step == Vector2.zero) { CancelDash(); return; }
            float distance = step.magnitude;
            var direction = step.normalized;
            int count = _body.Cast(direction, _filter, _hits, distance + ContactGap);
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (Physics2D.GetIgnoreCollision(_collider, hit.collider) || Vector2.Dot(hit.normal, direction) >= 0f) continue;
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - ContactGap));
                _dash.Stop();
            }
            _dashVelocity = true;
            _dashStepTime = Time.fixedTimeAsDouble;
            _body.linearVelocity = direction * (distance / dt);
        }

        private void OnDisable()
        {
            CancelDash();
            _moveDirection = Vector2.zero;
            Body.linearVelocity = Vector2.zero;
        }
    }
}
