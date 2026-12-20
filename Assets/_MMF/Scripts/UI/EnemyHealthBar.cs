using MMF.Combat;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Follows the top of the camera-facing enemy after its windup pose is applied.</summary>
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public sealed class EnemyHealthBar : MonoBehaviour
    {
        private const float Width = 1.05f;
        private const float Height = .11f;
        private const float Gap = .14f;
        private Monster _monster;
        private Transform _body, _track, _fill;
        private float _top;
        private int _spawnHealth, _lastHealth;

        private void Awake()
        {
            _monster = GetComponent<Monster>();
            _body = _monster.Body.transform;
            _top = _monster.Body.sprite.bounds.max.y;
            _track = CreateStrip("Enemy HP", transform, new Color(.13f, .04f, .05f), 10);
            _track.localScale = new Vector3(Width, Height, 1);
            _fill = CreateStrip("Fill", _track, new Color(1f, .17f, .18f), 11);
        }

        private Transform CreateStrip(string label, Transform parent, Color color, int order)
        {
            var strip = new GameObject(label).AddComponent<SpriteRenderer>();
            strip.transform.SetParent(parent, false);
            strip.sprite = _monster.Body.sprite;
            strip.color = color;
            strip.sortingOrder = order;
            return strip.transform;
        }

        private void OnEnable()
        {
            _spawnHealth = Mathf.Max(1, _monster.MaxHealth);
            Refresh();
        }

        private void LateUpdate()
        {
            Vector3 head = _body.TransformPoint(Vector3.up * _top);
            _track.SetPositionAndRotation(head + _body.up * (Gap * transform.lossyScale.y), _body.rotation);
            if (_lastHealth != _monster.Health) Refresh();
        }

        private void Refresh()
        {
            _lastHealth = _monster.Health;
            float fraction = Mathf.Clamp01((float)_lastHealth / _spawnHealth);
            _fill.localScale = new Vector3(fraction, .72f, 1);
            _fill.localPosition = Vector3.left * ((1f - fraction) * .5f);
        }
    }
}
