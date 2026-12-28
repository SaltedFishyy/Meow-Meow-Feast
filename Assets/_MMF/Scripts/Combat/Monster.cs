using System;
using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>A solid monster that walks straight toward its target and accepts weapon hits.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class Monster : MonoBehaviour
    {
        [SerializeField] private MonsterDefinition _definition = null;
        internal WaveTuning WaveApproach { private get; set; }
        private ForestTrees _forest;
        private MapBounds _map;
        private TruckArea _truck;
        private CustomerWander _wander;
        private Vector2? _treeCorner;
        private MonsterTargeting _targeting;
        private MonsterAttack _attack;
        private BoundZombie _binding;
        private bool IsBound => _binding != null && _binding.IsBoundAt(Time.timeAsDouble);
        private EnemyBrain _brain;
        private AnimalRoaming _animal;
        internal EnemyDefinition Enemy => _definition as EnemyDefinition;
        private BoxCollider2D _collider;
        private Rigidbody2D _body;
        private SpriteRenderer _renderer;
        private ContactFilter2D _filter;
        private readonly RaycastHit2D[] _hits = new RaycastHit2D[32];
        private int _health;
        private MonsterSkillTarget _skillTarget;
        internal int Health => _health;
        internal SpriteRenderer Body => _renderer;
        private Color? _baseColor;
        internal Color BaseColor => _baseColor ?? _definition.Color;

        internal void SetBaseColor(Color color)
        {
            _baseColor = color;
            _renderer.color = color;
        }
        internal static event Action<Monster, int> Damaged;
        internal void BeginGrip()
        {
            ClearHitPush();
            _attack?.InterruptGrip();
        }
        internal void ClearHitPush() => _knockback = Vector2.zero;
        internal int MaxHealth => _definition.Health;
        private float _flashRemaining;
        private Vector2 _knockback;
        private Vector2 _shove;
        private bool _shoved;
        private Vector2 _avoidanceDirection;
        private float _avoidanceRemaining;
        private static readonly HashSet<Collider2D> _activeColliders = new();

        internal static HashSet<Collider2D> ActiveColliders => _activeColliders;

        private const float ContactGap = 0.002f;

        /// <summary>Raised once after hiding a monster whose health reached zero.</summary>
        public event Action<Monster> Died;

        /// <summary>Current sidestep direction, or zero while waiting or not avoiding.</summary>
        public Vector2 AvoidanceDirection => _avoidanceRemaining > 0f ? _avoidanceDirection : Vector2.zero;

        internal bool IsHitFlashing => _flashRemaining > 0f;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _forest = FindAnyObjectByType<ForestTrees>();
            if (_forest != null)
            {
                _map = FindAnyObjectByType<MapBounds>();
                _truck = FindAnyObjectByType<TruckArea>();
            }
            _targeting = GetComponent<MonsterTargeting>();
            _attack = GetComponent<MonsterAttack>();
            _binding = GetComponent<BoundZombie>();
            _brain = GetComponent<EnemyBrain>();
            if (_brain == null && _targeting == null) _animal = GetComponent<AnimalRoaming>();
            if (_forest != null || _animal != null) _wander = GetComponent<CustomerWander>();
            _collider = GetComponent<BoxCollider2D>();
            _renderer = GetComponentInChildren<SpriteRenderer>();
            _filter = new ContactFilter2D { useTriggers = false };
            _skillTarget = GetComponent<MonsterSkillTarget>();
            if (_skillTarget == null) _skillTarget = gameObject.AddComponent<MonsterSkillTarget>();
        }

        private void OnEnable()
        {
            _activeColliders.Add(_collider);
            _treeCorner = null;
            _health = _definition.Health;
            _flashRemaining = 0f;
            _knockback = Vector2.zero;
            _shove = Vector2.zero;
            _shoved = false;
            _avoidanceRemaining = 0f;
            transform.localScale = Vector3.one * _definition.Size;
            _renderer.color = BaseColor;
        }

        private void OnDisable()
        {
            _activeColliders.Remove(_collider);
        }

        private bool IgnoresContact(Collider2D other) => Physics2D.GetIgnoreCollision(_collider, other);

        private void Update()
        {
            if (_flashRemaining <= 0f) return;
            _flashRemaining -= Time.deltaTime;
            if (_flashRemaining <= 0f) _renderer.color = BaseColor;
        }

        private void FixedUpdate()
        {
            if (IsBound)
            {
                ClearHitPush();
                _shove = Vector2.zero;
                _shoved = false;
                return;
            }
            Vector2 target = _body.position;
            float speed = _definition.Speed;
            if (_brain == null && _targeting != null)
            {
                target = _targeting.TargetPosition(_body.position);
                speed = _targeting.ScentSpeed ?? speed;
                if (WaveApproach != null)
                {
                    if (_targeting.AtTruck(_body.position, _collider.bounds.extents.x))
                        WaveApproach = null;
                    else if (!_targeting.IsChasingPlayer)
                        speed = WaveApproach.ApproachSpeed;
                }
            }
            else if (_animal != null) target = _animal.NextPosition(_body.position, out speed);
            bool hasExternalMotion = _shoved || _knockback.sqrMagnitude > 0f;
            bool held = _skillTarget != null && _skillTarget.HeldBy != null;
            if (_skillTarget != null && (held || _skillTarget.IsStunned) && !hasExternalMotion) return;
            Vector2 attackDisplacement = Vector2.zero;
            bool attackControlsMovement = _brain != null
                ? _brain.Step(_body.position, hasExternalMotion || held || _skillTarget.IsStunned,
                    out target, out attackDisplacement)
                : !held && _attack != null && _attack.isActiveAndEnabled &&
                    _attack.Step(_body.position, hasExternalMotion, out attackDisplacement);
            bool sliding = !hasExternalMotion && !attackControlsMovement;
            Vector2 displacement;
            if (_knockback.sqrMagnitude > 0f)
            {
                displacement = _knockback;
                _knockback = Vector2.zero;
            }
            else if (_shoved)
                displacement = _shove;
            else if (attackControlsMovement)
                displacement = attackDisplacement;
            else
            {
                if (_forest != null && _forest.Thickets.Count != 0)
                {
                    target = TreeRoute.NextWaypoint(_body.position, target, _collider.bounds.extents.x,
                        _forest.Thickets, _map.WorldRect, _truck.ExteriorRect, ref _treeCorner);
                    if (_wander != null) _wander.RouteCorner = _treeCorner;
                }
                displacement = Vector2.ClampMagnitude(target - _body.position,
                    speed * Time.fixedDeltaTime);
            }
            if (!hasExternalMotion && _skillTarget != null) displacement *= _skillTarget.MovementSpeedMultiplier;
            _shoved = false;
            _shove = Vector2.zero;
            float distance = displacement.magnitude;
            if (distance <= 0f) return;
            Vector2 direction = displacement / distance;
            int count = _body.Cast(direction, _filter, _hits, distance + ContactGap);
            for (int i = 0; i < count; i++)
                if (!IgnoresContact(_hits[i].collider) && Vector2.Dot(_hits[i].normal, direction) < 0f)
                    distance = Mathf.Min(distance, Mathf.Max(0f, _hits[i].distance - ContactGap));
            if (sliding && TryAvoidMonster(count, direction, distance, speed)) return;
            Vector2 movement = direction * distance;
            if (sliding)
            {
                Vector2 remaining = displacement - movement;
                for (int i = 0; i < count; i++)
                    if (!IgnoresContact(_hits[i].collider) && _hits[i].distance <= distance + ContactGap && Vector2.Dot(remaining, _hits[i].normal) < 0f)
                        remaining -= Vector2.Dot(remaining, _hits[i].normal) * _hits[i].normal;
                float slideDistance = remaining.magnitude;
                if (slideDistance > 0f)
                {
                    Vector2 slideDirection = remaining / slideDistance;
                    int slideCount = Physics2D.BoxCast((Vector2)_collider.bounds.center + movement,
                        _collider.bounds.size, _body.rotation, slideDirection, _filter, _hits,
                        slideDistance + ContactGap);
                    for (int i = 0; i < slideCount; i++)
                        if (_hits[i].rigidbody != _body && !IgnoresContact(_hits[i].collider) &&
                            Vector2.Dot(_hits[i].normal, slideDirection) < 0f)
                            slideDistance = Mathf.Min(slideDistance, Mathf.Max(0f, _hits[i].distance - ContactGap));
                    if (TryAvoidMonster(slideCount, slideDirection, slideDistance, speed)) return;
                    movement += slideDirection * slideDistance;
                }
            }
            _avoidanceRemaining = 0f;
            movement = LimitDynamicContact(movement);
            if (attackControlsMovement && !hasExternalMotion &&
                movement.sqrMagnitude < attackDisplacement.sqrMagnitude - ContactGap * ContactGap)
            {
                if (_brain != null) _brain.StopTravel();
                else _attack.StopLunge();
            }
            MoveWithinRange(movement);
        }

        private void MoveWithinRange(Vector2 movement)
        {
            Vector2 next = _body.position + movement;
            if (_animal != null && _wander != null && _wander.Contains(_body.position) &&
                (!_wander.Contains(next) || !_wander.ClearPath(_body.position, next))) return;
            _body.MovePosition(next);
        }

        private bool TryAvoidMonster(int count, Vector2 direction, float distance, float speed)
        {
            if (!IsBlockedByMonster(count, direction, distance, out Monster blocker)) return false;
            Vector2 otherAvoidanceDirection = blocker.AvoidanceDirection;
            float step = speed * Time.fixedDeltaTime;
            if (_avoidanceRemaining <= 0f)
            {
                Vector2 right = MonsterAvoidance.SelectDirection(direction, true, false);
                bool rightClear = AvoidanceDistance(right, step) >= step;
                bool leftClear = !rightClear && AvoidanceDistance(-right, step) >= step;
                _avoidanceDirection = MonsterAvoidance.SelectDirection(direction, rightClear, leftClear,
                    otherAvoidanceDirection);
                _avoidanceRemaining = _definition.AvoidanceDuration;
            }
            else
            {
                Vector2 right = MonsterAvoidance.SelectDirection(direction, true, false);
                // Handle the other monster starting its sidestep later in the same physics tick.
                if (Vector2.Dot(_avoidanceDirection, right) < 0f)
                    _avoidanceDirection = MonsterAvoidance.SelectDirection(direction, false, true,
                        otherAvoidanceDirection);
            }
            float avoidanceStep = speed * Mathf.Min(Time.fixedDeltaTime, _avoidanceRemaining);
            float avoidanceDistance = AvoidanceDistance(_avoidanceDirection, avoidanceStep);
            _avoidanceRemaining = Mathf.Max(0f, _avoidanceRemaining - Time.fixedDeltaTime);
            if (avoidanceDistance <= 0f && _avoidanceDirection.sqrMagnitude > 0f) _avoidanceRemaining = 0f;
            MoveWithinRange(LimitDynamicContact(_avoidanceDirection * avoidanceDistance));
            return true;
        }

        private Vector2 LimitDynamicContact(Vector2 movement)
        {
            float distance = movement.magnitude;
            if (distance <= 0f) return Vector2.zero;
            Vector2 direction = movement / distance;
            // Keep moving kinematic bodies outside both colliders' contact skins.
            float padding = Physics2D.defaultContactOffset * 2f + ContactGap;
            int count = Physics2D.BoxCast(_collider.bounds.center,
                (Vector2)_collider.bounds.size + Vector2.one * (padding * 2f),
                _body.rotation, direction, _filter, _hits, distance + ContactGap);
            for (int i = 0; i < count; i++)
            {
                RaycastHit2D hit = _hits[i];
                if (hit.rigidbody == null || hit.rigidbody.bodyType != RigidbodyType2D.Dynamic ||
                    IgnoresContact(hit.collider)) continue;
                if (hit.distance <= 0f)
                {
                    // A player can enter the padding: still allow the monster to move away.
                    ColliderDistance2D separation = _collider.Distance(hit.collider);
                    Vector2 away = separation.pointA - separation.pointB;
                    if (separation.isOverlapped) away = -away;
                    if (!separation.isValid || Vector2.Dot(direction, away) <= 0f)
                        distance = 0f;
                }
                else if (Vector2.Dot(hit.normal, direction) < 0f)
                    distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - ContactGap));
            }
            return direction * distance;
        }

        private bool IsBlockedByMonster(int count, Vector2 direction, float distance, out Monster blocker)
        {
            blocker = null;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].rigidbody == _body || IgnoresContact(_hits[i].collider) || _hits[i].distance > distance + ContactGap ||
                    Vector2.Dot(_hits[i].normal, direction) >= 0f) continue;
                if (!_hits[i].collider.TryGetComponent<Monster>(out Monster monster)) return false;
                blocker = monster;
            }
            return blocker != null;
        }

        private float AvoidanceDistance(Vector2 direction, float distance)
        {
            if (direction.sqrMagnitude <= 0f || distance <= 0f) return 0f;
            int count = _body.Cast(direction, _filter, _hits, distance + ContactGap);
            for (int i = 0; i < count; i++)
                if (!IgnoresContact(_hits[i].collider) && Vector2.Dot(_hits[i].normal, direction) < 0f)
                    distance = Mathf.Min(distance, Mathf.Max(0f, _hits[i].distance - ContactGap));
            return distance;
        }

        /// <summary>Queues collision-limited movement for this physics tick without damage or flashing.</summary>
        public void Shove(Vector2 displacement)
        {
            if (_health <= 0 || !isActiveAndEnabled || IsBound) return;
            _shove = displacement;
            _shoved = true;
        }

        internal void ReactToHit(Vector2 direction)
        {
            Flash(_definition.FlashDuration);
            if (!IsBound && (Enemy == null || !Enemy.Immovable))
                _knockback = direction.normalized * _definition.KnockbackDistance;
        }

        internal void Flash(float seconds)
        {
            _flashRemaining = seconds;
            _renderer.color = seconds > 0 ? Color.white : BaseColor;
        }

        /// <summary>Applies positive damage and pushes along the supplied attack direction.</summary>
        public void TakeHit(int damage, Vector2 direction)
        {
            if (_health <= 0 || damage <= 0 || !isActiveAndEnabled) return;
            int lost = Mathf.Min(_health, damage);
            _health -= lost;
            Damaged?.Invoke(this, lost);
            ReactToHit(direction);
            if (_health > 0) return;
            gameObject.SetActive(false);
            Died?.Invoke(this);
        }
    }
}
