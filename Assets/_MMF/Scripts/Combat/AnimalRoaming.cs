using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Wanders like a customer until a direct hit starts a flight.</summary>
    public sealed class AnimalRoaming : MonoBehaviour
    {
        [SerializeField] private ForageTuning _tuning = null;
        [SerializeField] private MonsterDefinition _definition = null;
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private Transform _player = null;
        private CustomerWander _wander;
        private readonly Vector2[] _samples = new Vector2[32];
        private FleeTimer _timer;
        private Vector2 _destination;
        private Vector2 _previous;
        private bool _hasDestination;
        private const float Arrival = 0.1f;

        /// <summary>Tracks elapsed time from the latest hit against the live duration.</summary>
        public struct FleeTimer
        {
            private float? _lastHit;
            public void Hit(float now) => _lastHit = now;
            public bool Active(float now, float duration)
            {
                if (_lastHit.HasValue && now - _lastHit.Value < duration) return true;
                _lastHit = null;
                return false;
            }
        }

        private void Awake() => _wander = GetComponent<CustomerWander>();

        private void OnEnable()
        {
            _timer = default;
            _hasDestination = false;
        }

        internal void OnWeaponHit()
        {
            _timer.Hit(Time.time);
            _hasDestination = false;
        }

        internal Vector2 NextPosition(Vector2 position, out float speed)
        {
            if (!_timer.Active(Time.time, _tuning.FleeSeconds))
            {
                speed = _definition.Speed;
                return _wander.NextPosition(position, Time.fixedDeltaTime);
            }

            speed = _tuning.FleeSpeed;
            float half = _definition.Size * 0.5f;
            Rect truck = _truck.ExteriorRect;
            Rect map = _wander.RangeRect(_map);
            if (!_hasDestination || !_wander.Contains(_destination) || position == _previous ||
                Vector2.Distance(position, _destination) <= Arrival)
            {
                float inset = half + MonsterTargeting.WallClearance;
                for (int i = 0; i < _samples.Length; i++)
                    _samples[i] = new Vector2(Random.Range(map.xMin + inset, map.xMax - inset),
                        Random.Range(map.yMin + inset, map.yMax - inset));
                _destination = PickFleePoint(position, _player.position, map, truck, half, _samples, _wander);
                _hasDestination = true;
            }
            _previous = position;
            return _wander.Route(position, _destination, truck, half);
        }

        /// <summary>Prefer distant points with a safe first leg. In corners take the least head-on exit.</summary>
        public static Vector2 PickFleePoint(Vector2 position, Vector2 player, Rect map, Rect truck,
            float half, Vector2[] samples, CustomerWander wander = null)
        {
            float pad = half + MonsterTargeting.WallClearance;
            Vector2 min = map.min + Vector2.one * pad;
            Vector2 max = map.max - Vector2.one * pad;
            if (min.x > max.x || min.y > max.y) return wander == null ? map.center : position;
            Vector2 inside = Vector2.Max(min, Vector2.Min(position, max));
            Vector2 away = position - player;
            Vector2 best = wander == null ? inside : position;
            float bestDistance = away.sqrMagnitude;
            float bestAlignment = float.NegativeInfinity;
            bool found = false;
            // Include edge exits when random samples leave no outward route.
            for (int i = 0; i < samples.Length + 4; i++)
            {
                if (i == samples.Length && found) break;
                Vector2 point = i < samples.Length ? samples[i] : (i - samples.Length) switch
                {
                    0 => new Vector2(min.x, inside.y),
                    1 => new Vector2(max.x, inside.y),
                    2 => new Vector2(inside.x, min.y),
                    _ => new Vector2(inside.x, max.y)
                };
                if (point.x < min.x || point.x > max.x || point.y < min.y || point.y > max.y ||
                    (point.x > truck.xMin - pad && point.x < truck.xMax + pad &&
                     point.y > truck.yMin - pad && point.y < truck.yMax + pad) ||
                    Vector2.Distance(position, point) <= Arrival) continue;

                if (wander != null && !wander.Contains(point)) continue;
                Vector2 next = wander == null ? MonsterTargeting.NextWaypoint(position, point, truck, half)
                    : wander.Route(position, point, truck, half);
                if (wander != null && (!wander.Contains(next) || !wander.ClearPath(position, next))) continue;
                Vector2 leg = next - position;
                float alignment = Vector2.Dot(leg.normalized, away);
                float distance = (point - player).sqrMagnitude;
                if (alignment >= 0f && distance > bestDistance)
                {
                    best = point;
                    bestDistance = distance;
                    found = true;
                }
                else if (!found && alignment > bestAlignment)
                {
                    best = point;
                    bestAlignment = alignment;
                }
            }
            return best;
        }
    }
}
