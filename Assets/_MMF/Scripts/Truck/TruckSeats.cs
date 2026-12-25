using System.Collections.Generic;
using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Places truck seats and selects a free seat by distance to its footprint.</summary>
    public sealed class TruckSeats : MonoBehaviour
    {
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private CarryTuning _tuning = null;
        [SerializeField] private TruckSeat[] _seats = null;

        private void Start() => RefreshLayout();

        /// <summary>Applies the current truck layout during scene generation and at startup.</summary>
        public void RefreshLayout()
        {
            Rect interior = _truck.InteriorRect;
            Transform rightWall = _truck.Wall(3);
            float doorWidth = 2f * rightWall.localPosition.x - rightWall.localScale.x;
            for (int i = 0; i < _seats.Length; i++)
            {
                bool fits = TryPosition(interior, doorWidth, i, out Vector2 position);
                _seats[i].transform.position = position;
                _seats[i].gameObject.SetActive(fits && i < _tuning.SeatCount);
            }
        }

        /// <summary>Checks a one-cell footprint against the other seats and centered door openings.</summary>
        public static bool TryPosition(Rect interior, float doorWidth, int index, out Vector2 position)
        {
            float right = interior.xMax - 0.5f;
            float bottom = interior.yMin + 0.5f;
            position = index switch
            {
                0 => new Vector2(right, interior.yMax - 0.5f),
                1 => new Vector2(right, bottom),
                2 => new Vector2(interior.xMin + 0.5f, bottom),
                _ => new Vector2(right, interior.center.y)
            };
            if (index == 3) return interior.height >= 3f;
            return interior.width >= doorWidth + 2f;
        }

        /// <summary>Finds the nearest available seat within reach.</summary>
        public TruckSeat NearestFree(Vector2 origin, float range) => NearestFree(origin, range, _seats);

        /// <summary>Measures distance to the nearest point of each one-cell square.</summary>
        public static TruckSeat NearestFree(Vector2 origin, float range, IReadOnlyList<TruckSeat> seats)
        {
            TruckSeat nearest = null;
            float best = range * range;
            for (int i = 0; i < seats.Count; i++)
            {
                TruckSeat seat = seats[i];
                if (seat == null || !seat.isActiveAndEnabled || seat.Occupied) continue;
                Vector2 delta = origin - seat.Position;
                float x = Mathf.Max(0f, Mathf.Abs(delta.x) - 0.5f);
                float y = Mathf.Max(0f, Mathf.Abs(delta.y) - 0.5f);
                float distance = x * x + y * y;
                if (distance > best) continue;
                nearest = seat;
                best = distance;
            }
            return nearest;
        }
    }
}
