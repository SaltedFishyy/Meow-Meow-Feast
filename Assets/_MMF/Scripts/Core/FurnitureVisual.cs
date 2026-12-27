using UnityEngine;

namespace MMF.Core
{
    /// <summary>Faces the card toward the camera while its sorting point stays on the ground.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class FurnitureVisual : MonoBehaviour
    {
        [SerializeField] private Transform _surface = null;
        [SerializeField] private SpriteRenderer _shadow = null;
        private Transform _card;
        private Transform _camera;

        /// <summary>Attachment point at the center of the top face.</summary>
        public Transform Surface => _surface;

        /// <summary>Shows the ground shadow only while the furniture is grounded.</summary>
        public void SetShadowVisible(bool visible) => _shadow.enabled = visible;

        private void Awake()
        {
            _card = _surface.parent;
            _camera = Camera.main.transform;
        }

        private void LateUpdate() => _card.rotation = _camera.rotation;
    }
}
