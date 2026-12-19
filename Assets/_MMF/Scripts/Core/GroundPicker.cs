using UnityEngine;

namespace MMF.Core
{
    /// <summary>Projects screen points onto the XY gameplay plane.</summary>
    public static class GroundPicker
    {
        private static readonly Plane Ground = new Plane(Vector3.forward, Vector3.zero);

        /// <summary>Returns false when the forward ray misses the ground.</summary>
        public static bool TryPick(Camera camera, Vector2 screenPosition, out Vector2 point)
        {
            Ray ray = camera.ScreenPointToRay(screenPosition);
            point = default;
            if (!Ground.Raycast(ray, out float distance)) return false;
            point = ray.GetPoint(distance);
            return true;
        }
    }
}
