using MMF.Core;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Fades the overlay row after upright sprites have faced the camera.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class BackpackBarFade : MonoBehaviour
    {
        [SerializeField] private RectTransform _row = null;
        [SerializeField] private CanvasGroup _group = null;
        [SerializeField] private Camera _camera = null;
        [SerializeField, Range(0f, 1f)] private float _overlapAlpha = 0.35f;
        [SerializeField, Min(0f)] private float _fadeSeconds = 0.15f;

        private readonly Vector3[] _corners = new Vector3[4];

        private void LateUpdate()
        {
            _row.GetWorldCorners(_corners);
            // Screen Space Overlay corners are already in screen pixels.
            Rect row = Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y);
            float target = HasOverlap(row) ? _overlapAlpha : 1f;
            float step = _fadeSeconds > 0f ? (1f - _overlapAlpha) * Time.unscaledDeltaTime / _fadeSeconds : 1f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, step);
        }

        private bool HasOverlap(Rect row)
        {
            var active = UprightVisual.Active;
            int mask = _camera.cullingMask;
            for (int i = 0; i < active.Count; i++)
            {
                SpriteRenderer body = active[i].Body;
                if (!body || !body.enabled || !body.gameObject.activeInHierarchy || body.forceRenderingOff ||
                    !body.sprite || body.color.a <= 0f || (mask & (1 << body.gameObject.layer)) == 0)
                    continue;

                if (Overlaps(row, body.bounds))
                    return true;
            }
            return false;
        }

        private bool Overlaps(Rect row, Bounds bounds)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector3 first = _camera.WorldToScreenPoint(min);
            Vector3 low = first;
            Vector3 high = first;
            // The tilted camera mixes world axes, so project all eight corners.
            for (int i = 1; i < 8; i++)
            {
                Vector3 corner = new Vector3((i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                Vector3 point = _camera.WorldToScreenPoint(corner);
                low = Vector3.Min(low, point);
                high = Vector3.Max(high, point);
            }
            return high.z >= _camera.nearClipPlane && low.z <= _camera.farClipPlane &&
                row.Overlaps(Rect.MinMaxRect(low.x, low.y, high.x, high.y));
        }
    }
}
