using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Shares queued dishes with guests seated when each meal ends.</summary>
    public sealed class DiningTable : MonoBehaviour
    {
        [SerializeField] private DiningTuning _tuning = null;
        [SerializeField] private TruckSeats _seats = null;
        private readonly DishQueue _dishes = new DishQueue();
        private int _instantMealFrame = -1;
        private double _servedAt;

        /// <summary>Position being eaten, or -1 while idle.</summary>
        public int CurrentSlot { get; private set; } = -1;

        /// <summary>Dish at a fixed table position, including waiting dishes.</summary>
        public ItemDefinition DishAt(int slot) => _dishes.DishAt(slot);

        /// <summary>Dish being eaten, or null while idle.</summary>
        private ItemDefinition CurrentDish => CurrentSlot < 0 ? null : DishAt(CurrentSlot);

        /// <summary>Elapsed fraction of the current meal.</summary>
        public float Progress => CurrentDish == null ? 0f : _tuning.EatSeconds <= 0f ? 1f :
            Mathf.Clamp01((float)(Time.timeAsDouble - _servedAt) / _tuning.EatSeconds);

        /// <summary>Checks reach against the full dining layout.</summary>
        public bool InRange(Vector2 origin) => isActiveAndEnabled &&
            TruckSeats.InRange(origin, transform.position, _tuning.ServeRange);

        private void Update()
        {
            FinishIfDue();
            TryStartMeal();
        }

        /// <summary>Checks food and available space without applying effects.</summary>
        public bool CanServe(ItemDefinition dish) =>
            dish != null && dish.Food != ItemDefinition.FoodKind.None &&
            (!_dishes.IsFull || Progress >= 1f);

        /// <summary>Places a dish even if nobody can eat yet.</summary>
        public bool TryServe(ItemDefinition dish)
        {
            if (!CanServe(dish)) return false;
            // Input can run before Update on the frame a meal ends.
            FinishIfDue();
            if (!_dishes.TryAdd(dish)) return false;
            TryStartMeal();
            return true;
        }

        private void FinishIfDue()
        {
            if (Progress < 1f) return;
            var food = CurrentDish.Food;
            _dishes.Remove(CurrentSlot);
            CurrentSlot = -1;
            if (_tuning.EatSeconds <= 0f) _instantMealFrame = Time.frameCount;

            var seats = _seats.Seats;
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                if (seat.isActiveAndEnabled && seat.Occupant != null)
                    seat.Occupant.TryFeed(food);
            }
        }

        private void TryStartMeal()
        {
            int slot = _dishes.NextSlot;
            if (CurrentSlot >= 0 || slot < 0 || _instantMealFrame == Time.frameCount) return;

            var seats = _seats.Seats;
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                if (!seat.isActiveAndEnabled || seat.Occupant == null || !seat.Occupant.CanEat) continue;

                CurrentSlot = slot;
                _servedAt = Time.timeAsDouble;
                if (_tuning.EatSeconds <= 0f) FinishIfDue();
                return;
            }
        }
    }
}
