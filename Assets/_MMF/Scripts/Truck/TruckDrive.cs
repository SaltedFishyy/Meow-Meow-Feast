using MMF.Core;
using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Translates the truck before riders update.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class TruckDrive : MonoBehaviour
    {
        [SerializeField] private DriveTuning _tuning = null;
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private LayerMask _obstacles = 0;
        [SerializeField] private WorldZones _zones = null;
        private TruckArea _area;
        private TruckRiders _riders;
        private TruckPush _push;
        private Vector2 _direction;
        private bool _onRoad;
        private float _speedLimit;
        private const float RoadEdgeTolerance = 0.01f;
        private const float Gap = 0.00001f; // Allow rounding at a flush forest edge.

        public Vector2 Velocity { get; private set; }
        public bool Moving => Velocity != Vector2.zero;

        private void Awake()
        {
            _area = GetComponent<TruckArea>();
            _riders = GetComponent<TruckRiders>();
            _push = GetComponent<TruckPush>();
        }

        /// <summary>Requests proportional movement, or braking for zero input.</summary>
        public void SetDirection(Vector2 direction) => _direction = Vector2.ClampMagnitude(direction, 1f);

        private void OnDisable()
        {
            if (_riders != null) _riders.RestoreInterpolation();
        }

        // Per frame, so the ground scrolls smoothly at any refresh rate.
        private void Update()
        {
            if (Time.timeScale == 0f) return;
            Step(Time.deltaTime);
        }

        private void Step(float dt)
        {
            if (!Moving && _direction == Vector2.zero)
            {
                _riders.RestoreInterpolation();
                return;
            }
            Rect before = _area.ExteriorRect;
            float previousLimit = _speedLimit;
            float speed = SpeedLimit(before.center, dt);
            Vector2 current = speed < previousLimit ? Velocity * (speed / previousLimit) : Velocity;
            float duration = _direction == Vector2.zero ? _tuning.Braking : _tuning.Acceleration;
            Vector2 target = _direction * speed;
            Vector2 velocity = duration <= 0f || speed <= 0f ? target :
                Vector2.MoveTowards(current, target, speed * dt / duration);
            Rect map = _map.WorldRect;
            Vector2 requested = velocity * dt;
            Vector2 delta = Vector2.Max(map.min - before.min, Vector2.Min(map.max - before.max, requested));
            if (_zones != null)
            {
                Rect box = before;
                delta.x = Sweep(box, 0, delta.x);
                box.position += Vector2.right * delta.x;
                delta.y = Sweep(box, 1, delta.y);
            }

            if (delta.x != requested.x) velocity.x = 0f;
            if (delta.y != requested.y) velocity.y = 0f;
            Velocity = velocity;
            if (delta == Vector2.zero)
            {
                _riders.RestoreInterpolation();
                return;
            }

            transform.position += (Vector3)delta;
            if (_push != null) _push.Collect(before, _area.ExteriorRect);
            _riders.Translate(before, delta);
            if (_push != null) _push.Apply(_area.ExteriorRect, delta, map, _obstacles, _tuning.SideSlip);
            Physics2D.SyncTransforms();
        }

        private float SpeedLimit(Vector2 center, float dt)
        {
            // Keep the release rate fixed even if the truck coasts across an edge.
            if (_direction == Vector2.zero) return _speedLimit;

            bool onRoad = _zones == null || _zones.IsOnRoad(center);
            if (!Moving || _zones == null || onRoad == _onRoad || PastRoadEdge(center, onRoad))
                _onRoad = onRoad;

            float speed = _tuning.Speed;
            float target = _onRoad ? speed : speed * _tuning.OffRoadMultiplier;
            float duration = target < _speedLimit ? _tuning.Braking : _tuning.Acceleration;
            _speedLimit = !Moving || duration <= 0f || speed <= 0f ? target :
                Mathf.MoveTowards(_speedLimit, target, speed * dt / duration);
            return _speedLimit;
        }

        private bool PastRoadEdge(Vector2 center, bool entering)
        {
            // Shrink roads on entry and expand them on exit to reject edge jitter.
            float margin = entering ? -RoadEdgeTolerance : RoadEdgeTolerance;
            var roads = _zones.Roads;
            for (int i = 0; i < roads.Count; i++)
            {
                Rect road = roads[i];
                if (center.x >= road.xMin - margin && center.x < road.xMax + margin &&
                    center.y >= road.yMin - margin && center.y < road.yMax + margin)
                    return entering;
            }
            return !entering;
        }

        private float Sweep(Rect box, int axis, float distance)
        {
            if (distance == 0f) return 0f;
            int tangent = 1 - axis;
            var forests = _zones.Forests;
            for (int i = 0; i < forests.Count; i++)
            {
                Rect forest = forests[i];
                if (box.max[tangent] <= forest.min[tangent] + Gap ||
                    box.min[tangent] >= forest.max[tangent] - Gap) continue;

                float ahead = forest.min[axis] - box.max[axis];
                float behind = box.min[axis] - forest.max[axis];
                if (distance > 0f && ahead >= -Gap)
                    distance = Mathf.Min(distance, Mathf.Max(0f, ahead));
                if (distance < 0f && behind >= -Gap)
                    distance = Mathf.Max(distance, Mathf.Min(0f, -behind));
            }
            return distance;
        }
    }
}
