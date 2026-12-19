using System.Linq;
using AbilityStudio.Model;
using UnityEngine;
using static MMF.Editor.WeaponWorkshop.TongsAudio;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Upgrade existing branches in place, retaining their IDs and pull completion link.</summary>
    internal static class TongsPreset
    {
        internal static void Configure(SkillDefinition skill)
        {
            var bite = (LineThrustAttack)skill.AttacksFor(SkillKind.NormalAttack).Single();
            var hook = (LineThrustAttack)skill.AttacksFor(SkillKind.SpecialAttack).Single();
            var instant = (InstantRelease)skill.ReleaseForAttack(bite);
            var charge = (ChargeRelease)skill.ReleaseForAttack(hook);
            var pull = skill.Effects.OfType<PullEffect>().Single();
            var stun = skill.Effects.OfType<StunEffect>().Single();
            void Place(SkillModule node, int x, int y) => skill.SetBoardPosition(node.ModuleId, new Vector2(x, y));
            void Effect(SkillModule from, EffectModule node, int x, int y, string port = "")
            {
                skill.AddEffect(node);
                skill.SetBinding(from.ModuleId, node.ModuleId, BindingRules.Targets, port);
                Place(node, x, y);
            }
            void Scale(SkillModule node, string input = BindingRules.Charge) =>
                skill.SetBinding(charge.ModuleId, node.ModuleId, input, BindingRules.Charge);

            instant.Repeat = 1;
            bite.AimMode = 1; bite.InputBuffer = .12f;
            bite.Windup = .08f; bite.ActiveTime = .06f; bite.Recovery = .11f;
            bite.Length = bite.Settings.Distance = 3; bite.Width = 1.8f; bite.TipLength = 1.5f;
            bite.Settings.BaseDamage = 10; bite.Settings.Cooldown = .3f; bite.MovePercent = 100;
            bite.MaxTargets = 0;
            charge.Duration = .65f;
            hook.Priority = 1; hook.MaxTargets = 1; hook.MovePercent = 70;
            hook.Windup = .08f; hook.ActiveTime = 0; hook.Recovery = .3f;
            hook.MinLength = 4; hook.Length = hook.Settings.Distance = 8; hook.MinWidth = 1.2f; hook.Width = 2;
            hook.Settings.BaseDamage = 10; hook.ChargedDamagePercent = 200; hook.Settings.Cooldown = 1.5f;
            pull.Grip = 1; pull.Duration = .3f; pull.StopDistance = 1.8f; pull.Buffer = .15f;
            stun.MinDuration = .8f; stun.Duration = 1.2f;
            Place(charge, 390, 1350); Place(hook, 810, 1350); Place(pull, 1260, 1350); Place(stun, 1720, 1620);
            Scale(hook); Scale(hook, BindingRules.WidthCharge); Scale(stun);
            var mark = new GripMark();
            var crush = new CrushEffect();
            Effect(pull, mark, 1720, 1230);
            Effect(bite, crush, 2190, 600, BindingRules.TipTargets);
            skill.SetBinding(mark.ModuleId, crush.ModuleId, BindingRules.Mark, BindingRules.Mark);
            Effect(bite, new KnockbackEffect { Distance = .15f, MinDistance = .15f, Easing = 1, Duration = .1f }, 1260, 0);
            void Feedback(LineThrustAttack line, int y, bool grab)
            {
                var motion = new GripMotion { Open = grab ? Get(Cue.Open) : null, Extend = Get(Cue.Extend),
                    Ready = grab ? Get(Cue.Ready) : null, Miss = Get(Cue.Miss), Reel = grab ? Get(Cue.Reel) : null };
                skill.AddResponse(motion);
                skill.SetBinding(line.ModuleId, motion.ModuleId, BindingRules.Grip, BindingRules.Grip);
                Place(motion, 1260, y + 430);
                Effect(line, new PinchFeedback { Hit = Get(grab ? Cue.Lock : Cue.Hit), Stop = grab ? .025f : .03f,
                    Body = grab ? null : Get(Cue.Body), Crush = grab ? null : Get(Cue.Crush) }, 1720, grab ? y + 640 : y);
            }
            Feedback(bite, 0, false);
            Feedback(hook, 1350, true);
        }
    }
}
