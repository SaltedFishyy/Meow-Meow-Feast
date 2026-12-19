using System.Linq;
using AbilityStudio.Model;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Installs editable nodes on the existing normal and special branches.</summary>
    internal static class KnifePreset
    {
        internal static void Configure(SkillDefinition skill)
        {
            var counter = new ComboCounter { Ready = KnifeAudio.Get(KnifeAudio.Cue.Ready) };
            var finish = new ComboFinisher();
            skill.AddResponse(counter);
            skill.AddResponse(finish);
            skill.SetBinding(counter.ModuleId, finish.ModuleId, BindingRules.Combo, BindingRules.Combo);
            skill.SetBoardPosition(counter.ModuleId, new Vector2(1250, 1120));
            skill.SetBoardPosition(finish.ModuleId, new Vector2(400, 1440));
            Branch(skill, SkillKind.NormalAttack, counter);
            Branch(skill, SkillKind.SpecialAttack, finish);
        }

        private static void Branch(SkillDefinition skill, SkillKind slot, HitResponseModule source)
        {
            bool heavy = slot == SkillKind.SpecialAttack;
            int y = heavy ? 1850 : 0;
            var cone = (ConeAttack)skill.AttacksFor(slot).Single();
            var release = (InstantRelease)skill.ReleaseForAttack(cone);
            release.Repeat = heavy ? 0 : 1;
            skill.SetBoardPosition(release.ModuleId, new Vector2(390, y));
            skill.SetBoardPosition(cone.ModuleId, new Vector2(810, y));
            if (heavy) skill.SetBinding(source.ModuleId, cone.ModuleId, BindingRules.Spend, BindingRules.Spend);
            else skill.SetBinding(cone.ModuleId, source.ModuleId, BindingRules.Swing, BindingRules.Swing);
            cone.Windup = heavy ? .12f : .03f;
            cone.ActiveTime = heavy ? 0 : .04f;
            cone.Recovery = heavy ? .05f : .03f;
            cone.InputBuffer = .1f;
            cone.Range = cone.Settings.Distance = heavy ? 2 : 1.8f;
            cone.AngleDegrees = heavy ? 150 : 60;
            cone.AimMode = 1;
            cone.Priority = heavy ? 0 : 1;

            void Place(SkillModule module, int column, int row) =>
                skill.SetBoardPosition(module.ModuleId, new Vector2(1250 + column * 440, y + row * 370));
            void Swing(SwingModule visual, int row)
            {
                skill.AddResponse(visual);
                skill.SetBinding(cone.ModuleId, visual.ModuleId, BindingRules.Swing, BindingRules.Swing);
                Place(visual, 0, row);
            }
            void Hit(EffectModule effect, int column, int row, bool scale = false)
            {
                skill.AddEffect(effect);
                skill.SetBinding(cone.ModuleId, effect.ModuleId, BindingRules.Targets);
                if (scale) skill.SetBinding(source.ModuleId, effect.ModuleId, BindingRules.Combo, BindingRules.Combo);
                Place(effect, column, row);
            }

            Swing(new SwingMotion { Shape = 1, Alternate = heavy ? 0 : 1, Settle = heavy ? .16f : .125f,
                Scale = .78f, Reach = .89f }, 0);
            Swing(new SwingTrail { Width = heavy ? .16f : .075f, Duration = heavy ? .15f : .085f,
                Tint = new Color(.94f, 1, 1, .9f) }, 1);
            Swing(new SwingAudio { Clip = KnifeAudio.Get(KnifeAudio.Cue.Swish), Volume = heavy ? .56f : .32f,
                Pitch = heavy ? .79f : 1.1f }, 2);
            Hit(new KnockbackEffect { Distance = heavy ? .6f : .05f, MinDistance = heavy ? .3f : .05f,
                Easing = 1, Duration = heavy ? .15f : .07f }, 1, 0, heavy);
            Hit(new CutFeedback { Width = heavy ? .11f : .065f }, 1, 1);
            Hit(new SliceFeedback(), 1, 2);
            Hit(new HitStopFeedback { MinDuration = heavy ? .035f : .015f, Duration = heavy ? .06f : .025f }, 2, 0, true);
            Hit(new SquashFeedback { MinAmount = heavy ? .18f : .10f, Amount = heavy ? .25f : .16f,
                Duration = heavy ? .14f : .10f }, 2, 1, true);
            Hit(new HitAudioFeedback
            {
                Clip = KnifeAudio.Get(heavy ? KnifeAudio.Cue.Sweep : KnifeAudio.Cue.Cut),
                Alternate = heavy ? null : KnifeAudio.Get(KnifeAudio.Cue.Slice),
                Third = heavy ? null : KnifeAudio.Get(KnifeAudio.Cue.Chop),
                FullClip = heavy ? KnifeAudio.Get(KnifeAudio.Cue.Finish) : null,
                MinVolume = heavy ? .65f : .48f, Volume = heavy ? .85f : .61f, TriggerMode = 1
            }, 3, 0, true);
            if (heavy) Hit(new CameraShakeFeedback { Strength = .05f, Duration = .11f, Frequency = 15 }, 3, 2, true);
        }
    }
}
