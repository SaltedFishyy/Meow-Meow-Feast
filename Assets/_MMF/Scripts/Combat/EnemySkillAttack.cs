using System.Collections.Generic;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using MMF.Data;
using UnityEngine;
using Slot = MMF.Data.EnemyDefinition.Slot;

namespace MMF.Combat
{
    /// <summary>One enemy's windup, locked cast, swept movement and recovery on the fixed clock.</summary>
    public sealed class EnemySkillAttack : ISkillCaster, ISkillClock, ITargetProvider
    {
        private readonly EnemyEncounter _world;
        private readonly Collider2D _body;
        private readonly SkillExecutor _executor;
        private readonly EnemyVictim _wall;
        private readonly MonsterTruckRoutine _routine;
        private readonly EnemyVictim[] _players;
        private readonly EnemyAttackCycle _cycle;
        private readonly EnemyShockwave _wave;
        private bool _waveCast, _blocked;
        private double _impactTime;
        private readonly List<ISkillTarget> _targets;
        private SkillDefinition _skill;
        private EnemyVictim _victim;
        private Vector2 _direction;
        private Vector2 _bodyPosition;
        private Vector2 _aim;
        private float _elapsed, _track, _windup, _active, _travel;
        private double _start, _now;
        private bool _cast;
        private const float WallSkin = .002f;

        internal EnemyDefinition Definition { get; }
        public bool Busy => _cycle.Busy;
        public bool Warning => Busy && _elapsed < _windup;
        public Vector2 Direction => _direction;
        public float Progress => _windup > 0 ? Mathf.Clamp01(_elapsed / _windup) : 1;
        public Vector3 Center { get; private set; }
        public float Radius { get; private set; }
        public bool Secondary => _cycle.Current == Slot.B;
        public EnemyAttackCycle Cycle => _cycle;
        internal EnemyShockwave Wave => _wave;
        internal bool WaveCast => _waveCast;
        internal float PushScale => Definition.PushScaleFor(_cycle.Current);
        internal bool CanDamageTruck => Definition.Policy != EnemyDefinition.Strategy.Tank || _routine.CanAttackTruck;
        internal void TruckHit()
        {
            if (Definition.Policy == EnemyDefinition.Strategy.Tank)
                _routine.Step(true, false, false, _bodyPosition, 0);
        }
        // Bump reach is measured from the front of the actor, not the sprite pivot.
        public Vector3 Position => _skill != null && _skill.Attack is ConeAttack
            ? _bodyPosition + _direction * (Definition.Size * .5f) : _bodyPosition;
        public Quaternion Rotation => Quaternion.FromToRotation(Vector3.right, _direction);
        public int Team => 1;
        public double Time { get; private set; }
        public IEnumerable<ISkillTarget> Targets => _targets;

        internal EnemySkillAttack(EnemyEncounter world, EnemyDefinition data, MonsterTruckRoutine routine, Collider2D body)
            : this(data, world.Players)
        {
            _world = world;
            _body = body;
            _routine = routine;
            _wall = new EnemyVictim(world.Health);
        }

        private EnemySkillAttack(EnemyDefinition data, EnemyVictim[] players)
        {
            Definition = data;
            _players = players;
            _cycle = new EnemyAttackCycle(data);
            _targets = new List<ISkillTarget>(players.Length + 1);
            _executor = new SkillExecutor(this, this);
            _wave = new EnemyShockwave(players, _executor.Walls);
        }

        /// <summary>Isolated workshop opponent. No scene objects or global clock.</summary>
        public EnemySkillAttack(EnemyDefinition data, Rect? arena, System.Action<float, Vector2> hit)
            : this(data, new[] { new EnemyVictim(hit) })
        {
            _executor.Walls.Arena = arena;
        }

        /// <summary>Read-only path and front for the preview renderer.</summary>
        public (Vector2 origin, Vector2 front, float width, float reach, bool flying) PreviewWave =>
            (_wave.Origin, _wave.Front, _wave.Width, Warning && _waveCast ? _wave.Reach : 0, _wave.Flying);

        /// <summary>Clears the isolated world including any already launched wave.</summary>
        public void ResetPreview()
        {
            Cancel(true, 0);
            _wave.Reset();
        }

        /// <summary>Returns null when the preview body may pursue the player normally.</summary>
        public Vector2? PreviewStep(double now, float delta, Vector2 position, Vector2 target, float radius,
            bool vulnerable, bool controlled, bool allowRush)
        {
            var player = _players[0];
            player.Contact = target;
            player.PreviewRadius = radius;
            player.PreviewAvailable = vulnerable;
            _wave.Tick(now);
            if (controlled)
            {
                if (Busy) Cancel(false, now);
                return Vector2.zero;
            }
            if (!Busy)
            {
                float gap = Vector2.Distance(position, target) - radius - Definition.Size * .5f;
                var slot = _cycle.Select(gap, now);
                if (!vulnerable || slot == null || slot == Slot.B && !allowRush) return null;
                Start(position, player, false, slot.Value, now);
            }
            return Step(position, now, delta);
        }

        internal bool Visible(Vector2 from, Vector2 to)
        {
            _executor.Walls.Solids = _world.Truck.CombatWalls;
            return !_executor.Walls.Blocked(from, to);
        }

