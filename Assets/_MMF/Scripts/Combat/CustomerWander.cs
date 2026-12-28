using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Selects wandering destinations and monitors progress along the truck route.</summary>
    public sealed class CustomerWander : MonoBehaviour
    {
        [SerializeField] private CustomerTuning _tuning = null;
        [SerializeField] private MonsterDefinition _definition = null;
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private TruckArea _truck = null;

        private const int TargetAttempts = 32;
        private const float ArrivalDistance = 0.1f;
        private const float ProgressDistance = 0.05f;
        private const float StuckTime = 2f;
        private static readonly System.Func<float, float, float> Range = Random.Range;
        private Vector2 _target;
        private Vector2 _waypoint;
        private float _bestDistance;
        private float _stuckElapsed;
        private float _pauseElapsed;
        private bool _hasTarget;
        private bool _paused;

        public enum Area { [InspectorName("到处")] Everywhere, [InspectorName("森林")] Forest, [InspectorName("草原")] Grass }

        private WorldZones _zones;
        private Area _area;
        private int _patch;

        /// <summary>Changes this individual's roaming area and discards its previous route.</summary>
        internal void SetRange(WorldZones zones, Area area, int patch)
        {
            _zones = zones;
            _area = area;
            _patch = patch;
            _hasTarget = _paused = false;
            RouteCorner = null;
        }

        internal RegionShape Home => _area switch
        {
            Area.Forest => _zones.Forests[_patch],
            Area.Grass => _zones.Grasslands[_patch],
            _ => null
        };

        internal Rect RangeRect(MapBounds map)
        {
            Rect rect = map.WorldRect;
            if (Home == null) return rect;
            Rect bounds = Home.Bounds;
            return Rect.MinMaxRect(Mathf.Max(rect.xMin, bounds.xMin), Mathf.Max(rect.yMin, bounds.yMin),
                Mathf.Min(rect.xMax, bounds.xMax), Mathf.Min(rect.yMax, bounds.yMax));
        }

        internal bool Contains(Vector2 point) => _map.WorldRect.Contains(point) &&
            (Home == null || Home.Contains(point) && (_area != Area.Grass || !_zones.InForest(point)));

        internal bool ClearPath(Vector2 from, Vector2 to)
        {
            if (Home == null) return true;
            if (Crosses(Home, from, to)) return false;
            if (_area != Area.Grass) return true;
            var forests = _zones.Forests;
            for (int i = 0; i < forests.Count; i++)
                if (Crosses(forests[i], from, to)) return false;
            return true;
        }

        private static bool Crosses(RegionShape shape, Vector2 from, Vector2 to)
        {
            Rect bounds = shape.Bounds;
            if (Mathf.Max(from.x, to.x) < bounds.xMin || Mathf.Min(from.x, to.x) > bounds.xMax ||
                Mathf.Max(from.y, to.y) < bounds.yMin || Mathf.Min(from.y, to.y) > bounds.yMax) return false;
            var points = shape.Points;
            Vector2 a = points[points.Count - 1];
            Vector2 ray = to - from;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 b = points[i], edge = b - a, offset = a - from;
                float det = ray.x * edge.y - ray.y * edge.x;
                if (det != 0f)
                {
                    float t = (offset.x * edge.y - offset.y * edge.x) / det;
                    float u = (offset.x * ray.y - offset.y * ray.x) / det;
                    if (t > 0f && t < 1f && u >= 0f && u <= 1f) return true;
                }
                a = b;
            }
            return false;
        }

        internal Vector2? RouteCorner { private get; set; }

        internal Vector2 NextPosition(Vector2 position, float deltaTime)
        {
            Vector2? corner = RouteCorner;
            RouteCorner = null;
            if (_area != Area.Everywhere)
            {
                if (!Contains(position)) _paused = false;
                if (_hasTarget && !Contains(_target)) _hasTarget = false;
            }
            if (_hasTarget && Vector2.Distance(position, _target) <= ArrivalDistance)
            {
                _hasTarget = false;
                _paused = true;
                _pauseElapsed = 0f;
            }
            if (_paused)
            {
                if (_pauseElapsed < _tuning.WanderPause)
                {
                    _pauseElapsed += deltaTime;
                    return position;
                }
                _paused = false;
            }

            if (_hasTarget)
            {
                Vector2 waypoint = Waypoint(position);
                Vector2 progressTarget = corner ?? waypoint;
                float distance = Vector2.Distance(position, progressTarget);
                if (progressTarget != _waypoint || distance <= _bestDistance - ProgressDistance)
                {
                    _waypoint = progressTarget;
                    _bestDistance = distance;
                    _stuckElapsed = 0f;
                }
                else _stuckElapsed += deltaTime;
                if (_stuckElapsed < StuckTime) return waypoint;
            }

            _hasTarget = TryPickPoint(_tuning.TruckDistance, null, out _target, position);
            if (!_hasTarget) return position;
            _waypoint = Waypoint(position);
            _bestDistance = Vector2.Distance(position, _waypoint);
            _stuckElapsed = 0f;
            return _waypoint;
        }

        private Vector2 Waypoint(Vector2 position) =>
            Route(position, _target, _truck.ExteriorRect, _definition.Size * 0.5f);

        internal Vector2 Route(Vector2 position, Vector2 destination, Rect truck, float half)
        {
            Vector2 next = MonsterTargeting.NextWaypoint(position, destination, truck, half);
            if (_area == Area.Everywhere) return next;

            Rect area = RangeRect(_map);
            float pad = half + MonsterTargeting.WallClearance;
            if (!Contains(position)) return next;
            // Close the route around the far side of a truck straddling the zone boundary.
            if (next.x < area.xMin + pad && position.x >= area.xMin + pad)
                truck.xMin -= area.width + area.height;
            else if (next.x > area.xMax - pad && position.x <= area.xMax - pad)
                truck.xMax += area.width + area.height;
            else if (next.y < area.yMin + pad && position.y >= area.yMin + pad)
                truck.yMin -= area.width + area.height;
            else if (next.y > area.yMax - pad && position.y <= area.yMax - pad)
                truck.yMax += area.width + area.height;
            else if (next != destination && (!Contains(next) || !ClearPath(position, next)))
            {
                // A curved boundary can block a corner well inside the bounding box.
                float span = area.width + area.height;
                if (position.x <= truck.xMin || position.x >= truck.xMax)
                {
                    if (next.y < truck.center.y) truck.yMin -= span;
                    else truck.yMax += span;
                }
                else if (next.x < truck.center.x) truck.xMin -= span;
                else truck.xMax += span;
            }
            else return next;
            return MonsterTargeting.NextWaypoint(position, destination, truck, half);
        }

        internal bool TryPickPoint(out Vector2 point)
        {
            return TryPickPoint(_tuning.TruckDistance, null, out point);
        }

        internal float BodySize => _definition.Size;

        internal bool TryPickPoint(float minimumDistance, System.Func<Vector2, bool> accept, out Vector2 point,
            Vector2? origin = null)
        {
            Rect map = RangeRect(_map);
            float padding = _definition.Size * 0.5f + MonsterTargeting.WallClearance;
            Rect inside = Rect.MinMaxRect(map.xMin + padding, map.yMin + padding,
                map.xMax - padding, map.yMax - padding);
            return TryPickPoint(inside, _truck.ExteriorRect, minimumDistance, Range, out point, padding, accept, this, origin);
        }

        /// <summary>Samples outside the truck with a bounded number of attempts.</summary>
        public static bool TryPickPoint(Rect map, Rect truck, float minimumDistance,
            System.Func<float, float, float> range, out Vector2 point, float padding = 0f,
            System.Func<Vector2, bool> accept = null, CustomerWander wander = null, Vector2? origin = null)
        {
            point = default;
            bool fallback = false;
            if (map.width <= 0f || map.height <= 0f) return false;
            // Keep the entire box outside the truck even at zero configured distance.
            Rect blocked = Rect.MinMaxRect(truck.xMin - padding, truck.yMin - padding,
                truck.xMax + padding, truck.yMax + padding);
            for (int i = 0; i < TargetAttempts; i++)
            {
                Vector2 sample = new Vector2(range(map.xMin, map.xMax), range(map.yMin, map.yMax));
                if (!map.Contains(sample) || blocked.Contains(sample)) continue;
                Vector2 nearest = new Vector2(Mathf.Clamp(sample.x, truck.xMin, truck.xMax),
                    Mathf.Clamp(sample.y, truck.yMin, truck.yMax));
                float distance = Vector2.Distance(sample, nearest);
                if (distance <= 0f || distance < minimumDistance) continue;
                if (wander != null && !wander.Contains(sample)) continue;
                if (accept != null && !accept(sample)) continue;
                point = sample;
                if (!origin.HasValue || wander == null || wander.ClearPath(origin.Value, sample)) return true;
                fallback = true;
            }
            return fallback;
        }
    }
}
