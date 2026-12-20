using System;
using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Tracks the truck's health for the current run.</summary>
    public sealed class TruckHealth : MonoBehaviour
    {
        [SerializeField] private TruckTuning _tuning = null;
        [SerializeField, HideInInspector] private bool _sandboxRefill;

        /// <summary>Remaining truck health.</summary>
        public int Current { get; private set; }

        /// <summary>Full health for this run.</summary>
        public int Max { get; private set; }

        /// <summary>Whether the truck still has health.</summary>
        public bool CanBeHit => Current > 0;

        /// <summary>Raised after damage changes health, with current and maximum health.</summary>
        public event Action<int, int> Changed;

        /// <summary>Raised on destruction. Sandbox refills never end the run.</summary>
        public event Action Destroyed;

        private int _bonusMaxHealth;

        /// <summary>Sets the permanent bonus before health initialization.</summary>
        public void SetBonusMaxHealth(int bonus) => _bonusMaxHealth = bonus;

        private void Awake()
        {
            Max = _tuning.MaxHealth + _bonusMaxHealth;
            Current = Max;
        }

        /// <summary>Applies positive damage down to a minimum of zero health.</summary>
        public void TakeHit(int damage)
        {
            if (!CanBeHit || damage <= 0) return;
            Current = Mathf.Max(0, Current - damage);
            bool destroyed = Current == 0;
            Changed?.Invoke(Current, Max);
            if (!destroyed) return;
            if (_sandboxRefill)
            {
                Current = Max;
                Changed?.Invoke(Current, Max);
                return;
            }
            Destroyed?.Invoke();
        }
    }
}
