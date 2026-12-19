using System;
using System.Collections.Generic;
using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Ground-plane combat geometry owned by one world. All distances are in metres.</summary>
    public sealed class CombatWalls
    {
        /// <summary>Inside faces of the arena walls, if present.</summary>
        public Rect? Arena { get; set; }
        /// <summary>Solid axis-aligned wall footprints, separate from actor and movement collision.</summary>
        public IReadOnlyList<Rect> Solids { get; set; } = Array.Empty<Rect>();

        /// <summary>True if the segment reaches a wall before or at its endpoint.</summary>
        public bool Blocked(Vector3 start, Vector3 end, float radius = 0)
        {
            Vector2 delta = end - start;
            float length = delta.magnitude;
            return length > 0 && Distance(start, delta / length, radius) <= length;
        }

        /// <summary>Clips a displacement at first contact without sliding or bouncing.</summary>
        public Vector3 Limit(Vector3 start, Vector3 displacement, float radius = 0)
        {
            float length = ((Vector2)displacement).magnitude;
            if (length == 0) return displacement;
            float hit = Distance(start, (Vector2)displacement / length, radius);
            return hit < length ? displacement * (hit / length) : displacement;
        }

        /// <summary>Clamps a displayed or simulated endpoint to the unobstructed path.</summary>
        public Vector3 Clip(Vector3 origin, Vector3 point, float radius = 0) => origin + Limit(origin, point - origin, radius);

        /// <summary>First contact distance for a disc or ray moving in a normalized XY direction.</summary>
        public float Distance(Vector2 origin, Vector2 direction, float radius = 0)
        {
            float nearest = float.PositiveInfinity;
            if (Arena is Rect arena)
            {
                if (origin.x < arena.xMin || origin.x > arena.xMax || origin.y < arena.yMin || origin.y > arena.yMax) return 0;
                if (direction.x != 0)
                    nearest = ((direction.x > 0 ? arena.xMax - radius : arena.xMin + radius) - origin.x) / direction.x;
                if (direction.y != 0)
                    nearest = Mathf.Min(nearest, ((direction.y > 0 ? arena.yMax - radius : arena.yMin + radius) - origin.y) / direction.y);
            }
            for (int i = 0; i < Solids.Count && nearest > 0; ++i)
                nearest = Mathf.Min(nearest, Contact(Solids[i], origin, direction, radius));
            return Mathf.Max(0, nearest);
        }

        private static float Contact(Rect wall, Vector2 p, Vector2 d, float radius)
        {
            var min = wall.min;
            var max = wall.max;
            Vector2 separation = p - Vector2.Min(max, Vector2.Max(min, p));
            // A wide projectile fired beside a wall may travel away from it.
            if (separation.sqrMagnitude <= radius * radius)
                return separation == Vector2.zero || Vector2.Dot(separation, d) < 0 ? 0 : float.PositiveInfinity;

            float hit = float.PositiveInfinity;
            if (d.x != 0)
            {
                float t = ((d.x > 0 ? min.x - radius : max.x + radius) - p.x) / d.x;
                float y = p.y + d.y * t;
                if (t >= 0 && y >= min.y && y <= max.y) hit = t;
            }
            if (d.y != 0)
            {
                float t = ((d.y > 0 ? min.y - radius : max.y + radius) - p.y) / d.y;
                float x = p.x + d.x * t;
                if (t >= 0 && x >= min.x && x <= max.x) hit = Mathf.Min(hit, t);
            }
            if (radius <= 0) return hit;
            // Rounded corners prevent both tunnelling and false hits in the square beyond a corner.
            for (int i = 0; i < 4; ++i)
            {
                var corner = new Vector2((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y);
                var offset = corner - p;
                float along = Vector2.Dot(offset, d);
                float cross = offset.x * d.y - offset.y * d.x;
                float discriminant = radius * radius - cross * cross;
                if (along >= 0 && discriminant >= 0)
                    hit = Mathf.Min(hit, along - Mathf.Sqrt(discriminant));
            }
            return hit;
        }
    }
}
