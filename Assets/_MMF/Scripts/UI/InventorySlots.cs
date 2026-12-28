using UnityEngine;

namespace MMF.UI
{
    /// <summary>An on-screen inventory that station drags can take from and return to.</summary>
    public abstract class InventorySlots : MonoBehaviour
    {
        /// <summary>The slot under the point, or -1.</summary>
        public abstract int SlotAtScreenPoint(Vector2 point);

        internal virtual bool OverHeld(Vector2 point) => false;
    }
}
