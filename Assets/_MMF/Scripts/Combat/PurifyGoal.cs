using System;
using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Tracks completed purifications for this run.</summary>
    public sealed class PurifyGoal : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner _spawner = null;
        [SerializeField] private CustomerTuning _tuning = null;
        private int _lastTarget;
        private bool _completed;

        /// <summary>Customers purified this run.</summary>
        public int Current { get; private set; }

        /// <summary>Live target from customer tuning.</summary>
        public int Target => _tuning.PurifyGoal;

        /// <summary>Raised when the count or target changes.</summary>
        public event Action Changed;

        /// <summary>Raised once when the target is reached.</summary>
        public event Action Completed;

        private void OnEnable()
        {
            _lastTarget = Target;
            _spawner.CustomerPurified += CountPurification;
        }

        private void OnDisable()
        {
            _spawner.CustomerPurified -= CountPurification;
        }

        private void Update()
        {
            if (!_completed && Target != _lastTarget)
                Refresh();
        }

        private void CountPurification()
        {
            if (_completed) return;
            Current++;
            Refresh();
        }

        private void Refresh()
        {
            _lastTarget = Target;
            _completed = Current >= _lastTarget;
            Changed?.Invoke();
            if (_completed) Completed?.Invoke();
        }
    }
}
