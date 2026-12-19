using AbilityStudio.Model;
using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Visual parameters captured for one windup or flight.</summary>
    public sealed class ProjectileStyle
    {
        public ProjectileLook Look { get; private set; }
        public ProjectileTrail Trail { get; private set; }
        public ProjectileLaunchSound Launch { get; private set; }
        public ProjectileSkewer Skewer { get; private set; }
        public ProjectileChargePose Pose { get; private set; }
        public ProjectileReady Ready { get; private set; }
        public ISkillCaster Caster { get; }
        public Vector3 Aim { get; }
        public float MinRadius { get; }
        public float Radius { get; }
        public float Windup { get; }
        public bool FollowAim { get; }
        public bool CustomView => Look != null || Trail != null || Skewer != null;

        internal ProjectileStyle(SkillDefinition skill, ProjectileAttack attack, ISkillCaster caster, Vector3 aim)
        {
            Caster = caster;
            Aim = aim;
            FollowAim = attack.AimMode == 1;
            Windup = attack.Windup;
            MinRadius = SkillChargeGeometry.Ballistics(skill, attack, 0).radius;
            Radius = attack.Size;
            foreach (var module in skill.Responses)
            {
                if (!(module is ProjectileVisualModule visual) || skill.BindingSource(module.ModuleId, BindingRules.Projectile) != attack.ModuleId) continue;
                switch (visual.Snapshot())
                {
                    case ProjectileLook look: Look = look; break;
                    case ProjectileTrail trail: Trail = trail; break;
                    case ProjectileLaunchSound launch: Launch = launch; break;
                    case ProjectileSkewer skewer: Skewer = skewer; break;
                    case ProjectileChargePose pose: Pose = pose; break;
                    case ProjectileReady ready: Ready = ready; break;
                }
            }
        }
    }
}
