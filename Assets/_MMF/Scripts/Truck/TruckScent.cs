using MMF.Cooking;
using MMF.Data;
using UnityEngine;
using Pan = MMF.Cooking.PanCookingModel.CookingState;
using Soup = MMF.Cooking.SoupPotModel.CookingState;

namespace MMF.Truck
{
    /// <summary>Cooking affects detection immediately, independently of the ground sprite fade.</summary>
    public sealed class TruckScent : MonoBehaviour
    {
        [SerializeField] private ScentTuning _tuning = null;
        [SerializeField] private PanCooking _pan = null;
        [SerializeField] private SoupPot _pot = null;
        [SerializeField] private SpriteRenderer _circle = null;
        /// <summary>Interior alpha baked into the sprite to leave room for the brighter rim.</summary>
        public const float FillAlpha = 0.8f;
        private const float FadeSeconds = 0.3f;
        private float _fade;

        public float Speed => _tuning.Speed;
        private bool Active => Emits(_pan.State, _pot.State);

        private void Awake()
        {
            // Compensate in the shader so the sprite's vertex alpha stays within [0, 1].
            var properties = new MaterialPropertyBlock();
            _circle.GetPropertyBlock(properties);
            properties.SetColor("_Color", new Color(1f, 1f, 1f, 1f / FillAlpha));
            _circle.SetPropertyBlock(properties);
        }

        /// <summary>Only cooking and ready food give off scent.</summary>
        public static bool Emits(Pan pan, Soup soup) =>
            pan is Pan.CookingFirst or Pan.CookingSecond or Pan.ReadyFirst or Pan.ReadySecond ||
            soup is Soup.Cooking or Soup.Ready;

        /// <summary>Includes the outer edge of the circle.</summary>
        public static bool InRange(Vector2 offset, float radius) => offset.sqrMagnitude <= radius * radius;

        /// <summary>Tests a world point against the current truck center.</summary>
        public bool Reaches(Vector2 point) => isActiveAndEnabled && Active &&
            InRange(point - (Vector2)transform.position, _tuning.Radius);

        private void LateUpdate()
        {
            _fade = Mathf.MoveTowards(_fade, Active ? 1f : 0f, Time.deltaTime / FadeSeconds);
            _circle.enabled = _fade > 0f;
            if (!_circle.enabled) return;

            // The camera projects the XY ground plane into an ellipse.
            float diameter = 2f * _tuning.Radius / _circle.sprite.bounds.size.x;
            _circle.transform.localScale = new Vector3(diameter, diameter, 1f);
            Color color = _circle.color;
            color.a = _fade * _tuning.Opacity;
            _circle.color = color;
        }
    }
}
