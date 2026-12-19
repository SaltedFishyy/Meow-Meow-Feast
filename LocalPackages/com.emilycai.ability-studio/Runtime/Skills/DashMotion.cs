using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Shared ground movement for a single dash. Hosts resolve solid obstacles.</summary>
    public sealed class DashMotion
    {
        private const float StepTolerance = .000001f;
        private Vector2 _lastDirection = Vector2.down;
        private Vector2 _direction;
        private double _started = double.NegativeInfinity;
        private float _elapsed, _travelled;

        /// <summary>True until the last travel step or contact with a solid.</summary>
        public bool Active { get; private set; }

        /// <summary>Keep diagonal intent independently of any four-way interaction facing.</summary>
        public void Remember(Vector2 input)
        {
            if (input.sqrMagnitude > .000001f) _lastDirection = input.normalized;
        }

        /// <summary>Locks the current direction, falling back to the last nonzero movement.</summary>
        public bool TryStart(Vector2 input, double now, float distance, float duration, float cooldown)
        {
            if (Active || distance <= 0f || duration <= 0f || now - _started < cooldown) return false;
            Remember(input);
            _direction = _lastDirection;
            _started = now;
            _elapsed = _travelled = 0f;
            Active = true;
            return true;
        }

        /// <summary>Return only the remaining distance on the final, possibly fractional, step.</summary>
        public Vector2 Step(float delta, float distance, float duration)
        {
            if (!Active || delta <= 0f) return Vector2.zero;
            float timeLeft = duration - _elapsed;
            float remaining = distance - _travelled;
            if (timeLeft <= 0f || remaining <= 0f) { Stop(); return Vector2.zero; }
            bool final = timeLeft - delta <= StepTolerance;
            float step = final ? remaining : remaining * (delta / timeLeft);
            _elapsed += delta;
            _travelled += step;
            if (final || _travelled >= distance) Stop();
            return _direction * step;
        }

        /// <summary>Stop without refunding the cooldown.</summary>
        public void Stop() => Active = false;

        /// <summary>Clear movement history and cooldown for a fresh practice session.</summary>
        public void Reset()
        {
            Stop();
            _started = double.NegativeInfinity;
            _lastDirection = Vector2.down;
        }
    }
}
