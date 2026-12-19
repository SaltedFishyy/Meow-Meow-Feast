using System.Linq;
namespace AbilityStudio.Model
{
    /// <summary>Small typed vocabulary for position, hit-target and completed-pull bindings; no arbitrary execution graph.</summary>
    public static class BindingRules
    {
        public const string Trigger = "trigger", Normal = "normal", Special = "special", Cast = "cast", Endpoint = "endpoint";
        public const string Release = "release";
        public const string Charge = "charge";
        public const string Combo = "combo", Spend = "spend";
        public const string WidthCharge = "widthCharge", Grip = "grip", Mark = "mark";
        public const string AngleCharge = "angleCharge", Swing = "swing";
        /// <summary>Effects with a separate charge input for their own parameters.</summary>
        public static bool ScalesWithCharge(SkillModule module) => module is KnockbackEffect || module is LaunchFeedback ||
            module is HitStopFeedback || module is CameraShakeFeedback || module is SquashFeedback || module is HitAudioFeedback;
        public const string Pierced = "pierced", Terminal = "terminal", FullFirst = "fullFirst";
        public const string BodyTargets = "body";
        public const string TipTargets = "tip";
        /// <summary>Area center or attack origin.</summary>
        public const string Position = "position";
        public const string Origin = "origin";
        /// <summary>Targets from an attack or a completed Pull.</summary>
        public const string Targets = "targets";
        /// <summary>Pull destination position.</summary>
        public const string Destination = "destination";
        /// <summary>Projectile whose flight is modified by a hit response.</summary>
        public const string Projectile = "projectile";
        /// <summary>Whether an effect has a target chain rooted in an attack.</summary>
        public static bool HasAttackTargets(SkillDefinition skill, EffectModule effect)
        {
            if (skill == null || effect == null) return false;
            var visited = new System.Collections.Generic.HashSet<string>();
            string current = effect.ModuleId;
            while (visited.Add(current))
            {
                var source = skill.FindModule(skill.BindingSource(current, Targets));
                if (source is AttackModule) return true;
                if (!(source is PullEffect)) return false;
                current = source.ModuleId;
            }
            return false;
        }
        /// <summary>Whether a typed connection is legal and does not introduce a completion cycle.</summary>
        public static bool CanConnect(SkillDefinition skill, string sourceId, string targetId, string input, string sourcePort = "")
        {
            if (skill == null || (sourceId == targetId && !(skill.IntegratedAttacks && input == Position && sourcePort == Endpoint))) return false;
            if (!skill.HasCore && (sourceId == SkillDefinition.CoreLayoutId || targetId == SkillDefinition.CoreLayoutId)) return false;
            var source = skill.FindModule(sourceId); var target = skill.FindModule(targetId);
            sourcePort = sourcePort ?? "";
            if (skill.AreaGraph && input == Position && !(target is CircleAttack) && sourceId != SkillDefinition.CoreLayoutId && !(source is PositionModule)) return false;
            if (input == Trigger) return skill.WeaponMode && sourceId == SkillDefinition.CoreLayoutId && (skill.IntegratedAttacks ? target is AttackModule : target is ReleaseModule) && (sourcePort == Normal || sourcePort == Special) && !skill.Bindings.Any(b => b.Input == Trigger && b.SourcePort == sourcePort && b.TargetId != targetId);
            if (input == Cast) return skill.WeaponMode && !skill.IntegratedAttacks && source is ReleaseModule && target is AttackModule && sourcePort == "";
            if ((source is ReleaseModule || (skill.IntegratedAttacks && source is AttackModule)) && sourcePort == Endpoint) return skill.WeaponMode && ((input == Position && target is AttackModule) || (input == Destination && target is PullEffect));
            if (input == Release) return !skill.WeaponMode && source is ReleaseModule && targetId == SkillDefinition.CoreLayoutId && sourcePort == "";
            if (input == WidthCharge) return !skill.IntegratedAttacks && source is ChargeRelease && target is LineThrustAttack && sourcePort == Charge;
            if (input == Grip) return source is LineThrustAttack && target is GripMotion && sourcePort == Grip;
            if (input == Mark) return source is GripMark && target is CrushEffect && sourcePort == Mark;
            if (input == Targets && target is GripMark) return source is PullEffect && sourcePort == "";
            if (input == Targets && target is CrushEffect) return source is LineThrustAttack && sourcePort == TipTargets;
            if (input == Targets && target is PinchFeedback) return source is LineThrustAttack && sourcePort == "";
            if (input == Spend) return sourcePort == Spend && source is ComboFinisher && target is ConeAttack;
            if (input == Combo && sourcePort == Combo)
                return source is ComboCounter && target is ComboFinisher ||
                    (source is ComboCounter || source is ComboFinisher) && ScalesWithCharge(target) && !(target is LaunchFeedback);
            if (input == Targets && (target is CutFeedback || target is SliceFeedback))
                return source is ConeAttack && sourcePort == "";
            if (input == Swing) return source is ConeAttack && target is SwingModule && sourcePort == Swing;
            if (input == AngleCharge) return !skill.IntegratedAttacks && source is ChargeRelease && target is ConeAttack && sourcePort == Charge;
            if (input == Charge) return !skill.IntegratedAttacks && source is ChargeRelease && (target is LineThrustAttack || target is CircleAttack || target is ConeAttack || target is ProjectileAttack || target is PierceResponse || target is StunEffect || ScalesWithCharge(target)) && sourcePort == Charge;
            if (source is ProjectileAttack && input == Targets && (sourcePort == Pierced || sourcePort == Terminal || sourcePort == FullFirst))
                return target is HitFeedbackEffect;
            if (sourcePort != "" && !(source is LineThrustAttack && input == Targets && (sourcePort == BodyTargets || sourcePort == TipTargets))) return false;
            if (input == Projectile) return source is ProjectileAttack && target is HitResponseModule && !(target is SwingModule) && !(target is ComboFinisher) && !(target is GripMotion);
            bool isPosition = source is PositionModule || sourceId == SkillDefinition.CoreLayoutId;
            if (input == Origin) return isPosition && target is AttackModule;
            if (input == Position) return isPosition && target is AttackModule;
            if (input == Destination) return isPosition && target is PullEffect;
            if (input == Targets)
            {
                if (!(target is EffectModule)) return false;
                if (source is AttackModule) return true;
                if (!(source is PullEffect)) return false;
                var visited = new System.Collections.Generic.HashSet<string>();
                var current = sourceId;
                while (current != null)
                {
                    if (current == targetId || !visited.Add(current)) return false;
                    current = skill.BindingSource(current, Targets);
                }
                return true;
            }
            return false;
        }
    }
}
