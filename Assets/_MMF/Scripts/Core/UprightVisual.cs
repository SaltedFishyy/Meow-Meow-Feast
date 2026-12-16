using UnityEngine;

namespace MMF.Core
{
    /// <summary>Faces the camera around the character's ground contact after camera follow.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class UprightVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _body = null;
        private Transform _camera;
        private Transform _center;
        private Transform _sprite;
        private float _bottom;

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
