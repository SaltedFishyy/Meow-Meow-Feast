using UnityEngine;

namespace MMF.Core
{
    /// <summary>Orthographic view checks for positions on the XY ground plane.</summary>
    public static class CameraView
    {
        /// <summary>Tests screen-aligned world margins around the feet, including an optional upright body.</summary>
        public static bool Contains(Camera camera, Vector2 ground, float margin = 0f, Vector2 body = default)
        {
            Vector3 local = camera.transform.InverseTransformPoint(ground);
            float half = camera.orthographicSize;
            return Mathf.Abs(local.x) <= half * camera.aspect + margin + body.x * 0.5f
                && local.y <= half + margin && local.y + body.y >= -half - margin;
        }
    }
}
