using AbilityStudio.Model;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AbilityStudio.Editor
{
    /// <summary>Shared parameter controls for the Inspector and composition board.</summary>
    public static class SkillParameterFields
    {
        /// <summary>Creates controls over a serialized subtree; all edits use asset commands.</summary>
        public static VisualElement Create(SkillDefinition skill, string prefix)
        {
            var root = new VisualElement();
            if (prefix == "")
            {
                Text(root, skill, "displayName", "名称");
                Choice(root, skill, "attackMode", "攻击模式", "单攻击", "双攻击");
                AttackKey(root, skill, "normalKey", skill.DualAttack ? "普通攻击键位" : "攻击键位");
                if (skill.DualAttack) AttackKey(root, skill, "specialKey", "特殊攻击键位");
            }
            else
            {
                using var serialized = new SerializedObject(skill);
                var module = serialized.FindProperty(prefix)?.managedReferenceValue;
                if (module is AttackModule)
                {
                    Number(root, skill, prefix + ".settings.baseDamage", "基础伤害");
                    Number(root, skill, prefix + ".settings.cooldown", "冷却时间（秒）");
                    Number(root, skill, prefix + ".settings.distance", "最大施法距离（米）");
                    if (skill.AreaGraph)
                    {
                        Number(root, skill, prefix + ".windup", "前摇（秒）");
                        if (!(module is ProjectileAttack))
                        {
                            Number(root, skill, prefix + ".activeTime", "生效时长（秒）");
                            Integer(root, skill, prefix + ".maxTargets", "目标上限（0 不限）");
                        }
                        Number(root, skill, prefix + ".recovery", "后摇（秒）");
                        Number(root, skill, prefix + ".inputBuffer", "瞬发输入缓存（秒）");
                        if (!(module is ProjectileAttack) && !(module is ConeAttack)) Choice(root, skill, prefix + ".motion", "武器动作", "无", "砧板下砸", "砧板推击");
                        Number(root, skill, prefix + ".movePercent", "攻击移速（%）");
                        Number(root, skill, prefix + ".chargedDamagePercent", "蓄满伤害（%）");
                    }
                    Offset(root, skill, prefix + ".castOriginOffset");
                }
                bool inline = skill.IntegratedAttacks && module is AttackModule;
                bool charging = inline && ((AttackModule)module).IsCharged;
                if (module is AttackModule) Choice(root, skill, prefix + ".damageMode", "伤害结算", "默认基础伤害", "连接倍率节点");
                if (module is HitFeedbackEffect)
                {
                    Choice(root, skill, prefix + ".triggerMode", "触发方式", "每次命中", "每次攻击首次命中");
                    Number(root, skill, prefix + ".minInterval", "最短触发间隔（秒）");
                    if (module is PinchFeedback)
                    {
                        Number(root, skill, prefix + ".amount", "夹紧比例");
                        Number(root, skill, prefix + ".duration", "回弹时间（秒）");
                        Number(root, skill, prefix + ".deathTime", "消散时间（秒）");
                        Number(root, skill, prefix + ".distance", "弹开距离（米）");
                        Number(root, skill, prefix + ".height", "弹起高度（米）");
                        Number(root, skill, prefix + ".bodyStop", "夹柄顿帧（秒）");
                        Number(root, skill, prefix + ".stop", "夹头顿帧（秒）");
                        Number(root, skill, prefix + ".boostStop", "强化顿帧（秒）");
                        Number(root, skill, prefix + ".shake", "强化震幅（米）");
                        Asset(root, skill, prefix + ".body", "夹柄音", typeof(AudioClip));
                        Asset(root, skill, prefix + ".hit", "咬合音", typeof(AudioClip));
                        Asset(root, skill, prefix + ".crush", "强化音", typeof(AudioClip));
                    }
                    else if (module is CutFeedback)
                    {
                        Number(root, skill, prefix + ".flash", "受击闪白（秒）");
                        Number(root, skill, prefix + ".duration", "刀痕时间（秒）");
                        Number(root, skill, prefix + ".width", "刀痕宽度（米）");
                    }
                    else if (module is SliceFeedback)
                    {
                        Number(root, skill, prefix + ".distance", "单片分离距离（米）");
                        Number(root, skill, prefix + ".height", "弹起高度（米）");
                        Number(root, skill, prefix + ".spin", "旋转角度（度）");
                        Number(root, skill, prefix + ".duration", "消散时间（秒）");
                    }
                    else if (module is RecoilFeedback)
                    {
                        Number(root, skill, prefix + ".angle", "后仰角度（度）");
                        Number(root, skill, prefix + ".leanDuration", "后仰时间（秒）");
                        Number(root, skill, prefix + ".recoveryDuration", "回正时间（秒）");
                    }
                    else if (module is LaunchFeedback)
                    {
                        Choice(root, skill, prefix + ".distanceMode", "击飞方向及距离", "优先跟随击退", "独立径向扇飞");
                        Number(root, skill, prefix + ".distance", "独立飞行距离（米）");
                        Number(root, skill, prefix + ".minDistance", "起始飞行距离（米）", true);
                        Number(root, skill, prefix + ".minHeight", "起始高度（米）", true);
                        Number(root, skill, prefix + ".minDuration", "起始飞行时间（秒）", true);
                        Number(root, skill, prefix + ".minSpin", "起始旋转（度）", true);
                        Number(root, skill, prefix + ".spinDegrees", "空中旋转（度）");
                        Number(root, skill, prefix + ".bounceHeight", "落地弹高（米，0 关闭）");
                        Number(root, skill, prefix + ".bounceDuration", "回弹时间（秒）");
                        Number(root, skill, prefix + ".height", "弧顶高度（米）");
                        Number(root, skill, prefix + ".duration", "飞行时间（秒）");
                    }
                    else if (module is SquashFeedback)
                    {
                        Number(root, skill, prefix + ".minAmount", "起始压扁比例", true);
                        Number(root, skill, prefix + ".amount", "压扁比例（0–1）");
                        Number(root, skill, prefix + ".duration", "回弹时间（秒）");
                    }
                    else if (module is ImpactFeedback)
                    {
                        Number(root, skill, prefix + ".duration", "消散时间（秒）");
                    }
                    else if (module is HitStopFeedback)
                    {
                        Number(root, skill, prefix + ".minDuration", "起始停顿（秒）", true);
                        Number(root, skill, prefix + ".duration", "停顿时间（秒）");
                    }
                    else if (module is CameraShakeFeedback)
                    {
                        Number(root, skill, prefix + ".minStrength", "起始震动（米）", true);
                        Number(root, skill, prefix + ".strength", "震动强度（米）");
                        Number(root, skill, prefix + ".duration", "持续时间（秒）");
                        Number(root, skill, prefix + ".frequency", "震动频率（Hz）");
                    }
                    else if (module is HitVfxFeedback)
                    {
                        Asset(root, skill, prefix + ".prefab", "特效预制体", typeof(GameObject));
                        Number(root, skill, prefix + ".scale", "大小倍率");
                        Number(root, skill, prefix + ".lifetime", "存活时间（秒）");
                        var field = new Vector3Field("世界偏移") { name = prefix + ".offset" };
                        string feedbackId = ((HitVfxFeedback)module).ModuleId;
                        bool SameFeedback(SerializedObject so) => (so.FindProperty(prefix)?.managedReferenceValue as HitVfxFeedback)?.ModuleId == feedbackId;
                        field.SetValueWithoutNotify(((HitVfxFeedback)module).Offset);
                        field.RegisterValueChangedCallback(evt => { if (skill == null) return; using var so = new SerializedObject(skill); if (SameFeedback(so)) SkillAssetCommands.SetParameter(skill, prefix + ".offset", evt.newValue); });
                        field.schedule.Execute(() => { if (skill == null || IsEditing(field)) return; using var so = new SerializedObject(skill); if (SameFeedback(so)) field.SetValueWithoutNotify(so.FindProperty(prefix + ".offset").vector3Value); }).Every(150);
                        root.Add(field);
                        root.Add(new HelpBox("未指定预制体时不生成特效。请使用不带战斗逻辑的视觉预制体。", HelpBoxMessageType.Info));
                    }
                    else if (module is HitAudioFeedback)
                    {
                        Number(root, skill, prefix + ".minVolume", "起始音量", true);
                        Asset(root, skill, prefix + ".fullClip", "满蓄或满层音效", typeof(AudioClip));
                        Asset(root, skill, prefix + ".alternate", "轮换音效 2", typeof(AudioClip));
                        Asset(root, skill, prefix + ".third", "轮换音效 3", typeof(AudioClip));
                        Asset(root, skill, prefix + ".clip", "音效资源", typeof(AudioClip));
                        Number(root, skill, prefix + ".volume", "音量（0–1）");
                        Number(root, skill, prefix + ".pitch", "音调（0.1–3）");
                        root.Add(new HelpBox("未指定音效资源时不播放声音。", HelpBoxMessageType.Info));
                    }
                }
                else if (module is InstantRelease) Choice(root, skill, prefix + ".repeat", "输入方式", "按下释放", "按住连续释放");
                else if (module is ComboCounter)
                {
                    Integer(root, skill, prefix + ".limit", "层数上限");
                    Number(root, skill, prefix + ".timeout", "脱战清空（秒）");
                    Asset(root, skill, prefix + ".ready", "满层提示音", typeof(AudioClip));
                }
                else if (module is ComboFinisher)
                {
                    Number(root, skill, prefix + ".rangeBonus", "满层额外距离（米）");
                    Number(root, skill, prefix + ".angleBonus", "满层额外角度（度）");
                    int step = 0;
                    foreach (var key in new[] { "one", "two", "three", "four", "five" })
                        Number(root, skill, prefix + "." + key, (++step * 20) + "% 额外伤害");
                }
                else if (module is ChargeRelease) Number(root, skill, prefix + ".duration", "最长蓄力时间（秒）");
                else if (module is HealEffect)
                {
                    Choice(root, skill, prefix + ".mode", "治疗方式", "固定治疗量", "基础数值百分比", "目标最大生命值百分比");
                    Number(root, skill, prefix + ".amount", "治疗量／百分比（%）");
                    root.Add(new HelpBox("仅治疗范围内存活友方（含自身），不超过生命上限。百分比模式下 100 表示 100%。基础数值使用所属技能范围的基础伤害。", HelpBoxMessageType.Info));
                }
                else if (module is DamageEffect) Number(root, skill, prefix + ".multiplierPercent", "基础伤害倍率（%）");
                else if (module is PierceResponse)
                {
                    Integer(root, skill, prefix + ".count", "固定／蓄满穿透次数");
                    if (!skill.IntegratedAttacks) Integer(root, skill, prefix + ".minCount", "起始穿透次数（接比例）");
                    root.Add(new Label("命中上限为穿透次数加一"));
                }
                else if (module is GripMotion)
                {
                    Number(root, skill, prefix + ".openWidth", "张开宽度倍率");
                    Number(root, skill, prefix + ".settle", "收势时间（秒）");
                    Asset(root, skill, prefix + ".open", "张开音", typeof(AudioClip));
                    Asset(root, skill, prefix + ".extend", "伸出音", typeof(AudioClip));
                    Asset(root, skill, prefix + ".ready", "蓄满提示", typeof(AudioClip));
                    Asset(root, skill, prefix + ".miss", "空夹音", typeof(AudioClip));
                    Asset(root, skill, prefix + ".reel", "回拉音", typeof(AudioClip));
                }
                else if (module is GripMark) Number(root, skill, prefix + ".duration", "标记时间（秒）");
                else if (module is CrushEffect)
                {
                    Number(root, skill, prefix + ".tipDamage", "前端总伤害");
                    Number(root, skill, prefix + ".minDamage", "起始强化总伤害");
                    Number(root, skill, prefix + ".fullDamage", "满蓄强化总伤害");
                }
                else if (module is SwingMotion)
                {
                    Choice(root, skill, prefix + ".shape", "内置外观", "平底锅", "菜刀");
                    Asset(root, skill, prefix + ".sprite", "自定义武器图片", typeof(Sprite));
                    Number(root, skill, prefix + ".scale", "外观倍率");
                    Number(root, skill, prefix + ".reach", "接触位置（0–1）");
                    Choice(root, skill, prefix + ".alternate", "挥击方向", "固定", "左右交替");
                    Number(root, skill, prefix + ".settle", "收势时间（秒）");
                }
                else if (module is SwingAudio || module is SwingCharge)
                {
                    if (module is SwingCharge)
                    {
                        Number(root, skill, prefix + ".pullback", "后拉角度（度）");
                        Number(root, skill, prefix + ".flash", "高光时间（秒）");
                    }
                    Asset(root, skill, prefix + ".clip", module is SwingCharge ? "蓄满提示音" : "破风声", typeof(AudioClip));
                    Number(root, skill, prefix + ".volume", "音量（0–1）");
                    Number(root, skill, prefix + ".pitch", "音调（0.1–3）");
                }
                else if (module is ProjectileLook)
                {
                    Asset(root, skill, prefix + ".sprite", "水平向右图片（默认叉子）", typeof(Sprite));
                    Number(root, skill, prefix + ".scale", "外观倍率");
                    Number(root, skill, prefix + ".angle", "朝向偏移（度）");
                    Number(root, skill, prefix + ".spin", "旋转（度/秒）");
                }
                else if (module is ProjectileTrail || module is SwingTrail)
                {
                    if (module is ProjectileTrail) Number(root, skill, prefix + ".length", "长度（米）");
                    Number(root, skill, prefix + ".width", "宽度（米）");
                    Number(root, skill, prefix + (module is SwingTrail ? ".duration" : ".fade"), "消散时间（秒）");
                    var field = new UnityEditor.UIElements.ColorField("颜色") { name = prefix + ".tint" };
                    string id = ((SkillModule)module).ModuleId;
                    bool Matches(SerializedObject so) => (so.FindProperty(prefix)?.managedReferenceValue as SkillModule)?.ModuleId == id;
                    field.SetValueWithoutNotify(serialized.FindProperty(prefix + ".tint").colorValue);
                    field.RegisterValueChangedCallback(evt => { if (skill == null) return; using var so = new SerializedObject(skill); if (Matches(so)) SkillAssetCommands.SetParameter(skill, field.name, evt.newValue); });
                    field.schedule.Execute(() => { if (skill == null || IsEditing(field)) return; using var so = new SerializedObject(skill); if (Matches(so)) field.SetValueWithoutNotify(so.FindProperty(field.name).colorValue); }).Every(150);
                    root.Add(field);
                }
                else if (module is ProjectileChargePose)
                {
                    Number(root, skill, prefix + ".pullback", "蓄力后拉（米）");
                    Number(root, skill, prefix + ".glow", "高光强度（0–1）");
                }
                else if (module is ProjectileReady || module is ProjectileLaunchSound)
                {
                    Asset(root, skill, prefix + ".clip", "音效资源", typeof(AudioClip));
                    Number(root, skill, prefix + ".volume", "音量（0–1）");
                    Number(root, skill, prefix + ".pitch", "音调（0.1–3）");
                    if (module is ProjectileReady) Number(root, skill, prefix + ".duration", "闪光时间（秒）");
                }
                else if (module is ProjectileSkewer)
                {
                    Number(root, skill, prefix + ".spacing", "串烧间距（米）");
                    Number(root, skill, prefix + ".distance", "惯性距离（米）");
                    Number(root, skill, prefix + ".duration", "消散时间（秒）");
                }
                else if (module is ChainResponse)
                { Integer(root, skill, prefix + ".count", "连锁次数"); Number(root, skill, prefix + ".distance", "搜索距离（米）"); }
                else if (module is ReturnResponse) Number(root, skill, prefix + ".speedMultiplier", "返回速度倍率");
                else if (module is SkillEndpointPosition)
                    Number(root, skill, prefix + ".distance", "终点距离（米）");
                else if (module is SelfPosition) root.Add(new Label("施法时的玩家位置"));
                else if (module is MousePosition) root.Add(new Label("施法时的鼠标地面位置"));
                else if (module is ProjectileAttack)
                {
                    Choice(root, skill, prefix + ".aimMode", "瞄准时点", "按下锁定", "出手跟随鼠标");
                    Choice(root, skill, prefix + ".targetMode", "伤害权限", "随角色位置", "发射时锁定");
                    if (!skill.IntegratedAttacks)
                    {
                        Number(root, skill, prefix + ".minSpeed", "起始弹速（米/秒）", true);
                        Number(root, skill, prefix + ".minRange", "起始射程（米）", true);
                        Number(root, skill, prefix + ".minSize", "起始半径（米）", true);
                    }
                    Number(root, skill, prefix + ".speed", "固定／蓄满弹速（米/秒）");
                    Number(root, skill, prefix + ".range", "距离（米）");
                    Number(root, skill, prefix + ".size", "投射物尺寸（半径，米）");
                    root.Q<FloatField>(prefix + ".size").tooltip = "同时控制投射物外观和碰撞半径；例如 0.5 米对应直径 1 米。修改后对新发射的投射物生效。";
                }
                else if (module is ConeAttack)
                {
                    Choice(root, skill, prefix + ".priority", "目标优先级", "最近距离", "瞄准方向优先");
                    if (!inline || charging) Number(root, skill, prefix + ".minRange", inline ? "起始距离（米）" : "蓄力最短距离（米）", !inline);
                    Number(root, skill, prefix + ".range", inline ? (charging ? "蓄满距离（米）" : "距离（米）") : "固定／最远距离（米）");
                    Choice(root, skill, prefix + ".aimMode", "瞄准时点", "按下锁定", "出手跟随鼠标");
                    if (!inline) Number(root, skill, prefix + ".minAngle", "起始角度（度）", true, BindingRules.AngleCharge);
                    Number(root, skill, prefix + ".angleDegrees", "固定／蓄满角度（度）");
                }
                else if (module is LineThrustAttack)
                {
                    Number(root, skill, prefix + ".length", inline ? (charging ? "蓄满长度（米）" : "长度（米）") : "固定／最长长度（米）");
                    if (!inline || charging) Number(root, skill, prefix + ".minLength", inline ? "起始长度（米）" : "蓄力最短长度（米）", !inline);
                    Choice(root, skill, prefix + ".aimMode", "瞄准时机", "释放时", "首次判定时");
                    Choice(root, skill, prefix + ".priority", "目标优先级", "距离最近", "瞄准线优先，前排阻挡");
                    if (!inline) Number(root, skill, prefix + ".minWidth", "起始宽度（米）", true, BindingRules.WidthCharge);
                    Number(root, skill, prefix + ".tipLength", "前端区域长度（米）");
                    Number(root, skill, prefix + ".width", "宽度（米）");
                }
                else if (module is CircleAttack)
                {
                    Number(root, skill, prefix + ".radius", inline ? (charging ? "蓄满半径（米）" : "半径（米）") : "固定／最大半径（米）");
                    if (!inline || charging) Number(root, skill, prefix + ".minRadius", inline ? "起始半径（米）" : "蓄力最小半径（米）", !inline);
                }
                else if (module is SlowEffect)
                {
                    Number(root, skill, prefix + ".reductionPercent", "减速比例（%）");
                    Number(root, skill, prefix + ".duration", "减速时间（秒）");
                }
                else if (module is BleedEffect)
                {
                    Number(root, skill, prefix + ".damagePerSecond", "每秒流血伤害");
                    Number(root, skill, prefix + ".duration", "流血时间（秒）");
                }
                else if (module is StunEffect)
                {
                    Number(root, skill, prefix + ".minDuration", "起始眩晕（秒）", true);
                    Number(root, skill, prefix + ".duration", "眩晕时间（秒）");
                }
                else if (module is KnockbackEffect)
                {
                    Number(root, skill, prefix + ".minDistance", "起始击退距离（米）", true);
                    Number(root, skill, prefix + ".distance", "击退距离（米）");
                    Number(root, skill, prefix + ".duration", "击退时间（秒）");
                    Choice(root, skill, prefix + ".directionMode", "击退方向", "远离角色", "出手瞄准方向");
                    Choice(root, skill, prefix + ".easing", "速度曲线", "平滑", "爆发减速");
                }
                else if (module is PullEffect)
                {
                    Choice(root, skill, prefix + ".grip", "拉拽方式", "普通", "沿出手方向夹回");
                    Number(root, skill, prefix + ".buffer", "夹回末段缓存（秒）");
                    Number(root, skill, prefix + ".stopDistance", "目的地间距（米）");
                    Number(root, skill, prefix + ".duration", "拉拽时间（秒）");
                }
            }
            return root;
        }
        private static void AttackKey(VisualElement root, SkillDefinition skill, string path, string label)
        {
            var keys = (SkillInputKey[])System.Enum.GetValues(typeof(SkillInputKey));
            var choices = new System.Collections.Generic.List<string>();
            foreach (var key in keys) choices.Add(key == SkillInputKey.MouseLeft ? "鼠标左键" : key == SkillInputKey.MouseRight ? "鼠标右键" : key == SkillInputKey.MouseMiddle ? "鼠标中键" : key.ToString().Replace("Digit", ""));
            var field = new DropdownField(label, choices, 0) { name = path };
            void Refresh()
            {
                if (skill == null || IsEditing(field)) return;
                using var so = new SerializedObject(skill);
                field.SetValueWithoutNotify(choices[Mathf.Clamp(so.FindProperty(path).intValue, 0, choices.Count - 1)]);
            }
            Refresh(); field.RegisterValueChangedCallback(evt => SkillAssetCommands.SetParameter(skill, path, choices.IndexOf(evt.newValue)));
            field.schedule.Execute(Refresh).Every(150); root.Add(field);
        }
        private static void Offset(VisualElement root, SkillDefinition skill, string path)
        {
            var field = new Vector2Field("施法偏移（XY）") { name = path };
            using var initial = new SerializedObject(skill);
            string ownerPath = path.Substring(0, path.LastIndexOf('.'));
            string ownerId = (initial.FindProperty(ownerPath)?.managedReferenceValue as SkillModule)?.ModuleId;
            bool SameOwner(SerializedObject so) => (so.FindProperty(ownerPath)?.managedReferenceValue as SkillModule)?.ModuleId == ownerId;
            void Refresh()
            {
                if (skill == null || IsEditing(field)) return;
                using var so = new SerializedObject(skill); if (SameOwner(so)) field.SetValueWithoutNotify(so.FindProperty(path).vector3Value);
            }
            Refresh(); field.RegisterValueChangedCallback(evt =>
            {
                if (skill == null) return;
                using var so = new SerializedObject(skill);
                if (SameOwner(so)) SkillAssetCommands.SetParameter(skill, path, new Vector3(evt.newValue.x, evt.newValue.y, 0));
            });
            field.schedule.Execute(Refresh).Every(150); root.Add(field);
        }
        private static void Asset(VisualElement root, SkillDefinition skill, string path, string label, System.Type type)
        {
            var field = new UnityEditor.UIElements.ObjectField(label) { name = path, objectType = type, allowSceneObjects = false };
            using var initial = new SerializedObject(skill);
            string ownerPath = path.Substring(0, path.LastIndexOf('.'));
            string ownerId = (initial.FindProperty(ownerPath)?.managedReferenceValue as SkillModule)?.ModuleId;
            bool SameOwner(SerializedObject so) => (so.FindProperty(ownerPath)?.managedReferenceValue as SkillModule)?.ModuleId == ownerId;
            void Refresh() { if (skill == null || IsEditing(field)) return; using var so = new SerializedObject(skill); if (SameOwner(so)) field.SetValueWithoutNotify(so.FindProperty(path).objectReferenceValue); }
            field.RegisterValueChangedCallback(evt => { if (skill == null) return; using var so = new SerializedObject(skill); if (SameOwner(so)) SkillAssetCommands.SetParameter(skill, path, evt.newValue); });
            Refresh(); field.schedule.Execute(Refresh).Every(150); root.Add(field);
        }
        private static void Choice(VisualElement root, SkillDefinition skill, string path, string label, params string[] choices)
        {
            var field = new DropdownField(label, new System.Collections.Generic.List<string>(choices), 0) { name = path };
            string OwnerId()
            {
                if (skill == null || !path.Contains(".")) return null;
                using var serialized = new SerializedObject(skill);
                return (serialized.FindProperty(path.Substring(0, path.LastIndexOf('.')))?.managedReferenceValue as SkillModule)?.ModuleId;
            }
            var ownerId = OwnerId();
            void Refresh()
            {
                if (skill == null || IsEditing(field) || OwnerId() != ownerId) return;
                using var serialized = new SerializedObject(skill); var property = serialized.FindProperty(path);
                if (property != null) field.SetValueWithoutNotify(choices[Mathf.Clamp(property.intValue, 0, choices.Length - 1)]);
            }
            Refresh(); field.RegisterValueChangedCallback(evt =>
            { if (skill != null && OwnerId() == ownerId) SkillAssetCommands.SetParameter(skill, path, System.Array.IndexOf(choices, evt.newValue)); });
            field.schedule.Execute(Refresh).Every(150); root.Add(field);
        }
        private static void Integer(VisualElement root, SkillDefinition skill, string path, string label)
        {
            var field = new IntegerField(label) { name = path, isDelayed = true };
            string OwnerId()
            {
                if (skill == null) return null;
                using var serialized = new SerializedObject(skill);
                return (serialized.FindProperty(path.Substring(0, path.LastIndexOf('.')))?.managedReferenceValue as SkillModule)?.ModuleId;
            }
            var ownerId = OwnerId();
            void Refresh()
            {
                if (skill == null || IsEditing(field) || OwnerId() != ownerId) return;
                using var serialized = new SerializedObject(skill);
                var property = serialized.FindProperty(path);
                if (property != null) field.SetValueWithoutNotify(property.intValue);
            }
            Refresh();
            field.RegisterValueChangedCallback(evt => { if (skill != null && OwnerId() == ownerId) SkillAssetCommands.SetParameter(skill, path, evt.newValue); });
            field.schedule.Execute(Refresh).Every(150); root.Add(field);
        }
        private static void Number(VisualElement root, SkillDefinition skill, string path, string label, bool chargeOnly = false, string input = BindingRules.Charge)
        {
            var field = new FloatField(label) { name = path, isDelayed = true };
            string OwnerId()
            {
                if (skill == null || !path.Contains(".")) return null;
                using var serialized = new SerializedObject(skill);
                return (serialized.FindProperty(path.Substring(0, path.LastIndexOf('.')))?.managedReferenceValue as SkillModule)?.ModuleId;
            }
            var ownerId = OwnerId();
            bool CanEdit() => !chargeOnly || (skill != null &&
                (skill.BindingSource(ownerId, BindingRules.Combo) != null ||
                 skill.FindModule(skill.BindingSource(ownerId, input)) is ChargeRelease && skill.BindingOutput(ownerId, input) == BindingRules.Charge));
            field.labelElement.enableRichText = true;
            void Refresh()
            {
                bool allowed = CanEdit();
                field.SetEnabled(allowed);
                field.label = allowed ? label : "<s>" + label + "</s>";
                field.tooltip = !allowed ? "接入对应比例后可修改，断开连接会保留当前值。" : "";
                if (skill == null || (allowed && IsEditing(field)) || OwnerId() != ownerId) return;
                using var serialized = new SerializedObject(skill);
                var property = serialized.FindProperty(path);
                if (property != null) field.SetValueWithoutNotify(property.floatValue);
            }
            Refresh();
            field.RegisterValueChangedCallback(evt =>
            {
                if (skill != null && OwnerId() == ownerId && CanEdit()) SkillAssetCommands.SetParameter(skill, path, evt.newValue);
                else Refresh();
            });
            field.schedule.Execute(Refresh).Every(150);
            root.Add(field);
        }
        private static void Text(VisualElement root, SkillDefinition skill, string path, string label)
        {
            var field = new TextField(label) { name = path, isDelayed = true };
            field.SetValueWithoutNotify(skill.DisplayName);
            field.RegisterValueChangedCallback(evt => SkillAssetCommands.SetParameter(skill, path, evt.newValue));
            field.schedule.Execute(() => { if (skill != null && !IsEditing(field)) field.SetValueWithoutNotify(skill.DisplayName); }).Every(150);
            root.Add(field);
        }
        private static bool IsEditing(VisualElement field) =>
            field.focusController?.focusedElement is VisualElement focused && (focused == field || field.Contains(focused));
    }
}








