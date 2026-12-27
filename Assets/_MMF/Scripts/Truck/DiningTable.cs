using MMF.Combat;
using MMF.Data;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Tracks a separate portion and timer for each seated guest.</summary>
    public sealed class DiningTable : MonoBehaviour
    {
        [SerializeField] private DiningTuning _tuning = null;
        [SerializeField] private TruckSeats _seats = null;
        private readonly DishQueue _dishes = new DishQueue();
        private Meal[] _meals;

        private sealed class Meal
        {
            public Customer Guest;
            public int Slot = -1;
            public double StartedAt;
            public Customer InstantGuest;
            public int InstantFrame = -1;
        }

        private void Awake()
        {
            _meals = new Meal[_seats.Seats.Count];
            for (int i = 0; i < _meals.Length; i++) _meals[i] = new Meal();
        }

        /// <summary>Dish at a fixed table position, including waiting dishes.</summary>
        public ItemDefinition DishAt(int slot) => _dishes.DishAt(slot);

        /// <summary>Unfinished portions at a dish position.</summary>
        public int RemainingAt(int slot) => _dishes.RemainingAt(slot);

        /// <summary>Whether any guest is eating from this position.</summary>
        public bool IsEating(int slot) => _dishes.EatersAt(slot) > 0;

        /// <summary>Dish being eaten at this seat, or null while idle.</summary>
        public ItemDefinition EatingAt(int seat) =>
            _meals[seat].Slot < 0 ? null : DishAt(_meals[seat].Slot);

        /// <summary>Elapsed fraction at this seat using the live duration.</summary>
        public float ProgressAt(int seat) => _meals[seat].Slot < 0 ? 0f : _tuning.EatSeconds <= 0f ? 1f :
            Mathf.Clamp01((float)(Time.timeAsDouble - _meals[seat].StartedAt) / _tuning.EatSeconds);

        /// <summary>Checks reach against the full dining layout.</summary>
        public bool InRange(Vector2 origin) => isActiveAndEnabled &&
            TruckSeats.InRange(origin, transform.position, _tuning.ServeRange);

        private void Update()
        {
            FinishIfDue();
            StartMeals();
        }

        /// <summary>Checks food and available space without applying effects.</summary>
        public bool CanServe(ItemDefinition dish) =>
            dish != null && dish.Dish != null &&
            (!_dishes.IsFull || WillFreeSlot());

        /// <summary>Places a dish even if nobody can eat yet.</summary>
        public bool TryServe(ItemDefinition dish)
        {
            if (!CanServe(dish)) return false;
            // Input can run before Update on the frame a meal ends.
            FinishIfDue();
            if (!_dishes.TryAdd(dish)) return false;
            StartMeals();
            return true;
        }

        private Customer EligibleGuest(int index)
        {
            var seat = _seats.Seats[index];
            var guest = seat.Occupant;
            return seat.isActiveAndEnabled && guest != null && guest.CanEat ? guest : null;
        }

        private bool StillEating(int index) =>
            _meals[index].Guest != null && _meals[index].Guest == EligibleGuest(index);

        private bool WillFreeSlot()
        {
            for (int slot = 0; slot < DishQueue.Capacity; slot++)
            {
                int left = RemainingAt(slot);
                if (_dishes.EatersAt(slot) < left) continue;
                for (int i = 0; i < _meals.Length; i++)
                    if (_meals[i].Slot == slot && StillEating(i) && ProgressAt(i) >= 1f && --left == 0)
                        return true;
            }
            return false;
        }

        private void FinishIfDue()
        {
            for (int i = 0; i < _meals.Length; i++)
            {
                var meal = _meals[i];
                if (meal.Slot < 0) continue;
                if (!StillEating(i))
                {
                    _dishes.Cancel(meal.Slot);
                    meal.Slot = -1;
                    meal.Guest = null;
                }
                else if (ProgressAt(i) >= 1f) Finish(meal);
            }
        }

        private void Finish(Meal meal)
        {
            var guest = meal.Guest;
            var food = DishAt(meal.Slot).Dish;
            _dishes.Finish(meal.Slot);
            meal.Slot = -1;
            meal.Guest = null;
            if (_tuning.EatSeconds <= 0f)
            {
                meal.InstantGuest = guest;
                meal.InstantFrame = Time.frameCount;
            }
            guest.TryFeed(food);
        }

        private void StartMeals()
        {
            // Guests choosing at the same moment get their favorites before others take the rest.
            StartMeals(true);
            StartMeals(false);
        }

        private void StartMeals(bool favoriteOnly)
        {
            for (int i = 0; i < _meals.Length; i++)
            {
                var meal = _meals[i];
                if (meal.Slot >= 0) continue;
                var guest = EligibleGuest(i);
                if (guest == null || (meal.InstantFrame == Time.frameCount && meal.InstantGuest == guest)) continue;
                meal.InstantGuest = null;
                meal.Slot = _dishes.Reserve(guest.Species, favoriteOnly);
                if (meal.Slot < 0) continue;
                meal.Guest = guest;
                meal.StartedAt = Time.timeAsDouble;
                if (_tuning.EatSeconds <= 0f) Finish(meal);
            }
        }
    }
}
