using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>One enemy's windup, locked cast, swept movement and recovery on the fixed clock.</summary>
    internal sealed class EnemySkillAttack : ISkillCaster, ISkillClock, ITargetProvider
    {
        private readonly EnemyEncounter _world;
        private readonly SkillExecutor _executor;
        private readonly EnemyVictim _wall;
        private readonly List<ISkillTarget> _targets;
        private SkillDefinition _skill;
        private EnemyVictim _victim;
        private Vector2 _direction;
        private Vector2 _bodyPosition;
        private Vector2 _aim;
        private float _elapsed, _track, _windup, _active, _unlock, _travel;
        private double _start, _ready;
        private bool _cast;
        private const float WallSkin = .002f;

        internal EnemyDefinition Definition { get; }
        internal bool Busy { get; private set; }
        internal bool Ready => !Busy && UnityEngine.Time.fixedTimeAsDouble >= _ready;
        internal bool Warning => Busy && _elapsed < _windup;
        internal Vector2 Direction => _direction;
        internal float Progress => _windup > 0 ? Mathf.Clamp01(_elapsed / _windup) : 1;
        internal Vector3 Center { get; private set; }
        internal float Radius { get; private set; }
        // Bump reach is measured from the front of the actor, not the sprite pivot.
        public Vector3 Position => _skill != null && _skill.Attack is ConeAttack
            ? _bodyPosition + _direction * (Definition.Size * .5f) : _bodyPosition;
        public Quaternion Rotation => Quaternion.FromToRotation(Vector3.right, _direction);
        public int Team => 1;
        public double Time { get; private set; }
        public IEnumerable<ISkillTarget> Targets => _targets;

        internal EnemySkillAttack(EnemyEncounter world, EnemyDefinition data)
        {
            _world = world;
            Definition = data;
            _wall = new EnemyVictim(world.Health);
            _targets = new List<ISkillTarget>(world.Players.Length + 1);
            _executor = new SkillExecutor(this, this);
        }

        internal bool Visible(Vector2 from, Vector2 to)
        {
            _executor.Walls.Solids = _world.Truck.CombatWalls;
            return !_executor.Walls.Blocked(from, to);
        }

        internal void Start(Vector2 position, EnemyVictim player, bool front)
        {
            _skill = Definition.Skill;
            if (_skill == null || _skill.Attack == null) return;
            _bodyPosition = position;
            var area = _skill.Attack;
            _victim = player;
            _targets.Clear();
            foreach (var candidate in _world.Players) _targets.Add(candidate);
            var rect = _world.Truck.ExteriorRect;
            _wall.Contact = new Vector2(front ? rect.xMax + WallSkin : rect.xMin - WallSkin,
                Mathf.Clamp(position.y, rect.yMin, rect.yMax));
            if (player == null || area is CircleAttack) _targets.Add(_wall);
            _executor.Walls.Solids = _world.Truck.CombatWalls;
            _start = UnityEngine.Time.fixedTimeAsDouble;
            _elapsed = 0;
            _windup = area.Windup;
            _track = Mathf.Min(_windup, Definition.TrackSeconds);
            _active = area.ActiveTime;
            _travel = Definition.Travel;
            _unlock = _windup + _active + area.Recovery;
            _ready = _start + _windup + _active + area.Recovery + area.Settings.Cooldown;
            _cast = false;
            Busy = true;
            Aim();
        }

        private void Aim()
        {
            if (_victim != null && !_victim.Available) return;
            Vector2 delta = (_victim == null ? _wall.Contact : (Vector2)_victim.Position) - _bodyPosition;
            _direction = delta.sqrMagnitude > 0 ? delta.normalized : Vector2.right;
            var area = _skill.Attack;
            _aim = (Vector2)Position + _direction * area.Settings.Distance;
            if (area is CircleAttack circle)
            {
                // The truck's outer face is solid. Keep the impact on the visible side of it.
                float limit = _executor.Walls.Distance(Position, _direction);
                _aim = (Vector2)Position + _direction * Mathf.Min(area.Settings.Distance, Mathf.Max(0, limit - WallSkin));
                Center = SkillPositions.AttackPosition(_skill, area, this, _aim);
                Radius = SkillChargeGeometry.Radius(_skill, circle, 0);
                Rect rect = _world.Truck.ExteriorRect;
                Vector2 nearest = Vector2.Max(rect.min, Vector2.Min(rect.max, Center));
                _wall.Contact = nearest + ((Vector2)Center - nearest).normalized * WallSkin;
            }
            else Radius = 0;
        }

        internal Vector2 Step(Vector2 position)
        {
            _bodyPosition = position;
            float previous = _elapsed;
            _elapsed = (float)(UnityEngine.Time.fixedTimeAsDouble - _start);
            if (!_cast)
            {
                if (previous < _track) Aim();
                if (_elapsed < _track) return Vector2.zero;
                // Snapshot the locked aim now, retaining the original start of windup.
                Time = _start;
                if (_executor.TryCast(_skill, this, _aim, 0, SkillKind.NormalAttack) != CastResult.Success)
                {
                    Busy = false;
                    return Vector2.zero;
                }
                _cast = true;
            }
            Time = UnityEngine.Time.fixedTimeAsDouble;
            _executor.Tick(UnityEngine.Time.fixedDeltaTime);
            if (_elapsed >= _unlock) Busy = false;
            if (_travel <= 0 || _active <= 0) return Vector2.zero;
            float step = Mathf.Clamp(_elapsed - _windup, 0, _active) - Mathf.Clamp(previous - _windup, 0, _active);
            return _direction * (_travel * step / _active);
        }

        internal void StopTravel() => _travel = 0;

        internal void Cancel(bool resetCooldown)
        {
            _executor.Reset();
            Busy = false;
            _travel = 0;
            if (resetCooldown) _ready = 0;
        }
    }
}
