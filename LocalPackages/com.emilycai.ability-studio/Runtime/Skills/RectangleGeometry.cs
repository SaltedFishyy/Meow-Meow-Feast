using UnityEngine;
namespace AbilityStudio.Runtime
{
    /// <summary>Shared XY geometry for rectangular targeting and presentation.</summary>
    public static class RectangleGeometry
    {
        /// <summary>Tests circular target bounds against a rectangle starting at origin. Direction must be normalized on XY.</summary>
        public static bool Intersects(Vector3 origin, Vector3 direction, float length, float width, Vector3 target, float radius)
        {
            var offset = target - origin; offset.z = 0;
            var right = new Vector3(direction.y, -direction.x, 0);
            float forward = Vector3.Dot(offset, direction), side = Vector3.Dot(offset, right);
            float dz = forward - Mathf.Clamp(forward, 0, length);
            float dx = side - Mathf.Clamp(side, -width * 0.5f, width * 0.5f);
            radius = Mathf.Max(0, radius);
            return dx * dx + dz * dz <= radius * radius + 0.000001f;
        }
        /// <summary>Samples all four edges so partial cover also clips the middle of a long side.</summary>
        public const int OutlineSamples = 64;

        /// <summary>Returns a wall-clipped perimeter sample. The tip zone uses the original attack source.</summary>
        public static Vector3 OutlinePoint(CombatWalls walls, Vector3 origin, Vector3 direction,
            float length, float width, int index, float start = 0)
        {
            const int steps = OutlineSamples / 4;
            int side = index / steps % 4;
            var p = origin + direction * start;
            var a = Corner(p, direction, length, width, side);
            var b = Corner(p, direction, length, width, (side + 1) % 4);
            return walls.Clip(origin, Vector3.Lerp(a, b, (index % steps) / (float)steps));
        }

        /// <summary>Returns one of four perimeter corners using the same dimensions as targeting.</summary>
        public static Vector3 Corner(Vector3 origin, Vector3 direction, float length, float width, int index)
        {
            var right = new Vector3(direction.y, -direction.x, 0) * (width * 0.5f);
            return origin + (index == 1 || index == 2 ? direction * length : Vector3.zero) + (index < 2 ? -right : right);
        }
    }
}

