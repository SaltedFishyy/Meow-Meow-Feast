using System.Linq;
using AbilityStudio.Editor;
using AbilityStudio.Model;
using MMF.Data;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Edits combat definitions and opens their independent Ability Studio graphs.</summary>
    public sealed class EnemyWorkshopWindow : EditorWindow
    {
        private static readonly string[] Tabs = { "基础属性", "行为 AI", "攻击技能", "掉落" };
        private EnemyDefinition[] _assets;
        [SerializeField] private EnemyDefinition _selected;
        [SerializeField] private int _tab;
        private string _search = "";
        private Vector2 _scroll;

        [MenuItem("MMF/敌人工坊")]
        private static void Open()
        {
            GetWindow<EnemyWorkshopWindow>("敌人工坊").minSize = new Vector2(560, 360);
        }

        private void OnEnable() => Refresh();
        private void OnProjectChange() => Refresh();
        private void Refresh()
        {
            _assets = AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyPresets.Monsters.TrimEnd('/') })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null).OrderBy(asset => asset.Policy).ToArray();
            if (_selected == null) _selected = _assets.FirstOrDefault();
            Repaint();
        }

        private void OnGUI()
        {
            using var horizontal = new EditorGUILayout.HorizontalScope();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(148)))
            {
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                foreach (var asset in _assets)
                {
                    if (!(asset.Title ?? "").Contains(_search) && !asset.name.ToLowerInvariant().Contains(_search.ToLowerInvariant())) continue;
                    if (GUILayout.Toggle(asset == _selected, asset.Title, "Button", GUILayout.Height(28)) && _selected != asset)
                    {
                        _selected = asset;
                        _scroll = Vector2.zero;
                    }
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("补齐预设") && !EditorApplication.isPlaying)
                {
                    EnemyPresets.Ensure();
                    Refresh();
                }
            }
            if (_selected == null) return;
            using var right = new EditorGUILayout.VerticalScope();
            EditorGUILayout.LabelField(_selected.Title + "    " + _selected.name, EditorStyles.boldLabel);
            _tab = GUILayout.Toolbar(_tab, Tabs);
            using var scroll = new EditorGUILayout.ScrollViewScope(_scroll);
            _scroll = scroll.scrollPosition;
            using var data = new SerializedObject(_selected);
            void Field(string property, string label) =>
                EditorGUILayout.PropertyField(data.FindProperty(property), new GUIContent(label), true);
            switch (_tab)
            {
                case 0:
                    Field("_title", "名称");
                    Field("_count", "数量（下次 Play）");
                    Field("_health", "血量（下次出生）");
                    Field("_size", "体型（下次出生）");
                    Field("_color", "占位颜色（下次出生）");
                    Field("_speed", "移动速度");
                    Field("_respawnDelay", "重生等待（秒）");
                    Field("_immovable", "免疫击退与拉拽");
                    break;
                case 1:
                    Field("_strategy", "寻敌策略");
                    if (_selected.Policy != EnemyDefinition.Strategy.Tank)
                    {
                        Field("_chaseStartDistance", "感知距离");
                        Field("_chaseStopDistance", "放弃追击距离");
                    }
                    if (_selected.Policy == EnemyDefinition.Strategy.Basic)
                    {
                        Field("_lockSeconds", "锁定时间（秒）");
                        Field("_quietSeconds", "转移前停手（秒）");
                    }
                    Field("_leftEndProbability", "去车尾概率（下次出生）");
                    Field("_truckWaitMin", "车边最短等待（秒）");
                    Field("_truckWaitMax", "车边最长等待（秒）");
                    if (_selected.Policy != EnemyDefinition.Strategy.Tank)
                    {
                        Field("_wanderMin", "最短游荡（秒）");
                        Field("_wanderMax", "最长游荡（秒）");
                        Field("_wanderNear", "最近游荡距离");
                        Field("_wanderFar", "最远游荡距离");
                    }
                    break;
                case 2:
                    Field("_attackGap", "公共攻击间隔（秒）");
                    Field("_warningFlashes", "前摇闪烁次数（0 用默认值）");
                    Field("_truckSlot", "打车使用技能");
                    Field("_truckRange", "打车触发距离");
                    Field("_truckDamage", "打车伤害");
                    if (_selected.Policy == EnemyDefinition.Strategy.Swarm)
                        Field("_rushLimit", "每名玩家同时遭受冲撞上限");
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("技能 A · 近身", EditorStyles.boldLabel);
                    Field("_attackRange", "触发距离上限（边到边）");
                    Field("_pushScale", "击退玩家倍率");
                    Field("_trackSeconds", "前摇内追踪（秒）");
                    Field("_skill", "技能 A 资产");
                    DrawSkill(_selected.Skill);
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("技能 B · 中距离", EditorStyles.boldLabel);
                    Field("_rangeB", "触发距离上限（边到边）");
                    Field("_pushScaleB", "击退玩家倍率");
                    Field("_skillB", "技能 B 资产");
                    if (_selected.RangeB <= _selected.AttackRange)
                        EditorGUILayout.HelpBox("技能 B 的距离上限需大于技能 A。", MessageType.Warning);
                    if (_selected.SkillB?.Attack is LineThrustAttack line)
                    {
                        bool wave = _selected.Policy == EnemyDefinition.Strategy.Tank;
                        float travel = wave ? line.Length : line.Settings.Distance;
                        EditorGUILayout.LabelField(wave ? "传播距离（矩形长度）" : "前冲距离（节点距离）", travel.ToString("0.##"));
                        if (line.ActiveTime > 0)
                        {
                            float speed = travel / line.ActiveTime;
                            EditorGUILayout.LabelField("速度（单位/秒）", _selected.Policy == EnemyDefinition.Strategy.Swarm
                                ? $"{_selected.Speed:0.##} → {2 * speed - _selected.Speed:0.##}" : speed.ToString("0.##"));
                        }
                    }
                    DrawSkill(_selected.SkillB);
                    break;
                case 3:
                    using (new EditorGUI.DisabledScope(true)) Field("_drops", "独立掉落表");
                    if (_selected.Drops != null)
                    {
                        using var drops = new SerializedObject(_selected.Drops);
                        EditorGUILayout.PropertyField(drops.FindProperty("_entries"), new GUIContent("单项掉落概率"), true);
                        EditorGUILayout.PropertyField(drops.FindProperty("_scatterRadius"), new GUIContent("散开半径"));
                        Save(drops);
                    }
                    break;
            }
            Save(data);
        }

        private static void Save(SerializedObject data)
        {
            if (data.ApplyModifiedProperties()) AssetDatabase.SaveAssetIfDirty(data.targetObject);
        }

        private static void DrawSkill(SkillDefinition skill)
        {
            if (skill == null || skill.Attack == null) return;
            var a = skill.Attack;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("对玩家伤害", a.Settings.BaseDamage.ToString("0.##"));
            EditorGUILayout.LabelField("完整周期", $"{a.Windup + a.ActiveTime + a.Recovery + a.Settings.Cooldown:0.##} 秒");
            EditorGUILayout.HelpBox("伤害、范围和各阶段时长在技能画板中调整。在 Playground 开启敌人可测试完整攻击。", MessageType.Info);
            using var row = new EditorGUILayout.HorizontalScope();
            if (GUILayout.Button("打开技能画板")) SkillBoardWindow.OpenSkill(skill);
            if (GUILayout.Button("技能预览")) PlaygroundWindow.OpenSkill(skill);
        }
    }
}
