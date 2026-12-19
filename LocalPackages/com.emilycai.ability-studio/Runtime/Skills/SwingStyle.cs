using AbilityStudio.Model;
using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Per-action pose and contact data shared by gameplay and preview renderers.</summary>
    public sealed class SwingStyle
    {
        public SwingMotion Motion { get; private set; }
        public SwingTrail Trail { get; private set; }
        public SwingAudio Audio { get; private set; }
        public SwingCharge ChargePose { get; private set; }
        public ISkillCaster Caster { get; }
        public Vector3 Aim { get; }
        public bool TrackAim { get; }
        public float Windup { get; }
        public float Range { get; internal set; }
        public float Angle { get; internal set; }
        public float FullAngle { get; }
        public float FullRange { get; }
        public float Charge { get; }
        public Vector3 Direction { get; internal set; }
        public double? ContactTime { get; internal set; }
        internal ComboCounter Counter { get; private set; }
        internal ComboMeter Meter;
        internal ComboFinisher Finisher;
        internal bool Credited;
        public float ComboRatio { get; internal set; }
        public bool Finishing => Finisher != null;
        /// <summary>Live glow expires independently of a finishing swing's locked strength.</summary>
        public float Glow(double now) => Counter == null ? ComboRatio : Meter?.Ratio(now) ?? 0;
        public bool Building => Counter != null;
        public bool HasPose => Motion != null || Trail != null;

        internal SwingStyle(SkillDefinition skill, ConeAttack cone, ISkillCaster caster, Vector3 aim, float charge)
        {
            Caster = caster; Aim = aim; Charge = charge; Windup = cone.Windup;
            TrackAim = cone.AimMode == 1;
            Direction = SkillPositions.AreaDirection(skill, cone, caster, aim);
            Range = SkillChargeGeometry.Range(skill, cone, charge);
            Angle = SkillChargeGeometry.Angle(skill, cone, charge);
            FullAngle = cone.AngleDegrees; FullRange = cone.Range;
            foreach (var response in skill.Responses)
            {
                if (!(response is SwingModule visual) || skill.BindingSource(visual.ModuleId, BindingRules.Swing) != cone.ModuleId) continue;
                switch (visual.Snapshot())
                {
                    case ComboCounter _: Counter = (ComboCounter)visual; break;
                    case SwingMotion motion: Motion = motion; break;
                    case SwingTrail trail: Trail = trail; break;
                    case SwingAudio sound: Audio = sound; break;
                    case SwingCharge pose: ChargePose = pose; break;
                }
            }
        }
    }
}
