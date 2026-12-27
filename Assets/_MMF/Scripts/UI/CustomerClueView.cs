using MMF.Combat;
using MMF.Data;
using MMF.Run;
using UnityEngine;

namespace MMF.UI
{
    /// <summary>Shows a personal favorite reaction and the species preference shared this run.</summary>
    public sealed class CustomerClueView : MonoBehaviour
    {
        [SerializeField] private Customer _customer = null;
        [SerializeField] private CustomerTuning _tuning = null;
        [SerializeField] private SpeciesKnowledge _knowledge = null;
        [SerializeField] private SpriteRenderer _heart = null;
        [SerializeField] private SpriteRenderer _icon = null;

        private Vector3 _origin;
        private float _shownAt;

        private void Awake() => _origin = _heart.transform.localPosition;

        private void OnEnable()
        {
            _customer.FavoriteEaten += OnFavorite;
            _knowledge.Discovered += OnDiscovered;
            _heart.enabled = false;
            RefreshIcon();
        }

        // The spawner assigns the species after activation.
        private void Start() => RefreshIcon();

        private void OnDisable()
        {
            _customer.FavoriteEaten -= OnFavorite;
            _knowledge.Discovered -= OnDiscovered;
        }

        private void OnDiscovered(SpeciesDefinition species)
        {
            if (species == _customer.Species) RefreshIcon();
        }

        private void RefreshIcon()
        {
            _icon.enabled = _knowledge.IsKnown(_customer.Species);
            if (_icon.enabled) _icon.sprite = _customer.Species.KnownIcon;
        }

        private void OnFavorite()
        {
            _knowledge.RecordFavorite(_customer.Species);
            _shownAt = Time.time;
            _heart.transform.localPosition = _origin;
            _heart.color = Color.white;
            _heart.enabled = _tuning.HeartSeconds > 0f;
        }

        private void LateUpdate()
        {
            if (!_heart.enabled) return;
            float elapsed = Time.time - _shownAt;
            float duration = _tuning.HeartSeconds;
            if (elapsed >= duration)
            {
                _heart.enabled = false;
                return;
            }

            float progress = elapsed / duration;
            _heart.transform.localPosition = _origin + Vector3.up * (0.24f * progress);
            _heart.color = new Color(1f, 1f, 1f, Mathf.InverseLerp(1f, 0.7f, progress));
        }
    }
}
