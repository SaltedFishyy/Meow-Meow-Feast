using System.Collections.Generic;
using AbilityStudio.Model;
using UnityEngine;
namespace AbilityStudio.Runtime
{
    /// <summary>A cast-time snapshot ticked by the shared executor; has no rendering dependency.</summary>
    public sealed class SkillProjectile
    {
        internal ISkillCaster Caster;
        /// <summary>Current normalized flight direction.</summary>
        public Vector3 Direction { get; internal set; }
        public ProjectileStyle Style { get; internal set; }
        public float Charge { get; internal set; }
        internal IEnumerable<ISkillTarget> LaunchTargets;
        internal CastEffects Pierced, Terminal, FullFirst;
        internal Vector3 Aim;
        public float Speed { get; internal set; }
        internal float Remaining;
        internal float Damage;
        internal CastEffects Effects;
        internal int Pierces, Chains;
        internal float ChainDistance, ReturnMultiplier;
        public float OriginalRange { get; internal set; }
        internal readonly HashSet<ISkillTarget> HitTargets = new HashSet<ISkillTarget>();
        /// <summary>Whether this shot is on its return leg.</summary>
        public bool Returning { get; internal set; }
        /// <summary>Current world position.</summary>
        public Vector3 Position { get; internal set; }
        /// <summary>Collision radius.</summary>
        public float Radius { get; internal set; }
        /// <summary>Whether the shot has expired or hit.</summary>
        public bool Finished { get; internal set; }
        /// <summary>Stopped by solid cover, without an impact on another target or a return leg.</summary>
        public bool HitWall { get; internal set; }
    }
}

