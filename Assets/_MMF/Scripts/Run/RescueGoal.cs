using System;
using MMF.Combat;
using MMF.Data;
using UnityEngine;

namespace MMF.Run
{
    /// <summary>Counts rescues and transformations until the first mission result.</summary>
    public sealed class RescueGoal : MonoBehaviour
    {
        [SerializeField] private CustomerSpawner _spawner = null;
        [SerializeField] private MissionTuning _tuning = null;

        /// <summary>Customers rescued this mission.</summary>
        public int Rescued { get; private set; }

        /// <summary>Rescue goal sampled at startup.</summary>
        public int Target { get; private set; }

        /// <summary>Customers turned this mission.</summary>
        public int Turned { get; private set; }

        /// <summary>Failure threshold sampled at startup.</summary>
        public int TurnedLimit { get; private set; }

        /// <summary>Raised once when the transformation limit is reached.</summary>
        public event Action Failed;

        /// <summary>Raised when either count changes.</summary>
        public event Action Changed;

        /// <summary>Raised once when the target is reached.</summary>
        public event Action Completed;

        private void Awake()
        {
            Target = _tuning.RescueGoal;
            TurnedLimit = _tuning.TurnedLimit;
        }

        private void OnEnable()
        {
            _spawner.CustomerPurified += CountRescue;
            _spawner.CustomerTurned += CountTurned;
        }

        private void OnDisable()
        {
            _spawner.CustomerPurified -= CountRescue;
            _spawner.CustomerTurned -= CountTurned;
        }

        private bool Ended => Rescued >= Target || Turned >= TurnedLimit;

        private void CountTurned()
        {
            if (Ended) return;
            int count = ++Turned;
            Changed?.Invoke();
            if (count == TurnedLimit) Failed?.Invoke();
        }

        private void CountRescue()
        {
            if (Ended) return;
            int count = ++Rescued;
            Changed?.Invoke();
            if (count == Target) Completed?.Invoke();
        }
    }
}