        internal void Start(Vector2 position, EnemyVictim player, bool front, Slot slot, double now)
        {
            _skill = Definition.AttackFor(slot);
            if (_skill == null || _skill.Attack == null) return;
            _bodyPosition = position;
            var area = _skill.Attack;
            _cycle.Begin(slot, now);
            _victim = player;
            _targets.Clear();
            foreach (var candidate in _players) _targets.Add(candidate);
            if (_world != null)
            {
                var rect = _world.Truck.ExteriorRect;
                _wall.Contact = new Vector2(front ? rect.xMax + WallSkin : rect.xMin - WallSkin,
                    Mathf.Clamp(position.y, rect.yMin, rect.yMax));
                if (player == null || area is CircleAttack) _targets.Add(_wall);
                _executor.Walls.Solids = _world.Truck.CombatWalls;
                _executor.Walls.Arena = _world.Arena;
            }
            _start = now;
            _elapsed = 0;
            _windup = area.Windup;
            _track = Secondary ? 0 : Mathf.Min(_windup, Definition.TrackSeconds);
            _active = area.ActiveTime;
            _waveCast = Secondary && Definition.Policy == EnemyDefinition.Strategy.Tank && area is LineThrustAttack;
            _travel = _cycle.ChargingForward ? area.Settings.Distance : 0;
            _cast = _blocked = false;
            _executor.Reset();
            Aim();
        }

        private void Aim()
        {
            if (_victim != null && !_victim.Available) return;
            Vector2 delta = (_victim == null ? _wall.Contact : (Vector2)_victim.Position) - _bodyPosition;
            _direction = delta.sqrMagnitude > 0 ? delta.normalized : Vector2.right;
            var area = _skill.Attack;
            _aim = (Vector2)Position + _direction * area.Settings.Distance;
            if (_waveCast)
                _wave.Aim(_bodyPosition + _direction * (Definition.Size * .5f), _direction, (LineThrustAttack)area, PushScale);
            if (area is CircleAttack circle)
            {
                // The truck's outer face is solid. Keep the impact on the visible side of it.
                float limit = _executor.Walls.Distance(Position, _direction);
                _aim = (Vector2)Position + _direction * Mathf.Min(area.Settings.Distance, Mathf.Max(0, limit - WallSkin));
                Center = SkillPositions.AttackPosition(_skill, area, this, _aim);
                Radius = SkillChargeGeometry.Radius(_skill, circle, 0);
                if (_world == null) return;
                Rect rect = _world.Truck.ExteriorRect;
                Vector2 nearest = Vector2.Max(rect.min, Vector2.Min(rect.max, Center));
                _wall.Contact = nearest + ((Vector2)Center - nearest).normalized * WallSkin;
            }
            else Radius = 0;
        }

        internal Vector2 Step(Vector2 position, double now, float delta)
        {
            _bodyPosition = position;
            float previous = _elapsed;
            _now = now;
            _elapsed = (float)(now - _start);
            if (_waveCast)
            {
                if (!_cast && !Warning)
                {
                    _wave.Launch(_start + _windup);
                    _cast = true;
                }
                _cycle.Advance(now);
                return Vector2.zero;
            }
            if (!_cast)
            {
                if (previous < _track) Aim();
                if (_elapsed < _track) return Vector2.zero;
                // Snapshot the locked aim now, retaining the original start of windup.
                Time = _start;
                if (_executor.TryCast(_skill, this, _aim, 0, SkillKind.NormalAttack) != CastResult.Success)
                {
                    _cycle.Interrupt(now);
                    return Vector2.zero;
                }
                _cast = true;
            }
            if (_cycle.Current == Slot.B && !_cycle.ChargingForward)
            {
                _cycle.Advance(now);
                return Vector2.zero;
            }
            // Sample the final physics contact before advancing into recovery.
            Time = _travel > 0 && previous < _windup + _active && _elapsed >= _windup + _active
                ? _start + _windup + _active - 1e-6 : now;
            _executor.Tick(delta);
            if (_blocked)
            {
                ResolveCornerContact();
                EndTravel(_impactTime);
            }
            if (_elapsed >= _windup + _active) _cycle.Impact(_start + _windup + _active);
            _cycle.Advance(now);
            if (_travel <= 0 || _active <= 0) return Vector2.zero;
            bool accelerate = Definition.Policy == EnemyDefinition.Strategy.Swarm;
            float At(float t) => EnemyAttackCycle.TravelAt(t - _windup, _active, _travel, Definition.Speed, accelerate);
            return _direction * (At(_elapsed) - At(previous));
        }

        // Box corners can stop physics before the graph's circular target proxy reaches the line.
        // A successful graph hit already cleared _blocked. Only consider actual front contacts here.
        private void ResolveCornerContact()
        {
            if (_body == null || !(_skill.Attack is LineThrustAttack line)) return;
            float closest = float.PositiveInfinity;
            EnemyVictim first = null;
            foreach (var player in _players)
            {
                if (!player.IsAlive) continue;
                Vector2 offset = (Vector2)player.Position - _bodyPosition;
                float along = Vector2.Dot(offset, _direction);
                if (along <= 0 || along >= closest ||
                    Mathf.Abs(Vector2.Dot(offset, Vector2.Perpendicular(_direction))) > line.Width * .5f + player.Radius)
                    continue;
                var contact = _body.Distance(player.Collider);
                if (!contact.isValid || contact.distance > Physics2D.defaultContactOffset * 4 ||
                    _executor.Walls.Blocked(_bodyPosition, player.Position)) continue;
                closest = along;
                first = player;
            }
            first?.ApplyDamage(line.Settings.BaseDamage, this);
        }

        internal void StopTravel() => EndTravel(_now);

        private void EndTravel(double now)
        {
            if (_travel <= 0) return;
            _cycle.Impact(now);
            _travel = 0;
            _blocked = false;
        }

        /// <summary>Finish the charge once physics has committed its last contact.</summary>
        public void Obstacle()
        {
            _blocked = _travel > 0;
            _impactTime = _now;
        }

        internal void Cancel(bool resetCooldown, double now)
        {
            _executor.Reset();
            _travel = 0;
            if (resetCooldown) _cycle.Reset();
            else _cycle.Interrupt(now);
        }
    }
}
