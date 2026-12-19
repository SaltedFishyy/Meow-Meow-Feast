using AbilityStudio.Runtime;
using MMF.Data;
using UnityEngine;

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

        private void Awake()
        {
            _data = GetComponent<Monster>().Enemy;
            _body = GetComponent<Collider2D>();
            _targeting = GetComponent<MonsterTargeting>();
            _routine = GetComponent<MonsterTruckRoutine>();
            _warning = GetComponent<EnemyTelegraph>();
            _attack = new EnemySkillAttack(_world, _data);
        }

        private void OnDisable()
        {
            _attack?.Cancel(true);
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
            _attack.Cancel(false);
            _warning.Clear();
        }

        internal void StopTravel() => _attack.StopTravel();

        private bool InRange(Vector2 position, EnemyVictim player)
        {
            var separation = _body.Distance(player.Collider);
            return player.IsAlive && separation.isValid && separation.distance <= _data.AttackRange &&
                _attack.Visible(position, player.Position);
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
                if (distance >= nearest || (tank ? !InRange(position, player) : distance > _data.ChaseStartDistance)) continue;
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
            return front ? position.x >= rect.xMax && _body.bounds.min.x - rect.xMax <= _data.AttackRange :
                position.x <= rect.xMin && rect.xMin - _body.bounds.max.x <= _data.AttackRange;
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
            if (!_attack.Busy)
            {
                if (displaced) return true;
                int index = Choose(position);
                _aggro.Select(index, Time.timeAsDouble, _data.LockSeconds);
                var player = index < 0 ? null : _world.Players[index];
                bool front = _targeting.TargetsFront;
                bool nearTruck = AtTruck(position, front);
                bool chase = player != null && !tank;
                _routine.Step(chase, nearTruck, false, position, Time.fixedDeltaTime);
                bool canHitPlayer = player != null && InRange(position, player);
                bool canHitTruck = player == null && nearTruck && _routine.CanAttackTruck && _world.Health.CanBeHit;
                if (!_attack.Ready || !(canHitPlayer || canHitTruck))
                {
                    if (!chase && nearTruck && !_routine.IsWandering) return true;
                    target = Destination(position, chase ? player : null, front);
                    return false;
                }
                _truckAttack = canHitTruck;
                _launched = false;
                _attack.Start(position, player, front);
                if (!_attack.Busy) return true;
            }

            motion = _attack.Step(position);
            _warning.Show(_attack);
            if (!_launched && !_attack.Warning)
            {
                _launched = true;
                if (_truckAttack)
                {
                    if (tank) _routine.Step(true, false, false, position, 0);
                    else _routine.OnTruckAttackLaunched();
                }
            }
            return true;
        }
    }
}
