using AbilityStudio.Model;
using UnityEngine;
using System.Linq;
namespace AbilityStudio.Runtime
{
    /// <summary>Input-independent press/hold/release lifecycle shared by gameplay adapters and tests.</summary>
    public sealed class SkillReleaseSession
    {
        private readonly SkillExecutor _executor;
        private SkillDefinition _skill;
        private ISkillCaster _caster;
        private string _releaseId;
        private int _generation;
        private SkillKind _kind;
        private bool _weaponMode;
        private SkillDefinition _repeat;
        private ISkillCaster _repeatCaster;
        private Vector3 _repeatAim;
        private int _repeatGeneration;
        private double _repeatAt;
        /// <summary>Whether the normal button is held for automatic attacks.</summary>
        public bool Repeating => _repeat != null && _repeatGeneration == _executor.Generation;

        /// <summary>Starts a physical button press. Programmatic Press remains a single attack.</summary>
        public CastResult PressHeld(SkillDefinition skill, ISkillCaster caster, Vector3 aim, SkillKind slot)
        {
            bool continuous = skill != null && slot == SkillKind.NormalAttack &&
                skill.ReleaseFor(slot) is InstantRelease instant && instant.Repeat == 1;
            if (slot == SkillKind.SpecialAttack && Repeating && Buffered && _kind == SkillKind.NormalAttack)
                _queued = null;
            var result = Press(skill, caster, aim, slot);
            if (continuous && !IsCharging && result != CastResult.Invalid && result != CastResult.Stunned)
            {
                _repeat = skill; _repeatCaster = caster; _repeatAim = aim - caster.Position;
                _repeatGeneration = _executor.Generation;
                ScheduleRepeat();
            }
            return result;
        }

        /// <summary>Releasing the button must not cancel a queued special attack.</summary>
        public void StopRepeat()
        {
            // A buffered physical tap is independent of the held-button repeat.
            _repeat = null;
            _repeatCaster = null;
        }

        private void ScheduleRepeat() => _repeatAt = _executor.Time +
            _executor.CooldownRemaining(_repeat, _repeatCaster, SkillKind.NormalAttack);

        private void RepeatNormal()
        {
            if (!Repeating || _executor.Time + 1e-6 < _repeatAt || _executor.Busy(_repeatCaster)) return;
            if (_repeatCaster is Object obj && obj == null || _repeatCaster is ISkillTarget actor && !actor.IsAlive ||
                _repeatCaster is IStatusReceiver status && status.IsStunned ||
                !(_repeat.ReleaseFor(SkillKind.NormalAttack) is InstantRelease release) || release.Repeat != 1)
            { StopRepeat(); return; }
            var aim = _repeatCaster.Position + _repeatAim;
            if (_repeatCaster is ILaunchAim pointer) aim = pointer.LaunchAim(aim);
            _executor.TryCast(_repeat, _repeatCaster, aim, 0, SkillKind.NormalAttack);
            if (Repeating) ScheduleRepeat();
        }

