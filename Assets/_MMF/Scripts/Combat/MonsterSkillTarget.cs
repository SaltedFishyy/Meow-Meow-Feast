using System;
using System.Collections.Generic;
using AbilityStudio.Runtime;
using UnityEngine;
namespace MMF.Combat
{
    /// <summary>Adapts workshop effects to the monster's existing health and collision-limited movement.</summary>
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class MonsterSkillTarget : MonoBehaviour, ISkillTarget, IDamageable, IGripTarget, IStatusReceiver, IBleedReceiver, ISlowReceiver, IBurstDisplaceable, IHitFlash
    {
        internal static readonly HashSet<MonsterSkillTarget> Active = new();
        private Monster _monster;
        private EnemyBrain _brain;
        private AnimalRoaming _animal;
        private CustomerStun _customer;
        private Collider2D _collider;
        private float _pendingDamage, _slowPercent, _bleedRate, _bleedProgress, _bleedPending;
        private ISkillCaster _bleedSource;
        private Vector3 _moveStart, _moveEnd;
        private float _moveElapsed, _moveDuration;
        private bool _burst;
        internal SpriteRenderer Body => _monster.Body;
        internal Color BaseColor => _monster.BaseColor;
        private Action _completed;
        public int Life { get; private set; }
        public GripCast HeldBy { get; private set; }
        public Vector3 GripPosition => _collider.attachedRigidbody != null ? (Vector3)_collider.attachedRigidbody.position : Position;
        public void BeginGrip(GripCast grip, Vector3 delta, float duration, Action completed)
        {
            if (_monster.Enemy != null && _monster.Enemy.Immovable) return;
            if (CustomerDown) return;
            DisplaceTracked(delta, duration, completed);
            HeldBy = grip;
            _moveStart = GripPosition;
            _monster.BeginGrip();
        }
        public void ReleaseGrip()
        {
            HeldBy = null; _moveDuration = 0; _completed = null;
        }
        public Vector3 Position => transform.position;
        public float Radius => Mathf.Max(_collider.bounds.extents.x, _collider.bounds.extents.y);
        public int Team => 1;
        // Projectile effects check IsAlive after damage. Leaving Active on stun is not a kill.
        public bool IsAlive => this != null && _monster != null && _monster.Health > 0 &&
            (isActiveAndEnabled || (CustomerDown && gameObject.activeInHierarchy));
        private bool CustomerDown => _customer != null && _customer.Stunned;
        public float CurrentHp => _monster.Health;
        public float MaxHp => _monster.MaxHealth;
        public float Armor => 0;
        public float StunRemaining { get; private set; }
        public bool IsStunned => StunRemaining > 0;
        public float SlowRemaining { get; private set; }
        public bool IsSlowed => SlowRemaining > 0;
        public float MovementSpeedMultiplier => IsSlowed ? 1 - _slowPercent / 100 : 1;
        public float BleedRemaining { get; private set; }
        public bool IsBleeding => BleedRemaining > 0;
        private void Awake()
        {
            _monster = GetComponent<Monster>();
            _collider = GetComponent<Collider2D>();
            _brain = GetComponent<EnemyBrain>();
            _animal = GetComponent<AnimalRoaming>();
            _customer = GetComponent<CustomerStun>();
        }
        private void OnEnable() { _pendingDamage = 0; Active.Add(this); }
        private void OnDisable()
        {
            if (RiderInterpolation.HasValue)
            {
                if (_collider != null && RiderBody != null) RiderBody.interpolation = RiderInterpolation.Value;
                RiderInterpolation = null;
            }
            Life++; HeldBy = null;
            Active.Remove(this); StunRemaining = SlowRemaining = BleedRemaining = 0;
            _bleedProgress = _bleedPending = _moveDuration = 0; _completed = null; _bleedSource = null;
        }
        public void ApplyDamage(float amount, ISkillCaster source)
            => ReceiveDamage(amount, source, true);

        private void ReceiveDamage(float amount, ISkillCaster source, bool direct)
        {
            if (source is WorkshopWeaponController weapon) amount *= weapon.DamageMultiplier;
            if (!IsAlive || !float.IsFinite(amount) || amount <= 0) return;
            if (_customer != null)
            {
                if (!direct || !_monster.isActiveAndEnabled) return;
                _monster.ReactToHit(source == null ? Vector2.zero : (Vector2)(Position - source.Position));
                _customer.RegisterHit(this);
                return;
            }
            if (direct && _brain != null) _brain.OnWeaponHit(source);
            if (direct && _animal != null) _animal.OnWeaponHit();
            _pendingDamage = Mathf.Min(CurrentHp, _pendingDamage + amount);
            int points = Mathf.FloorToInt(_pendingDamage); _pendingDamage -= points;
            _monster.TakeHit(points, source == null ? Vector2.zero : (Vector2)(Position - source.Position));
        }
        public void Flash(float seconds)
        {
            if (!CustomerDown) _monster.Flash(seconds);
        }
        public void ApplyStun(float duration)
        {
            if (CustomerDown || !float.IsFinite(duration) || duration <= 0) return;
            StunRemaining = duration;
            _brain?.Interrupt();
        }
        public void ApplySlow(float reductionPercent, float duration)
        {
            if (CustomerDown || !float.IsFinite(reductionPercent) || reductionPercent <= 0 || reductionPercent > 100 || !float.IsFinite(duration) || duration <= 0) return;
            _slowPercent = reductionPercent; SlowRemaining = duration;
        }
        public void ApplyBleed(float damagePerSecond, float duration, ISkillCaster source)
        {
            if (_customer != null || !IsAlive || !float.IsFinite(damagePerSecond) || damagePerSecond <= 0 || !float.IsFinite(duration) || duration <= 0) return;
            if (!IsBleeding) _bleedProgress = _bleedPending = 0;
            _bleedRate = damagePerSecond; BleedRemaining = duration; _bleedSource = source;
        }
        public void Displace(Vector3 delta, float duration) => DisplaceTracked(delta, duration, null);
        public void DisplaceTracked(Vector3 delta, float duration, Action completed)
        {
            if (_monster.Enemy != null && _monster.Enemy.Immovable) return;
            if (CustomerDown) return;
            _brain?.Interrupt();
            if (HeldBy != null) ReleaseGrip();
            _burst = false;
            _moveStart = Position; _moveEnd = Position + new Vector3(delta.x, delta.y, 0);
            _moveElapsed = 0; _moveDuration = Mathf.Max(.001f, duration); _completed = completed;
        }
        /// <inheritdoc/>
        public void DisplaceBurst(Vector3 delta, float duration)
        {
            // Replace the generic single-tick nudge so it cannot fight the authored path.
            if (CustomerDown) return;
            _monster.ClearHitPush();
            Displace(delta, duration);
            _burst = true;
        }
        internal RigidbodyInterpolation2D? RiderInterpolation;
        internal Rigidbody2D RiderBody => _collider.attachedRigidbody;

        internal void TranslateMotion(Vector2 delta)
        {
            if (_moveDuration <= 0f) return;
            _moveStart += (Vector3)delta;
            _moveEnd += (Vector3)delta;
        }

        private void FixedUpdate()
        {
            if (!IsAlive) return;
            if (_moveDuration <= 0 && _completed != null) { var completed = _completed; _completed = null; completed(); }
            float dt = Time.fixedDeltaTime;
            StunRemaining = Mathf.Max(0, StunRemaining - dt); SlowRemaining = Mathf.Max(0, SlowRemaining - dt);
            if (IsBleeding)
            {
                float active = Mathf.Min(dt, BleedRemaining); _bleedProgress += active; _bleedPending += active * _bleedRate;
                BleedRemaining = Mathf.Max(0, BleedRemaining - active);
                if (_bleedProgress >= 1 || !IsBleeding)
                { float damage = _bleedPending; _bleedProgress = _bleedPending = 0; ReceiveDamage(damage, _bleedSource, false); }
            }
            if (!IsAlive || _moveDuration <= 0) return;
            _moveElapsed = Mathf.Min(_moveDuration, _moveElapsed + dt);
            float t = _moveElapsed / _moveDuration;
            Vector3 desired = Vector3.Lerp(_moveStart, _moveEnd, _burst ? 1 - Mathf.Pow(1 - t, 3) : Mathf.SmoothStep(0, 1, t));
            _monster.Shove(desired - (HeldBy != null ? GripPosition : Position));
            if (_moveElapsed >= _moveDuration) _moveDuration = 0;
        }
    }
}
