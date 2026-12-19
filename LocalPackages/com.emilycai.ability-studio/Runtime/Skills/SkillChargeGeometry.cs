using AbilityStudio.Model;
using UnityEngine;
namespace AbilityStudio.Runtime
{
    /// <summary>Shared charge-scaled geometry for targeting and live previews.</summary>
    public static class SkillChargeGeometry
    {
        /// <summary>Unconnected rectangles keep their original fixed length.</summary>
        public static float Length(SkillDefinition skill, LineThrustAttack rectangle, float chargeRatio)
        {
            if (skill.IntegratedAttacks) return rectangle.IsCharged ? Mathf.Lerp(rectangle.MinLength,rectangle.Length,Mathf.Clamp01(chargeRatio)) : rectangle.Length;
            var source = skill.BindingSource(rectangle.ModuleId, BindingRules.Charge);
            if (source == null) return rectangle.Length;
            float ratio = (skill.WeaponMode ? skill.ReleaseForAttack(rectangle)?.ModuleId : skill.ActiveRelease?.ModuleId) == source ? Mathf.Clamp01(chargeRatio) : 0;
            return Mathf.Lerp(rectangle.MinLength, rectangle.Length, ratio);
        }
        /// <summary>Width has its own charge input, independent of length.</summary>
        public static float Width(SkillDefinition skill, LineThrustAttack line, float ratio) =>
            skill.BindingSource(line.ModuleId, BindingRules.WidthCharge) == null ? line.Width :
                Mathf.Lerp(line.MinWidth, line.Width, ratio);

        /// <summary>Unconnected circles retain their fixed radius.</summary>
        public static float Radius(SkillDefinition skill, CircleAttack circle, float chargeRatio) => Scale(skill, circle, circle.MinRadius, circle.Radius, chargeRatio);
        /// <summary>Unconnected cones retain their fixed reach and angle.</summary>
        public static float Range(SkillDefinition skill, ConeAttack cone, float chargeRatio) => Scale(skill, cone, cone.MinRange, cone.Range, chargeRatio);
        /// <summary>Angle and reach can be connected independently.</summary>
        public static float Angle(SkillDefinition skill, ConeAttack cone, float ratio) =>
            skill.BindingSource(cone.ModuleId, BindingRules.AngleCharge) == null ? cone.AngleDegrees :
                Mathf.Lerp(cone.MinAngle, cone.AngleDegrees, ratio);

        // Called on the detached effect only. An unwired module keeps its fixed value.
        internal static void ScaleEffect(EffectModule effect, float ratio)
        {
            switch (effect)
            {
                case StunEffect stun: stun.Duration = Mathf.Lerp(stun.MinDuration, stun.Duration, ratio); break;
                case KnockbackEffect push: push.Distance = Mathf.Lerp(push.MinDistance, push.Distance, ratio); break;
                case LaunchFeedback flight:
                    flight.Distance = Mathf.Lerp(flight.MinDistance, flight.Distance, ratio);
                    flight.Height = Mathf.Lerp(flight.MinHeight, flight.Height, ratio);
                    flight.SpinDegrees = Mathf.Lerp(flight.MinSpin, flight.SpinDegrees, ratio);
                    flight.Duration = Mathf.Lerp(flight.MinDuration, flight.Duration, ratio);
                    break;
                case HitStopFeedback stop: stop.Duration = Mathf.Lerp(stop.MinDuration, stop.Duration, ratio); break;
                case CameraShakeFeedback shake: shake.Strength = Mathf.Lerp(shake.MinStrength, shake.Strength, ratio); break;
                case SquashFeedback squash: squash.Amount = Mathf.Lerp(squash.MinAmount, squash.Amount, ratio); break;
                case HitAudioFeedback audio:
                    audio.Volume = Mathf.Lerp(audio.MinVolume, audio.Volume, ratio);
                    if (ratio >= 1 && audio.FullClip != null) audio.Clip = audio.FullClip;
                    break;
            }
        }

        /// <summary>Resolved speed, reach and radius for the same cast or guide.</summary>
        public static (float speed, float range, float radius) Ballistics(SkillDefinition skill, ProjectileAttack shot, float charge)
        {
            if (skill.IntegratedAttacks || skill.BindingSource(shot.ModuleId, BindingRules.Charge) == null)
                return (shot.Speed, shot.Range, shot.Size);
            return (Scale(skill, shot, shot.MinSpeed, shot.Speed, charge),
                Scale(skill, shot, shot.MinRange, shot.Range, charge), Scale(skill, shot, shot.MinSize, shot.Size, charge));
        }

        /// <summary>Count additional hits only, unlocking the last one at full charge.</summary>
        public static int Pierces(SkillDefinition skill, PierceResponse pierce, float charge)
        {
            if (skill.BindingSource(pierce.ModuleId, BindingRules.Charge) == null) return pierce.Count;
            return pierce.MinCount + Mathf.FloorToInt((pierce.Count - pierce.MinCount) * Mathf.Clamp01(charge));
        }

        private static float Scale(SkillDefinition skill, AttackModule attack, float min, float max, float chargeRatio)
        {
            if (skill.IntegratedAttacks) return attack.IsCharged ? Mathf.Lerp(min,max,Mathf.Clamp01(chargeRatio)) : max;
            var source = skill.BindingSource(attack.ModuleId, BindingRules.Charge);
            if (source == null) return max;
            return Mathf.Lerp(min, max, (skill.WeaponMode ? skill.ReleaseForAttack(attack)?.ModuleId : skill.ActiveRelease?.ModuleId) == source ? Mathf.Clamp01(chargeRatio) : 0);
        }
        /// <summary>Front-zone origin using actual length rather than maximum configured length.</summary>
        public static Vector3 TipOrigin(Vector3 origin, Vector3 direction, float length, float tipLength) =>
            origin + direction * Mathf.Max(0, length - tipLength);
        /// <summary>Targets overlapping the front zone belong exclusively to the front subset.</summary>
        public static bool IsTip(Vector3 origin, Vector3 direction, float length, float width, float tipLength, ISkillTarget target) =>
            RectangleGeometry.Intersects(TipOrigin(origin, direction, length, tipLength), direction, Mathf.Min(length, tipLength), width, target.Position, target.Radius);
    }
}
