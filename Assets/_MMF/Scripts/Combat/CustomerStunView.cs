using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Flattens only the body sprite, leaving the condition bar unchanged.</summary>
    public sealed class CustomerStunView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual = null;
        [SerializeField] private Color _downedColor = new Color(0.55f, 0.55f, 0.55f);
        [SerializeField] private Vector2 _downedScale = new Vector2(1.2f, 0.5f);
        private CustomerStun _stun;

        private void Awake()
        {
            _stun = GetComponent<CustomerStun>();
            _stun.StunnedChanged += ShowDowned;
        }

        private void OnDestroy() => _stun.StunnedChanged -= ShowDowned;

        private void ShowDowned()
        {
            // Darken the species color so a downed guest is still recognizable.
            SpeciesDefinition species = GetComponent<Customer>().Species;
            _visual.color = species != null ? _downedColor * species.Color : _downedColor;
            _visual.transform.localScale = Vector3.Scale(_visual.transform.localScale,
                new Vector3(_downedScale.x, _downedScale.y, 1f));
        }
    }
}
