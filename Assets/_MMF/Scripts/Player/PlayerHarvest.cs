using MMF.Cooking;
using UnityEngine;

namespace MMF.Player
{
    /// <summary>Tracks one E press. A held interaction never transfers to another plant.</summary>
    public sealed class PlayerHarvest : MonoBehaviour
    {
        [SerializeField] private HarvestField _field;
        private PlayerInputReader _input;
        private CropPlant _target;
        private double _startedAt;

        internal CropPlant Nearby => isActiveAndEnabled && _input.isActiveAndEnabled
            ? _target ?? _field.Nearest(transform.position) : null;
        internal float Progress => _target == null || _target.HoldSeconds <= 0f
            ? 0f : Mathf.Clamp01((float)(Time.timeAsDouble - _startedAt) / _target.HoldSeconds);

        private void Awake() => _input = GetComponent<PlayerInputReader>();

        internal bool TryBegin()
        {
            var plant = Nearby;
            if (plant == null) return false;
            _startedAt = Time.timeAsDouble;
            if (plant.YieldAt(_startedAt) == 0) return true;
            if (plant.HoldSeconds > 0f) _target = plant;
            else _field.Collect(plant, _startedAt, transform.position);
            return true;
        }

        internal void Cancel() => _target = null;

        private void OnDisable() => Cancel();

        private void Update()
        {
            if (_target == null) return;
            if (!_field.InReach(_target, transform.position) || _target.YieldAt(Time.timeAsDouble) == 0)
            {
                Cancel();
                return;
            }
            if (Time.timeAsDouble - _startedAt < _target.HoldSeconds) return;
            _field.Collect(_target, _startedAt, transform.position);
            Cancel();
        }
    }
}
