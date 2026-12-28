using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Routes a zombie through one of the two doors centered on the kitchen.</summary>
    public static class TruckExitRoute
    {
        /// <summary>Approaches the shorter exit from inside, then crosses perpendicular to the wall.</summary>
        public static Vector2 NextWaypoint(Vector2 position, Vector2 player, Rect exterior, Rect interior, float halfSize)
        {
            float padding = halfSize + MonsterTargeting.WallClearance;
            float door = interior.center.x;
            Vector2 top = new Vector2(door, interior.yMax - padding);
            Vector2 bottom = new Vector2(door, interior.yMin + padding);
            Vector2 above = OuterDoor(exterior, door, true, halfSize);
            Vector2 below = OuterDoor(exterior, door, false, halfSize);
            // The two straight doorway crossings have equal length.
            float upper = Vector2.Distance(position, top) + OutsideDistance(above, player, padding, exterior, 1f);
            float lower = Vector2.Distance(position, bottom) + OutsideDistance(below, player, padding, exterior, -1f);
            bool up = upper <= lower;
            Vector2 entry = up ? top : bottom;
            if (Mathf.Abs(position.x - entry.x) < 0.0001f &&
                (up ? position.y >= entry.y - 0.0001f : position.y <= entry.y + 0.0001f))
                return up ? above : below;
            return entry;
        }

        /// <summary>Returns the point just outside the upper or lower door.</summary>
        public static Vector2 OuterDoor(Rect exterior, float door, bool up, float halfSize)
        {
            float padding = halfSize + MonsterTargeting.WallClearance;
            return new Vector2(door, up ? exterior.yMax + padding : exterior.yMin - padding);
        }

        private static float OutsideDistance(Vector2 exit, Vector2 player, float padding, Rect exterior, float direction)
        {
            float y = (player.y - exterior.center.y) * direction;
            if (y >= exterior.height * 0.5f) return Vector2.Distance(exit, player);
            // The cab makes one side longer, so compare walking around both.
            return Mathf.Min(Around(player.x - exit.x, exterior.xMax - exit.x + padding),
                Around(exit.x - player.x, exit.x - exterior.xMin + padding));

            float Around(float x, float width)
            {
                float dx = x - width;
                float halfHeight = Mathf.Abs(exit.y - exterior.center.y);
                if (dx < 0f && y < -exterior.height * 0.5f)
                    return width + 2f * halfHeight + new Vector2(dx, y + halfHeight).magnitude;
                return width + new Vector2(dx, y - halfHeight).magnitude;
            }
        }
    }
}
