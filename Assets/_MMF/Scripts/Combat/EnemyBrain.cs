using AbilityStudio.Runtime;
using MMF.Data;
using UnityEngine;
using Slot = MMF.Data.EnemyDefinition.Slot;

namespace MMF.Combat
{
    /// <summary>Chooses targets and steering without changing the legacy customer or dumpling AI.</summary>
    [RequireComponent(typeof(Monster), typeof(MonsterTargeting), typeof(MonsterTruckRoutine))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        [SerializeField] private EnemyEncounter _world;
        private readonly EnemyAggro _aggro = new();
        private MonsterTargeting _targeting;
        private MonsterTruckRoutine _routine;
        private Collider2D _body;
        private EnemyDefinition _data;
        private EnemyTelegraph _warning;
        private Vector2 _formation;
        private bool _truckAttack;
        private bool _launched;
        private EnemySkillAttack _attack;
        private MonsterSkillTarget _status;
        private int _rushIndex = -1, _intent = -1;
        internal EnemyShockwave Wave => _attack.Wave;

        private void Awake()
        {
            _data = GetComponent<Monster>().Enemy;
            _body = GetComponent<Collider2D>();
            _targeting = GetComponent<MonsterTargeting>();
            _routine = GetComponent<MonsterTruckRoutine>();
            _warning = GetComponent<EnemyTelegraph>();
            _attack = new EnemySkillAttack(_world, _data, _routine, _body);
            if (_data.Policy == EnemyDefinition.Strategy.Swarm) _rushIndex = _world.RushSlots.Register();
        }

        // Monster creates its skill target in Awake.
        private void Start() => _status = GetComponent<MonsterSkillTarget>();

        private void OnDisable()
        {
            _attack?.Cancel(true, Time.fixedTimeAsDouble);
            if (_rushIndex >= 0) _world.RushSlots.Set(_rushIndex, -1, 0, false);
            _aggro.Select(-1, 0, 0);
        }

        internal void SetFormation(int slot, int count)
        {
            float angle = 2 * Mathf.PI * slot / count;
            _formation = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        internal void OnWeaponHit(ISkillCaster source)
        {
            if (source == null || _data.Policy != EnemyDefinition.Strategy.Basic) return;
            for (int i = 0; i < _world.Players.Length; i++)
            {
                var player = _world.Players[i];
                if (player.Weapon != source || !player.Available) continue;
                float distance = Vector2.Distance(transform.position, player.Position);
                if (i == _aggro.Target || distance <= _data.ChaseStartDistance)
                    _aggro.Hit(i, Time.timeAsDouble, distance, _attack.Busy);
                return;
            }
        }

        internal void Interrupt()
        {
            if (!_attack.Busy) return;
            _attack.Cancel(false, Time.fixedTimeAsDouble);
            if (_rushIndex >= 0) _world.RushSlots.Set(_rushIndex, -1, 0, false);
            _warning.Clear();
        }

        internal void StopTravel() => _attack.Obstacle();

        private float Gap(Vector2 position, EnemyVictim player)
        {
            if (!player.IsAlive) return float.PositiveInfinity;
            var separation = _body.Distance(player.Collider);
            return separation.isValid && _attack.Visible(position, player.Position)
                ? separation.distance : float.PositiveInfinity;
        }

        // The encounter samples all contenders before any monster can claim a rush.
        internal void Prepare()
        {
            Vector2 position = _body.attachedRigidbody.position;
            if (_data.Policy == EnemyDefinition.Strategy.Tank)
                _routine.Step(false, AtTruck(position, _targeting.TargetsFront), false, position, Time.fixedDeltaTime);
            if (_rushIndex < 0) return;
            if (_attack.Cycle.Rushing)
            {
                _world.RushSlots.Set(_rushIndex, _aggro.Target, 0, true);
                return;
            }
            _intent = _attack.Busy || (_status != null && (_status.IsStunned || _status.HeldBy != null))
                ? -1 : Choose(position);
            float gap = _intent < 0 ? float.PositiveInfinity : Gap(position, _world.Players[_intent]);
            bool candidate = _attack.Cycle.Select(gap, Time.fixedTimeAsDouble) == Slot.B;
            _world.RushSlots.Set(_rushIndex, candidate ? _intent : -1, gap, false);
        }

        private bool InSight(int index, Vector2 position, float range)
        {
            if (index < 0) return false;
            EnemyVictim player = _world.Players[index];
            return player.Available && ((Vector2)player.Position - position).sqrMagnitude <= range * range;
        }

        private int Choose(Vector2 position)
        {
            bool tank = _data.Policy == EnemyDefinition.Strategy.Tank;
            bool swarm = _data.Policy == EnemyDefinition.Strategy.Swarm;
            int candidate = _aggro.Resolve(_data.Policy, _data.QuietSeconds);
            if (!tank)
            {
                if (candidate != _aggro.Target && InSight(candidate, position, _data.ChaseStartDistance)) return candidate;
                if (InSight(_aggro.Target, position, _data.ChaseStopDistance)) return _aggro.Target;
                if (swarm && InSight(_world.SwarmFocus, position, _data.ChaseStartDistance)) return _world.SwarmFocus;
            }

            float nearest = float.PositiveInfinity;
            int best = -1;
            for (int i = 0; i < _world.Players.Length; i++)
            {
                var player = _world.Players[i];
                if (!player.Available) continue;
                float distance = Vector2.Distance(position, player.Position);
                if (distance >= nearest || (tank ? Gap(position, player) > _data.RangeB : distance > _data.ChaseStartDistance)) continue;
                nearest = distance;
                best = i;
            }
            if (swarm && best >= 0) _world.SwarmFocus = best;
            return best;
        }

        private bool AtTruck(Vector2 position, bool front)
        {
            Rect rect = _world.Truck.ExteriorRect;
            if (position.y < rect.yMin || position.y > rect.yMax) return false;
            return front ? position.x >= rect.xMax && _body.bounds.min.x - rect.xMax <= _data.TruckRange :
                position.x <= rect.xMin && rect.xMin - _body.bounds.max.x <= _data.TruckRange;
        }

        private Vector2 Destination(Vector2 position, EnemyVictim player, bool front)
        {
            float half = _body.bounds.extents.x;
            Vector2 destination;
            if (player != null)
            {
                destination = player.Position;
                if (_data.Policy == EnemyDefinition.Strategy.Swarm)
                    destination += _formation * (player.Radius + half);
            }
            else if (_routine.IsWandering) destination = _routine.WanderTarget;
            else destination = _world.Truck.EndPoint(front) +
                (front ? Vector2.right : Vector2.left) * (half + MonsterTargeting.WallClearance);
            return MonsterTargeting.NextWaypoint(position, destination, _world.Truck.ExteriorRect, half);
        }

        internal bool Step(Vector2 position, bool displaced, out Vector2 target, out Vector2 motion)
        {
            target = position;
            motion = Vector2.zero;
            bool tank = _data.Policy == EnemyDefinition.Strategy.Tank;
            double now = Time.fixedTimeAsDouble;
            if (displaced && !tank) { Interrupt(); return true; }
            if (!_attack.Busy)
            {
                if (displaced) return true;
                int index = _rushIndex >= 0 ? _intent : Choose(position);
                _aggro.Select(index, Time.timeAsDouble, _data.LockSeconds);
                var player = index < 0 ? null : _world.Players[index];
                bool front = _targeting.TargetsFront;
                bool nearTruck = AtTruck(position, front);
                bool chase = player != null && !tank;
                if (!tank) _routine.Step(chase, nearTruck, false, position, Time.fixedDeltaTime);
                bool truckDue = (tank || player == null) && nearTruck && _routine.CanAttackTruck && _world.Health.CanBeHit;
                Slot? slot = truckDue ? _data.TruckSlot :
                    player == null ? null : _attack.Cycle.Select(Gap(position, player), now);
                if (!truckDue && slot == Slot.B && _rushIndex >= 0 &&
                    !_world.RushSlots.Granted(_rushIndex, index, _data.RushLimit)) slot = null;
                if (!slot.HasValue || !_attack.Cycle.Ready(slot.Value, now))
                {
                    if (!chase && nearTruck && !_routine.IsWandering) return true;
                    target = Destination(position, chase ? player : null, front);
                    return false;
                }
                _truckAttack = truckDue;
                _launched = false;
                _attack.Start(position, truckDue ? null : player, front, slot.Value, now);
                if (!_attack.Busy) return true;
            }

            motion = _attack.Step(position, now, Time.fixedDeltaTime);
            _warning.Show(_attack);
            if (!_launched && !_attack.Warning)
            {
                _launched = true;
                if (_truckAttack && !tank) _routine.OnTruckAttackLaunched();
            }
            return true;
        }
    }
}
