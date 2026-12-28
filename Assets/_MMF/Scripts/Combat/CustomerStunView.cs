using MMF.Data;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Displays the fallen and seated poses without moving the sorting pivot.</summary>
    public sealed class CustomerStunView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _visual = null;
        [SerializeField] private Color _downedColor = new Color(0.55f, 0.55f, 0.55f);
        [SerializeField] private Vector2 _downedScale = new Vector2(1.2f, 0.5f);
        [SerializeField] private Transform _bar = null;
        [SerializeField] private float _downedBarDrop = 0.52f;
        [SerializeField] private VisualTuning _visualTuning = null;
        private CustomerStun _stun;
        private Customer _customer;
        private Vector3 _standingScale;
        private Vector3 _standingPosition;
        private Vector3 _barPosition;
        private Color _standingColor;

        private void Awake()
        {
            _stun = GetComponent<CustomerStun>();
            _customer = GetComponent<Customer>();
            _stun.StunnedChanged += ShowDowned;
            _customer.SeatedChanged += ShowSeated;
        }

        private void OnDestroy()
        {
            _stun.StunnedChanged -= ShowDowned;
            _customer.SeatedChanged -= ShowSeated;
        }

        private void ShowDowned()
        {
            // Darken the species color so a downed guest is still recognizable.
            SpeciesDefinition species = _customer.Species;
            _standingColor = species != null ? species.Color : _visual.color;
            _standingScale = _visual.transform.localScale;
            _standingPosition = _visual.transform.localPosition;
            if (_bar != null) _barPosition = _bar.localPosition;
            _visual.color = species != null ? _downedColor * species.Color : _downedColor;
            _visual.transform.localScale = Vector3.Scale(_standingScale,
                new Vector3(_downedScale.x, _downedScale.y, 1f));
            if (_bar != null) _bar.localPosition += Vector3.down * _downedBarDrop;
        }

        private void ShowSeated()
        {
            _visual.transform.localScale = _standingScale;
            _visual.color = _standingColor;
            if (_bar != null) _bar.localPosition = _barPosition;
            ApplySeatedDrop();
        }

        private void LateUpdate()
        {
            if (_customer.Seated) ApplySeatedDrop();
        }

        private void ApplySeatedDrop()
        {
            _visual.transform.localPosition = _standingPosition + Vector3.down * _visualTuning.SeatedDrop;
        }
    }
}
