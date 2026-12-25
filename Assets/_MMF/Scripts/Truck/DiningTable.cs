using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Feeds seated customers once and holds the dish until eating ends.</summary>
    public sealed class DiningTable : MonoBehaviour
    {
        [SerializeField] private DiningTuning _tuning = null;
        [SerializeField] private TruckSeats _seats = null;
        private double _servedAt;

        /// <summary>Dish on the table, or null when free.</summary>
        public ItemDefinition CurrentDish { get; private set; }

        /// <summary>Elapsed fraction of the current meal.</summary>
        public float Progress => CurrentDish == null ? 0f : _tuning.EatSeconds <= 0f ? 1f :
            Mathf.Clamp01((float)(Time.timeAsDouble - _servedAt) / _tuning.EatSeconds);

        /// <summary>Checks reach against the full dining layout.</summary>
        public bool InRange(Vector2 origin) => isActiveAndEnabled &&
            TruckSeats.InRange(origin, transform.position, _tuning.ServeRange);

        private void Update()
        {
            if (Progress >= 1f) CurrentDish = null;
        }

        /// <summary>Accepts one dish only if at least one guest eats it.</summary>
        public bool TryServe(ItemDefinition dish)
        {
            if (dish == null || dish.Food == ItemDefinition.FoodKind.None) return false;
            // Input can run before Update on the frame a meal ends.
            if (CurrentDish != null && Progress < 1f) return false;
            CurrentDish = null;
            bool fed = false;
            var seats = _seats.Seats;
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                if (seat.isActiveAndEnabled && seat.Occupant != null)
                    fed |= seat.Occupant.TryFeed(dish.Food);
            }
            if (!fed) return false;

            _servedAt = Time.timeAsDouble;
            if (_tuning.EatSeconds > 0f) CurrentDish = dish;
            return true;
        }
    }
}
