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
        private TruckArea _area;
        private TruckRiders _riders;
        private TruckPush _push;
        private Vector2 _direction;
        private const float Gap = 0.015f; // Wider than the skin Box2D adds to casts.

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
            float speed = _tuning.Speed;
            float duration = _direction == Vector2.zero ? _tuning.Braking : _tuning.Acceleration;
            Vector2 target = _direction * speed;
            Vector2 velocity = duration <= 0f || speed <= 0f ? target :
                Vector2.MoveTowards(Velocity, target, speed * dt / duration);
            Rect before = _area.ExteriorRect;
            Rect map = _map.WorldRect;
            Vector2 requested = velocity * dt;
            Vector2 delta = Vector2.Max(map.min - before.min, Vector2.Min(map.max - before.max, requested));
            if (_obstacles.value != 0)
            {
                Rect box = before;
                delta.x = Sweep(box, Vector2.right, delta.x);
                box.position += Vector2.right * delta.x;
                delta.y = Sweep(box, Vector2.up, delta.y);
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

        private float Sweep(Rect box, Vector2 axis, float distance)
        {
            if (distance == 0f) return 0f;
            float sign = Mathf.Sign(distance);
            // Inset the cast so an existing flush contact permits sliding and reversing.
            var hit = Physics2D.BoxCast(box.center, box.size - Vector2.one * (2f * Gap), 0f, axis * sign,
                Mathf.Abs(distance) + Gap, _obstacles);
            return hit.collider == null ? distance : sign * Mathf.Max(0f, hit.distance - Gap);
        }
    }
}
