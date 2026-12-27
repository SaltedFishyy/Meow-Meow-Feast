using System.Collections.Generic;
using MMF.Data;

namespace MMF.Truck
{
    /// <summary>Fixed table positions with a separate serving order.</summary>
    public sealed class DishQueue
    {
        public const int Capacity = 4;
        private readonly ItemDefinition[] _slots = new ItemDefinition[Capacity];
        private readonly List<int> _order = new List<int>(Capacity);

        private readonly int[] _remaining = new int[Capacity];
        private readonly int[] _eaters = new int[Capacity];

        public bool IsFull => _order.Count == Capacity;

        /// <summary>Includes portions still being eaten.</summary>
        public int RemainingAt(int slot) => _remaining[slot];

        /// <summary>Number of portions reserved at this position.</summary>
        public int EatersAt(int slot) => _eaters[slot];

        /// <summary>Returns the dish at a fixed position, or null if empty.</summary>
        public ItemDefinition DishAt(int slot) => _slots[slot];

        /// <summary>Fills the first free position in row-major order.</summary>
        public bool TryAdd(ItemDefinition dish)
        {
            if (dish == null || dish.Dish == null || IsFull) return false;
            for (int i = 0; i < Capacity; i++)
            {
                if (_slots[i] != null) continue;
                _slots[i] = dish;
                _remaining[i] = dish.Dish.Portions;
                _order.Add(i);
                return true;
            }
            return false;
        }

        /// <summary>Reserves the oldest available favorite, optionally falling back to serving order.</summary>
        public int Reserve(SpeciesDefinition species, bool favoriteOnly)
        {
            int choice = -1;
            foreach (int slot in _order)
            {
                if (_remaining[slot] <= _eaters[slot]) continue;
                if (choice < 0 && !favoriteOnly) choice = slot;
                if (species == null || !species.Likes(_slots[slot].Dish)) continue;
                choice = slot;
                break;
            }
            if (choice >= 0) _eaters[choice]++;
            return choice;
        }

        /// <summary>Returns an unfinished portion to the table.</summary>
        public void Cancel(int slot) => _eaters[slot]--;

        /// <summary>Consumes a reservation and frees the position after the last portion.</summary>
        public void Finish(int slot)
        {
            _eaters[slot]--;
            if (--_remaining[slot] != 0) return;
            _order.Remove(slot);
            _slots[slot] = null;
        }
    }
}
