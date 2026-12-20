using MMF.Data;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Fills the viewport with a fixed rectangle on the XY ground plane.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FixedAreaCamera : MonoBehaviour
    {
        [SerializeField] private Rect _area;
        [SerializeField] private CameraTuning _tuning;
        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.farClipPlane = FollowCamera.CameraDistance * 2f;
        }

        private void LateUpdate()
        {
            float pitch = _tuning.Pitch;
            float projectedHeight = _area.height * Mathf.Sin(pitch * Mathf.Deg2Rad);
            _camera.orthographicSize = Mathf.Min(_area.width / _camera.aspect, projectedHeight) * 0.5f;
            Quaternion rotation = Quaternion.Euler(pitch - 90f, 0f, 0f);
            Vector3 center = _area.center;
            transform.SetPositionAndRotation(center + rotation * Vector3.back * FollowCamera.CameraDistance, rotation);
        }
    }
}
