using System.Collections.Generic;
using AbilityStudio.Model;
using UnityEngine;
namespace AbilityStudio.Runtime
{
    // Immutable routing/parameter snapshot owned by a cast, never by the board.
    internal sealed class CastEffects
    {
        internal SkillProjectile Projectile;
        internal SwingStyle Swing;
        internal GripCast Grip;
        internal float BaseDamage;
        internal SkillDefinition Skill;
        internal Vector3 Direction, Origin;
        internal KnockbackEffect Knockback;
        internal float Radius;
        internal readonly HashSet<EffectModule> ComboScaled = new();
        internal readonly HashSet<HitFeedbackEffect> FiredFeedback = new HashSet<HitFeedbackEffect>();
        internal readonly List<EffectModule> Modules = new List<EffectModule>();
        internal readonly Dictionary<EffectModule, Vector3> Destinations = new Dictionary<EffectModule, Vector3>();
        internal readonly Dictionary<EffectModule, CastEffects> Completions = new Dictionary<EffectModule, CastEffects>();
    }
}
