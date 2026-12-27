using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Places the dining table and selects the nearest free seat.</summary>
    public sealed class TruckSeats : MonoBehaviour
    {
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private CarryTuning _tuning = null;
        [SerializeField] private TruckSeat[] _seats = null;

        [SerializeField] private BoxCollider2D _table = null;

        private const float TableSize = 2f;
        private const float SeatSize = 1f;
        private const float SeatOffset = (TableSize + SeatSize) * 0.5f;
        private const float LayoutSize = TableSize + 2f * SeatSize;

        private void Start() => RefreshLayout();

        /// <summary>Applies the current truck layout during scene generation and at startup.</summary>
        public void RefreshLayout()
        {
            Rect interior = _truck.InteriorRect;
            Transform rightWall = _truck.Wall(3);
            float doorWidth = 2f * rightWall.localPosition.x - rightWall.localScale.x;
            bool fits = TryPosition(interior, doorWidth, out Vector2 center);
            _table.transform.position = center;
            _table.transform.localScale = Vector3.one;
            _table.size = Vector2.one * TableSize;
            _table.gameObject.SetActive(fits);
            for (int i = 0; i < _seats.Length; i++)
            {
                _seats[i].transform.position = SeatPosition(center, i);
                _seats[i].gameObject.SetActive(fits && i < _tuning.SeatCount);
            }
        }

        /// <summary>Fits the whole dining area between the doorway and the right wall.</summary>
        public static bool TryPosition(Rect interior, float doorWidth, out Vector2 center)
        {
            center = new Vector2(interior.xMax - LayoutSize * 0.5f, interior.center.y);
            return (interior.width - doorWidth) * 0.5f >= LayoutSize && interior.height >= LayoutSize;
        }

        /// <summary>Returns seat centers in top, bottom, left, right order.</summary>
        public static Vector2 SeatPosition(Vector2 center, int index) =>
            center + SeatOffset * (index switch
            {
                0 => Vector2.up,
                1 => Vector2.down,
                2 => Vector2.left,
                _ => Vector2.right
            });

        /// <summary>Lets a turned zombie cross all active dining furniture.</summary>
        public void IgnoreFurniture(Collider2D body)
        {
            if (!_table.isActiveAndEnabled) return;
            Physics2D.IgnoreCollision(body, _table);
            foreach (TruckSeat seat in _seats)
                if (seat.gameObject.activeInHierarchy)
                    Physics2D.IgnoreCollision(body, seat.GetComponent<Collider2D>());
        }

        /// <summary>Finds the nearest available seat within reach of the dining area.</summary>
        public TruckSeat NearestFree(Vector2 origin, float range) =>
            NearestFree(origin, range, _table.transform.position, _seats);

        /// <summary>Seats in layout order, without copying the array.</summary>
        public IReadOnlyList<TruckSeat> Seats => _seats;

        /// <summary>Checks reach once for the entire area, then compares seat centers.</summary>
        public static TruckSeat NearestFree(Vector2 origin, float range, Vector2 center, IReadOnlyList<TruckSeat> seats)
        {
            if (!InRange(origin, center, range)) return null;

            TruckSeat nearest = null;
            float best = float.PositiveInfinity;
            for (int i = 0; i < seats.Count; i++)
            {
                TruckSeat seat = seats[i];
                if (seat == null || !seat.isActiveAndEnabled || seat.Occupied) continue;
                float distance = (origin - seat.Position).sqrMagnitude;
                if (distance >= best) continue;
                nearest = seat;
                best = distance;
            }
            return nearest;
        }

        /// <summary>Measures reach from the nearest edge of the entire dining area.</summary>
        public static bool InRange(Vector2 origin, Vector2 center, float range)
        {
            Vector2 delta = origin - center;
            float x = Mathf.Max(0f, Mathf.Abs(delta.x) - LayoutSize * 0.5f);
            float y = Mathf.Max(0f, Mathf.Abs(delta.y) - LayoutSize * 0.5f);
            return x * x + y * y <= range * range;
        }
    }
}
