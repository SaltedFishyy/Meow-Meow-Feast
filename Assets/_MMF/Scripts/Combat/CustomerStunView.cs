using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Flattens the body sprite and lowers the condition bar to match.</summary>
    public sealed class CustomerStunView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual = null;
        [SerializeField] private Color _downedColor = new Color(0.55f, 0.55f, 0.55f);
        [SerializeField] private Vector2 _downedScale = new Vector2(1.2f, 0.5f);
        [SerializeField] private Transform _bar = null;
        [SerializeField] private float _downedBarDrop = 0.52f;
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
            if (_bar != null) _bar.localPosition += Vector3.down * _downedBarDrop;
        }
    }
}
