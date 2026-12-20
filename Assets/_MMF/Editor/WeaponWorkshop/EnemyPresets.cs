using System;
using AbilityStudio.Model;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Data.EnemyDefinition;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Creates missing prototype assets without overwriting designer changes.</summary>
    internal static class EnemyPresets
    {
        internal const string Monsters = "Assets/_MMF/Data/Monsters/";
        internal const string Skills = "Assets/_MMF/Data/EnemySkills";
        [MenuItem("MMF/配置敌人双技能")]
        private static void ConfigureAttacks()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Ensure();
        }

        internal static EnemyDefinition[] Ensure()
        {
            if (!AssetDatabase.IsValidFolder(Skills))
                AssetDatabase.CreateFolder("Assets/_MMF/Data", "EnemySkills");
            return new[]
            {
                Create("OfficeWorker", "上班族", Strategy.Basic, 3, 40, 1.5f, 1, 2, 1,
                    new Color(.32f, .47f, .92f), "Lunge"),
                Create("Intern", "实习生", Strategy.Swarm, 6, 35, 2.2f, .6f, 1, .5f,
                    new Color(.14f, .76f, .58f), "Bump"),
                Create("MiddleManager", "中层经理", Strategy.Tank, 1, 100, .8f, 1.5f, 8, 2,
                    new Color(.84f, .23f, .19f), "Slam")
            };
        }

        private static EnemyDefinition Create(string id, string title, Strategy policy, int count,
            int hp, float speed, float trigger, int truckDamage, float push, Color color, string move)
        {
            string path = Monsters + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (existing != null)
            {
                InstallPair(existing, id, policy);
                return existing;
            }
            var data = ScriptableObject.CreateInstance<EnemyDefinition>();
            try
            {
                string dropPath = Monsters + id + "Drops.asset";
                if (!System.IO.File.Exists(dropPath) &&
                    !AssetDatabase.CopyAsset(Monsters + "CursedDumplingDrops.asset", dropPath))
                    throw new InvalidOperationException("无法复制掉落表 " + dropPath);
                var drops = AssetDatabase.LoadAssetAtPath<DropTable>(dropPath);
                if (drops == null) throw new InvalidOperationException(dropPath);
                string skillPath = Skills + "/Skill_" + id + "_" + move + ".asset";
                var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>(skillPath);
                if (skill == null)
                {
                    skill = BuildSkill(id, title, policy, data.Size);
                    SaveNew(skill, skillPath);
                }
                using var obj = new SerializedObject(data);
                obj.FindProperty("_title").stringValue = title;
                obj.FindProperty("_strategy").enumValueIndex = (int)policy;
                obj.FindProperty("_count").intValue = count;
                obj.FindProperty("_health").intValue = hp;
                obj.FindProperty("_speed").floatValue = speed;
                obj.FindProperty("_attackRange").floatValue = trigger;
                obj.FindProperty("_truckDamage").intValue = truckDamage;
                obj.FindProperty("_pushScale").floatValue = push;
                obj.FindProperty("_color").colorValue = color;
                obj.FindProperty("_immovable").boolValue = policy == Strategy.Tank;
                obj.FindProperty("_trackSeconds").floatValue = policy == Strategy.Tank ? .3f : 0;
                obj.FindProperty("_drops").objectReferenceValue = drops;
                obj.FindProperty("_skill").objectReferenceValue = skill;
                if (policy == Strategy.Swarm)
                {
                    obj.FindProperty("_chaseStartDistance").floatValue = 12;
                    obj.FindProperty("_chaseStopDistance").floatValue = 16;
                }
                obj.ApplyModifiedPropertiesWithoutUndo();
                SaveNew(data, path);
                InstallPair(data, id, policy);
                return data;
            }
            finally
            {
                if (!AssetDatabase.Contains(data)) UnityEngine.Object.DestroyImmediate(data);
            }
        }

        // Only the one-skill schema can enter this migration. Re-running preserves edited graphs.
        private static void InstallPair(EnemyDefinition data, string id, Strategy policy)
        {
            using var obj = new SerializedObject(data);
            if (obj.FindProperty("_dualConfigured").boolValue || data.SkillB != null) return;
            bool basic = policy == Strategy.Basic, swarm = policy == Strategy.Swarm;
            string name = basic ? "Swipe" : swarm ? "Rush" : "Shockwave";
            string path = $"{Skills}/Skill_{id}_{name}.asset";
            var extra = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
            if (extra == null)
            {
                extra = ScriptableObject.CreateInstance<SkillDefinition>();
                extra.Id = "enemy_" + id.ToLowerInvariant() + "_" + name.ToLowerInvariant();
                extra.DisplayName = data.Title + (basic ? "挥击" : swarm ? "冲撞" : "冲击波");
                extra.BaseDamage = 1;
                extra.Cooldown = basic ? 1.1f : swarm ? 3.5f : 6f;
                extra.Distance = basic ? 1.1f : swarm ? 2.25f : 4.5f;
                AttackModule area = basic
                    ? new ConeAttack { Range = 1.1f, AngleDegrees = 120, Windup = .45f, ActiveTime = .1f, Recovery = .35f }
                    : swarm
                    ? new LineThrustAttack { Length = data.Size * .5f + Physics2D.defaultContactOffset * 4,
                        Width = data.Size, MaxTargets = 1, Windup = .45f, ActiveTime = .5f, Recovery = .55f }
                    : new LineThrustAttack { Length = 4.5f, Width = 1.6f, Windup = .8f, ActiveTime = .6f, Recovery = .6f };
                FinishGraph(extra, area);
                SaveNew(extra, path);
            }
            if (basic)
            {
                var lunge = data.Skill;
                if (AssetDatabase.GetAssetPath(lunge) != Skills + "/Skill_OfficeWorker_Lunge.asset" ||
                    !(lunge.Attack is LineThrustAttack line))
                    throw new InvalidOperationException("上班族原技能已更换，请确认突进节点。");
                line.Windup = .65f;
                line.ActiveTime = .3f;
                line.Recovery = .65f;
                line.Settings.Distance = 3.3f;
                line.Settings.Cooldown = 3;
                EditorUtility.SetDirty(lunge);
                AssetDatabase.SaveAssetIfDirty(lunge);
                obj.FindProperty("_skill").objectReferenceValue = extra;
                obj.FindProperty("_pushScale").floatValue = .5f;
            }
            obj.FindProperty("_skillB").objectReferenceValue = basic ? data.Skill : extra;
            obj.FindProperty("_rangeB").floatValue = basic ? 3 : swarm ? 2 : 4;
            obj.FindProperty("_pushScaleB").floatValue = basic ? 1 : swarm ? .5f : 1.5f;
            obj.FindProperty("_truckRange").floatValue = data.AttackRange;
            obj.FindProperty("_truckSlot").enumValueIndex = (int)(basic ? Slot.B : Slot.A);
            obj.FindProperty("_dualConfigured").boolValue = true;
            obj.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(data);
        }

        private static void SaveNew(ScriptableObject asset, string path)
        {
            if (System.IO.File.Exists(path)) throw new InvalidOperationException("已存在同名资产 " + path);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        private static SkillDefinition BuildSkill(string id, string title, Strategy policy, float size)
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            skill.Id = "enemy_" + id.ToLowerInvariant();
            skill.DisplayName = title;
            AttackModule area;
            switch (policy)
            {
                case Strategy.Basic:
                    area = new LineThrustAttack { Length = size * .5f + Physics2D.defaultContactOffset * 4,
                        Width = size, MaxTargets = 1, Windup = .65f, ActiveTime = .3f, Recovery = .65f };
                    skill.Distance = 3.3f;
                    skill.Cooldown = 3;
                    break;
                case Strategy.Swarm:
                    area = new ConeAttack { Range = .6f, AngleDegrees = 90, MaxTargets = 1,
                        Windup = .3f, ActiveTime = .1f, Recovery = .3f };
                    skill.Distance = size * .5f + .6f;
                    skill.Cooldown = 1f;
                    break;
                default:
                    area = new CircleAttack { Radius = 1.5f, Windup = 1, ActiveTime = .2f, Recovery = 1.2f };
                    skill.Distance = 1.2f;
                    skill.Cooldown = 2.5f;
                    break;
            }
            skill.BaseDamage = policy == Strategy.Tank ? 2 : 1;
            FinishGraph(skill, area);
            return skill;
        }

        private static void FinishGraph(SkillDefinition skill, AttackModule area)
        {
            area.MovePercent = 0;
            skill.SetAttack(area);
            SkillGraphMigration.Upgrade(skill);
            if (area is CircleAttack)
                skill.SetBinding(SkillDefinition.CoreLayoutId, area.ModuleId, BindingRules.Position);
            var release = skill.ReleaseFor(SkillKind.NormalAttack);
            skill.SetBoardPosition(SkillDefinition.CoreLayoutId, new Vector2(0, 150));
            skill.SetBoardPosition(release.ModuleId, new Vector2(390, 150));
            skill.SetBoardPosition(area.ModuleId, new Vector2(780, 150));
            var errors = SkillValidator.Validate(skill);
            if (errors.Count != 0) throw new InvalidOperationException(skill.DisplayName + " " + string.Join(" / ", errors));
        }
    }
}
