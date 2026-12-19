using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Pose-only warnings for light attacks, plus the locked ground footprint for a slam.</summary>
    public sealed class EnemyTelegraph : MonoBehaviour
    {
        private const int Segments = 64;
        private Transform _sprite;
        private Vector3 _scale, _offset;
        private LineRenderer _ring;
        private Material _material;

        private void Awake()
        {
            _sprite = GetComponentInChildren<SpriteRenderer>().transform;
            _scale = _sprite.localScale;
            _offset = _sprite.localPosition;
            if (GetComponent<Monster>().Enemy.Policy != Data.EnemyDefinition.Strategy.Tank) return;
            _ring = gameObject.AddComponent<LineRenderer>();
            _ring.enabled = false;
            _ring.loop = true;
            _ring.useWorldSpace = true;
            _ring.positionCount = Segments;
            _ring.widthMultiplier = .06f;
            _ring.sortingOrder = 1;
            _material = new Material(Shader.Find("Sprites/Default"));
            _ring.sharedMaterial = _material;
        }

        internal void Show(EnemySkillAttack attack)
        {
            if (!attack.Warning) { Clear(); return; }
            float t = attack.Progress;
            float stretch = _ring == null ? -.28f * t : .32f * t;
            _sprite.localScale = Vector3.Scale(_scale, new Vector3(1 - stretch, 1 + stretch, 1));
            _sprite.localPosition = _offset - _sprite.parent.InverseTransformVector(attack.Direction * (.12f * t));
            if (_ring == null || attack.Radius <= 0) return;
            _ring.enabled = true;
            _ring.startColor = _ring.endColor = Color.Lerp(Color.yellow, Color.red, t);
            for (int i = 0; i < Segments; i++)
            {
                float a = i * (2 * Mathf.PI / Segments);
                _ring.SetPosition(i, attack.Center + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * attack.Radius
                    + Vector3.back * .03f);
            }
        }

        internal void Clear()
        {
            if (_ring != null) _ring.enabled = false;
            if (_sprite == null) return;
            _sprite.localScale = _scale;
            _sprite.localPosition = _offset;
        }

        private void OnDisable() => Clear();
        private void OnDestroy() { if (_material != null) Destroy(_material); }
    }
}
