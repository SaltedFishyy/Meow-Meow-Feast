using System;
using MMF.Combat;
using MMF.Data;
using UnityEngine;

namespace MMF.Run
{
    /// <summary>Counts rescued customers until the mission is complete.</summary>
    public sealed class RescueGoal : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner _spawner = null;
        [SerializeField] private MissionTuning _tuning = null;

        /// <summary>Customers rescued this mission.</summary>
        public int Rescued { get; private set; }

        /// <summary>Rescue goal sampled at startup.</summary>
        public int Target { get; private set; }

        /// <summary>Raised when the rescue count changes.</summary>
        public event Action Changed;

        /// <summary>Raised once when the target is reached.</summary>
        public event Action Completed;

        private void Awake()
        {
            Target = _tuning.RescueGoal;
        }

        private void OnEnable()
        {
            _spawner.CustomerPurified += CountRescue;
        }

        private void OnDisable()
        {
            _spawner.CustomerPurified -= CountRescue;
        }

        private void CountRescue()
        {
            if (Rescued >= Target) return;
            int count = ++Rescued;
            Changed?.Invoke();
            if (count == Target) Completed?.Invoke();
        }
    }
}
