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
        internal static EnemyDefinition[] Ensure()
        {
            if (!AssetDatabase.IsValidFolder(Skills))
                AssetDatabase.CreateFolder("Assets/_MMF/Data", "EnemySkills");
            return new[]
            {
                Create("OfficeWorker", "上班族", Strategy.Basic, 3, 30, 1.5f, 1, 2, 1,
                    new Color(.32f, .47f, .92f), "Lunge"),
                Create("Intern", "实习生", Strategy.Swarm, 6, 8, 2.2f, .6f, 1, .5f,
                    new Color(.14f, .76f, .58f), "Bump"),
                Create("MiddleManager", "中层经理", Strategy.Tank, 1, 150, .8f, 1.5f, 8, 2,
                    new Color(.84f, .23f, .19f), "Slam")
            };
        }

        private static EnemyDefinition Create(string id, string title, Strategy policy, int count,
            int hp, float speed, float trigger, int truckDamage, float push, Color color, string move)
        {
            string path = Monsters + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (existing != null) return existing;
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
                obj.FindProperty("_travel").floatValue = policy == Strategy.Basic ? 1.2f : 0;
                obj.FindProperty("_drops").objectReferenceValue = drops;
                obj.FindProperty("_skill").objectReferenceValue = skill;
                if (policy == Strategy.Swarm)
                {
                    obj.FindProperty("_chaseStartDistance").floatValue = 12;
                    obj.FindProperty("_chaseStopDistance").floatValue = 16;
                }
                obj.ApplyModifiedPropertiesWithoutUndo();
                SaveNew(data, path);
                return data;
            }
            finally
            {
                if (!AssetDatabase.Contains(data)) UnityEngine.Object.DestroyImmediate(data);
            }
        }

        private static void SaveNew(ScriptableObject asset, string path)
        {
            if (System.IO.File.Exists(path)) throw new InvalidOperationException("已存在同名资产 " + path);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        internal static SkillDefinition BuildSkill(string id, string title, Strategy policy, float size)
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            skill.Id = "enemy_" + id.ToLowerInvariant();
            skill.DisplayName = title;
            AttackModule area;
            switch (policy)
            {
                case Strategy.Basic:
                    area = new LineThrustAttack { Length = size * .5f + Physics2D.defaultContactOffset * 4,
                        Width = size, MaxTargets = 1, Windup = .5f, ActiveTime = .15f, Recovery = .5f };
                    skill.Distance = 1.2f;
                    skill.Cooldown = 1.5f;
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
            area.MovePercent = 0;
            skill.BaseDamage = policy == Strategy.Tank ? 2 : 1;
            skill.SetAttack(area);
            SkillGraphMigration.Upgrade(skill);
            if (area is CircleAttack)
                skill.SetBinding(SkillDefinition.CoreLayoutId, area.ModuleId, BindingRules.Position);
            var release = skill.ReleaseFor(SkillKind.NormalAttack);
            skill.SetBoardPosition(SkillDefinition.CoreLayoutId, new Vector2(0, 150));
            skill.SetBoardPosition(release.ModuleId, new Vector2(390, 150));
            skill.SetBoardPosition(area.ModuleId, new Vector2(780, 150));
            var errors = SkillValidator.Validate(skill);
            if (errors.Count != 0) throw new InvalidOperationException(title + " " + string.Join(" / ", errors));
            return skill;
        }
    }
}
