using AbilityStudio.Model;
using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Per-caster, per-weapon combo. Detached meters cannot credit a later equip.</summary>
    internal sealed class ComboMeter
    {
        internal readonly SkillDefinition Skill;
        internal readonly ComboCounter Counter;
        private double _expires;
        private int _hits;
        internal bool Detached;

        internal ComboMeter(SkillDefinition skill, ComboCounter counter)
        { Skill = skill; Counter = counter; }

        internal int Hits(double now) => Detached || now >= _expires ? 0 : Mathf.Min(_hits, Counter.Limit);
        internal float Ratio(double now) => Hits(now) / (float)Mathf.Max(1, Counter.Limit);

        internal bool Credit(double now)
        {
            if (Detached) return false;
            int previous = Hits(now);
            _hits = Mathf.Min(Counter.Limit, previous + 1);
            _expires = now + Counter.Timeout;
            return previous < Counter.Limit && _hits == Counter.Limit;
        }

        internal void Spend() { _hits = 0; }
    }
}
