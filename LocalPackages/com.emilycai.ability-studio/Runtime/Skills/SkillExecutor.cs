using System;
using System.Collections.Generic;
using System.Linq;
using AbilityStudio.Model;
using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Shared cast pipeline for gameplay, preview and deterministic tests.</summary>
    public sealed class SkillExecutor
    {
        private readonly Dictionary<ISkillCaster, ComboMeter> _meters = new();
        private readonly Dictionary<(ISkillCaster, SkillDefinition, string), int> _soundVariants = new();

        /// <summary>Discard unspent hits without resetting projectiles or cooldowns.</summary>
        public void ClearCombo(ISkillCaster caster)
        {
            if (_meters.TryGetValue(caster, out var meter)) meter.Detached = true;
            _meters.Remove(caster);
        }

        /// <summary>Current unexpired hits on the equipped weapon.</summary>
        public int ComboHits(ISkillCaster caster, SkillDefinition skill) =>
            _meters.TryGetValue(caster, out var meter) && meter.Skill == skill ? meter.Hits(Time) : 0;

        private void BindCombo(SkillDefinition skill, ConeAttack cone, ISkillCaster caster, SwingStyle swing)
        {
            var counter = swing.Counter;
            if (skill.FindModule(skill.BindingSource(cone.ModuleId, BindingRules.Spend)) is ComboFinisher finish &&
                skill.FindModule(skill.BindingSource(finish.ModuleId, BindingRules.Combo)) is ComboCounter source)
            { counter = source; swing.Finisher = finish; }
            if (counter == null) return;
            if (!_meters.TryGetValue(caster, out var meter) || meter.Skill != skill || meter.Counter != counter)
            {
                ClearCombo(caster);
                _meters[caster] = meter = new ComboMeter(skill, counter);
            }
            swing.Meter = meter;
            swing.ComboRatio = meter.Ratio(Time);
            if (!swing.Finishing) return;
            swing.Range += swing.Finisher.RangeBonus * swing.ComboRatio;
            swing.Angle += swing.Finisher.AngleBonus * swing.ComboRatio;
        }

        /// <summary>Use the committed sector during windup, including a pending finisher.</summary>
        public SwingStyle PendingSwing(ISkillCaster caster)
        {
            foreach (var action in _actions)
                if (action.Caster == caster && !action.Started && action.Effects.Swing?.Meter != null)
                    return action.Effects.Swing;
            return null;
        }

        private void CreditHit(SwingStyle swing)
        {
            if (swing?.Counter == null || swing.Credited || swing.Meter.Detached) return;
            swing.Credited = true;
            bool full = swing.Meter.Credit(Time);
            swing.ComboRatio = swing.Meter.Ratio(Time);
            if (full && swing.Counter.Ready != null)
                SwingSound?.Invoke(new HitAudioFeedback { Clip = swing.Counter.Ready });
        }

        private readonly Dictionary<ISkillCaster, GripCast> _grabs = new();
        internal IEnumerable<ISkillTarget> GripTargets => _targets.Targets;
        internal GripCast Returning(ISkillCaster caster) =>
            _grabs.TryGetValue(caster, out var grip) && grip.Check() ? grip : null;
        public event Action<GripCast> GripStarted;

        /// <summary>Release attached victims and cancel unfinished line actions without affecting shots.</summary>
        public void CancelGrip(ISkillCaster caster)
        {
            if (_grabs.TryGetValue(caster, out var grip)) { grip.Cancel(); _grabs.Remove(caster); }
            for (int i = _actions.Count - 1; i >= 0; i--)
            {
                var action = _actions[i];
                if (action.Caster != caster || action.Effects.Grip == null) continue;
                action.Effects.Grip.Cancel();
                _actions.RemoveAt(i);
            }
        }

        internal void CastBuffered(SkillDefinition skill, ISkillCaster caster, Vector3 aim, SkillKind kind, GripCast grip)
        {
            if (TryCast(skill, caster, aim, 0, kind) != CastResult.Success || grip == null) return;
            foreach (var action in _actions)
                if (action.Caster == caster && action.Effects.Grip?.Crush != null && !action.Started)
                    action.Effects.Grip.FollowUp = grip;
        }

        private void Cue(AudioClip clip)
        {
            if (clip != null) SwingSound?.Invoke(new HitAudioFeedback { Clip = clip });
        }

        private readonly ISkillClock _clock;
        private readonly ITargetProvider _targets;
        private readonly IEffectOrderPolicy _order;
        private readonly List<IEffectHandler> _handlers;
        private readonly Dictionary<(ISkillCaster, SkillDefinition, SkillKind), double> _ready = new Dictionary<(ISkillCaster, SkillDefinition, SkillKind), double>();
        private readonly Dictionary<(ISkillCaster, SkillDefinition, string), double> _areaReady = new Dictionary<(ISkillCaster, SkillDefinition, string), double>();
        private readonly List<SkillProjectile> _projectiles = new List<SkillProjectile>();
        private readonly Dictionary<(ISkillCaster, SkillDefinition, string), double> _feedbackReady = new Dictionary<(ISkillCaster, SkillDefinition, string), double>();
        /// <summary>Presentation-only hit requests; subscribing does not change combat resolution.</summary>
        public event Action<HitFeedbackRequest> FeedbackRequested;
        /// <summary>Held pose for an accepted charge or a delayed throw.</summary>
        public event Action<ProjectileStyle, SkillReleaseSession> ProjectilePreparing;
        /// <summary>Fired before any swept hits, including point-blank kills.</summary>
        public event Action<SkillProjectile> ProjectileLaunched;
        /// <summary>Non-impact one-shots use the same audio mix as hit feedback.</summary>
        public event Action<HitAudioFeedback> ProjectileSound;
        /// <summary>Non-impact swing and charge cues, including misses.</summary>
        public event Action<HitAudioFeedback> SwingSound;
        /// <summary>A held pose has a session. A committed swing has a frozen charge.</summary>
        public event Action<SwingStyle, SkillReleaseSession> SwingStarted;
        /// <summary>Fallback guide for cones without authored motion or trails.</summary>
        public event Action<Vector3, Vector3, float, float> ConeOutline;

        internal void BeginCharge(SkillDefinition skill, SkillKind slot, ISkillCaster caster, Vector3 aim, SkillReleaseSession session)
        {
            foreach (var attack in skill.AttacksFor(slot))
            {
                if (attack is ProjectileAttack projectile)
                    ProjectilePreparing?.Invoke(new ProjectileStyle(skill, projectile, caster, aim), session);
                else if (attack is LineThrustAttack line)
                {
                    var pose = new GripCast(this, skill, line, caster, caster.Position, SkillPositions.AreaDirection(skill, line, caster, aim), 0, session);
                    if (pose.Motion != null) { GripStarted?.Invoke(pose); Cue(pose.Motion.Open); }
                }
                else if (attack is ConeAttack cone && SwingStarted != null)
                    SwingStarted.Invoke(new SwingStyle(skill, cone, caster, aim, 0), session);
            }
        }

        internal void ChargeReady(SkillDefinition skill, SkillKind slot)
        {
            foreach (var attack in skill.AttacksFor(slot))
                foreach (var response in skill.Responses)
                {
                    if (response is ProjectileReady ready && ready.Clip != null && skill.BindingSource(ready.ModuleId, BindingRules.Projectile) == attack.ModuleId)
                        ProjectileSound?.Invoke(new HitAudioFeedback { Clip = ready.Clip, Volume = ready.Volume, Pitch = ready.Pitch });
                    else if (response is GripMotion jaws && skill.BindingSource(jaws.ModuleId, BindingRules.Grip) == attack.ModuleId)
                        Cue(jaws.Ready);
                    else if (response is SwingCharge cue && cue.Clip != null && skill.BindingSource(cue.ModuleId, BindingRules.Swing) == attack.ModuleId)
                        SwingSound?.Invoke(new HitAudioFeedback { Clip = cue.Clip, Volume = cue.Volume, Pitch = cue.Pitch });
                }
        }
        /// <summary>Starts the weapon pose on a committed action, including misses.</summary>
        public event Action<ISkillCaster, AttackModule, Vector3> AttackStarted;
        /// <summary>Presentation adapters clear transient objects and restore camera offsets on reset.</summary>
        public event Action ResetPerformed;
        /// <summary>Creates a runtime with explicit world and time dependencies.</summary>
        public SkillExecutor(ISkillClock clock, ITargetProvider targets, IEffectOrderPolicy order = null, IEnumerable<IEffectHandler> handlers = null)
        { _clock = clock; _targets = targets; _order = order ?? new FixedTypeOrderPolicy(); _handlers = handlers?.ToList() ?? new List<IEffectHandler> { new DamageEffectHandler(), new HealEffectHandler(), new PullEffectHandler(), new KnockbackEffectHandler(), new StunEffectHandler(), new BleedEffectHandler(), new SlowEffectHandler() }; }
        /// <summary>Live projectiles for presentation.</summary>
        public IReadOnlyList<SkillProjectile> Projectiles => _projectiles;
        /// <summary>The host supplies live wall footprints independent of weapon configuration.</summary>
        public CombatWalls Walls { get; } = new CombatWalls();
        /// <summary>Impact notification after damage and effects.</summary>
        public event Action<SkillProjectile, ISkillTarget> Hit;
        /// <summary>Instant area activation for presentation, including casts hitting no targets.</summary>
        public event Action<Vector3, float> AreaCast;
        /// <summary>Rectangle activation: origin, normalized direction, length and width.</summary>
        public event Action<Vector3, Vector3, float, float> RectangleCast;
        /// <summary>Shape fallback for lines with no authored jaw animation.</summary>
        public event Action<Vector3, Vector3, float, float> RectangleOutline;
        /// <summary>Cone activation: origin, direction, range and full angle.</summary>
        public event Action<Vector3, Vector3, float, float> ConeCast;
        /// <summary>Click position and ready time on the world clock. A zero timestamp clears the label.</summary>
        public event Action<Vector3, double> CooldownHint;

        /// <summary>Sample before processing a mouse press, including presses that will be buffered.</summary>
        public void ShowCooldownAt(SkillDefinition skill, ISkillCaster caster, SkillKind slot, Vector3 point)
        {
            if (skill == null || caster == null || CooldownHint == null) return;
            float remaining = CooldownRemaining(skill, caster, slot);
            if (remaining > 0) CooldownHint.Invoke(point, _clock.Time + remaining);
        }

        /// <summary>Dismiss feedback for a weapon that is no longer equipped.</summary>
        public void ClearCooldownHint() => CooldownHint?.Invoke(Vector3.zero, 0);

        /// <summary>Seconds remaining on the current cast's cooldown.</summary>
        public float CooldownRemaining(SkillDefinition skill, ISkillCaster caster, SkillKind? slot = null)
        {
            if (skill != null && skill.AreaGraph)
                return skill.AttacksFor(slot ?? skill.Kind).Select(a => AreaCooldownRemaining(skill, caster, a)).DefaultIfEmpty(0).Min();
            return _ready.TryGetValue((caster, skill, skill != null && skill.WeaponMode ? slot ?? skill.Kind : SkillKind.NormalAttack), out var ready) ? (float)Math.Max(0, ready - _clock.Time) : 0;
        }
        private float AreaCooldownRemaining(SkillDefinition skill, ISkillCaster caster, AttackModule area) =>
            _areaReady.TryGetValue((caster, skill, area.ModuleId), out var ready) ? (float)Math.Max(0, ready - _clock.Time) : 0;
        private int _generation;
        internal int Generation => _generation;
        internal double Time => _clock.Time;
        internal double UnlockTime(ISkillCaster caster)
        {
            double time = _clock.Time;
            foreach (var action in _actions)
                if (action.Caster == caster) time = Math.Max(time, action.Unlock);
            return time;
        }
        private readonly List<AttackSnapshot> _actions = new();
        internal bool Busy(ISkillCaster caster)
        {
            if (Returning(caster) != null) return true;
            foreach (var action in _actions)
                if (action.Caster == caster && (!action.Started || _clock.Time < action.Unlock)) return true;
            return false;
        }

        internal float MovementScale(ISkillCaster caster)
        {
            float speed = float.PositiveInfinity;
            foreach (var action in _actions)
                if (action.Caster == caster && _clock.Time < action.Unlock) speed = Mathf.Min(speed, action.Speed);
            return float.IsPositiveInfinity(speed) ? 1f : speed;
        }

        private sealed class AttackSnapshot
        {
            internal AttackModule Module;
            internal ISkillCaster Caster;
            internal Vector3 Aim, Start;
            internal double FirstHit, ActiveEnd, Unlock;
            internal float Speed, Damage;
            internal int Limit;
            internal bool Started, Follow;
            internal readonly HashSet<ISkillTarget> Struck = new();
            internal readonly List<(ISkillTarget target, bool tip, float distance, float alignment)> Candidates = new();
            internal Vector3 Position, Direction;
            internal CastEffects Effects, BodyEffects, TipEffects, Pierced, Terminal;
            internal DamageMode DamageMode;
            internal ProjectileStyle Style;
            internal float Charge;
            internal CastEffects FullFirst;
            internal int Pierces, Chains;
            internal float ChainDistance, ReturnMultiplier;
        }
        private AttackSnapshot SnapshotAttack(SkillDefinition skill, AttackModule attack, ISkillCaster caster, Vector3 aim, float chargeRatio)
        {
            bool explicitDamage = attack.DamageMode == DamageMode.ConnectedDamage;
            float baseDamage = skill.AreaGraph ? attack.Settings.BaseDamage : skill.WeaponMode ? skill.ReleaseForAttack(attack).BaseDamage : skill.BaseDamage;
            if (skill.AreaGraph && skill.ReleaseForAttack(attack) is ChargeRelease)
                baseDamage *= Mathf.Lerp(1f, attack.ChargedDamagePercent / 100f, chargeRatio);
            var snapshot = new AttackSnapshot { Module = CloneAttack(attack), Position = SkillPositions.AttackPosition(skill, attack, caster, aim), DamageMode = attack.DamageMode,
                Effects = SnapshotEffects(skill, attack.ModuleId, caster, aim, "", explicitDamage, baseDamage, attack, chargeRatio) };
            CastEffects Route(string port) => SnapshotEffects(skill, attack.ModuleId, caster, aim, port, explicitDamage, baseDamage, attack, chargeRatio);
            if (attack is LineThrustAttack)
            {
                snapshot.BodyEffects = Route(BindingRules.BodyTargets);
                snapshot.TipEffects = Route(BindingRules.TipTargets);
            }
            var direction = aim - SkillPositions.AreaOrigin(skill, attack, caster, aim); direction.z = 0; snapshot.Direction = direction.normalized;
            if (attack is ProjectileAttack projectile)
            {
                var ballistics = SkillChargeGeometry.Ballistics(skill, projectile, chargeRatio);
                var copy = (ProjectileAttack)snapshot.Module;
                copy.Speed = ballistics.speed; copy.Range = ballistics.range; copy.Size = ballistics.radius;
                snapshot.Style = new ProjectileStyle(skill, projectile, caster, aim);
                snapshot.Charge = chargeRatio;
                snapshot.Pierced = Route(BindingRules.Pierced);
                snapshot.Terminal = Route(BindingRules.Terminal);
                if (chargeRatio >= 1 && (skill.WeaponMode ? skill.ReleaseForAttack(attack) : skill.ActiveRelease) is ChargeRelease)
                    snapshot.FullFirst = Route(BindingRules.FullFirst);
            }
            if (attack is LineThrustAttack rectangle)
            {
                var copy = (LineThrustAttack)snapshot.Module;
                copy.Length = SkillChargeGeometry.Length(skill, rectangle, chargeRatio);
                copy.Width = SkillChargeGeometry.Width(skill, rectangle, chargeRatio);
                var grip = new GripCast(this, skill, rectangle, caster, snapshot.Position, snapshot.Direction, chargeRatio);
                if (grip.Motion != null || grip.Grabbing || grip.Crush != null || rectangle.Priority == 1 ||
                    rectangle.AimMode == 1 || snapshot.Effects.Modules.Any(m => m is PinchFeedback))
                    snapshot.Effects.Grip = grip;
            }
            if (attack is CircleAttack circle) ((CircleAttack)snapshot.Module).Radius = SkillChargeGeometry.Radius(skill, circle, chargeRatio);
            if (attack is ConeAttack cone)
            {
                var swing = new SwingStyle(skill, cone, caster, aim, chargeRatio);
                BindCombo(skill, cone, caster, swing);
                snapshot.Effects.Swing = swing;
                if (swing.Finishing) snapshot.Effects.BaseDamage += swing.Finisher.Bonus(swing.ComboRatio);
                foreach (var module in snapshot.Effects.Modules)
                {
                    if (!snapshot.Effects.ComboScaled.Contains(module)) continue;
                    if (module is KnockbackEffect) SkillChargeGeometry.ScaleEffect(module, swing.ComboRatio);
                }
                var copy = (ConeAttack)snapshot.Module;
                copy.Range = swing.Range;
                copy.AngleDegrees = swing.Angle;
            }
            foreach (var response in skill.Responses.Where(r => skill.BindingSource(r.ModuleId, BindingRules.Projectile) == attack.ModuleId))
            {
                if (response is PierceResponse pierce) snapshot.Pierces = (int)Math.Min(int.MaxValue, (long)snapshot.Pierces + SkillChargeGeometry.Pierces(skill, pierce, chargeRatio));
                if (response is ChainResponse chain) { snapshot.Chains = (int)Math.Min(int.MaxValue, (long)snapshot.Chains + chain.Count); snapshot.ChainDistance = Mathf.Max(snapshot.ChainDistance, chain.Distance); }
                if (response is ReturnResponse back) snapshot.ReturnMultiplier = Mathf.Max(snapshot.ReturnMultiplier, back.SpeedMultiplier);
            }
            return snapshot;
        }
        private static EffectModule CloneEffect(EffectModule module)
        {
            switch (module)
            {
                case HitFeedbackEffect feedback: return feedback.Snapshot();
                case HealEffect heal: return new HealEffect { Mode = heal.Mode, Amount = heal.Amount };
                case DamageEffect damage: return new DamageEffect { MultiplierPercent = damage.MultiplierPercent };
                case GripMark mark: return mark.Snapshot();
                case PullEffect pull: return new PullEffect { Grip = pull.Grip, StopDistance = pull.StopDistance, Duration = pull.Duration };
                case StunEffect stun: return new StunEffect { MinDuration = stun.MinDuration, Duration = stun.Duration };
                case KnockbackEffect knockback: return new KnockbackEffect { Distance = knockback.Distance, MinDistance = knockback.MinDistance,
                    DirectionMode = knockback.DirectionMode, Duration = knockback.Duration, Easing = knockback.Easing };
                case BleedEffect bleed: return new BleedEffect { DamagePerSecond = bleed.DamagePerSecond, Duration = bleed.Duration };
                case SlowEffect slow: return new SlowEffect { ReductionPercent = slow.ReductionPercent, Duration = slow.Duration };
                default: throw new ArgumentException("Unsupported effect");
            }
        }
        private static AttackModule CloneAttack(AttackModule module)
        {
            switch (module)
            {
                case ProjectileAttack p: return new ProjectileAttack { TargetMode = p.TargetMode };
                case CircleAttack c: return new CircleAttack { Radius = c.Radius };
                case LineThrustAttack r: return new LineThrustAttack { Length = r.Length, Width = r.Width, AimMode = r.AimMode, Priority = r.Priority, MinLength = r.MinLength, TipLength = r.TipLength };
                case ConeAttack c: return new ConeAttack { Range = c.Range, AngleDegrees = c.AngleDegrees, Priority = c.Priority };
                default: throw new ArgumentException("Unsupported attack");
            }
        }
        private static CastEffects SnapshotEffects(SkillDefinition skill, string attackId, ISkillCaster caster, Vector3 aim, string sourcePort = "", bool explicitDamage = false, float baseDamage = 0, AttackModule area = null, float chargeRatio = 0)
        {
            var result = new CastEffects { BaseDamage = baseDamage, Skill = skill,
                Direction = area == null ? SkillPositions.Direction(skill, caster, aim) : SkillPositions.AreaDirection(skill, area, caster, aim) };
            foreach (var original in skill.Effects)
            {
                var source = skill.BindingSource(original.ModuleId, BindingRules.Targets);
                if (source != attackId || skill.BindingOutput(original.ModuleId, BindingRules.Targets) != sourcePort) continue;
                if (original is CrushEffect || original is DamageEffect && !explicitDamage) continue;
                var clone = CloneEffect(original);
                if (skill.BindingSource(original.ModuleId, BindingRules.Combo) != null) result.ComboScaled.Add(clone);
                if (skill.BindingSource(original.ModuleId, BindingRules.Charge) != null) SkillChargeGeometry.ScaleEffect(clone, chargeRatio);
                result.Modules.Add(clone);
                if (clone is KnockbackEffect knockback) result.Knockback = knockback;
                if (!(original is PullEffect)) continue;
                var destination = skill.BindingSource(original.ModuleId, BindingRules.Destination);
                if (destination != null) result.Destinations[clone] = skill.AreaGraph && area != null && destination == SkillDefinition.CoreLayoutId ? SkillPositions.AreaEndpoint(skill, area, caster, aim) : SkillPositions.ResolveBinding(destination, skill, caster, aim);
                var completed = SnapshotEffects(skill, original.ModuleId, caster, aim, "", explicitDamage, baseDamage, area, chargeRatio);
                if (completed.Modules.Count > 0) result.Completions[clone] = completed;
            }
            return result;
        }
        /// <summary>Reads data/bindings afresh and snapshots positions, target routing and parameters for this cast.</summary>
        public CastResult TryCast(SkillDefinition skill, ISkillCaster caster, Vector3 aimPoint, float chargeRatio = 0, SkillKind? slot = null)
        {
            if (caster == null || !float.IsFinite(chargeRatio) || chargeRatio < 0 || chargeRatio > 1 || SkillValidator.HasErrors(skill)) return CastResult.Invalid;
            if (caster is IStatusReceiver status && status.IsStunned) return CastResult.Stunned;
            if (Busy(caster)) return CastResult.Busy;
            var selectedSlot = slot ?? skill.Kind;
            var release = skill.ReleaseFor(selectedSlot);
            var selectedAttacks = skill.AttacksFor(selectedSlot).ToArray();
            if (skill.WeaponMode && (release == null || selectedAttacks.Length == 0)) return CastResult.Invalid;
            var origin = skill.AreaGraph ? caster.Position : SkillPositions.CastOrigin(skill, caster);
            var delta = aimPoint - origin; delta.z = 0;
            bool needsDirection = selectedAttacks.Any(a => !(a is CircleAttack)) ||
                skill.Bindings.Any(b => skill.FindModule(b.SourceId) is SkillEndpointPosition);
            if (!float.IsFinite(aimPoint.x) || !float.IsFinite(aimPoint.y) || !float.IsFinite(aimPoint.z) ||
                !float.IsFinite(delta.sqrMagnitude) || (!skill.AreaGraph && delta.sqrMagnitude < 0.0001f && needsDirection)) return CastResult.Invalid;
            if (CooldownRemaining(skill, caster, selectedSlot) > 0) return CastResult.OnCooldown;
            if (skill.AreaGraph) selectedAttacks = selectedAttacks.Where(a => AreaCooldownRemaining(skill, caster, a) <= 0).ToArray();
            if (skill.AreaGraph && selectedAttacks.Any(a =>
            {
                float squared = GroundDelta(SkillPositions.AreaOrigin(skill, a, caster, aimPoint), aimPoint).sqrMagnitude;
                return !float.IsFinite(squared) || (!(a is CircleAttack) && squared < .0001f);
            })) return CastResult.Invalid;
            var attacks = selectedAttacks.Select(a => SnapshotAttack(skill, a, caster, aimPoint, chargeRatio)).ToArray();
            float damage = skill.WeaponMode ? release.BaseDamage : skill.BaseDamage;
            if (skill.AreaGraph)
            {
                for (int i = 0; i < attacks.Length; i++)
                {
                    var area = selectedAttacks[i];
                    var action = attacks[i];
                    action.FirstHit = _clock.Time + area.Windup;
                    action.ActiveEnd = action.FirstHit + (area is ProjectileAttack ? 0 : area.ActiveTime);
                    action.Unlock = action.ActiveEnd + area.Recovery;
                    action.Speed = area.MovePercent / 100f;
                    action.Limit = area.MaxTargets;
                    action.Follow = action.Effects.Grip?.Grabbing != true && skill.BindingSource(area.ModuleId, BindingRules.Origin) == null &&
                        skill.BindingSource(area.ModuleId, BindingRules.Position) == null;
                    _areaReady[(caster, skill, area.ModuleId)] = action.Unlock + area.Settings.Cooldown;
                }
            }
            else _ready[(caster, skill, skill.WeaponMode ? selectedSlot : SkillKind.NormalAttack)] = _clock.Time + (skill.WeaponMode ? release.Cooldown : skill.Cooldown);
            for (int index = 0; index < attacks.Length; index++)
            {
                var snapshot = attacks[index];
                snapshot.Caster = caster;
                snapshot.Aim = aimPoint;
                snapshot.Start = caster.Position;
                if (!skill.AreaGraph) snapshot.Direction = delta.normalized;
                snapshot.Damage = snapshot.DamageMode == DamageMode.BaseDamage ? (skill.AreaGraph ? snapshot.Effects.BaseDamage : damage) : 0;
                if (skill.AreaGraph && snapshot.Unlock > _clock.Time) _actions.Add(snapshot);
                if (snapshot.Module is CircleAttack circle) snapshot.Effects.Radius = circle.Radius;
                AttackStarted?.Invoke(caster, selectedAttacks[index], snapshot.Direction);
                if (snapshot.Effects.Grip is GripCast grip)
                {
                    if (grip.Grabbing)
                    {
                        if (_grabs.TryGetValue(caster, out var old)) old.Cancel();
                        _grabs[caster] = grip;
                    }
                    if (grip.Motion != null) { GripStarted?.Invoke(grip); Cue(grip.Motion.Extend); }
                }
                if (snapshot.Effects.Swing is SwingStyle swing)
                {
                    SwingStarted?.Invoke(swing, null);
                    var sound = swing.Audio;
                    if (sound?.Clip != null) SwingSound?.Invoke(new HitAudioFeedback { Clip = sound.Clip, Volume = sound.Volume, Pitch = sound.Pitch });
                }
                if (!skill.AreaGraph || snapshot.FirstHit <= _clock.Time) Sample(snapshot);
                else if (snapshot.Style != null) ProjectilePreparing?.Invoke(snapshot.Style, null);
            }
            return CastResult.Success;
        }

        private void AdvanceActions()
        {
            int generation = _generation;
            for (int i = _actions.Count - 1; i >= 0; i--)
            {
                var action = _actions[i];
                if (action.Caster is UnityEngine.Object obj && obj == null ||
                    action.Caster is ISkillTarget target && !target.IsAlive)
                {
                    action.Effects.Grip?.Cancel();
                    _actions.RemoveAt(i);
                    continue;
                }
                // A short active window can fall entirely between two frames.
                if (_clock.Time >= action.FirstHit && (!action.Started || _clock.Time < action.ActiveEnd))
                    Sample(action);
                if (_generation != generation) return;
                if (action.Effects.Grip is GripCast grip)
                {
                    if (grip.Check()) continue;
                    if (!grip.HasHit && _clock.Time >= action.ActiveEnd && !grip.SoundPlayed)
                    { Cue(grip.Motion?.Miss); grip.SoundPlayed = true; }
                }
                if (_clock.Time >= action.Unlock) _actions.RemoveAt(i);
            }
        }

        private void Sample(AttackSnapshot snapshot)
        {
            var caster = snapshot.Caster;
            var attack = snapshot.Module;
            var effects = snapshot.Effects;
            var position = snapshot.Position;
            if (snapshot.Follow) position += caster.Position - snapshot.Start;
            effects.Origin = position;
            var direction = snapshot.Direction;
            var aimPoint = snapshot.Aim;
            float automaticDamage = snapshot.Damage;
            bool first = !snapshot.Started;
            snapshot.Started = true;
            if (first && effects.Swing is SwingStyle swing)
            {
                if (swing.TrackAim && caster is ILaunchAim aimSource)
                {
                    var point = aimSource.LaunchAim(aimPoint);
                    var delta = GroundDelta(position, point);
                    if (float.IsFinite(delta.sqrMagnitude) && delta.sqrMagnitude >= .0001f)
                    {
                        direction = snapshot.Direction = effects.Direction = delta.normalized;
                        aimPoint = snapshot.Aim = point;
                    }
                }
                swing.Direction = direction;
                swing.ContactTime = _clock.Time;
                if (swing.Finishing) swing.Meter.Spend();
            }
            var grip = effects.Grip;
            if (first && grip != null)
            {
                if (attack is LineThrustAttack { AimMode: 1 } && caster is ILaunchAim pointerAim)
                {
                    var delta = GroundDelta(position, grip.FollowUp?.Marked == true
                        ? grip.FollowUp.Target.Position : pointerAim.LaunchAim(aimPoint));
                    if (float.IsFinite(delta.sqrMagnitude) && delta.sqrMagnitude >= .0001f)
                        direction = snapshot.Direction = effects.Direction = delta.normalized;
                }
                grip.Bite(position, direction);
            }
            // Explicit origins (including mouse and endpoint bindings) cannot bypass cover.
            if (Walls.Blocked(caster.Position, position)) return;
            if (attack is ProjectileAttack projectile)
            {
                if (snapshot.Style.FollowAim && snapshot.Style.Windup > 0 && caster is ILaunchAim pointer)
                {
                    var point = pointer.LaunchAim(aimPoint);
                    var delta = GroundDelta(position, point);
                    if (float.IsFinite(delta.sqrMagnitude) && delta.sqrMagnitude >= .0001f)
                    { direction = delta.normalized; aimPoint = point; }
                }
                // Windups can end after this frame's projectile tick. Never show a shot inside a wall.
                if (Walls.Distance(position, direction, projectile.Size) <= 0) return;
                var shot = new SkillProjectile { Caster = caster, Position = position, Direction = direction,
                    Style = snapshot.Style, Charge = snapshot.Charge,
                    Pierced = snapshot.Pierced, Terminal = snapshot.Terminal, FullFirst = snapshot.FullFirst,
                    LaunchTargets = projectile.TargetMode == 1 && _targets is ILaunchTargets world ? world.CaptureLaunchTargets() : null,
                    Aim = aimPoint, Speed = projectile.Speed, Remaining = projectile.Range, Radius = projectile.Size,
                    Damage = automaticDamage, Effects = effects, OriginalRange = projectile.Range,
                    Pierces = snapshot.Pierces, Chains = snapshot.Chains, ChainDistance = snapshot.ChainDistance, ReturnMultiplier = snapshot.ReturnMultiplier };
                void BindFlight(CastEffects route)
                {
                    route.Direction = direction; route.Origin = position; route.Projectile = shot;
                }
                BindFlight(effects); BindFlight(shot.Pierced); BindFlight(shot.Terminal);
                if (shot.FullFirst != null) BindFlight(shot.FullFirst);
                _projectiles.Add(shot);
                ProjectileLaunched?.Invoke(shot);
                var sound = shot.Style.Launch;
                if (sound?.Clip != null)
                    ProjectileSound?.Invoke(new HitAudioFeedback { Clip = sound.Clip, Volume = sound.Volume, Pitch = sound.Pitch });
                return;
            }
            if (snapshot.Limit > 0 && snapshot.Struck.Count >= snapshot.Limit) return;
            bool Intersects(ISkillTarget target)
            {
                if (target == null || !target.IsAlive || (target.Team == caster.Team && !HasHealing(effects) && !HasHealing(snapshot.BodyEffects) && !HasHealing(snapshot.TipEffects))) return false;
                if (attack is CircleAttack circle)
                {
                    var offset = target.Position - position; offset.z = 0;
                    return offset.sqrMagnitude <= Mathf.Pow(circle.Radius + Mathf.Max(0, target.Radius), 2);
                }
                if (attack is ConeAttack cone) return ConeGeometry.Intersects(position, direction, cone.Range, cone.AngleDegrees, target.Position, target.Radius);
                var rectangle = (LineThrustAttack)attack;
                return RectangleGeometry.Intersects(position, direction, rectangle.Length, rectangle.Width, target.Position, target.Radius);
            }
            // Classify the entire hit set before effects can move or kill any targets.
            var candidates = snapshot.Candidates;
            candidates.Clear();
            bool single = attack is LineThrustAttack { Priority: 1 };
            var selected = single ? grip.Pick() : null;
            foreach (var target in TargetsIncludingCaster(caster))
            {
                if (single && target != selected) continue;
                if (snapshot.Struck.Contains(target) || !Intersects(target)) continue;
                if (Walls.Blocked(position, target.Position) ||
                    (position != caster.Position && Walls.Blocked(caster.Position, target.Position))) continue;
                bool tip = attack is LineThrustAttack rect &&
                    SkillChargeGeometry.IsTip(position, direction, rect.Length, rect.Width, rect.TipLength, target);
                var delta = GroundDelta(position, target.Position);
                float alignment = attack is ConeAttack sector && sector.Priority == 1 ?
                    Vector3.Dot(direction, delta.normalized) : 0;
                candidates.Add((target, tip, delta.sqrMagnitude, alignment));
            }
            if (snapshot.Limit > 0) candidates.Sort((a, b) => a.alignment == b.alignment
                ? a.distance.CompareTo(b.distance) : b.alignment.CompareTo(a.alignment));
            foreach (var hit in candidates)
            {
                if (snapshot.Limit > 0 && snapshot.Struck.Count >= snapshot.Limit) break;
                var target = hit.target;
                if (!snapshot.Struck.Add(target)) continue;
                float radius = target.Radius;
                if (target.Team != caster.Team) CreditHit(effects.Swing);
                float damage = automaticDamage;
                if (grip != null)
                {
                    grip.HasHit = true;
                    grip.Boosted = false;
                    grip.Tip = hit.tip || grip.Grabbing;
                    if (hit.tip && grip.Crush is CrushEffect crush)
                    {
                        damage = crush.TipDamage;
                        if (_grabs.TryGetValue(caster, out var mark) && mark.Consume(grip, target))
                        {
                            grip.Boosted = true;
                            damage = Mathf.Lerp(crush.MinDamage, crush.FullDamage, mark.Charge);
                        }
                    }
                }
                ApplyHit(caster, target, target.Position, aimPoint, damage, effects, radius);
                if (attack is LineThrustAttack) ApplyEffects(caster, target, target.Position, aimPoint, hit.tip ? snapshot.TipEffects : snapshot.BodyEffects, radius);
            }
            if (!first) return;
            if (attack is CircleAttack c) AreaCast?.Invoke(position, c.Radius);
            else if (attack is ConeAttack cone)
            {
                ConeCast?.Invoke(position, direction, cone.Range, cone.AngleDegrees);
                if (!effects.Swing.HasPose) ConeOutline?.Invoke(position, direction, cone.Range, cone.AngleDegrees);
            }
            else if (attack is LineThrustAttack r)
            {
                RectangleCast?.Invoke(position, direction, r.Length, r.Width);
                if (grip?.Motion == null) RectangleOutline?.Invoke(position, direction, r.Length, r.Width);
            }
        }
        private void ApplyEffect(EffectModule effect, EffectContext context)
        {
            foreach (var handler in _handlers)
                if (handler.CanHandle(effect)) { handler.Apply(effect, context); break; }
        }
        private void ApplyHit(ISkillCaster caster, ISkillTarget target, Vector3 point, Vector3 aim, float damage, CastEffects effects, float targetRadius)
        {
            if (target.Team != caster.Team && damage > 0 && target is IDamageable health) health.ApplyDamage(damage * 100 / (100 + Mathf.Max(0, health.Armor)), caster);
            ApplyEffects(caster, target, point, aim, effects, targetRadius);
        }
        private void ApplyEffects(ISkillCaster caster, ISkillTarget target, Vector3 point, Vector3 aim, CastEffects effects, float targetRadius)
        {
            foreach (var effect in _order.Order(effects.Modules))
            {
                bool friendly = target.Team == caster.Team;
                if (effect is HealEffect ? !friendly : friendly && (!(effect is HitFeedbackEffect) || !HasHealing(effects))) continue;
                if (effect is GripMark mark) { effects.Grip?.Mark(mark); continue; }
                if (effect is HitFeedbackEffect feedback)
                {
                    if ((feedback is LaunchFeedback || feedback is SliceFeedback) && target.IsAlive) continue;
                    if (effects.ComboScaled.Contains(feedback) && effects.Swing is SwingStyle style)
                    {
                        if (feedback is CameraShakeFeedback && style.ComboRatio < 1) continue;
                        feedback = feedback.Snapshot();
                        float ratio = style.ComboRatio;
                        if (!style.Finishing && ratio < 1) ratio = ratio >= .5f ? .32f : 0;
                        SkillChargeGeometry.ScaleEffect(feedback, ratio);
                    }
                    if (feedback is CameraShakeFeedback shake && shake.Strength <= 0) continue;
                    if (feedback.TriggerMode == 1 && !effects.FiredFeedback.Add((HitFeedbackEffect)effect)) continue;
                    var key = (caster, effects.Skill, feedback.ModuleId);
                    if (_feedbackReady.TryGetValue(key, out var ready) && _clock.Time < ready) continue;
                    if (feedback.MinInterval > 0) _feedbackReady[key] = _clock.Time + feedback.MinInterval;
                    if (feedback is CutFeedback cut && target.IsAlive && target is IHitFlash receiver) receiver.Flash(cut.Flash);
                    if (feedback is HitAudioFeedback audio && audio.Alternate != null && audio.Clip != audio.FullClip)
                    {
                        _soundVariants.TryGetValue(key, out int index);
                        _soundVariants[key] = (index + 1) % (audio.Third == null ? 2 : 3);
                        var variant = (HitAudioFeedback)audio.Snapshot();
                        variant.Clip = index == 0 ? audio.Clip : index == 1 ? audio.Alternate : audio.Third;
                        feedback = variant;
                    }
                    var displacement = effects.Knockback == null ? Vector3.zero :
                        KnockbackEffectHandler.Delta(effects.Knockback, caster, point, effects.Direction);
                    if (feedback is LaunchFeedback launch && (effects.Knockback == null || launch.DistanceMode == 1))
                    {
                        var away = point - caster.Position;
                        away.z = 0;
                        displacement = (away.sqrMagnitude > .0001f ? away.normalized : caster.Rotation * Vector3.right) * launch.Distance;
                    }
                    if (displacement != Vector3.zero)
                        displacement = Walls.Limit(point, displacement, targetRadius);
                    var grip = effects.Grip;
                    if (feedback is PinchFeedback pinch && grip != null)
                    {
                        grip.Stop = Mathf.Max(grip.Stop, grip.Boosted ? pinch.BoostStop : grip.Tip ? pinch.Stop : pinch.BodyStop);
                        if (!grip.SoundPlayed || grip.Boosted)
                        {
                            Cue(grip.Boosted ? pinch.Crush : grip.Tip ? pinch.Hit : pinch.Body);
                            grip.SoundPlayed = true;
                        }
                        if (grip.Boosted && pinch.Shake > 0)
                            FeedbackRequested?.Invoke(new HitFeedbackRequest(new CameraShakeFeedback { Strength = pinch.Shake, Duration = pinch.Duration }, caster, target, point));
                    }
                    FeedbackRequested?.Invoke(new HitFeedbackRequest(feedback.Snapshot(), caster, target, point,
                        effects.Direction, displacement, effects.Radius, effects.Origin, effects.Projectile, effects.Swing, grip, grip?.Boosted == true));
                    continue;
                }
                Vector3? destination = effects.Destinations.TryGetValue(effect, out var value) ? value : (Vector3?)null;
                Action completed = null;
                if (effects.Completions.TryGetValue(effect, out var afterPull))
                {
                    afterPull.Grip = effects.Grip;
                    int generation = _generation;
                    completed = () =>
                    {
                        if (generation != _generation || !target.IsAlive) return;
                        ApplyEffects(caster, target, target.Position, aim, afterPull, target.Radius);
                    };
                }
                if (effect is PullEffect { Grip: 1 } && effects.Grip != null)
                {
                    effects.Grip.Reel(target, point, targetRadius, completed);
                    if (!effects.Grip.Failed) Cue(effects.Grip.Motion?.Reel);
                    continue;
                }
                ApplyEffect(effect, new EffectContext(caster, target, point, aim, destination, completed, effects.BaseDamage, effects.Direction, Walls));
            }
        }
        private static Vector3 GroundDelta(Vector3 from, Vector3 to)
        { var delta = to - from; delta.z = 0; return delta; }
        private static bool HasHealing(CastEffects effects) => effects != null && effects.Modules.Any(effect => effect is HealEffect);
        private IEnumerable<ISkillTarget> TargetsIncludingCaster(ISkillCaster caster, IEnumerable<ISkillTarget> launchTargets = null)
        {
            foreach (var target in launchTargets ?? _targets.Targets) yield return target;
            if (caster is ISkillTarget self) yield return self;
        }
        private static bool ValidTarget(SkillProjectile shot, ISkillTarget target) =>
            target != null && target.IsAlive && (target.Team != shot.Caster.Team || HasHealing(shot.Effects)) && !shot.HitTargets.Contains(target);
        private static void EndOutbound(SkillProjectile shot)
        {
            if (shot.Returning || shot.ReturnMultiplier <= 0) { shot.Finished = true; return; }
            shot.Returning = true;
            shot.HitTargets.Clear();
            shot.Speed *= shot.ReturnMultiplier;
            // Bound pursuit so a faster moving caster cannot keep the projectile alive forever.
            shot.Remaining = Mathf.Max(shot.OriginalRange, GroundDelta(shot.Position, shot.Caster.Position).magnitude) * 2;
        }
        private void ContinueAfterHit(SkillProjectile shot, ISkillTarget[] candidates)
        {
            if (shot.Returning) return;
            if (shot.Pierces > 0) { shot.Pierces--; return; }
            if (shot.Chains > 0)
            {
                ISkillTarget next = null; float nearest = shot.ChainDistance * shot.ChainDistance;
                foreach (var target in candidates)
                {
                    if (!ValidTarget(shot, target) || Walls.Blocked(shot.Position, target.Position)) continue;
                    float distance = GroundDelta(shot.Position, target.Position).sqrMagnitude;
                    if (distance > nearest || (next != null && distance == nearest)) continue;
                    nearest = distance; next = target;
                }
                if (next != null)
                {
                    shot.Chains--;
                    var delta = GroundDelta(shot.Position, next.Position);
                    if (delta.sqrMagnitude > .000001f) shot.Direction = delta.normalized;
                    shot.Remaining = shot.ChainDistance;
                    return;
                }
            }
            EndOutbound(shot);
        }
        /// <summary>Consumes swept collisions and leftover frame time across pierces, chains and return transitions.</summary>
        public void Tick(float deltaTime)
        {
            if (!float.IsFinite(deltaTime) || deltaTime <= 0) return;
            foreach (var key in _feedbackReady.Where(pair => pair.Value <= _clock.Time).Select(pair => pair.Key).ToArray()) _feedbackReady.Remove(key);
            int generation = _generation;
            foreach (var shot in _projectiles.ToArray())
            {
                if (shot.Finished) continue;
                if (shot.Caster is UnityEngine.Object obj && obj == null) { shot.Finished = true; continue; }
                var candidates = TargetsIncludingCaster(shot.Caster, shot.LaunchTargets).Distinct().ToArray();
                float time = deltaTime;
                while (time > 0 && !shot.Finished)
                {
                    float homeDistance = float.PositiveInfinity;
                    if (shot.Returning)
                    {
                        var home = GroundDelta(shot.Position, shot.Caster.Position);
                        homeDistance = home.magnitude;
                        if (homeDistance <= .001f) { shot.Finished = true; break; }
                        shot.Direction = home / homeDistance;
                    }
                    if (shot.Remaining <= .000001f) { EndOutbound(shot); continue; }
                    float distance = Mathf.Min(shot.Speed * time, shot.Remaining, homeDistance);
                    ISkillTarget first = null;
                    // Re-sweep on every substep, including after a pierce, turn or return.
                    float wall = Walls.Distance(shot.Position, shot.Direction, shot.Radius);
                    float nearest = Mathf.Min(distance, wall);
                    foreach (var target in candidates)
                    {
                        if (!ValidTarget(shot, target)) continue;
                        var offset = GroundDelta(target.Position, shot.Position);
                        float radius = shot.Radius + Mathf.Max(0, target.Radius);
                        float b = Vector3.Dot(offset, shot.Direction);
                        float c = offset.sqrMagnitude - radius * radius;
                        float discriminant = b * b - c;
                        if (discriminant < 0) continue;
                        float entry = c <= 0 ? 0 : -b - Mathf.Sqrt(discriminant);
                        if (entry < 0 || entry > nearest || entry >= wall || (first != null && entry == nearest)) continue;
                        if (Walls.Blocked(shot.Position + shot.Direction * entry, target.Position)) continue;
                        nearest = entry; first = target;
                    }
                    shot.Position += shot.Direction * nearest;
                    shot.Remaining = Mathf.Max(0, shot.Remaining - nearest);
                    time = Mathf.Max(0, time - nearest / shot.Speed);
                    if (wall <= nearest)
                    {
                        shot.Finished = true;
                        shot.HitWall = true;
                        break;
                    }
                    if (first != null)
                    {
                        shot.HitTargets.Add(first);
                        // A lethal hit can disable the collider before visual effects are dispatched.
                        float targetRadius = first.Radius;
                        ApplyHit(shot.Caster, first, shot.Position, shot.Aim, shot.Damage, shot.Effects, targetRadius);
                        if (_generation != generation) return;
                        if (shot.FullFirst != null)
                        {
                            ApplyEffects(shot.Caster, first, shot.Position, shot.Aim, shot.FullFirst, targetRadius);
                            if (_generation != generation) return;
                            shot.FullFirst = null;
                        }
                        bool pierced = !shot.Returning && shot.Pierces > 0 && shot.Remaining > .000001f;
                        ContinueAfterHit(shot, candidates);
                        if (pierced || shot.Finished || shot.Remaining <= .000001f)
                        {
                            var route = pierced ? shot.Pierced : shot.Terminal;
                            if (route.Modules.Count > 0) ApplyEffects(shot.Caster, first, shot.Position, shot.Aim, route, targetRadius);
                        }
                        if (_generation != generation) return;
                        Hit?.Invoke(shot, first);
                        if (_generation != generation) return;
                    }
                    else if (shot.Returning && nearest >= homeDistance) shot.Finished = true;
                    else if (shot.Remaining <= .000001f) EndOutbound(shot);
                    else break;
                }
            }
            _projectiles.RemoveAll(p => p.Finished);
            AdvanceActions();
        }
        /// <summary>Clears projectiles and cooldowns for a fresh test.</summary>
        public void Reset()
        {
            foreach (var grab in _grabs.Values) grab.Cancel();
            _grabs.Clear(); _meters.Clear(); _soundVariants.Clear(); _generation++; _actions.Clear();
            foreach (var shot in _projectiles) shot.Finished = true;
            _projectiles.Clear(); _ready.Clear(); _areaReady.Clear(); _feedbackReady.Clear();
            ResetPerformed?.Invoke();
        }
    }
}



















