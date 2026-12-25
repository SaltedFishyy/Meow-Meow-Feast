using System;
using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Stops combat permanently while the customer's condition keeps ticking.</summary>
    public sealed class CustomerStun : MonoBehaviour
    {
        [SerializeField] private CustomerTuning _tuning = null;
        private static readonly List<Customer> _active = new();
        private Customer _customer;

        /// <summary>Enabled customers who have fallen.</summary>
        public static IReadOnlyList<Customer> Active => _active;

        private readonly Counter _counter = new();
        private Monster _monster;
        private MonsterAttack _attack;
        private MonsterTargeting _targeting;
        private Collider2D _collider;
        private Rigidbody2D _body;

        /// <summary>Whether the customer will retaliate when in range.</summary>
        public bool Provoked => _counter.Provoked;

        /// <summary>Whether the customer has fallen.</summary>
        public bool Stunned => _counter.Stunned;

        /// <summary>Raised once after combat and collisions stop.</summary>
        public event Action StunnedChanged;

        private void Awake()
        {
            _customer = GetComponent<Customer>();
            _monster = GetComponent<Monster>();
            _attack = GetComponent<MonsterAttack>();
            _targeting = GetComponent<MonsterTargeting>();
            _collider = GetComponent<Collider2D>();
            _body = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            if (Stunned) _active.Add(_customer);
        }

        private void OnDisable() => _active.Remove(_customer);

        internal void RegisterHit(MonsterSkillTarget target)
        {
            if (!_counter.Hit(Time.time, _tuning.HitsToStun, _tuning.HitSpacing)) return;

            _attack.enabled = false;
            _targeting.enabled = false;
            _monster.ClearHitPush();
            _monster.enabled = false;
            // OnDisable invalidates the grip's life token and cancels tracked movement.
            target.enabled = false;
            _collider.enabled = false;
            _body.simulated = false;
            if (isActiveAndEnabled) _active.Add(_customer);
            StunnedChanged?.Invoke();
        }

        /// <summary>Counts direct hits independently of Unity's clock and scene.</summary>
        public sealed class Counter
        {
            private float _lastHit = float.NegativeInfinity;
            public int Hits { get; private set; }
            public bool Provoked => Hits > 0 && !Stunned;
            public bool Stunned { get; private set; }

            /// <summary>Returns true only on the transition to stunned.</summary>
            public bool Hit(float now, int threshold, float spacing)
            {
                if (Stunned || now < _lastHit + spacing) return false;
                _lastHit = now;
                Hits++;
                Stunned = Hits >= threshold;
                return Stunned;
            }
        }
    }
}
