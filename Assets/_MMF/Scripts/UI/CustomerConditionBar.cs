using MMF.Combat;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Shows customer progress with a fixed left edge above the body.</summary>
    public sealed class CustomerConditionBar : MonoBehaviour
    {
        [SerializeField] private Customer _customer = null;
        [SerializeField] private SpriteRenderer _fill = null;
        [SerializeField] private Color _turnedColor = new Color(0.65f, 0.2f, 0.9f);
        [SerializeField] private Color _curedColor = new Color(0.2f, 1f, 0.35f);
        [SerializeField] private Color _pausedColor = new Color(0.8f, 0.94f, 1f);
        [SerializeField] private Vector2 _size = new Vector2(1f, 0.12f);

        private void LateUpdate()
        {
            float fraction = _customer.Progress / 100f;
            float width = _size.x * fraction;
            _fill.transform.localScale = new Vector3(width, _size.y, 1f);
            _fill.transform.localPosition = new Vector3((width - _size.x) * 0.5f, 0f, 0f);
            _fill.color = _customer.IsPaused ? _pausedColor : Color.Lerp(_turnedColor, _curedColor, fraction);
        }
    }
}
