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
        private Camera _camera;
        private Vector3 _focus;
        private float _size;
        private float _halfWidth;
        public const float CameraDistance = 100f;
        private Vector3 _velocity;
        private Vector3 _positionStart;
        private Vector3 _followPosition;
        private bool _positionTransition;
        private bool _inside;
        private float _zoomStart;
        private float _zoomElapsed;
        private void Awake() { _camera = GetComponent<Camera>(); }
        private void Start()
        {
            _inside = _truck.Contains(_target.position);
            _camera.orthographic = true;
            _camera.farClipPlane = CameraDistance * 2f;
            UpdateProjection(_inside ? _tuning.InsideSize : _tuning.OutsideSize);
            _zoomStart = _size;
            _zoomElapsed = _tuning.ZoomDuration;
            Canvas.ForceUpdateCanvases();
            _map.RefreshLayout();
            ApplyBounds(_inside ? InsidePosition() : (_tuning.FixedOutside ? OutsideCenter() : _target.position));
            _followPosition = _focus;
        }
        private void LateUpdate()
        {
            bool inside = _truck.Contains(_target.position);
            if (inside != _inside)
            {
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
            UpdateProjection(Mathf.Lerp(_zoomStart, _inside ? _tuning.InsideSize : _tuning.OutsideSize, Mathf.SmoothStep(0f, 1f, t)));
            Vector3 target = _target.position;
            target.z = 0f;
            Vector3 position;
            if (_inside)
            {
                position = InsidePosition();
            }
            else if (_tuning.FixedOutside)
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
            if (_positionTransition)
            {
                position = Vector3.Lerp(_positionStart, position, Mathf.SmoothStep(0f, 1f, t));
                _positionTransition = t < 1f;
            }
            ApplyBounds(position);
        }
        private Vector3 InsidePosition()
        {
            Vector3 position = _truck.transform.position;
            position.y -= _size * _map.BackpackScreenFraction;
            position.z = 0f;
            return position;
        }
        private Vector3 OutsideCenter()
        {
            Vector3 position = _map.WorldRect.center;
            position.z = 0f;
            return position;
        }
        private void UpdateProjection(float size)
        {
            float pitch = _tuning.Pitch * Mathf.Deg2Rad;
            float sin = Mathf.Sin(pitch);
            float widthFactor = sin * _camera.aspect;
            Rect rect = _map.WorldRect;
            _size = Mathf.Min(size, Mathf.Min(rect.height * 0.5f, rect.width * 0.5f / widthFactor));
            _halfWidth = _size * widthFactor;
            _camera.orthographicSize = _size * sin;
        }
        private void ApplyBounds(Vector3 position)
        {
            Rect rect = _map.WorldRect;
            position.x = Mathf.Clamp(position.x, rect.xMin + _halfWidth, rect.xMax - _halfWidth);
            float minY = rect.yMin + _size;
            if (!_inside && !_tuning.FixedOutside)
                minY -= 2f * _size * _map.BackpackScreenFraction;
            position.y = Mathf.Clamp(position.y, minY, rect.yMax - _size);
            position.z = 0f;
            _focus = position;
            Quaternion rotation = Quaternion.Euler(_tuning.Pitch - 90f, 0f, 0f);
            transform.SetPositionAndRotation(_focus + rotation * Vector3.back * CameraDistance, rotation);
        }
    }
}
