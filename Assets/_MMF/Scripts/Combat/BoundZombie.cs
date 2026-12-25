using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Tracks the one-time struggle of a zombie that turned in a seat.</summary>
    public sealed class BoundZombie : MonoBehaviour
    {
        [SerializeField] private DiningTuning _tuning = null;
        private double _started;
        private bool _bound;

        /// <summary>Starts the struggle at the supplied game time.</summary>
        public void Bind(double now)
        {
            _started = now;
            _bound = _tuning.BreakFreeSeconds > 0f;
        }

        /// <summary>Applies live tuning until the rope breaks permanently.</summary>
        public bool IsBoundAt(double now)
        {
            if (_bound && now - _started >= _tuning.BreakFreeSeconds) _bound = false;
            return _bound;
        }
    }
}
