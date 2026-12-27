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

        public bool IsFull => _order.Count == Capacity;
        public int NextSlot => _order.Count == 0 ? -1 : _order[0];

        /// <summary>Returns the dish at a fixed position, or null if empty.</summary>
        public ItemDefinition DishAt(int slot) => _slots[slot];

        /// <summary>Fills the first free position in row-major order.</summary>
        public bool TryAdd(ItemDefinition dish)
        {
            if (dish == null || IsFull) return false;
            for (int i = 0; i < Capacity; i++)
            {
                if (_slots[i] != null) continue;
                _slots[i] = dish;
                _order.Add(i);
                return true;
            }
            return false;
        }

        /// <summary>Frees one position without moving any other dish.</summary>
        public void Remove(int slot)
        {
            if (_order.Remove(slot)) _slots[slot] = null;
        }
    }
}
