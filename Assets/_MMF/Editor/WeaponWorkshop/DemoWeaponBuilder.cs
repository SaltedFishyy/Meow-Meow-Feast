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
            var swing = new ConeAttack();
            Branch(skill, BindingRules.Normal, swing, 3, 10, .2f);
            Effect(skill, swing, new KnockbackEffect(), 0);
            var heavy = new ConeAttack();
            Branch(skill, BindingRules.Special, heavy, 4, 10, 2, .8f, 20);
            Effect(skill, heavy, new KnockbackEffect(), 1260);
            PanPreset.Configure(skill);
        }

        /// <summary>Upgrades only the original two-cone demo and never equips it.</summary>
        [MenuItem("MMF/平底锅/应用方案 B")]
        public static void UpgradePan()
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(Folder + "Demo_FryingPan.asset");
            if (skill == null) { Create("FryingPan", "平底锅", Pan); return; }
            if (skill.Responses.Any(r => r is SwingModule))
            {
                Debug.Log("平底锅已有挥击表现，保留现有参数和连线。");
                return;
            }
            if (skill.Id != "demo_fryingpan" || !skill.AreaGraph || skill.IntegratedAttacks ||
                !(skill.ReleaseFor(SkillKind.NormalAttack) is InstantRelease) || !(skill.ReleaseFor(SkillKind.SpecialAttack) is ChargeRelease) ||
                skill.Attacks.Count() != 2 || skill.Attacks.Any(a => !(a is ConeAttack)) || skill.Bindings.Count != 6 ||
                skill.Responses.Count != 0 || skill.Effects.Count != 2 || skill.Effects.Any(e => !(e is KnockbackEffect)))
                throw new InvalidOperationException("平底锅原有连线已变，未修改。");
            var draft = UnityEngine.Object.Instantiate(skill);
            try
            {
                draft.name = skill.name;
                PanPreset.Configure(draft);
                var errors = SkillValidator.Validate(draft);
                if (errors.Count > 0) throw new InvalidOperationException(string.Join(" / ", errors));
                Undo.RegisterCompleteObjectUndo(skill, "平底锅方案 B");
                EditorUtility.CopySerialized(draft, skill);
                EditorUtility.SetDirty(skill);
                AssetDatabase.SaveAssetIfDirty(skill);
                Debug.Log("平底锅方案 B 已应用，保留原有伤害和当前装备。");
            }
            finally { UnityEngine.Object.DestroyImmediate(draft); }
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
            TongsPreset.Configure(skill);
        }

        [MenuItem("MMF/夹子/应用方案 B")]
        public static void UpgradeTongs()
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(Folder + "Demo_Tongs.asset");
            if (skill == null) { Create("Tongs", "夹子", Tongs); return; }
            if (skill.Responses.Any(r => r is GripMotion))
            { Debug.Log("夹子已有夹击节点，保留当前设置。"); return; }
            if (skill.Id != "demo_tongs" || !skill.AreaGraph || skill.IntegratedAttacks ||
                !(skill.ReleaseFor(SkillKind.NormalAttack) is InstantRelease) ||
                !(skill.ReleaseFor(SkillKind.SpecialAttack) is ChargeRelease) || skill.Bindings.Count != 6 ||
                skill.AttacksFor(SkillKind.NormalAttack).Count() != 1 || skill.AttacksFor(SkillKind.SpecialAttack).Count() != 1 ||
                skill.Attacks.Count() != 2 || skill.Attacks.Any(a => !(a is LineThrustAttack)) ||
                skill.Effects.Count != 2 || skill.Responses.Count != 0 ||
                skill.Effects.OfType<PullEffect>().Count() != 1 || skill.Effects.OfType<StunEffect>().Count() != 1 ||
                skill.BindingSource(skill.Effects.OfType<PullEffect>().Single().ModuleId, BindingRules.Targets) != skill.AttacksFor(SkillKind.SpecialAttack).Single().ModuleId ||
                skill.BindingSource(skill.Effects.OfType<StunEffect>().Single().ModuleId, BindingRules.Targets) != skill.Effects.OfType<PullEffect>().Single().ModuleId)
                throw new InvalidOperationException("夹子原有连线已修改，未覆盖。");
            var draft = UnityEngine.Object.Instantiate(skill);
            try
            {
                draft.name = skill.name;
                TongsPreset.Configure(draft);
                var errors = SkillValidator.Validate(draft);
                if (errors.Count > 0) throw new InvalidOperationException(string.Join(" / ", errors));
                Undo.RegisterCompleteObjectUndo(skill, "夹子方案 B");
                EditorUtility.CopySerialized(draft, skill);
                EditorUtility.SetDirty(skill);
                AssetDatabase.SaveAssetIfDirty(skill);
                Debug.Log("已应用夹子方案 B，装备保持不变。");
            }
            finally { UnityEngine.Object.DestroyImmediate(draft); }
        }

        private static void Knife(SkillDefinition skill)
        {
            var cut = new ConeAttack { Range = 1.5f, AngleDegrees = 45, MaxTargets = 1, Windup = .03f, ActiveTime = .02f, Recovery = .05f };
            Branch(skill, BindingRules.Normal, cut, cut.Range, 6, .1f);
            var sweep = new ConeAttack { Range = 2, AngleDegrees = 180, Windup = .2f };
            Branch(skill, BindingRules.Special, sweep, sweep.Range, 12, 1.5f);
            KnifePreset.Configure(skill);
        }

        /// <summary>Only upgrade the original two-cut demo. Keep the current loadout and designer edits.</summary>
        [MenuItem("MMF/菜刀/应用方案 B")]
        public static void UpgradeKnife()
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(Folder + "Demo_Knife.asset");
            if (skill == null) { Create("Knife", "菜刀", Knife); return; }
            if (skill.Responses.Any(r => r is ComboCounter))
            { Debug.Log("菜刀已有连击节点，保留当前设置。"); return; }
            if (skill.Id != "demo_knife" || !skill.AreaGraph || skill.IntegratedAttacks ||
                !(skill.ReleaseFor(SkillKind.NormalAttack) is InstantRelease) ||
                !(skill.ReleaseFor(SkillKind.SpecialAttack) is InstantRelease) || skill.Bindings.Count != 4 ||
                skill.AttacksFor(SkillKind.NormalAttack).Count() != 1 || skill.AttacksFor(SkillKind.SpecialAttack).Count() != 1 ||
                skill.Attacks.Count() != 2 || skill.Attacks.Any(a => !(a is ConeAttack)) ||
                skill.Effects.Count != 0 || skill.Responses.Count != 0)
                throw new InvalidOperationException("菜刀原有连线已修改，未覆盖。");
            var draft = UnityEngine.Object.Instantiate(skill);
            try
            {
                draft.name = skill.name;
                KnifePreset.Configure(draft);
                var errors = SkillValidator.Validate(draft);
                if (errors.Count > 0) throw new InvalidOperationException(string.Join(" / ", errors));
                Undo.RegisterCompleteObjectUndo(skill, "菜刀方案 B");
                EditorUtility.CopySerialized(draft, skill);
                EditorUtility.SetDirty(skill);
                AssetDatabase.SaveAssetIfDirty(skill);
                Debug.Log("已应用菜刀方案 B，装备保持不变。");
            }
            finally { UnityEngine.Object.DestroyImmediate(draft); }
        }

        private static void Fork(SkillDefinition skill)
        {
            var shot = new ProjectileAttack();
            var heavy = new ProjectileAttack();
            Branch(skill, BindingRules.Normal, shot, 8, 12, .4f);
            Branch(skill, BindingRules.Special, heavy, 12, 12, 2.5f, .8f, 25);
            ConfigureFork(skill, shot, new PierceResponse(), false);
            ConfigureFork(skill, heavy, new PierceResponse(), true);
        }

        /// <summary>Applies the fork preset once without changing the equipped weapon.</summary>
        [MenuItem("MMF/叉子/应用方案 B")]
        public static void UpgradeFork()
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(Folder + "Demo_Fork.asset");
            if (skill == null) { Create("Fork", "叉子", Fork); return; }
            if (skill.Responses.Any(r => r is ProjectileVisualModule))
            {
                Debug.Log("叉子已有投射物表现，保留现有连线与参数。");
                return;
            }
            if (skill.Id != "demo_fork" || !skill.AreaGraph || skill.IntegratedAttacks ||
                !(skill.ReleaseFor(SkillKind.NormalAttack) is InstantRelease) || !(skill.ReleaseFor(SkillKind.SpecialAttack) is ChargeRelease) ||
                skill.Responses.Count != 2 || skill.Bindings.Count != 6 || skill.Effects.Count != 0 || skill.Attacks.Count() != 2)
                throw new InvalidOperationException("叉子原有连线已改变，未修改。");
            var draft = UnityEngine.Object.Instantiate(skill);
            try
            {
                draft.name = skill.name;
                foreach (var slot in new[] { SkillKind.NormalAttack, SkillKind.SpecialAttack })
                {
                    var shot = (ProjectileAttack)draft.AttacksFor(slot).Single();
                    var pierce = draft.Responses.OfType<PierceResponse>().Single(r =>
                        draft.BindingSource(r.ModuleId, BindingRules.Projectile) == shot.ModuleId);
                    ConfigureFork(draft, shot, pierce, slot == SkillKind.SpecialAttack);
                }
                var errors = SkillValidator.Validate(draft);
                if (errors.Count > 0) throw new InvalidOperationException(string.Join(" / ", errors));
                Undo.RegisterCompleteObjectUndo(skill, "叉子方案 B");
                EditorUtility.CopySerialized(draft, skill);
                EditorUtility.SetDirty(skill);
                AssetDatabase.SaveAssetIfDirty(skill);
                Debug.Log("叉子方案 B 已应用，当前装备未变。");
            }
            finally { UnityEngine.Object.DestroyImmediate(draft); }
        }

        private static void ConfigureFork(SkillDefinition skill, ProjectileAttack shot, PierceResponse pierce, bool heavy)
        {
            int y = heavy ? 1270 : 0;
            var release = skill.ReleaseForAttack(shot);
            skill.SetBoardPosition(release.ModuleId, new Vector2(390, y));
            skill.SetBoardPosition(shot.ModuleId, new Vector2(780, y));
            shot.AimMode = shot.TargetMode = 1;
            shot.Windup = heavy ? 0 : .08f;
            shot.Recovery = heavy ? 0 : .12f;
            shot.MovePercent = heavy ? 100 : 90;
            shot.InputBuffer = heavy ? 0 : .1f;
            shot.Settings.Cooldown = heavy ? 2.5f : .4f;
            shot.Speed = heavy ? 24 : 16;
            shot.Range = heavy ? 12 : 8;
            shot.Size = heavy ? .6f : .3f;
            pierce.Count = heavy ? 5 : 2;
            if (heavy)
            {
                ((ChargeRelease)release).Duration = .8f;
                shot.MinSpeed = 14; shot.MinRange = 8; shot.MinSize = .3f;
                pierce.MinCount = 1;
                skill.SetBinding(release.ModuleId, shot.ModuleId, BindingRules.Charge, BindingRules.Charge);
                skill.SetBinding(release.ModuleId, pierce.ModuleId, BindingRules.Charge, BindingRules.Charge);
            }
            void Response(HitResponseModule node, int column, int row)
            {
                if (!skill.Responses.Contains(node)) skill.AddResponse(node);
                skill.SetBinding(shot.ModuleId, node.ModuleId, BindingRules.Projectile);
                skill.SetBoardPosition(node.ModuleId, new Vector2(1210 + 425 * column, y + 385 * row));
            }
            void Feedback(HitFeedbackEffect node, string port, int column, int row)
            {
                Effect(skill, shot, node, y + 385 * row, 1210 + 425 * column);
                if (port != "") skill.SetBinding(shot.ModuleId, node.ModuleId, BindingRules.Targets, port);
            }
            Response(pierce, 0, 0);
            Response(new ProjectileLook(), 0, 1);
            Response(new ProjectileTrail { Length = heavy ? 2.2f : 1.35f, Width = heavy ? .18f : .1f }, 0, 2);
            Response(new ProjectileLaunchSound { Clip = ForkAudio.Get(ForkAudio.Cue.Throw), Pitch = heavy ? .86f : 1.14f }, 1, 0);
            Response(new ProjectileSkewer(), 1, 1);
            Feedback(new ImpactFeedback { TriggerMode = 0, Duration = .1f }, "", 1, 2);
            Feedback(new HitAudioFeedback { Clip = ForkAudio.Get(ForkAudio.Cue.Pierce), Volume = .48f }, BindingRules.Pierced, 2, 0);
            Feedback(new HitAudioFeedback { Clip = ForkAudio.Get(ForkAudio.Cue.Stop), Volume = .74f }, BindingRules.Terminal, 2, 1);
            if (!heavy) return;
            Response(new ProjectileChargePose(), 0, 3);
            Response(new ProjectileReady { Clip = ForkAudio.Get(ForkAudio.Cue.Ready) }, 1, 3);
            Feedback(new HitStopFeedback { Duration = .04f }, BindingRules.FullFirst, 2, 2);
            Feedback(new CameraShakeFeedback { Strength = .038f, Duration = .1f, Frequency = 12 }, BindingRules.FullFirst, 2, 3);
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
