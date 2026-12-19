using AbilityStudio.Model;
using UnityEngine;
namespace AbilityStudio.Runtime
{
    /// <summary>Presentation request emitted by the shared runtime; games choose camera/audio/VFX adapters.</summary>
    public readonly struct HitFeedbackRequest
    {
        /// <summary>Creates a request with cast-time parameters and hit-time context.</summary>
        public HitFeedbackRequest(HitFeedbackEffect effect, ISkillCaster caster, ISkillTarget target, Vector3 position,
            Vector3 direction = default, Vector3 knockback = default, float radius = 0, Vector3 origin = default, SkillProjectile projectile = null, SwingStyle swing = null, GripCast grip = null, bool boosted = false)
        {
            Effect = effect; Caster = caster; Target = target; Position = position;
            Direction = direction; Knockback = knockback; Radius = radius; Origin = origin; Projectile = projectile; Swing = swing; Grip = grip; Boosted = boosted;
        }
        /// <summary>Resolved sector on a melee contact.</summary>
        public SwingStyle Swing { get; }
        public GripCast Grip { get; }
        public bool Boosted { get; }
        /// <summary>Flight that caused this impact, when applicable.</summary>
        public SkillProjectile Projectile { get; }
        /// <summary>Locked ground direction, independent of later pointer motion.</summary>
        public Vector3 Direction { get; }
        /// <summary>Intended displacement before collision, including on a lethal hit.</summary>
        public Vector3 Knockback { get; }
        /// <summary>Actual area center at sampling time.</summary>
        public Vector3 Origin { get; }
        /// <summary>Resolved circle radius, zero for directional attacks.</summary>
        public float Radius { get; }
        /// <summary>Detached parameter snapshot; never the editable skill module.</summary>
        public HitFeedbackEffect Effect { get; }
        /// <summary>Source for player/camera filtering.</summary>
        public ISkillCaster Caster { get; }
        /// <summary>Target, including a target killed by this hit.</summary>
        public ISkillTarget Target { get; }
        /// <summary>Impact position in runtime world coordinates.</summary>
        public Vector3 Position { get; }
    }
}
