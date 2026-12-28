using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Rolls the wheels, bobs the shell and puffs smoke from the real truck velocity.</summary>
    [RequireComponent(typeof(TruckTrim))]
    public sealed class TruckMotion : MonoBehaviour
    {
        [SerializeField] private DriveTuning _tuning = null;
        [SerializeField] private Sprite _puffSprite = null;
        private const int PuffCount = 12;
        private const int PuffOrder = 3;
        private const float SettleSpeed = 0.4f;
        private static readonly Color Smoke = new Color(0.85f, 0.85f, 0.83f, 0.6f);

        private readonly SpriteRenderer[] _puffs = new SpriteRenderer[PuffCount];
        private readonly float[] _ages = new float[PuffCount];
        private TruckDrive _drive;
        private TruckVisual _visual;
        private TruckTrim _trim;
        private TruckArea _area;
        private Transform _camera;
        private Transform _pool;
        private float _phase;
        private float _height;
        private float _nextPuff;
        private int _next;
        private int _alive;

        private void Awake()
        {
            _drive = GetComponent<TruckDrive>();
            _visual = GetComponent<TruckVisual>();
            _trim = GetComponent<TruckTrim>();
            _area = GetComponent<TruckArea>();
            _camera = Camera.main.transform;
            // Smoke stays behind in the world instead of following the truck.
            _pool = new GameObject("Truck Smoke").transform;
            for (int i = 0; i < PuffCount; i++)
            {
                var puff = new GameObject("Puff").AddComponent<SpriteRenderer>();
                puff.transform.SetParent(_pool, false);
                puff.sprite = _puffSprite;
                puff.sortingOrder = PuffOrder;
                puff.enabled = false;
                _puffs[i] = puff;
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector2 velocity = _drive.Velocity;
            bool moving = velocity != Vector2.zero;
            if (!moving && _height == 0f && _alive == 0) return;

            if (moving)
            {
                float turn = WheelTurn(velocity, dt);
                foreach (Transform wheel in _trim.Wheels) wheel.Rotate(0f, -turn, 0f, Space.Self);
                _phase = Mathf.Repeat(_phase + _tuning.BobsPerSecond * dt, 1f);
            }
            else _phase = 0f;
            float height = moving ? Bob(_phase, _tuning.BobHeight, velocity.magnitude, _tuning.Speed) : 0f;
            _height = Mathf.MoveTowards(_height, height, SettleSpeed * dt);
            _visual.Body.localPosition = Vector3.back * _height;

            Age(dt);
            if (moving && _tuning.SmokeInterval > 0f && _tuning.SmokeSeconds > 0f && (_nextPuff -= dt) <= 0f) Puff();
        }

        /// <summary>Clockwise degrees seen from the camera; sideways driving sets the direction, vertical driving still rolls.</summary>
        public static float WheelTurn(Vector2 velocity, float seconds)
        {
            float speed = velocity.x < 0f ? -velocity.magnitude : velocity.magnitude;
            return speed * seconds / TruckTrim.WheelRadius * Mathf.Rad2Deg;
        }

        /// <summary>Shell height for a cycle phase from 0 to 1, scaled by speed.</summary>
        public static float Bob(float phase, float height, float speed, float fullSpeed) =>
            fullSpeed <= 0f ? 0f : height * Mathf.Clamp01(speed / fullSpeed) * (0.5f - 0.5f * Mathf.Cos(phase * 2f * Mathf.PI));

        private void Puff()
        {
            _nextPuff = _tuning.SmokeInterval;
            Rect truck = _area.ExteriorRect;
            SpriteRenderer puff = _puffs[_next];
            if (!puff.enabled) _alive++;
            puff.enabled = true;
            puff.transform.position = new Vector3(truck.xMin - 0.15f, truck.yMin + 0.8f, -0.35f);
            _ages[_next] = 0f;
            Show(_next, 0f);
            _next = (_next + 1) % PuffCount;
        }

        private void Age(float dt)
        {
            for (int i = 0; i < PuffCount; i++)
            {
                if (!_puffs[i].enabled) continue;
                _ages[i] += dt;
                float t = _tuning.SmokeSeconds <= 0f ? 1f : _ages[i] / _tuning.SmokeSeconds;
                if (t >= 1f)
                {
                    _puffs[i].enabled = false;
                    _alive--;
                    continue;
                }
                _puffs[i].transform.position += Vector3.back * dt;
                Show(i, t);
            }
        }

        private void Show(int index, float t)
        {
            SpriteRenderer puff = _puffs[index];
            puff.transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 0.7f, t);
            puff.transform.rotation = _camera.rotation;
            Color color = Smoke;
            color.a *= 1f - t;
            puff.color = color;
        }

        private void OnDestroy()
        {
            if (_pool != null) Destroy(_pool.gameObject);
        }
    }
}
