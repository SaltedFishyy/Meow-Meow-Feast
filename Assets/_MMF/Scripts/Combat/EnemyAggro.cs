using MMF.Data;

namespace MMF.Combat
{
    /// <summary>Resolves player hits together at the next AI step, independent of weapon update order.</summary>
    public sealed class EnemyAggro
    {
        private double _lockedUntil;
        private double _lastHit = double.NegativeInfinity;
        private int _challenger = -1;
        private float _nearest = float.PositiveInfinity;
        private double _challengeTime;
        public int Target { get; private set; } = -1;

        /// <summary>Acquire or release a player. A retained target keeps its original lock deadline.</summary>
        public void Select(int index, double now, float duration)
        {
            if (Target == index && index >= 0) return;
            Target = index;
            _lockedUntil = index < 0 ? 0 : now + duration;
            _lastHit = double.NegativeInfinity;
            _challenger = -1;
            _nearest = float.PositiveInfinity;
        }

        /// <summary>Only direct, in-range weapon hits may challenge the current target.</summary>
        public void Hit(int index, double now, float distance, bool attacking)
        {
            if (index == Target)
            {
                _lastHit = now;
                return;
            }
            if (attacking || now < _lockedUntil || distance >= _nearest) return;
            _challenger = index;
            _nearest = distance;
            _challengeTime = now;
        }

        /// <summary>Returns a candidate for validation by the scene's targeting policy.</summary>
        public int Resolve(EnemyDefinition.Strategy policy, float quietSeconds)
        {
            int result = policy == EnemyDefinition.Strategy.Basic && _challenger >= 0 &&
                _challengeTime - _lastHit >= quietSeconds ? _challenger : Target;
            _challenger = -1;
            _nearest = float.PositiveInfinity;
            return result;
        }
    }
}
