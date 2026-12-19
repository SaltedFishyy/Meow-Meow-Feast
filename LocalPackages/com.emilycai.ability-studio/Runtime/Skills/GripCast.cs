using System;
using System.Linq;
using AbilityStudio.Model;
using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>One line action shared by hit sampling, tracked motion and both renderers.</summary>
    public sealed class GripCast
    {
        private readonly SkillExecutor _world;
        private readonly SkillDefinition _skill;
        private readonly LineThrustAttack _line;
        private readonly SkillReleaseSession _session;
        private readonly float _charge, _length, _width;
        private Vector3 _origin, _direction;
        private string _mark;
        private double _expires;
        private int _life;
        internal readonly PullEffect Pull;
        internal readonly CrushEffect Crush;
        internal readonly string MarkSource;
        internal GripCast FollowUp;
        internal bool Failed, Boosted, Tip, SoundPlayed;
        public bool Pending { get; private set; }
        public ISkillCaster Caster { get; }
        public GripMotion Motion { get; }
        public double Start { get; }
        public double? Contact { get; private set; }
        internal bool JustAttached => Contact == _world.Time;
        public float Windup { get; }
        public float ActiveTime { get; }
        public bool Charging => _session != null;
        public bool Cancelled => Failed || Charging && !_session.IsCharging;
        public float Charge => Charging ? _session.ChargeRatio : _charge;
        public float Length => Charging ? SkillChargeGeometry.Length(_skill, _line, Charge) : _length;
        public float Width => Charging ? SkillChargeGeometry.Width(_skill, _line, Charge) : _width;
        public bool Grabbing => Pull != null;
        public float Travel => Pull?.Duration ?? 0;
        public ISkillTarget Target { get; private set; }
        private Vector3 _from, _to;
        public bool Marked => _mark != null && _world.Time < _expires && ValidTarget;
        public float Stop { get; internal set; }
        public bool HasHit { get; internal set; }
        public Vector3 Origin => Charging || !Grabbing ? Caster.Position : _origin;
        public Vector3 Direction
        {
            get
            {
                if (!Contact.HasValue && FollowUp?.Marked == true) return (FollowUp.Target.Position - Origin).normalized;
                if (!Contact.HasValue && (Charging || _line.AimMode == 1) && Caster is ILaunchAim pointer)
                {
                    Vector2 delta = pointer.LaunchAim(Origin + _direction) - Origin;
                    if (delta.sqrMagnitude > .0001f) return delta.normalized;
                }
                return _direction;
            }
        }

        internal GripCast(SkillExecutor world, SkillDefinition skill, LineThrustAttack line, ISkillCaster caster,
            Vector3 origin, Vector3 direction, float charge, SkillReleaseSession session = null)
        {
            _world = world; _skill = skill; _line = line; Caster = caster;
            _origin = origin; _direction = direction; _charge = charge; _session = session;
            _length = SkillChargeGeometry.Length(skill, line, charge);
            _width = SkillChargeGeometry.Width(skill, line, charge);
            Start = world.Time; Windup = line.Windup; ActiveTime = line.ActiveTime;
            Motion = skill.Responses.OfType<GripMotion>().FirstOrDefault(r => skill.BindingSource(r.ModuleId, BindingRules.Grip) == line.ModuleId)?.Snapshot();
            foreach (var effect in skill.Effects)
            {
                if (skill.BindingSource(effect.ModuleId, BindingRules.Targets) != line.ModuleId) continue;
                if (effect is PullEffect pull && pull.Grip == 1)
                    Pull = new PullEffect { Grip = 1, StopDistance = pull.StopDistance, Duration = pull.Duration, Buffer = pull.Buffer };
                if (effect is CrushEffect crush)
                {
                    Crush = crush.Snapshot();
                    MarkSource = skill.BindingSource(crush.ModuleId, BindingRules.Mark);
                }
            }
        }

        internal void Bite(Vector3 origin, Vector3 direction)
        { Contact = _world.Time; _origin = origin; _direction = direction; }

        /// <summary>Choose by angle first. A nearer body intersecting the chosen ray intercepts the jaws.</summary>
        public ISkillTarget Pick()
        {
            Vector2 dir = Direction;
            Vector3 origin = Origin;
            float length = Length, width = Width;
            ISkillTarget best = null;
            float alignment = float.NegativeInfinity, distance = float.PositiveInfinity;
            bool Eligible(ISkillTarget t) => t != null && t.IsAlive && t.Team != Caster.Team &&
                RectangleGeometry.Intersects(origin, dir, length, width, t.Position, t.Radius) &&
                !_world.Walls.Blocked(origin, t.Position) && !_world.Walls.Blocked(Caster.Position, t.Position);
            foreach (var target in _world.GripTargets)
            {
                if (!Eligible(target)) continue;
                Vector2 offset = target.Position - origin;
                float score = Vector2.Dot(dir, offset.normalized);
                if (score < alignment || score == alignment && offset.sqrMagnitude >= distance) continue;
                alignment = score; distance = offset.sqrMagnitude; best = target;
            }
            if (best == null) return null;
            Vector2 ray = ((Vector2)(best.Position - origin)).normalized;
            float first = Mathf.Sqrt(distance);
            foreach (var target in _world.GripTargets)
            {
                if (target == best || !Eligible(target)) continue;
                Vector2 offset = target.Position - origin;
                float along = Vector2.Dot(offset, ray);
                if (along < 0 || along >= first || (offset - ray * along).sqrMagnitude > target.Radius * target.Radius) continue;
                first = along; best = target;
            }
            return best;
        }

        private bool ValidTarget => Target != null && Target.IsAlive && (!(Target is IGripTarget actor) || actor.Life == _life);
        internal bool Check()
        {
            if (Pending && (!ValidTarget || Caster is ISkillTarget owner && !owner.IsAlive ||
                Target is IGripTarget actor && actor.HeldBy != this ||
                _world.Walls.Blocked(Caster.Position, Target.Position) ||
                _world.Walls.Blocked(Target.Position, _to, Target.Radius))) Cancel();
            return Pending;
        }

        internal void Cancel()
        {
            Failed = true; _mark = null; Pending = false;
            if (Target is IGripTarget actor && actor.HeldBy == this) actor.ReleaseGrip();
        }

        internal void Reel(ISkillTarget target, Vector3 point, float radius, Action completed)
        {
            Target = target; _from = point;
            Vector2 offset = point - _origin;
            var goal = offset.magnitude <= Pull.StopDistance ? point : _origin + _direction * Pull.StopDistance;
            _to = _world.Walls.Clip(point, goal, radius);
            if (!target.IsAlive) return;
            if ((_to - goal).sqrMagnitude > .000001f || !(target is ITrackedDisplaceable body))
            { Cancel(); return; }
            Pending = true;
            if (target is IGripTarget actor)
            {
                _life = actor.Life;
                actor.BeginGrip(this, _to - point, Travel, Arrive);
            }
            else body.DisplaceTracked(_to - point, Travel, Arrive);
            void Arrive()
            {
                if (!Pending) return;
                Vector3 actual = target is IGripTarget held ? held.GripPosition : target.Position;
                if (!Check() || ((Vector2)(actual - _to)).sqrMagnitude > .0025f) { Cancel(); return; }
                Pending = false;
                if (target is IGripTarget victim) victim.ReleaseGrip();
                completed?.Invoke();
            }
        }

        internal void Mark(GripMark mark) { _expires = _world.Time + mark.Duration; _mark = mark.ModuleId; }
        internal bool Consume(GripCast attack, ISkillTarget victim)
        {
            if (!Marked || _skill != attack._skill || _mark != attack.MarkSource || Target != victim) return false;
            _mark = null;
            return true;
        }

        /// <summary>Use the same return path for a lethal copy as for a living target.</summary>
        public Vector3 JawPosition(double now) => Pending && ValidTarget ? Target.Position :
            Vector3.Lerp(_from, _to, Mathf.SmoothStep(0, 1, (float)(now - Contact.GetValueOrDefault()) / Travel));
    }
}
