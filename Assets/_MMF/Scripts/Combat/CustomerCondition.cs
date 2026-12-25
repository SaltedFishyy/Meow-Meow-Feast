using System;

namespace MMF.Combat
{
    /// <summary>Tracks one customer's progress until feeding or transformation.</summary>
    public sealed class CustomerCondition
    {
        private bool _stopped;

        /// <summary>Remaining progress on a scale of zero to 100.</summary>
        public float Progress { get; private set; }

        /// <summary>Raised once when progress reaches zero.</summary>
        public event Action Turned;

        /// <summary>Starts at the configured spawn progress.</summary>
        public CustomerCondition(float startProgress)
        {
            Progress = Math.Clamp(startProgress, 0f, 100f);
        }

        /// <summary>Stops decay as soon as feeding succeeds.</summary>
        public void Stop() => _stopped = true;

        /// <summary>Advances decay using the current rate and scaled elapsed time.</summary>
        public void Tick(float deltaTime, float turnPerSecond)
        {
            if (_stopped) return;
            Progress = Math.Max(0f, Progress - turnPerSecond * deltaTime);
            if (Progress > 0f) return;
            _stopped = true;
            Turned?.Invoke();
        }
    }
}
