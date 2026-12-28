using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Player
{
    /// <summary>Anchors the driver and returns them to a free spot relative to the truck.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDriving : MonoBehaviour
    {
        [SerializeField] private TruckDrive _drive = null;
        [SerializeField] private BoxCollider2D _seat = null;
        [SerializeField] private DriveTuning _tuning = null;

        [SerializeField] private VisualTuning _visualTuning = null;

        private Transform _picture;
        private Vector3 _standing;
        private Rigidbody2D _body;
        private BoxCollider2D _collider;
        private PlayerInteractor _interactor;
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerInputReader _input;
        private TruckArea _truck;
        private Vector2 _returnOffset;
        private RigidbodyConstraints2D _constraints;
        private readonly Collider2D[] _overlaps = new Collider2D[16];

        internal bool Driving { get; private set; }
        internal float CameraSize => _tuning.CameraSize;
        internal Transform Seat => _seat.transform;
        internal bool CanEnter => isActiveAndEnabled && _input.isActiveAndEnabled &&
            _drive.isActiveAndEnabled && _seat.gameObject.activeInHierarchy && !_health.IsDown &&
            _interactor.CanDrop && _truck.Contains(_body.position) &&
            Vector2.Distance(_seat.ClosestPoint(_body.position), _body.position) <= _tuning.SeatRange;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _collider = GetComponent<BoxCollider2D>();
            _interactor = GetComponent<PlayerInteractor>();
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _input = GetComponent<PlayerInputReader>();
            _truck = _drive.GetComponent<TruckArea>();
            _picture = GetComponentInChildren<MMF.Core.UprightVisual>().Body.transform;
        }

        internal void Enter(Vector2 direction)
        {
            Driving = true;
            _standing = _picture.localPosition;
            _picture.localPosition = _standing + Vector3.down * _visualTuning.SeatedDrop;
            _returnOffset = _body.position - (Vector2)Seat.position;
            _movement.SetMoveDirection(Vector2.zero);
            _movement.SetBlocked(true);
            _constraints = _body.constraints;
            // TruckRiders translates the frozen body. Keep it hittable during the ride.
            _body.constraints = RigidbodyConstraints2D.FreezeAll;
            Physics2D.IgnoreCollision(_collider, _seat, true);
            Place(Seat.position);
            _drive.SetDirection(direction);
        }

        internal void Steer(Vector2 direction) => _drive.SetDirection(direction);

        internal void Exit()
        {
            if (!Driving) return;
            Driving = false;
            if (_picture != null) _picture.localPosition = _standing;
            if (_drive != null) _drive.SetDirection(Vector2.zero);
            _body.constraints = _constraints;
            _body.linearVelocity = Vector2.zero;
            if (_seat != null)
            {
                Place(ReturnPosition());
                Physics2D.IgnoreCollision(_collider, _seat, false);
            }
            _movement.SetBlocked(_health.IsDown);
        }

        private void Place(Vector2 position)
        {
            _body.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        private Vector2 ReturnPosition()
        {
            Vector2 preferred = (Vector2)Seat.position + _returnOffset;
            if (Free(preferred)) return preferred;

            Vector2 best = preferred;
            float distance = float.PositiveInfinity;
            Search(_truck.InteriorRect);
            Search(_truck.CabRect);
            return best;

            void Search(Rect room)
            {
                for (int y = 0; y < Mathf.FloorToInt(room.height); y++)
                for (int x = 0; x < Mathf.FloorToInt(room.width); x++)
                {
                    Vector2 point = room.min + new Vector2(x + .5f, y + .5f);
                    float d = (point - preferred).sqrMagnitude;
                    if (d >= distance || !Free(point)) continue;
                    distance = d;
                    best = point;
                }
            }
        }

        private bool Free(Vector2 point)
        {
            const float inset = .05f;
            int count = Physics2D.OverlapBox(point, _collider.size - Vector2.one * inset, 0f,
                new ContactFilter2D { useTriggers = false }, _overlaps);
            for (int i = 0; i < count; i++)
                if (_overlaps[i] != _collider) return false;
            return true;
        }

        private void Update()
        {
            if (Driving && (!_drive.isActiveAndEnabled || !_seat.gameObject.activeInHierarchy)) Exit();
        }

        private void OnDisable() => Exit();
    }
}
