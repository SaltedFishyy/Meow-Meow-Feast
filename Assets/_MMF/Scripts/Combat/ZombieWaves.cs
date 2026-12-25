using MMF.Core;
using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Schedules independent waves and tracks only their survivors.</summary>
    public sealed class ZombieWaves : MonoBehaviour
    {
        [SerializeField] private WaveTuning _tuning = null;
        [SerializeField] private Monster _template = null;
        [SerializeField] private MonsterDefinition _definition = null;
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private Transform _player = null;
        private float _elapsed;
        private int _wave;
        private int _alive;

        /// <summary>Raised once per scheduled wave, including waves at capacity.</summary>
        public event System.Action<int> WaveStarted;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            _elapsed += Time.deltaTime;
            float delay = _wave == 0 ? _tuning.FirstDelay : _tuning.Interval;
            if (_elapsed < delay) return;
            // A shorter live interval must not queue missed waves.
            _elapsed = Mathf.Min(_elapsed - delay, Time.deltaTime);
            _wave++;
            int count = SpawnCount(_wave, _alive, _tuning);
            for (int i = 0; i < count; i++)
            {
                Vector2 point = EdgePoint(_map.WorldRect, _definition.Size * 0.5f, _player.position, _tuning.PlayerDistance);
                Monster zombie = Instantiate(_template, point, _template.transform.rotation, transform);
                zombie.gameObject.SetActive(true);
                zombie.Died += Remove;
                _alive++;
            }
            WaveStarted?.Invoke(_wave);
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

        /// <summary>Samples the inset perimeter, keeping the farthest fallback.</summary>
        public static Vector2 EdgePoint(Rect map, float halfSize, Vector2 player, float distance)
        {
            const int attempts = 16;
            float left = map.xMin + halfSize, right = map.xMax - halfSize;
            float bottom = map.yMin + halfSize, top = map.yMax - halfSize;
            Vector2 best = default;
            float farthest = -1f;
            for (int i = 0; i < attempts; i++)
            {
                Vector2 point = Random.Range(0, 4) switch
                {
                    0 => new Vector2(left, Random.Range(bottom, top)),
                    1 => new Vector2(right, Random.Range(bottom, top)),
                    2 => new Vector2(Random.Range(left, right), bottom),
                    _ => new Vector2(Random.Range(left, right), top)
                };
                float squared = (point - player).sqrMagnitude;
                if (squared >= distance * distance) return point;
                if (squared <= farthest) continue;
                best = point;
                farthest = squared;
            }
            return best;
        }
    }
}
