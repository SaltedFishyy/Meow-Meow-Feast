using System;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Tracks completed purifications for this station.</summary>
    public sealed class PurifyGoal : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner _spawner = null;
        private bool _completed;

        /// <summary>Customers purified this station.</summary>
        public int Current { get; private set; }

        /// <summary>Target for the current station.</summary>
        public int Target { get; private set; } = 1;

        /// <summary>Raised when the count or target changes.</summary>
        public event Action Changed;

        /// <summary>Raised once when the target is reached.</summary>
        public event Action Completed;

        private void OnEnable()
        {
            _spawner.CustomerPurified += CountPurification;
        }

        private void OnDisable()
        {
            _spawner.CustomerPurified -= CountPurification;
        }

        /// <summary>Resets progress and publishes the new station target.</summary>
        public void StartStation(int target)
        {
            Current = 0;
            Target = target;
            _completed = false;
            Changed?.Invoke();
        }

        private void CountPurification()
        {
            if (_completed) return;
            Current++;
            _completed = Current >= Target;
            Changed?.Invoke();
            if (_completed) Completed?.Invoke();
        }
    }
}
