using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Follows the interpolated player transform and bounds the current viewport.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform _target = null;
        [SerializeField] private MapBounds _map = null;
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private CameraTuning _tuning = null;
        [SerializeField] private WorldTuning _world = null;
        private Camera _camera;
        private Vector3 _focus;
        private float _size;
        private float _widthFactor;
        public const float CameraDistance = 100f;
        private Vector3 _velocity;
        private Vector3 _positionStart;
        private Vector3 _followPosition;
        private bool _positionTransition;
        private MMF.Player.PlayerDriving _driver;
        private bool _driving;
        private bool _inside;
        private float _zoomStart;
        private float _zoomElapsed;
        private bool FixedOutside => _world == null && _tuning.FixedOutside;
        private float OutsideSize => _world != null ? _world.OutsideSize : _tuning.OutsideSize;
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_target != null) _driver = _target.GetComponent<MMF.Player.PlayerDriving>();
        }
        private void Start()
        {
            _inside = _truck.Contains(_target.position);
            _camera.orthographic = true;
            _camera.farClipPlane = CameraDistance * 2f;
            Canvas.ForceUpdateCanvases();
            _map.RefreshLayout();
            UpdateProjection(1f);
            _zoomStart = _size;
            _zoomElapsed = _tuning.ZoomDuration;
            ApplyBounds(_inside ? InsidePosition(_size) : (FixedOutside ? OutsideCenter() : _target.position), 1f, _size);
            _followPosition = _focus;
        }
        private void LateUpdate()
        {
            bool inside = _truck.Contains(_target.position);
            bool driving = _driver != null && _driver.Driving;
            if (inside != _inside || driving != _driving)
            {
                _driving = driving;
                _inside = inside;
                _zoomStart = _size;
                _zoomElapsed = 0f;
                _positionStart = _focus;
                _followPosition = _focus;
                _velocity = Vector3.zero;
                _positionTransition = true;
            }
            _zoomElapsed += Time.deltaTime;
            float t = _tuning.ZoomDuration <= 0f ? 1f : Mathf.Clamp01(_zoomElapsed / _tuning.ZoomDuration);
            float blend = Mathf.SmoothStep(0f, 1f, t);
            float targetSize = UpdateProjection(blend);
            Vector3 target = _target.position;
            target.z = 0f;
            Vector3 position;
            if (_driving)
                position = _truck.ExteriorRect.center;
            else if (_inside)
            {
                position = InsidePosition(FixedOutside ? targetSize : _size);
            }
            else if (FixedOutside)
            {
                position = OutsideCenter();
                _followPosition = _focus;
                _velocity = Vector3.zero;
            }
            else
            {
                Vector3 followStart = _positionTransition ? _followPosition : _focus;
                // Keep the moving follow target independent of the transition blend.
                _followPosition = _tuning.FollowTime <= 0f ? target : Vector3.SmoothDamp(followStart, target, ref _velocity, _tuning.FollowTime);
                position = _followPosition;
            }
            ApplyBounds(position, blend, targetSize);
            _positionTransition = _positionTransition && t < 1f;
        }
        private Vector3 InsidePosition(float size)
        {
            Vector3 position = _truck.ExteriorRect.center;
            position.y -= size * _map.BackpackScreenFraction;
            position.z = 0f;
            return position;
        }
        private Vector3 OutsideCenter() => _map.WorldRect.center;
        private float UpdateProjection(float blend)
        {
            float pitch = _tuning.Pitch * Mathf.Deg2Rad;
            float sin = Mathf.Sin(pitch);
            _widthFactor = sin * _camera.aspect;
            Rect rect = _map.WorldRect;
            float limit = Mathf.Min(rect.height * 0.5f, rect.width * 0.5f / _widthFactor);
            float targetSize;
            if (!_inside && FixedOutside)
            {
                float margin = _tuning.FitMargin;
                targetSize = Mathf.Min((rect.width * 0.5f + margin) / _widthFactor,
                    rect.height * 0.5f + margin);
            }
            else
            {
                targetSize = _driving ? _driver.CameraSize : _inside ? _tuning.InsideSize : OutsideSize;
                if (FixedOutside)
                    targetSize = Mathf.Min(targetSize, limit);
            }
            _size = blend >= 1f ? targetSize : Mathf.Lerp(_zoomStart, targetSize, blend);
            if (!FixedOutside)
                _size = Mathf.Min(_size, limit);
            _camera.orthographicSize = _size * sin;
            return targetSize;
        }
        private void ApplyBounds(Vector3 position, float blend, float targetSize)
        {
            bool fixedBlend = _positionTransition && FixedOutside;
            if (_positionTransition && !fixedBlend)
                position = Vector3.Lerp(_positionStart, position, blend);
            if (!FixedOutside || _inside)
            {
                Rect rect = _map.WorldRect;
                float size = fixedBlend ? targetSize : _size;
                float halfWidth = size * _widthFactor;
                position.x = halfWidth >= rect.width * 0.5f ? rect.center.x
                    : Mathf.Clamp(position.x, rect.xMin + halfWidth, rect.xMax - halfWidth);
                float minY = rect.yMin + size;
                if (!_inside)
                    minY -= 2f * size * _map.BackpackScreenFraction;
                float maxY = rect.yMax - size;
                position.y = minY >= maxY ? (minY + maxY) * 0.5f : Mathf.Clamp(position.y, minY, maxY);
            }
            // Bound the destination before blending so an oversized view never snaps to an edge.
            if (fixedBlend)
                position = Vector3.Lerp(_positionStart, position, blend);
            position.z = 0f;
            _focus = position;
            Quaternion rotation = Quaternion.Euler(_tuning.Pitch - 90f, 0f, 0f);
            transform.SetPositionAndRotation(_focus + rotation * Vector3.back * CameraDistance, rotation);
        }
    }
}
