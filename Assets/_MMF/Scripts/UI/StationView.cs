using MMF.Cooking;
using MMF.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Shared station visibility, graphics and world-space layout.</summary>
    public abstract class StationView : MonoBehaviour
    {
        [SerializeField] private CookStation _station = null;
        [SerializeField] private Transform _player = null;
        [SerializeField] private CookingTuning _tuning = null;
        [SerializeField] private Canvas _canvas = null;
        [SerializeField] private RectTransform _hitRect = null;
        [SerializeField] private RectTransform _panRect = null;
        [SerializeField] private RectTransform _backpackRow = null;
        [SerializeField] private Image _food = null;
        [SerializeField, Min(0.01f)] private float _worldSize = 3f;
        [SerializeField] private float _height = 2f;

        [SerializeField] private Image[] _smoke = null;
        [SerializeField] private Color _smokeColor = new Color(0.72f, 0.72f, 0.72f, 0.8f);
        [SerializeField, Min(0f)] private float _smokeCyclesPerSecond = 1.2f;
        [SerializeField] private Vector2 _smokeRise = new Vector2(0f, 100f);
        [SerializeField] private float _smokeSpacing = 22f;

        private RectTransform _foodRect;
        private bool _screenSpace;
        private Camera _camera;
        private MMF.Player.PlayerDriving _driver;
        private CookStation[] _stations;

        protected CookingTuning Tuning => _tuning;
        protected RectTransform FoodRect => _foodRect;

        /// <summary>The visible area's hit target, including the right panel background.</summary>
        public RectTransform HitRect => _hitRect;
        /// <summary>The pan graphic used to measure swipe distance.</summary>
        public RectTransform PanRect => _panRect;
        /// <summary>The food graphic used for drags and swipe intersections.</summary>
        public Image Food => _food;
        /// <summary>The camera used to project this view's UI coordinates.</summary>
        public Camera EventCamera => _camera;
        /// <summary>Whether this view is selected by the live tuning switch and within reach.</summary>
        public bool IsVisible => isActiveAndEnabled && _screenSpace == _tuning.PanViewOnRight &&
            (_driver == null || !_driver.Driving) && SelectedStation() == _station;

        private CookStation SelectedStation()
        {
            foreach (CookStation station in _stations)
                if (station != null && station.transform.IsChildOf(_player))
                    return station;

            return CookStation.NearestInRange(_player.position);
        }

        protected void Awake()
        {
            _driver = _player.GetComponent<MMF.Player.PlayerDriving>();
            _stations = FindObjectsByType<CookStation>(FindObjectsInactive.Include);
            _foodRect = _food.rectTransform;
            _screenSpace = _canvas.renderMode == RenderMode.ScreenSpaceOverlay;
            _camera = _screenSpace ? null : _canvas.worldCamera;
        }

        protected bool UpdateVisibility()
        {
            bool visible = IsVisible;
            if (_hitRect.gameObject.activeSelf != visible)
                _hitRect.gameObject.SetActive(visible);
            return visible;
        }

        protected void UpdateSmoke(bool warning, float elapsed)
        {
            for (int i = 0; i < _smoke.Length; i++)
            {
                Image particle = _smoke[i];
                particle.enabled = warning;
                if (!warning)
                    continue;

                float phase = Mathf.Repeat(elapsed * _smokeCyclesPerSecond + (float)i / _smoke.Length, 1f);
                float x = (i - (_smoke.Length - 1) * 0.5f) * _smokeSpacing;
                particle.rectTransform.anchoredPosition = new Vector2(x, 25f) + _smokeRise * phase;
                Color color = _smokeColor;
                color.a *= 1f - phase;
                particle.color = color;
            }
        }

        protected void LateUpdate()
        {
            if (_screenSpace || !_hitRect.gameObject.activeSelf)
                return;

            Rect viewport = _camera.pixelRect;
            float bottom = viewport.yMin;
            if (_backpackRow != null)
            {
                Vector3 rowTop = _backpackRow.TransformPoint(0f, _backpackRow.rect.yMax, 0f);
                bottom = Mathf.Max(bottom, RectTransformUtility.WorldToScreenPoint(null, rowTop).y);
            }

            float availableHeight = viewport.yMax - bottom;
            if (viewport.width <= 0f || availableHeight <= 0f)
                return;

            float pixelsPerWorldUnit = viewport.height / (2f * _camera.orthographicSize);
            float desiredSize = _worldSize * pixelsPerWorldUnit;
            float size = Mathf.Min(desiredSize, Mathf.Min(viewport.width, availableHeight));
            float half = size * 0.5f;
            Vector3 center = _camera.WorldToScreenPoint(transform.TransformPoint(0f, _height, 0f));
            center.x = Mathf.Clamp(center.x, viewport.xMin + half, viewport.xMax - half);
            center.y = Mathf.Clamp(center.y, bottom + half, viewport.yMax - half);

            _panRect.localScale = Vector3.one * (_worldSize / _panRect.rect.width * (size / desiredSize));
            _panRect.position = _camera.ScreenToWorldPoint(center);
        }
    }
}
