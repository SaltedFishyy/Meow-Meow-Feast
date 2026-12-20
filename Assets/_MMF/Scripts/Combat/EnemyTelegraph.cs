using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Windup pose and flashes, plus the locked ground footprint for a slam.</summary>
    public sealed class EnemyTelegraph : MonoBehaviour
    {
        private const int Segments = 64;
        private static readonly Color WarningOrange = new Color(1f, .58f, .08f);
        private Monster _monster;
        private SpriteRenderer _body;
        private Transform _sprite;
        private Vector3 _scale, _offset;
        private LineRenderer _ring;
        private Material _material;
        internal Material WarningMaterial => _material;
        private Quaternion _rotation;

        private void Awake()
        {
            _monster = GetComponent<Monster>();
            _body = GetComponentInChildren<SpriteRenderer>();
            _sprite = _body.transform;
            _scale = _sprite.localScale;
            _rotation = _sprite.localRotation;
            _offset = _sprite.localPosition;
            if (_monster.Enemy.Policy != Data.EnemyDefinition.Strategy.Tank) return;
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

        /// <summary>Samples the same normalized windup in the scene and the workshop preview.</summary>
        public static Color WarningTint(Data.EnemyDefinition data, float progress)
        {
            bool lit = progress >= 0f && progress < 1f && Mathf.Repeat(progress * data.WarningFlashes, 1f) < .5f;
            return lit ? WarningOrange : data.Color;
        }

        /// <summary>Pose offsets for the locked windup, shared with the isolated preview.</summary>
        public static (float stretch, float turn, float shift) Pose(Data.EnemyDefinition.Strategy policy,
            bool secondary, float progress)
        {
            return policy switch
            {
                Data.EnemyDefinition.Strategy.Basic when !secondary => (-.1f * progress, 28f * progress, 0),
                Data.EnemyDefinition.Strategy.Swarm when secondary => (-.14f * progress, -18f * progress, .12f * progress),
                Data.EnemyDefinition.Strategy.Tank when !secondary => (.32f * progress, 0, -.12f * progress),
                Data.EnemyDefinition.Strategy.Tank => (-.36f * progress, 0, 0),
                _ => (-.28f * progress, 0, -.12f * progress)
            };
        }

        internal void Show(EnemySkillAttack attack)
        {
            if (!attack.Warning) { Clear(); return; }
            float t = attack.Progress;
            if (!_monster.IsHitFlashing) _body.color = WarningTint(attack.Definition, t);
            var (stretch, turn, shift) = Pose(attack.Definition.Policy, attack.Secondary, t);
            _sprite.localRotation = _rotation * Quaternion.Euler(0, 0, turn * Mathf.Sign(attack.Direction.x));
            _sprite.localScale = Vector3.Scale(_scale, new Vector3(1 - stretch, 1 + stretch, 1));
            _sprite.localPosition = _offset + _sprite.parent.InverseTransformVector(attack.Direction * shift);
            if (_ring == null) return;
            if (attack.WaveCast)
            {
                var wave = attack.Wave;
                _ring.enabled = wave.Reach > 0;
                _ring.positionCount = 4;
                _ring.startColor = _ring.endColor = Color.Lerp(Color.yellow, Color.red, t);
                for (int i = 0; i < 4; i++)
                    _ring.SetPosition(i, AbilityStudio.Runtime.RectangleGeometry.Corner(wave.Origin, wave.Direction,
                        wave.Reach, wave.Width, i) + Vector3.back * .03f);
                return;
            }
            if (attack.Radius <= 0) return;
            _ring.positionCount = Segments;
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
            if (!_monster.IsHitFlashing) _body.color = _monster.BaseColor;
            _sprite.localRotation = _rotation;
            _sprite.localScale = _scale;
            _sprite.localPosition = _offset;
        }

        private void OnDisable() => Clear();
        private void OnDestroy() { if (_material != null) Destroy(_material); }
    }
}
