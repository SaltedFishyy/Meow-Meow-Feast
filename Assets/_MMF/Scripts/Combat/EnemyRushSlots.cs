using System.Collections.Generic;

namespace MMF.Combat
{
    /// <summary>Rebuild reservations once per step before moving anyone. Ties use spawn order.</summary>
    public sealed class EnemyRushSlots
    {
        private readonly List<(int player, float gap, bool held)> _entries = new();

        public int Register()
        {
            _entries.Add((-1, 0, false));
            return _entries.Count - 1;
        }

        public void Set(int index, int player, float gap, bool held) => _entries[index] = (player, gap, held);

        /// <summary>Existing windups and active rushes keep their slots even if a closer enemy arrives.</summary>
        public bool Granted(int index, int player, int limit)
        {
            var own = _entries[index];
            if (player < 0 || own.player != player) return false;
            if (own.held) return true;
            for (int i = 0; i < _entries.Count; i++)
            {
                var other = _entries[i];
                if (other.player != player || i == index) continue;
                if (other.held || other.gap < own.gap || other.gap == own.gap && i < index) limit--;
            }
            return limit > 0;
        }
    }
}
