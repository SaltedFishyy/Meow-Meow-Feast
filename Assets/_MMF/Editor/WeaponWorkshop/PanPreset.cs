using System.Linq;
using AbilityStudio.Model;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Shared defaults for a new demo and the explicit one-time upgrade.</summary>
    internal static class PanPreset
    {
        internal static void Configure(SkillDefinition skill)
        {
            ConfigureBranch(skill, SkillKind.NormalAttack);
            ConfigureBranch(skill, SkillKind.SpecialAttack);
        }

        private static void ConfigureBranch(SkillDefinition skill, SkillKind slot)
        {
            bool heavy = slot == SkillKind.SpecialAttack;
            var cone = (ConeAttack)skill.AttacksFor(slot).Single();
            var release = skill.ReleaseForAttack(cone);
            var push = skill.Effects.OfType<KnockbackEffect>().Single(e =>
                skill.BindingSource(e.ModuleId, BindingRules.Targets) == cone.ModuleId);
            int y = heavy ? 1270 : 0;
            void Place(SkillModule module, int column, int row) =>
                skill.SetBoardPosition(module.ModuleId, new Vector2(1260 + column * 425, y + row * 390));
            void Drive(SkillModule module, string input = BindingRules.Charge)
            {
                if (heavy) skill.SetBinding(release.ModuleId, module.ModuleId, input, BindingRules.Charge);
            }
            void Visual(SwingModule module, int column, int row)
            {
                skill.AddResponse(module);
                skill.SetBinding(cone.ModuleId, module.ModuleId, BindingRules.Swing, BindingRules.Swing);
                Place(module, column, row);
            }
            void Hit(HitFeedbackEffect effect, int column, int row)
            {
                skill.AddEffect(effect);
                skill.SetBinding(cone.ModuleId, effect.ModuleId, BindingRules.Targets);
                if (BindingRules.ScalesWithCharge(effect)) Drive(effect);
                Place(effect, column, row);
            }

            skill.SetBoardPosition(release.ModuleId, new Vector2(390, y));
            skill.SetBoardPosition(cone.ModuleId, new Vector2(805, y));
            cone.Windup = .06f;
            cone.ActiveTime = heavy ? 0 : .06f;
            cone.Recovery = heavy ? 0 : .08f;
            cone.InputBuffer = heavy ? 0 : .1f;
            cone.AimMode = 1;
            cone.MovePercent = 100;
            cone.Range = heavy ? 4 : 3;
            cone.AngleDegrees = heavy ? 150 : 100;
            if (heavy)
            {
                ((ChargeRelease)release).Duration = .8f;
                cone.MinRange = 3;
                cone.MinAngle = 100;
                Drive(cone);
                Drive(cone, BindingRules.AngleCharge);
            }
            push.DirectionMode = 0; push.Easing = 1;
            push.Distance = heavy ? 3 : .7f;
            push.MinDistance = heavy ? 1 : .7f;
            push.Duration = .3f;
            Drive(push);
            Place(push, 0, 0);

            Visual(new SwingMotion { Alternate = heavy ? 0 : 1, Settle = heavy ? .2f : .14f }, 1, 0);
            Visual(new SwingTrail { Width = heavy ? .22f : .13f, Duration = heavy ? .17f : .12f }, 1, 1);
            Visual(new SwingAudio { Clip = PanAudio.Get(PanAudio.Cue.Swish), Pitch = heavy ? .84f : 1.14f }, 1, 2);
            if (heavy) Visual(new SwingCharge { Clip = PanAudio.Get(PanAudio.Cue.Ready) }, 1, 3);

            Hit(new LaunchFeedback
            {
                DistanceMode = 1, Distance = heavy ? 4 : 1.3f, Height = heavy ? 1 : .35f,
                Duration = heavy ? .45f : .25f, SpinDegrees = heavy ? 450 : 155,
                MinDistance = 1.5f, MinHeight = .35f, MinDuration = .25f, MinSpin = 155,
                BounceHeight = heavy ? .23f : .12f, BounceDuration = .14f
            }, 0, 1);
            Hit(new HitAudioFeedback
            {
                Clip = PanAudio.Get(PanAudio.Cue.Clang), FullClip = heavy ? PanAudio.Get(PanAudio.Cue.Slam) : null,
                Volume = heavy ? .84f : .62f, MinVolume = .6f, TriggerMode = 1
            }, 2, 0);
            Hit(new HitStopFeedback { Duration = heavy ? .075f : .035f, MinDuration = .03f }, 2, 1);
            Hit(new SquashFeedback { Amount = heavy ? .3f : .15f, MinAmount = .15f }, 2, 2);
            Hit(new ImpactFeedback { Duration = heavy ? .17f : .1f }, 3, 0);
            if (heavy) Hit(new CameraShakeFeedback { Strength = .05f, MinStrength = 0, Duration = .12f, Frequency = 11 }, 2, 3);
        }
    }
}
