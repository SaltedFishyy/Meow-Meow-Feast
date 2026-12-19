using System;
using System.Linq;
using AbilityStudio.Model;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Creates missing demo weapons without changing existing assets or the loadout.</summary>
    public static class DemoWeaponBuilder
    {
        private const string Folder = "Assets/_MMF/Data/Weapons/";

        [MenuItem("MMF/生成五把演示武器")]
        public static void Build()
        {
            Create("FryingPan", "平底锅", Pan);
            Create("Tongs", "夹子", Tongs);
            Create("Knife", "菜刀", Knife);
            Create("Fork", "叉子", Fork);
            Create("ChoppingBoard", "砧板", Board);
        }

        private static void Create(string name, string title, Action<SkillDefinition> configure)
        {
            string path = Folder + "Demo_" + name + ".asset";
            if (AssetDatabase.LoadMainAssetAtPath(path) != null || System.IO.File.Exists(path)) return;
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            try
            {
                skill.Id = "demo_" + name.ToLowerInvariant();
                skill.DisplayName = title;
                skill.WeaponMode = true;
                SkillGraphMigration.Upgrade(skill);
                skill.SetBoardPosition(SkillDefinition.CoreLayoutId, new Vector2(0, 200));
                configure(skill);
                var errors = SkillValidator.Validate(skill);
                if (errors.Count > 0) throw new InvalidOperationException(title + " " + string.Join(" / ", errors));
                AssetDatabase.CreateAsset(skill, path);
                AssetDatabase.SaveAssetIfDirty(skill);
            }
            finally
            {
                if (!AssetDatabase.Contains(skill)) UnityEngine.Object.DestroyImmediate(skill);
            }
        }

        private static void Branch(SkillDefinition skill, string slot, AttackModule area, float reach,
            float damage, float cooldown, float charge = 0, float fullDamage = 0)
        {
            int y = slot == BindingRules.Normal ? 0 : 720;
            ReleaseModule release = charge > 0 ? new ChargeRelease { Duration = charge } : new InstantRelease();
            area.Settings.Distance = reach;
            area.Settings.BaseDamage = damage;
            area.Settings.Cooldown = cooldown;
            if (charge > 0) area.ChargedDamagePercent = fullDamage / damage * 100;
            skill.AddRelease(release);
            skill.AddAttack(area);
            skill.SetBinding(SkillDefinition.CoreLayoutId, release.ModuleId, BindingRules.Trigger, slot);
            skill.SetBinding(release.ModuleId, area.ModuleId, BindingRules.Cast);
            skill.SetBoardPosition(release.ModuleId, new Vector2(390, y));
            skill.SetBoardPosition(area.ModuleId, new Vector2(780, y));
        }

        private static void Effect(SkillDefinition skill, SkillModule source, EffectModule effect, int y, int x = 1220)
        {
            skill.AddEffect(effect);
            skill.SetBinding(source.ModuleId, effect.ModuleId, BindingRules.Targets);
            skill.SetBoardPosition(effect.ModuleId, new Vector2(x, y));
        }

        private static void Pan(SkillDefinition skill)
        {
            var swing = new ConeAttack { Range = 3, AngleDegrees = 90, Windup = .05f, ActiveTime = .05f, Recovery = .1f };
            Branch(skill, BindingRules.Normal, swing, swing.Range, 10, .2f);
            Effect(skill, swing, new KnockbackEffect { Distance = 1 }, 0);
            var slam = new ConeAttack { Range = 4, AngleDegrees = 150 };
            Branch(skill, BindingRules.Special, slam, slam.Range, 10, 2, 1, 20);
            Effect(skill, slam, new KnockbackEffect { Distance = 3 }, 720);
        }

        private static void Tongs(SkillDefinition skill)
        {
            var slam = new LineThrustAttack { Length = 3, Width = 1.5f, Windup = .1f, ActiveTime = .1f, Recovery = .15f };
            Branch(skill, BindingRules.Normal, slam, slam.Length, 10, .3f);
            var hook = new LineThrustAttack { Length = 8, Width = 3, MaxTargets = 1, MovePercent = 50, ActiveTime = .1f, Recovery = .3f };
            Branch(skill, BindingRules.Special, hook, hook.Length, 10, .6f, 1, 20);
            var pull = new PullEffect { StopDistance = 1.5f, Duration = .45f };
            Effect(skill, hook, pull, 720);
            Effect(skill, pull, new StunEffect { Duration = 2 }, 720, 1630);
        }

        private static void Knife(SkillDefinition skill)
        {
            var cut = new ConeAttack { Range = 1.5f, AngleDegrees = 45, MaxTargets = 1, Windup = .03f, ActiveTime = .02f, Recovery = .05f };
            Branch(skill, BindingRules.Normal, cut, cut.Range, 6, .1f);
            var sweep = new ConeAttack { Range = 2, AngleDegrees = 180, Windup = .2f };
            Branch(skill, BindingRules.Special, sweep, sweep.Range, 12, 1.5f);
        }

        private static void Fork(SkillDefinition skill)
        {
            var shot = new ProjectileAttack { Range = 8, Speed = 12, Size = .3f, MovePercent = 80, Windup = .15f, Recovery = .15f };
            Branch(skill, BindingRules.Normal, shot, shot.Range, 12, .3f);
            Pierce(skill, shot, 2, 0);
            var heavy = new ProjectileAttack { Range = 12, Speed = 20, Size = .6f };
            Branch(skill, BindingRules.Special, heavy, heavy.Range, 12, 2.5f, 1.2f, 25);
            Pierce(skill, heavy, 5, 720);
        }

        private static void Pierce(SkillDefinition skill, ProjectileAttack shot, int count, int y)
        {
            var pierce = new PierceResponse { Count = count };
            skill.AddResponse(pierce);
            skill.SetBinding(shot.ModuleId, pierce.ModuleId, BindingRules.Projectile);
            skill.SetBoardPosition(pierce.ModuleId, new Vector2(1220, y));
        }

        private static void Board(SkillDefinition skill)
        {
            var slam = new CircleAttack { Radius = 2, Windup = .2f, ActiveTime = .1f, Recovery = .25f, MovePercent = 0 };
            Branch(skill, BindingRules.Normal, slam, slam.Radius, 35, .75f);
            Effect(skill, slam, new StunEffect { Duration = 1 }, 0);
            AddBoardFeedback(skill, slam, false);
            var push = new LineThrustAttack { Length = 3, Width = 3, Windup = .1f, MovePercent = 50 };
            Branch(skill, BindingRules.Special, push, push.Length, 10, 2);
            Effect(skill, push, new KnockbackEffect { Distance = 3, DirectionMode = 1, Easing = 1 }, 720);
            var stun = new StunEffect { Duration = 1 };
            Effect(skill, push, stun, 980);
            skill.SetBinding(push.ModuleId, stun.ModuleId, BindingRules.Targets, BindingRules.TipTargets);
            AddBoardFeedback(skill, push, true);
        }

        /// <summary>Upgrades only the original demo, retaining its identity, custom wiring and all other weapons.</summary>
        [MenuItem("MMF/砧板/应用方案 B")]
        public static void UpgradeBoard()
        {
            const string path = Folder + "Demo_ChoppingBoard.asset";
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
            if (skill == null) { Create("ChoppingBoard", "砧板", Board); return; }
            if (skill.Id != "demo_choppingboard" || !skill.AreaGraph ||
                !(skill.AttacksFor(SkillKind.NormalAttack).FirstOrDefault() is CircleAttack slam) ||
                !(skill.AttacksFor(SkillKind.SpecialAttack).FirstOrDefault() is LineThrustAttack push))
                throw new InvalidOperationException("砧板攻击连线已改变，未修改。");
            if (slam.Motion != 0 || push.Motion != 0 || skill.Effects.Any(effect => effect is HitFeedbackEffect))
            {
                Debug.Log("砧板已有动作或命中反馈，保留现有设置。");
                return;
            }
            var knockback = skill.Effects.OfType<KnockbackEffect>().Single(effect =>
                skill.BindingSource(effect.ModuleId, BindingRules.Targets) == push.ModuleId &&
                skill.BindingOutput(effect.ModuleId, BindingRules.Targets) == "");
            var slamClip = BoardImpactAudio.Get(false);
            var pushClip = BoardImpactAudio.Get(true);
            Undo.RegisterCompleteObjectUndo(skill, "砧板方案 B");
            slam.Windup = .2f; slam.ActiveTime = .1f; slam.Recovery = .25f;
            slam.MovePercent = 0; slam.Settings.Cooldown = .75f;
            knockback.DirectionMode = 1; knockback.Easing = 1;
            AddBoardFeedback(skill, slam, false, slamClip);
            AddBoardFeedback(skill, push, true, pushClip);
            EditorUtility.SetDirty(skill);
            AssetDatabase.SaveAssetIfDirty(skill);
            Debug.Log("砧板方案 B 已应用，原有眩晕和伤害设置已保留。");
        }

        private static void AddBoardFeedback(SkillDefinition skill, AttackModule area, bool push, AudioClip clip = null)
        {
            area.InputBuffer = .12f;
            area.Motion = push ? 2 : 1;
            int y = push ? 940 : -420;
            Effect(skill, area, new LaunchFeedback { Distance = 1.5f }, y, 1670);
            Effect(skill, area, new SquashFeedback { Amount = push ? .19f : .32f }, y + 360, 1670);
            Effect(skill, area, new ImpactFeedback(), y + 720, 1670);
            Effect(skill, area, new HitStopFeedback { Duration = push ? .035f : .07f }, y, 2110);
            Effect(skill, area, new HitAudioFeedback { Clip = clip != null ? clip : BoardImpactAudio.Get(push),
                Volume = push ? .62f : .8f, TriggerMode = 1 }, y + 360, 2110);
            if (!push) Effect(skill, area, new CameraShakeFeedback { Strength = .065f, Duration = .13f, Frequency = 11 }, y + 720, 2110);
        }
    }
}
