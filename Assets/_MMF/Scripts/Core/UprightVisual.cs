using System.Collections.Generic;
using UnityEngine;

namespace MMF.Core
{
    /// <summary>Faces the camera around the ground contact after camera follow.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class UprightVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _body = null;
        private Transform _camera;
        private Transform _center;
        private Transform _sprite;
        private float _bottom;

        private const int StandingOrder = 2;

        private static readonly List<UprightVisual> _active = new List<UprightVisual>();

        /// <summary>Currently enabled upright visuals.</summary>
        public static IReadOnlyList<UprightVisual> Active { get; } = _active.AsReadOnly();

        /// <summary>The upright sprite, excluding its ground shadow.</summary>
        public SpriteRenderer Body => _body;

        private void OnEnable() => _active.Add(this);
        private void OnDisable() => _active.Remove(this);

        /// <summary>Builds a foot-sorted upright sprite and a flat shadow under the same root.</summary>
        public static SpriteRenderer Create(Transform root, string name, Sprite sprite, Color color, Sprite circle)
        {
            Transform feet = new GameObject("Upright").transform;
            feet.gameObject.SetActive(false);
            feet.SetParent(root, false);
            feet.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = StandingOrder;
            Transform center = new GameObject("Visual Center").transform;
            center.SetParent(feet, false);
            center.localPosition = Vector3.up * -sprite.bounds.min.y;
            SpriteRenderer body = new GameObject(name).AddComponent<SpriteRenderer>();
            body.transform.SetParent(center, false);
            body.sprite = sprite;
            body.color = color;
            body.sortingOrder = StandingOrder;
            // Runtime AddComponent invokes Awake immediately on active objects.
            feet.gameObject.AddComponent<UprightVisual>()._body = body;
            feet.gameObject.SetActive(true);

            SpriteRenderer shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            shadow.transform.SetParent(root, false);
            shadow.sprite = circle;
            shadow.color = new Color(0.05f, 0.04f, 0.09f, 0.28f);
            shadow.sortingOrder = StandingOrder - 1;
            shadow.transform.localScale = new Vector3(sprite.bounds.size.x, 0.42f, 1f);
            return body;
        }

        private void Awake()
        {
            _camera = Camera.main.transform;
            _sprite = _body.transform;
            _center = _sprite.parent;
            _bottom = _body.sprite.bounds.min.y;
        }

        private void LateUpdate()
        {
            transform.rotation = _camera.rotation;
            _center.localPosition = Vector3.up * (-_bottom * _sprite.localScale.y);
        }
    }
}
