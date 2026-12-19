using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
namespace AbilityStudio.Model
{
    /// <summary>Checks the implemented vertical slice; unsupported modules are rejected explicitly.</summary>
    public static class SkillValidator
    {
        /// <summary>Returns actionable errors. An empty list permits casting.</summary>
        public static IReadOnlyList<string> Validate(SkillDefinition skill)
        {
            var errors = new List<string>();
            if (skill == null) { errors.Add("请选择技能资产。"); return errors; }
            if (!skill.HasCore) errors.Add("缺少技能基础，请从模块库重新添加并连接后再释放。");
            if (!System.Enum.IsDefined(typeof(SkillKind), skill.Kind)) errors.Add("请选择有效的技能类型。");
            if (skill.SchemaVersion != 1) errors.Add("不支持此技能数据版本。");
            if (string.IsNullOrEmpty(skill.Id) || !Regex.IsMatch(skill.Id, "^[a-z][a-z0-9_]*$")) errors.Add("标识只能使用小写英文字母、数字和下划线，且须以字母开头。");
            if (!skill.AreaGraph && !NonNegative(skill.Cooldown)) errors.Add("冷却时间必须是有限的非负数。");
            if (!skill.AreaGraph && !NonNegative(skill.BaseDamage)) errors.Add("伤害必须是有限的非负数。");
            if (!skill.AreaGraph && !Positive(skill.Distance)) errors.Add("最大施法距离必须是有限正数。");
            if (skill.AreaGraph && (skill.AttackMode < 0 || skill.AttackMode > 1)) errors.Add("请选择单攻击或双攻击。");
            if (!System.Enum.IsDefined(typeof(SkillInputKey), skill.NormalKey) || !System.Enum.IsDefined(typeof(SkillInputKey), skill.SpecialKey)) errors.Add("请选择有效键位。");
            if (skill.DualAttack && skill.NormalKey == skill.SpecialKey) errors.Add("普通攻击和特殊攻击不能使用相同键位。");
            var offset = skill.CastOriginOffset;
            if (!skill.AreaGraph && (!Finite(offset.x) || !Finite(offset.y) || !Finite(offset.z))) errors.Add("施法偏移必须是有限数值。");
            if (!skill.Attacks.Any()) errors.Add("请从模块库添加技能范围后再施法。");
            foreach (var release in skill.IntegratedAttacks ? System.Array.Empty<ReleaseModule>() : skill.Releases)
            {
                if (!skill.AreaGraph && skill.WeaponMode && release != null && (!NonNegative(release.BaseDamage) || !NonNegative(release.Cooldown) || !Positive(release.Distance))) errors.Add("释放节点的伤害、冷却须为非负数，施法距离须为正数。");
                if (release is ChargeRelease charge) { if (!Positive(charge.Duration)) errors.Add("最长蓄力时间必须是有限正数。"); }
                else if (release is InstantRelease instant && (instant.Repeat < 0 || instant.Repeat > 1 ||
                    instant.Repeat == 1 && skill.BindingOutput(instant.ModuleId, BindingRules.Trigger) == BindingRules.Special))
                    errors.Add("按住连续释放仅支持普通攻击。");
                else if (!(release is InstantRelease)) errors.Add("不支持的释放方式。");
            }
            foreach (var attack in skill.Attacks)
            {
                if (skill.AreaGraph && attack != null)
                {
                    if (!NonNegative(attack.Windup) || !NonNegative(attack.ActiveTime) || !NonNegative(attack.Recovery) ||
                        !NonNegative(attack.MovePercent) || !NonNegative(attack.ChargedDamagePercent) || attack.MaxTargets < 0)
                        errors.Add("攻击时长、移速比例、蓄力倍率和目标数须为有限非负数。");
                    if (!NonNegative(attack.InputBuffer) || attack.Motion < 0 || attack.Motion > 2)
                        errors.Add("输入缓存须为有限非负数，请选择有效武器动作。");
                    var local = attack.CastOriginOffset;
                    if (!NonNegative(attack.Settings.BaseDamage) || !NonNegative(attack.Settings.Cooldown) || !Positive(attack.Settings.Distance) || !Finite(local.x) || !Finite(local.y) || !Finite(local.z)) errors.Add("范围节点的伤害、冷却须为非负数，最大施法距离须为正数，偏移须为有限数值。");
                }
                if (skill.IntegratedAttacks && attack != null)
                {
                    if (attack.ReleaseMode < 0 || attack.ReleaseMode > 1) errors.Add("请选择瞬发或蓄力。");
                    if (!NonNegative(attack.Settings.BaseDamage) || !NonNegative(attack.Settings.Cooldown) || !Positive(attack.Settings.Distance) || (attack.IsCharged && !Positive(attack.Settings.Duration))) errors.Add("攻击伤害与冷却须为非负数，施法距离与蓄满时间须为正数。");
                }
                if (attack != null && !System.Enum.IsDefined(typeof(DamageMode), attack.DamageMode)) errors.Add("请选择有效的伤害结算方式。");
                if (attack is ProjectileAttack p)
                {
                    if (p.AimMode < 0 || p.AimMode > 1 || p.TargetMode < 0 || p.TargetMode > 1) errors.Add("投射物瞄准或目标规则无效。");
                    if (skill.BindingSource(p.ModuleId, BindingRules.Charge) is string chargeId)
                    {
                        if (chargeId != (skill.WeaponMode ? skill.ReleaseForAttack(p) : skill.ActiveRelease)?.ModuleId)
                            errors.Add("弹道比例须来自本次攻击的蓄力释放。");
                        if (!Positive(p.MinSpeed) || p.MinSpeed > p.Speed || !Positive(p.MinRange) || p.MinRange > p.Range ||
                            !Positive(p.MinSize) || p.MinSize > p.Size) errors.Add("起始弹速、射程与半径须为正数且不超过蓄满值。");
                    }
                    if (!Positive(p.Speed) || !Positive(p.Range) || !Positive(p.Size)) errors.Add("投射物速度、距离和尺寸（半径）必须是有限正数。");
                }
                else if (attack is CircleAttack circle)
                {
                    if ((skill.IntegratedAttacks ? circle.IsCharged : skill.BindingSource(circle.ModuleId, BindingRules.Charge) != null) && (!Positive(circle.MinRadius) || circle.MinRadius > circle.Radius)) errors.Add("蓄力最小半径必须为正数且不超过最大半径。");
                    if (!Positive(circle.Radius)) errors.Add("圆形范围半径必须是有限正数。");
                }
                else if (attack is ConeAttack cone)
                {
                    if (cone.Priority < 0 || cone.Priority > 1) errors.Add("扇形目标优先级无效。");
                    if (skill.FindModule(skill.BindingSource(cone.ModuleId, BindingRules.Spend)) is ComboFinisher finisher)
                    {
                        if (cone.AngleDegrees + finisher.AngleBonus > 360 || !Finite(cone.Range + finisher.RangeBonus) ||
                            !Finite(cone.Settings.BaseDamage + finisher.Five)) errors.Add("收割角度不得超过 360°，距离和伤害不能溢出。");
                        if (skill.Responses.Any(r => r is ComboCounter && skill.BindingSource(r.ModuleId, BindingRules.Swing) == cone.ModuleId))
                            errors.Add("同一个扇形不能同时积累和消耗连击。");
                    }
                    if (cone.AimMode < 0 || cone.AimMode > 1) errors.Add("扇形瞄准时点无效。");
                    var cast = (skill.WeaponMode ? skill.ReleaseForAttack(cone) : skill.ActiveRelease)?.ModuleId;
                    if (skill.BindingSource(cone.ModuleId, BindingRules.AngleCharge) is string angleSource)
                    {
                        if (angleSource != cast) errors.Add("角度比例须来自本次扇形攻击的蓄力释放。");
                        if (!Positive(cone.MinAngle) || cone.MinAngle > cone.AngleDegrees) errors.Add("起始角度须为正数且不超过蓄满角度。");
                    }
                    if (skill.BindingSource(cone.ModuleId, BindingRules.Charge) is string reachSource && reachSource != cast)
                        errors.Add("距离比例须来自本次扇形攻击的蓄力释放。");
                    if ((skill.IntegratedAttacks ? cone.IsCharged : skill.BindingSource(cone.ModuleId, BindingRules.Charge) != null) && (!Positive(cone.MinRange) || cone.MinRange > cone.Range)) errors.Add("蓄力最短距离必须为正数且不超过最大距离。");
                    if (!Positive(cone.Range) || !Positive(cone.AngleDegrees) || cone.AngleDegrees > 360) errors.Add("扇形距离必须为正数，角度须大于 0 且不超过 360 度。");
                }
                else if (attack is LineThrustAttack rectangle)
                {
                    var branch = (skill.WeaponMode ? skill.ReleaseForAttack(rectangle) : skill.ActiveRelease)?.ModuleId;
                    if (skill.BindingSource(rectangle.ModuleId, BindingRules.WidthCharge) is string widthId &&
                        (widthId != branch || !Positive(rectangle.MinWidth) || rectangle.MinWidth > rectangle.Width))
                        errors.Add("宽度比例须来自本分支，起始宽度须为正数且不超过最终宽度。");
                    if (skill.BindingSource(rectangle.ModuleId, BindingRules.Charge) is string lengthId && lengthId != branch)
                        errors.Add("长度比例须来自本分支。");
                    if (rectangle.AimMode < 0 || rectangle.AimMode > 1 || rectangle.Priority < 0 || rectangle.Priority > 1 ||
                        rectangle.Priority == 1 && rectangle.MaxTargets != 1) errors.Add("请检查长方形瞄准方式，前排阻挡仅适用于单目标。");
                    if (!Positive(rectangle.TipLength)) errors.Add("前端区域长度必须是有限正数。");
                    if ((skill.IntegratedAttacks ? rectangle.IsCharged : skill.BindingSource(rectangle.ModuleId, BindingRules.Charge) != null) && (!Positive(rectangle.MinLength) || rectangle.MinLength > rectangle.Length)) errors.Add("最短长度必须为正数且不超过最长长度。");
                    if (!Positive(rectangle.Length) || !Positive(rectangle.Width)) errors.Add("长方形长度和宽度必须是有限正数。");
                }
                else errors.Add("攻击模块缺失或不受支持。");
            }
            foreach (var position in skill.Positions)
            {
                if (position is SkillEndpointPosition endpoint) { if (!Positive(endpoint.Distance)) errors.Add("终点距离必须是有限正数。"); }
                else if (!(position is SelfPosition) && !(position is MousePosition)) errors.Add("位置来源缺失或不受支持。");
            }
            var visuals = new HashSet<(string, System.Type)>();
            bool Sound(float gain, float pitch) => NonNegative(gain) && gain <= 1 && Finite(pitch) && pitch >= .1f && pitch <= 3;
            foreach (var response in skill.Responses)
            {
                if (response is PierceResponse pierce)
                {
                    if (pierce.Count < 1 || pierce.Count > 64) errors.Add("穿透次数必须为 1 到 64 的整数。");
                    if (skill.BindingSource(pierce.ModuleId, BindingRules.Charge) is string chargeId)
                    {
                        if (pierce.MinCount < 0 || pierce.MinCount > pierce.Count) errors.Add("起始穿透次数须在 0 和蓄满次数之间。");
                        if (skill.FindModule(skill.BindingSource(pierce.ModuleId, BindingRules.Projectile)) is ProjectileAttack owner &&
                            chargeId != (skill.WeaponMode ? skill.ReleaseForAttack(owner) : skill.ActiveRelease)?.ModuleId)
                            errors.Add("穿透比例须来自对应投射物的蓄力释放。");
                    }
                }
                else if (response is ComboFinisher finish)
                {
                    if (!NonNegative(finish.RangeBonus) || !NonNegative(finish.AngleBonus) || !NonNegative(finish.One) ||
                        !NonNegative(finish.Two) || !NonNegative(finish.Three) || !NonNegative(finish.Four) || !NonNegative(finish.Five))
                        errors.Add("收割的额外距离、角度与各档伤害必须为有限非负值。");
                }
                else if (response is GripMotion jaws)
                {
                    var owner = skill.BindingSource(jaws.ModuleId, BindingRules.Grip);
                    if (!Positive(jaws.OpenWidth) || !Positive(jaws.Settle) || owner != null && !visuals.Add((owner, jaws.GetType())))
                        errors.Add("张开倍率与收势时间须为正数，同一长方形只接一个伸缩动作。");
                }
                else if (response is SwingModule swing)
                {
                    var owner = skill.BindingSource(swing.ModuleId, BindingRules.Swing);
                    if (owner != null && !visuals.Add((owner, swing.GetType()))) errors.Add("同一扇形的同类挥击表现只能连接一次。");
                    if (swing is ComboCounter counter && (counter.Limit < 1 || !Positive(counter.Timeout)))
                        errors.Add("连击上限和保留时间必须为正数。");
                    if (swing is SwingMotion motion && (motion.Shape < 0 || motion.Shape > 1 || !Positive(motion.Scale) || !Positive(motion.Reach) || motion.Reach > 1 ||
                        !Positive(motion.Settle) || motion.Alternate < 0 || motion.Alternate > 1))
                        errors.Add("挥击倍率和收势时间须为正数，接触位置须在 0 到 1 之间。");
                    if (swing is SwingTrail arc && (!Positive(arc.Width) || !Positive(arc.Duration))) errors.Add("挥击拖尾宽度与时间须为正数。");
                    if (swing is SwingAudio air && !Sound(air.Volume, air.Pitch)) errors.Add("挥击音量须为 0–1，音调须为 0.1–3。");
                    if (swing is SwingCharge cue && (!NonNegative(cue.Pullback) || !Positive(cue.Flash) || !Sound(cue.Volume, cue.Pitch)))
                        errors.Add("请检查蓄力后拉角、闪光时间和蓄满音效参数。");
                }
                else if (response is ProjectileVisualModule visual)
                {
                    var owner = skill.BindingSource(visual.ModuleId, BindingRules.Projectile);
                    if (owner != null && !visuals.Add((owner, visual.GetType()))) errors.Add("同一投射物的同类表现只能连接一次。");
                    if (visual is ProjectileLook look && (!Positive(look.Scale) || !Finite(look.Angle) || !Finite(look.Spin))) errors.Add("外观倍率须为正数，角度和转速须为有限值。");
                    if (visual is ProjectileTrail trail && (!Positive(trail.Length) || !Positive(trail.Width) || !Positive(trail.Fade))) errors.Add("拖尾长度、宽度和消散时间须为正数。");
                    if (visual is ProjectileChargePose pose && (!NonNegative(pose.Pullback) || !NonNegative(pose.Glow) || pose.Glow > 1)) errors.Add("后拉距离须为非负数，亮度须为 0–1。");
                    if (visual is ProjectileSkewer skewer && (!Positive(skewer.Spacing) || !NonNegative(skewer.Distance) || !Positive(skewer.Duration))) errors.Add("串烧间距和时间须为正数，惯性距离须为非负数。");
                    if (visual is ProjectileLaunchSound launch && !Sound(launch.Volume, launch.Pitch)) errors.Add("发射音量须为 0–1，音调须为 0.1–3。");
                    if (visual is ProjectileReady ready && (!Sound(ready.Volume, ready.Pitch) || !Positive(ready.Duration))) errors.Add("蓄满音量须为 0–1，音调须为 0.1–3，闪光时间须为正数。");
                }
                else if (response is ChainResponse chain)
                { if (chain.Count < 1 || chain.Count > 64 || !Positive(chain.Distance)) errors.Add("连锁次数必须为 1 到 64 的整数，搜索距离必须为有限正数。"); }
                else if (response is ReturnResponse back)
                { if (!Positive(back.SpeedMultiplier) || back.SpeedMultiplier > 10) errors.Add("返回速度倍率必须大于 0 且不超过 10。"); }
                else errors.Add("请移除空的或不支持的命中响应。");
            }
            foreach (var binding in skill.Bindings)
                if (binding == null || !BindingRules.CanConnect(skill, binding.SourceId, binding.TargetId, binding.Input, binding.SourcePort)) errors.Add("请删除无效的模块连线。");
            if (skill.Bindings.Where(b => b != null).GroupBy(b => b.TargetId + ":" + b.Input).Any(g => g.Count() > 1)) errors.Add("每个输入接口只能连接一个来源。");
            if (skill.WeaponMode && skill.Bindings.Where(b => b != null && b.Input == BindingRules.Trigger).GroupBy(b => b.SourcePort).Any(g => g.Count() > 1)) errors.Add("普通攻击与特殊攻击各只能接一个释放节点。");
            foreach (var effect in skill.Effects)
            {
                if (effect == null) { errors.Add("请删除空的效果模块。"); continue; }
                var sourceId = skill.BindingSource(effect.ModuleId, BindingRules.Targets);
                var sourceModule = skill.FindModule(sourceId);
                if (sourceId != null && (effect is CrushEffect || effect is GripMark || effect is PinchFeedback || effect is PullEffect { Grip: 1 }) &&
                    !visuals.Add((sourceId, effect.GetType()))) errors.Add("同一来源只能连接一次同类夹击效果。");
                string comboId = skill.BindingSource(effect.ModuleId, BindingRules.Combo);
                if (comboId != null || skill.BindingSource(effect.ModuleId, BindingRules.Charge) != null)
                {
                    var owner = skill.FindModule(skill.BindingSource(effect.ModuleId, BindingRules.Targets)) as AttackModule;
                    if (effect is StunEffect && sourceModule is PullEffect)
                        owner = skill.FindModule(skill.BindingSource(sourceId, BindingRules.Targets)) as AttackModule;
                    string chargeId = skill.BindingSource(effect.ModuleId, BindingRules.Charge);
                    if (comboId != null)
                    {
                        if (chargeId != null || !(owner is ConeAttack) ||
                            (skill.BindingSource(comboId, BindingRules.Swing) != owner.ModuleId && skill.BindingSource(owner.ModuleId, BindingRules.Spend) != comboId))
                            errors.Add("连击比例与命中目标须属于同一扇形，且不能同时接蓄力比例。");
                    }
                    else if (owner == null || chargeId != (skill.WeaponMode ? skill.ReleaseForAttack(owner) : skill.ActiveRelease)?.ModuleId)
                        errors.Add("效果的目标与蓄力比例须直接来自同一攻击分支。");
                    if (effect is KnockbackEffect push && (!Positive(push.MinDistance) || push.MinDistance > push.Distance) ||
                        effect is HitStopFeedback stop && (!Positive(stop.MinDuration) || stop.MinDuration > stop.Duration) ||
                        effect is CameraShakeFeedback camera && (!NonNegative(camera.MinStrength) || camera.MinStrength > camera.Strength) ||
                        effect is SquashFeedback shape && (!Positive(shape.MinAmount) || shape.MinAmount > shape.Amount) ||
                        effect is HitAudioFeedback sound && (!NonNegative(sound.MinVolume) || sound.MinVolume > sound.Volume))
                        errors.Add("蓄力起始值须在有效范围内且不超过蓄满值。");
                    if (effect is LaunchFeedback flight && (!Positive(flight.MinDistance) || flight.MinDistance > flight.Distance ||
                        !Positive(flight.MinHeight) || flight.MinHeight > flight.Height || !Positive(flight.MinDuration) ||
                        flight.MinDuration > flight.Duration || !NonNegative(flight.MinSpin) || flight.MinSpin > flight.SpinDegrees))
                        errors.Add("请检查致死击飞的起始距离、高度、时间与旋转角度。");
                }
                if (effect is HitFeedbackEffect feedback)
                {
                    if (feedback.TriggerMode < 0 || feedback.TriggerMode > 1 || !NonNegative(feedback.MinInterval)) errors.Add("命中反馈触发方式无效，最短间隔须为有限非负数。");
                    if (feedback is PinchFeedback pinch)
                    {
                        if (!Positive(pinch.Amount) || pinch.Amount >= 1 || !Positive(pinch.Duration) || !Positive(pinch.DeathTime) ||
                            !NonNegative(pinch.Distance) || !NonNegative(pinch.Height) || !NonNegative(pinch.BodyStop) ||
                            !NonNegative(pinch.Stop) || !NonNegative(pinch.BoostStop) || !NonNegative(pinch.Shake))
                            errors.Add("请检查夹紧比例、回弹、顿帧及消散参数。");
                    }
                    else if (feedback is CutFeedback cut)
                    { if (!NonNegative(cut.Flash) || !Positive(cut.Width) || !Positive(cut.Duration)) errors.Add("请检查刀痕宽度、持续时间与闪白时间。"); }
                    else if (feedback is SliceFeedback slice)
                    { if (!Positive(slice.Duration) || !NonNegative(slice.Distance) || !NonNegative(slice.Height) || !Finite(slice.Spin)) errors.Add("请检查切片分离距离、旋转、弹起高度与消散时间。"); }
                    else if (feedback is RecoilFeedback recoil)
                    { if (!NonNegative(recoil.Angle) || recoil.Angle > 60 || !Positive(recoil.LeanDuration) || !Positive(recoil.RecoveryDuration)) errors.Add("后仰角度须为 0–60 度，后仰与回正时间须为有限正数。"); }
                    else if (feedback is LaunchFeedback launch)
                    {
                        if (!Positive(launch.Distance) || !Positive(launch.Height) || !Positive(launch.Duration) || !NonNegative(launch.SpinDegrees) ||
                            !NonNegative(launch.BounceHeight) || (launch.BounceHeight > 0 && !Positive(launch.BounceDuration)) ||
                            launch.DistanceMode < 0 || launch.DistanceMode > 1) errors.Add("请检查致死击飞距离、旋转和落地回弹设置。");
                    }
                    else if (feedback is SquashFeedback squash)
                    { if (!Positive(squash.Amount) || squash.Amount >= 1 || !Positive(squash.Duration)) errors.Add("受击形变参数须为有限正数，压扁比例须小于 1。"); }
                    else if (feedback is ImpactFeedback impact)
                    { if (!Positive(impact.Duration)) errors.Add("地面冲击参数须为有限正数。"); }
                    else if (feedback is HitStopFeedback hitstop)
                    { if (!Positive(hitstop.Duration)) errors.Add("局部顿帧参数须为有限正数。"); }
                    else if (feedback is CameraShakeFeedback shake)
                    { if (!NonNegative(shake.Strength) || !Positive(shake.Duration) || !Positive(shake.Frequency)) errors.Add("镜头震动强度须为非负数，时间和频率须为有限正数。"); }
                    else if (feedback is HitVfxFeedback vfx)
                    { if (!Positive(vfx.Scale) || !Positive(vfx.Lifetime) || !Finite(vfx.Offset.x) || !Finite(vfx.Offset.y) || !Finite(vfx.Offset.z)) errors.Add("命中特效大小与存活时间须为有限正数，偏移须为有限数值。"); }
                    else if (feedback is HitAudioFeedback audio)
                    { if (!NonNegative(audio.Volume) || audio.Volume > 1 || !Positive(audio.Pitch) || audio.Pitch < .1f || audio.Pitch > 3) errors.Add("音量须为 0–1，音调须为 0.1–3 的有限数值。"); }
                    else errors.Add("不支持的命中反馈。");
                }
                else if (effect is HealEffect heal) { if (heal.Mode < 0 || heal.Mode > 2 || !NonNegative(heal.Amount)) errors.Add("治疗方式须有效，治疗量须为有限非负数。"); }
                else if (effect is DamageEffect direct) { if (!NonNegative(direct.MultiplierPercent) || (skill.AreaGraph ? skill.Attacks.Any(a => !float.IsFinite(a.Settings.BaseDamage * (direct.MultiplierPercent / 100f))) : !float.IsFinite(skill.BaseDamage * (direct.MultiplierPercent / 100f)))) errors.Add("伤害倍率须为有限非负数，结算伤害不得溢出。"); }
                else if (effect is CrushEffect crush)
                {
                    if (!NonNegative(crush.TipDamage) || !NonNegative(crush.MinDamage) || !NonNegative(crush.FullDamage) ||
                        crush.FullDamage < crush.MinDamage || sourceModule is AttackModule line && line.DamageMode != DamageMode.BaseDamage)
                        errors.Add("前端总伤害须接默认基础伤害，强化伤害范围须非负且递增。");
                }
                else if (effect is GripMark mark)
                {
                    if (!Positive(mark.Duration) || sourceModule is PullEffect carrier && carrier.Grip != 1)
                        errors.Add("抓取标记须接夹回模式的到达目标，持续时间须为正数。");
                }
                else if (effect is PullEffect pull)
                {
                    if (pull.Grip < 0 || pull.Grip > 1 || pull.Grip == 1 && (!NonNegative(pull.Buffer) ||
                        skill.BindingSource(pull.ModuleId, BindingRules.Destination) != null ||
                        sourceId != null && (!(sourceModule is LineThrustAttack grab) || grab.MaxTargets != 1 ||
                        grab.ActiveTime != 0 || skill.BindingOutput(pull.ModuleId, BindingRules.Targets) != "")))
                        errors.Add("夹回须接单目标、瞬时判定的长方形命中目标，不接目的地，缓存时间须非负。");
                    if (!NonNegative(pull.StopDistance) || !Positive(pull.Duration)) errors.Add("拉拽目的地间距须为非负数，持续时间须为正数。");
                }
                else if (effect is SlowEffect slow) { if (!Positive(slow.ReductionPercent) || slow.ReductionPercent > 100 || !Positive(slow.Duration)) errors.Add("减速比例须大于 0 且不超过 100%，持续时间须为正数。"); }
                else if (effect is BleedEffect bleed) { if (!Positive(bleed.DamagePerSecond) || !Positive(bleed.Duration)) errors.Add("流血每秒伤害和持续时间必须是有限正数。"); }
                else if (effect is StunEffect stun) { if (!Positive(stun.Duration) || skill.BindingSource(stun.ModuleId, BindingRules.Charge) != null && (!Positive(stun.MinDuration) || stun.MinDuration > stun.Duration)) errors.Add("眩晕持续时间必须是有限正数。"); }
                else if (effect is KnockbackEffect knockback)
                {
                    if (!Positive(knockback.Distance) || !Positive(knockback.Duration) || knockback.DirectionMode < 0 ||
                        knockback.DirectionMode > 1 || knockback.Easing < 0 || knockback.Easing > 1)
                        errors.Add("击退距离与时间须为有限正数，请选择有效方向与曲线。");
                }
                else errors.Add("不支持的效果：" + effect.GetType().Name);
            }
            return errors;
        }
        /// <summary>Whether errors prevent casting.</summary>
        public static bool HasErrors(SkillDefinition skill) => Validate(skill).Count > 0;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Positive(float value) => Finite(value) && value > 0;
        private static bool NonNegative(float value) => Finite(value) && value >= 0;
    }
}







