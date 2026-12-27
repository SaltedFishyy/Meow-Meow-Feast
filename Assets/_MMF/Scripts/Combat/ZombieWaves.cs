using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Schedules independent waves and tracks only their survivors.</summary>
    [DefaultExecutionOrder(110)] // Check visibility after camera follow.
    public sealed class ZombieWaves : MonoBehaviour
    {
        [SerializeField] private WaveTuning _tuning = null;
        [SerializeField] private Monster _template = null;
        [SerializeField] private MonsterDefinition _definition = null;
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private Transform _player = null;
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private Camera _view = null;
        private MMF.Player.PlayerDriving _driver;
        private Vector2 _spriteSize;
        private System.Func<Vector2, bool> _available;
        private int _pending;
        private float _elapsed;
        private int _wave;
        private int _alive;

        /// <summary>Raised once per scheduled wave, including waves at capacity.</summary>
        public event System.Action<int> WaveStarted;

        private void Awake()
        {
            _driver = _player.GetComponent<MMF.Player.PlayerDriving>();
            _spriteSize = _template.GetComponentInChildren<UprightVisual>(true).Body.sprite.bounds.size;
            _available = Available;
        }

        private bool Available(Vector2 point) =>
            !CameraView.Contains(_view, point, body: _spriteSize * _definition.Size) &&
            Physics2D.OverlapBox(point, Vector2.one * _definition.Size, 0f, Physics2D.AllLayers) == null;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            _elapsed += Time.deltaTime;
            float delay = _wave == 0 ? _tuning.FirstDelay : _tuning.Interval;
            if (_elapsed < delay) return;
            // A shorter live interval must not queue missed waves.
            _elapsed = Mathf.Min(_elapsed - delay, Time.deltaTime);
            _wave++;
            _pending += SpawnCount(_wave, _alive + _pending, _tuning);
            WaveStarted?.Invoke(_wave);
        }

        private void LateUpdate()
        {
            if (Time.timeScale == 0f || _pending == 0 || _alive >= _tuning.MaxAlive) return;
            float phase = Random.value;
            while (_pending > 0 && _alive < _tuning.MaxAlive)
            {
                Physics2D.SyncTransforms();
                if (!TryPoint(_map.WorldRect, _truck.ExteriorRect, _definition.Size * 0.5f,
                    _player.position, _tuning.PlayerDistance, _tuning.TruckDistance,
                    _driver != null && _driver.Driving, phase, Random.value, _available, out Vector2 point))
                    return;
                Monster zombie = Instantiate(_template, point, _template.transform.rotation, transform);
                zombie.WaveApproach = _tuning;
                zombie.gameObject.SetActive(true);
                zombie.Died += Remove;
                _alive++;
                _pending--;
                // Golden-angle spacing works even when only part of a ring fits the map.
                phase = Mathf.Repeat(phase + 0.381966f, 1f);
            }
        }

        private void Remove(Monster zombie)
        {
            zombie.Died -= Remove;
            _alive--;
            Destroy(zombie.gameObject);
        }

        /// <summary>Clips the one-based wave to the remaining capacity.</summary>
        public static int SpawnCount(int wave, int alive, WaveTuning tuning)
        {
            long requested = tuning.FirstCount + (wave - 1L) * tuning.Growth;
            return (int)System.Math.Min(requested, Mathf.Max(0, tuning.MaxAlive - alive));
        }

        /// <summary>Samples around the truck using supplied unit samples and a visibility/occupancy predicate.</summary>
        public static bool TryPoint(Rect map, Rect truck, float half, Vector2 player, float playerDistance,
            float minimum, bool driving, float phase, float depth, System.Func<Vector2, bool> available,
            out Vector2 point)
        {
            const int directions = 96;
            float outer = minimum + WaveTuning.SpawnBandWidth;
            float limit = driving ? Mathf.Max(outer, map.size.magnitude) : outer;
            float step = Mathf.Max(half, 0.1f);
            System.Span<Vector2> candidates = stackalloc Vector2[directions];
            point = default;
            for (int ring = -1; ring <= Mathf.CeilToInt((limit - outer) / step); ring++)
            {
                int valid = 0;
                for (int i = 0; i < directions; i++)
                {
                    float angle = (i + depth) * (2f * Mathf.PI / directions);
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float distance = ring < 0
                        ? minimum + WaveTuning.SpawnBandWidth * Mathf.Repeat(depth + i * 0.381966f, 1f)
                        : outer + ring * step;
                    // Project the expanded box onto the rounded corners of a constant-distance ring.
                    Vector2 edge = truck.size * 0.5f + Vector2.one * distance;
                    Vector2 offset = dir / Mathf.Max(Mathf.Abs(dir.x) / edge.x, Mathf.Abs(dir.y) / edge.y);
                    Vector2 nearest = new Vector2(Mathf.Clamp(offset.x, -truck.width * 0.5f, truck.width * 0.5f),
                        Mathf.Clamp(offset.y, -truck.height * 0.5f, truck.height * 0.5f));
                    Vector2 candidate = truck.center + nearest + (offset - nearest).normalized * distance;
                    if (candidate.x < map.xMin + half || candidate.x > map.xMax - half ||
                        candidate.y < map.yMin + half || candidate.y > map.yMax - half ||
                        (candidate - player).sqrMagnitude < playerDistance * playerDistance ||
                        !available(candidate)) continue;
                    candidates[valid++] = candidate;
                }
                if (valid == 0) continue;
                point = candidates[Mathf.Min(valid - 1, Mathf.FloorToInt(valid * phase))];
                return true;
            }
            return false;
        }
    }
}
