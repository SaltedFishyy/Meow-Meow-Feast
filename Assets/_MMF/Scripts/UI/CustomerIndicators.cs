using MMF.Combat;
using MMF.Core;
using MMF.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MMF.UI
{
    /// <summary>Tracks off-screen customers after the follow camera has moved.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class CustomerIndicators : MonoBehaviour
    {
        [SerializeField] private Camera _view = null;
        [SerializeField] private Transform _truck = null;
        [SerializeField] private CustomerSpawner _spawner = null;
        [SerializeField] private IndicatorTuning _tuning = null;
        [SerializeField] private CustomerWorldTuning _world = null;
        [SerializeField] private Sprite _circle = null;
        [SerializeField] private RectTransform _backpack = null;
        [SerializeField] private RectTransform _health = null;
        [SerializeField] private RectTransform _bar = null;
        [SerializeField] private RectTransform _notice = null;
        [SerializeField] private GameObject _overlay = null;

        private readonly Rect[] _hud = new Rect[3];
        private readonly Vector3[] _corners = new Vector3[4];
        private Marker[] _pool = System.Array.Empty<Marker>();
        private Vector2[] _placed = System.Array.Empty<Vector2>();
        private Canvas _canvas;

        private sealed class Marker
        {
            internal Customer Owner;
            internal RectTransform Root;
            internal Image Face;
            internal RectTransform Arrow;
            internal float Distance;
        }

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            GrowPool();
        }

        private void GrowPool()
        {
            int start = _pool.Length;
            System.Array.Resize(ref _pool, _world.MaxCount);
            System.Array.Resize(ref _placed, _pool.Length);
            for (int i = start; i < _pool.Length; i++)
            {
                Image disc = Part("Customer Indicator", transform, Vector2.one);
                disc.sprite = _circle;
                disc.color = new Color(0.18f, 0.13f, 0.11f, 0.92f);
                RectTransform root = disc.rectTransform;
                root.anchorMin = root.anchorMax = Vector2.zero;
                Image face = Part("Face", root, Vector2.one * 0.8f);
                face.preserveAspect = true;
                var arrow = (RectTransform)new GameObject("Pointer", typeof(RectTransform)).transform;
                arrow.SetParent(root, false);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Image arm = Part("Chevron", arrow, new Vector2(0.25f, 0.09f));
                    arm.rectTransform.anchoredPosition = new Vector2(0.64f, sign * 0.075f);
                    arm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -sign * 45f);
                    arm.color = new Color(1f, 0.84f, 0.39f);
                }
                root.gameObject.SetActive(false);
                _pool[i] = new Marker { Root = root, Face = face, Arrow = arrow };
            }
        }

        private static Image Part(string name, Transform parent, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(Image)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            Image image = rect.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private void LateUpdate()
        {
            if (_pool.Length < _world.MaxCount) GrowPool();
            int count = 0;
            if (!_overlay.activeSelf)
            {
                ReadHud();
                var customers = _spawner.Customers;
                for (int i = 0; i < customers.Count && count < _pool.Length; i++)
                {
                    var (customer, visual) = customers[i];
                    if (!customer || !customer.isActiveAndEnabled || !customer.HasMet || customer.Carried || customer.Seated) continue;
                    Vector2 ground = customer.transform.position;
                    if (!InRange(ground, _truck.position, _tuning.Radius)) continue;
                    Sprite face = visual.sprite;
                    Vector2 body = Vector3.Scale(face.bounds.size, visual.transform.lossyScale);
                    if (CameraView.Contains(_view, ground, body: body)) continue;
                    Vector2 direction = _view.transform.InverseTransformPoint(ground);
                    Show(count++, customer, face, direction);
                }
            }
            for (int i = count; i < _pool.Length; i++)
            {
                _pool[i].Owner = null;
                _pool[i].Root.gameObject.SetActive(false);
            }
        }

        private void ReadHud()
        {
            _backpack.GetWorldCorners(_corners);
            _hud[0] = Rect.MinMaxRect(0f, 0f, _corners[2].x, _corners[2].y);
            _bar.GetWorldCorners(_corners);
            float left = _corners[0].x;
            float right = _corners[2].x;
            _notice.GetWorldCorners(_corners);
            _hud[1] = Rect.MinMaxRect(left, _corners[0].y, right, Screen.height);
            _hud[2] = default;
            for (int i = _health.childCount - 1; i >= 0; i--)
            {
                var square = (RectTransform)_health.GetChild(i);
                if (!square.gameObject.activeSelf) continue;
                square.GetWorldCorners(_corners);
                _hud[2] = Rect.MinMaxRect(0f, _corners[0].y, _corners[2].x, Screen.height);
                break;
            }
        }

        private void Show(int index, Customer customer, Sprite face, Vector2 direction)
        {
            // Keep each customer's previous edge coordinate when another marker disappears.
            int slot = index;
            for (int i = index; i < _pool.Length; i++)
            {
                if (_pool[i].Owner == customer) { slot = i; break; }
                if (_pool[i].Owner == null) slot = i;
            }
            Marker marker = _pool[slot];
            _pool[slot] = _pool[index];
            _pool[index] = marker;
            float size = _tuning.Size;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            float? previous = marker.Owner == customer ? marker.Distance : (float?)null;
            Vector2 point = Place(screen, direction, size, _hud, _placed, index, previous,
                1f - Mathf.Exp(-24f * Time.unscaledDeltaTime), out marker.Distance);
            _placed[index] = point;
            marker.Owner = customer;
            marker.Face.sprite = face;
            marker.Face.color = customer.Species.Color;
            marker.Root.localScale = Vector3.one * (size / _canvas.scaleFactor);
            marker.Root.anchoredPosition = point / _canvas.scaleFactor;
            marker.Arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            marker.Root.gameObject.SetActive(true);
        }

        /// <summary>Inclusive distance from the truck on the ground plane.</summary>
        public static bool InRange(Vector2 ground, Vector2 truck, float radius) =>
            (ground - truck).sqrMagnitude <= radius * radius;

        /// <summary>Projects onto an inset perimeter in screen pixels, starting at bottom left.</summary>
        public static Vector2 Place(Vector2 screen, Vector2 direction, float size, Rect[] hud,
            Vector2[] placed, int count, float? previous, float blend, out float distance)
        {
            float pad = size * 0.8f + 3f;
            Vector2 span = Vector2.Max(Vector2.one, screen - Vector2.one * (2f * pad));
            float length = 2f * (span.x + span.y);
            Vector2 ray = direction / Mathf.Max(Mathf.Abs(direction.x) / span.x, Mathf.Abs(direction.y) / span.y);
            Vector2 hit = (span + ray) * 0.5f;
            float target = Mathf.Abs(ray.x) >= span.x - 0.001f
                ? (ray.x > 0f ? span.x + hit.y : length - hit.y)
                : (ray.y > 0f ? length - span.y - hit.x : hit.x);
            // Smooth along the edge, including across the wrap at the bottom-left corner.
            float start = previous ?? target;
            float delta = Mathf.Repeat(target - start + length * 0.5f, length) - length * 0.5f;
            float desired = start + blend * delta;
            float step = Mathf.Max(1f, size * 0.05f);
            for (int i = 0; i * step < length; i++)
            {
                float offset = ((i + 1) / 2) * step * (i % 2 == 0 ? -1f : 1f);
                distance = Mathf.Repeat(desired + offset, length);
                Vector2 point = Edge(distance, span, pad, hud);
                bool free = true;
                for (int j = 0; j < count; j++)
                    if ((point - placed[j]).sqrMagnitude < 4f * pad * pad) { free = false; break; }
                if (free) return point;
            }
            distance = target;
            return Edge(target, span, pad, hud);
        }

        private static Vector2 Edge(float d, Vector2 span, float pad, Rect[] hud)
        {
            float w = span.x;
            float h = span.y;
            Vector2 point = d < w ? new Vector2(d, 0f)
                : d < w + h ? new Vector2(w, d - w)
                : d < 2f * w + h ? new Vector2(2f * w + h - d, h)
                : new Vector2(0f, 2f * (w + h) - d);
            point += Vector2.one * pad;
            // Taper the detour outside each expanded HUD rectangle to avoid snapping at its ends.
            foreach (Rect rect in hud)
            {
                if (rect.height <= 0f) continue;
                float gap = Mathf.Max(0f, Mathf.Max(rect.xMin - point.x, point.x - rect.xMax) - pad);
                if (rect.yMin <= 0f) point.y = Mathf.Max(point.y, rect.yMax + pad - gap);
                else point.y = Mathf.Min(point.y, rect.yMin - pad + gap);
            }
            return point;
        }
    }
}