        private GripCast _queuedGrip;
        private SkillDefinition _queued;
        private Vector3 _queuedAim;
        private double _readyAt;
        /// <summary>True while an instant press is pending in this world.</summary>
        public bool Buffered => _queued != null && _generation == _executor.Generation;
        /// <summary>Input slot currently being held.</summary>
        public SkillKind Slot => _kind;
        /// <summary>Movement scale shared by the game and both previews.</summary>
        public float MovementScale => IsCharging ? _chargeSpeed : _executor.MovementScale(_caster);
        public bool ChargingGrip { get; private set; }
        private float _chargeSpeed;
        private float _elapsed, _duration;
        /// <summary>Creates one input session for one caster.</summary>
        public SkillReleaseSession(SkillExecutor executor) { _executor = executor; }
        /// <summary>True while a valid charge is held.</summary>
        public bool IsCharging => _skill != null;
        /// <summary>Current normalized charge, saturated at one until release.</summary>
        public float ChargeRatio => IsCharging ? Mathf.Clamp01(_elapsed / _duration) : 0;
        /// <summary>Press begins charging without damage/cooldown, or immediately casts an instant skill.</summary>
        public CastResult Press(SkillDefinition skill, ISkillCaster caster, Vector3 aim, SkillKind? slot = null)
        {
            if (IsCharging && Valid) return CastResult.Busy;
            if (caster == null || SkillValidator.HasErrors(skill)) return CastResult.Invalid;
            if (IsCharging) Cancel();
            if (caster is IStatusReceiver status && status.IsStunned) return CastResult.Stunned;
            bool busy = _executor.Busy(caster);
            var selectedSlot = slot ?? skill.Kind;
            var selectedRelease = skill.ReleaseFor(selectedSlot);
            if (skill.WeaponMode && (selectedRelease == null || !skill.AttacksFor(selectedSlot).Any())) return CastResult.Invalid;
            float cooldown = _executor.CooldownRemaining(skill, caster, selectedSlot);
            if (busy || cooldown > 0)
            {
                if (skill.AreaGraph && selectedRelease is InstantRelease && !Buffered)
                {
                    var area = skill.AttacksFor(selectedSlot).FirstOrDefault();
                    double now = _executor.Time;
                    double ready = System.Math.Max(_executor.UnlockTime(caster), now + cooldown);
                    var grip = selectedSlot == SkillKind.NormalAttack ? _executor.Returning(caster) : null;
                    float window = grip?.Pull.Buffer ?? area?.InputBuffer ?? 0;
                    if (window > 0 && ready - now <= window + 1e-6)
                    {
                        _queuedGrip = grip;
                        _queued = skill; _queuedAim = aim - caster.Position; _readyAt = ready;
                        _kind = selectedSlot; _caster = caster; _generation = _executor.Generation;
                        _releaseId = selectedRelease.ModuleId;
                        return CastResult.Buffered;
                    }
                }
                return busy ? CastResult.Busy : CastResult.OnCooldown;
            }
            bool gripCharge = selectedRelease is ChargeRelease &&
                skill.AttacksFor(selectedSlot).Any(a => a is LineThrustAttack { Priority: 1 });
            if (selectedSlot != SkillKind.SpecialAttack || !Repeating || selectedRelease is ChargeRelease && !gripCharge)
                Cancel();
            else { _queued = null; _queuedGrip = null; }
            _caster = caster;
            if (!(selectedRelease is ChargeRelease charge)) return _executor.TryCast(skill, caster, aim, 0, selectedSlot);
            _chargeSpeed = skill.AreaGraph ? skill.AttacksFor(selectedSlot).Min(a => a.MovePercent) / 100f : 1f;
            _skill = skill; _releaseId = charge.ModuleId; _duration = charge.Duration;
            _elapsed = 0; _generation = _executor.Generation; _kind = selectedSlot; _weaponMode = skill.WeaponMode;
            ChargingGrip = gripCharge;
            _executor.BeginCharge(skill, selectedSlot, caster, aim, this);
            return CastResult.Charging;
        }
        private bool Valid => IsCharging && _generation == _executor.Generation && _skill.WeaponMode == _weaponMode && (_weaponMode || _skill.Kind == _kind) &&
            _skill.ReleaseFor(_kind)?.ModuleId == _releaseId && (!_weaponMode || _skill.AttacksFor(_kind).Any()) && !SkillValidator.HasErrors(_skill) &&
            !(_caster is Object obj && obj == null) && !(_caster is IStatusReceiver status && status.IsStunned);
        /// <summary>Advances a held charge; reset, incompatible edits and stun cancel without casting.</summary>
        public void Tick(float deltaTime)
        {
            if (_queued != null)
            {
                if (_queuedGrip?.Failed == true || !Buffered || (_caster is Object obj && obj == null) || (_caster is ISkillTarget target && !target.IsAlive) ||
                    (_caster is IStatusReceiver status && status.IsStunned)) { Cancel(); return; }
                if (_executor.Time + 1e-6 < _readyAt || _executor.Busy(_caster)) return;
                if (_queuedGrip?.Failed == true) { Cancel(); return; }
                if (_executor.CooldownRemaining(_queued, _caster, _kind) > 0) return;
                var queued = _queued;
                var grip = _queuedGrip;
                _queuedGrip = null;
                _queued = null;
                if (grip != null && grip.Marked) _queuedAim = grip.Target.Position - _caster.Position;
                if (queued.ReleaseFor(_kind) is InstantRelease release && release.ModuleId == _releaseId)
                    _executor.CastBuffered(queued, _caster, _caster.Position + _queuedAim, _kind, grip);
                return;
            }
            if (!IsCharging) { RepeatNormal(); return; }
            if (!Valid) { Cancel(); return; }
            bool wasFull = _elapsed >= _duration;
            if (float.IsFinite(deltaTime) && deltaTime > 0) _elapsed = Mathf.Min(_duration, _elapsed + deltaTime);
            if (!wasFull && _elapsed >= _duration) _executor.ChargeReady(_skill, _kind);
        }
        /// <summary>Snapshots charge and uses the current aim exactly once on release.</summary>
        public CastResult Release(Vector3 aim)
        {
            if (!Valid) { Cancel(); return CastResult.Invalid; }
            var skill = _skill; var caster = _caster; float ratio = ChargeRatio;
            var slot = _kind;
            if (ChargingGrip && Repeating) { ChargingGrip = false; _skill = null; _elapsed = 0; }
            else Cancel();
            return _executor.TryCast(skill, caster, aim, ratio, slot);
        }
        /// <summary>Cancels without damage or spending cooldown.</summary>
        public void Cancel() { StopRepeat(); ChargingGrip = false; _queuedGrip = null; _queued = null; _skill = null; _elapsed = 0; }
    }
}
