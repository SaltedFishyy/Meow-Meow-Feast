using UnityEngine;

namespace MMF.Player
{
    /// <summary>Contact between two upright sprites anchored at their feet.</summary>
    public static class PickupTouch
    {
        /// <summary>Tests projected overlap, including touching edges and the screen-space margin.</summary>
        public static bool Overlaps(Vector2 offset, Vector2 playerSize, Vector2 itemSize, float groundScale, float margin)
        {
            // Allow for rounding when projected edges coincide.
            margin += 1e-6f;
            float y = offset.y * groundScale;
            return Mathf.Abs(offset.x) <= (playerSize.x + itemSize.x) * 0.5f + margin
                && y <= playerSize.y + margin && y >= -itemSize.y - margin;
        }
    }
}
