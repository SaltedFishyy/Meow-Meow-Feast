using System;

namespace MMF.Combat
{
    /// <summary>Tracks one customer's progress until cure or transformation.</summary>
    public sealed class CustomerCondition
    {
        private bool _resolved;
        private float _pauseRemaining;
        private float _snackScale = 1f;

        /// <summary>Whether dishes are temporarily preventing decay.</summary>
        public bool IsPaused => _pauseRemaining > 0f;

        /// <summary>Raised once when progress reaches 100.</summary>
        public event Action Cured;

        /// <summary>Remaining progress on a scale of zero to 100.</summary>
        public float Progress { get; private set; }

        /// <summary>Raised once when progress reaches zero.</summary>
        public event Action Turned;

        /// <summary>Starts at the configured spawn progress.</summary>
        public CustomerCondition(float startProgress)
        {
            Progress = Math.Clamp(startProgress, 0f, 100f);
        }

        /// <summary>Adds a diminishing pause and progress to any time still remaining.</summary>
        public void EatSnack(float seconds, float amount, float repeat)
        {
            if (_resolved) return;
            _pauseRemaining += seconds * _snackScale;
            float gain = amount * _snackScale;
            _snackScale *= repeat;
            AddProgress(gain);
        }

        /// <summary>Restores snack effectiveness without cancelling an active pause.</summary>
        public void EatMain(float amount, float seconds)
        {
            if (_resolved || Progress <= 0f) return;
            _snackScale = 1f;
            _pauseRemaining += seconds;
            AddProgress(amount);
        }

        private void AddProgress(float amount)
        {
            if (Progress <= 0f) return;
            Progress = Math.Min(100f, Progress + amount);
            if (Progress >= 100f) Cure();
        }

        private void Cure()
        {
            _resolved = true;
            _pauseRemaining = 0f;
            Cured?.Invoke();
        }

        /// <summary>Advances decay using the current rate and scaled elapsed time.</summary>
        public void Tick(float deltaTime, float turnPerSecond)
        {
            if (_resolved) return;
            if (Progress >= 100f)
            {
                Cure();
                return;
            }

            float paused = Math.Min(deltaTime, _pauseRemaining);
            _pauseRemaining -= paused;
            deltaTime -= paused;
            Progress = Math.Max(0f, Progress - turnPerSecond * deltaTime);
            if (Progress > 0f) return;
            _resolved = true;
            Turned?.Invoke();
        }
    }
}
