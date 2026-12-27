using System.Collections.Generic;
using MMF.Cooking;
using MMF.Truck;
using UnityEngine;
namespace MMF.Player
{
    /// <summary>Player-owned station interaction and carrying.</summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private TruckArea _truck = null;
        [SerializeField] private SpriteRenderer _placementShadow = null;
        [SerializeField] private SpriteRenderer _placementFailure = null;
        [SerializeField] private Vector3 _carryOffset = new Vector3(0f, 1.65f, 0f);
        private PlayerMovement _movement;
        private PlayerCarry _carry;
        private CookStation _carriedStation;
        private Vector3 _stationPositionBeforeLift;
        private readonly List<Collider2D> _placementOverlaps = new List<Collider2D>(16);
        private const float PlacementInset = 0.05f;
        public bool CanDrop => _carriedStation == null && (_carry == null || !_carry.Carrying);
        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _carry = GetComponent<PlayerCarry>();
        }
        /// <summary>Carries the nearest station or places it on a valid interior cell.</summary>
        public bool Lift()
        {
            if (_carry != null && _carry.Carrying) return false;
            if (_carriedStation == null)
            {
                _carriedStation = CookStation.NearestInRange(transform.position);
                if (_carriedStation == null) return false;
                _stationPositionBeforeLift = _truck.transform.InverseTransformPoint(_carriedStation.transform.position);
                _carriedStation.SetCarried(true);
                _carriedStation.transform.SetParent(transform, false); _carriedStation.transform.localPosition = _carryOffset;
                return true;
            }
            // EditMode callers may invoke Lift before Awake has run.
            if (_movement == null) _movement = GetComponent<PlayerMovement>();
            if (!TryGetPlacement(out Vector2 target)) return true;
            _carriedStation.transform.SetParent(_truck.transform, true); _carriedStation.transform.position = target;
            _carriedStation.SetCarried(false); _carriedStation = null;
            HidePlacement();
            return true;
        }
        /// <summary>Sets down the station on this cell or returns it to its last position.</summary>
        public void DropCarriedStation()
        {
            if (_carriedStation == null) return;
            bool valid = TryGetPlacement(transform.position, out Vector2 target);
            _carriedStation.transform.SetParent(_truck.transform, true);
            _carriedStation.transform.position = valid ? (Vector3)target : _truck.transform.TransformPoint(_stationPositionBeforeLift);
            _carriedStation.SetCarried(false);
            _carriedStation = null;
            HidePlacement();
        }
        private bool TryGetPlacement(out Vector2 target) =>
            TryGetPlacement((Vector2)transform.position + _movement.LastMoveDirection, out target);

        private bool TryGetPlacement(Vector2 position, out Vector2 target)
        {
            target = _truck.SnapCell(position, _carriedStation.Size);
            if (!_truck.ContainsFootprint(target, _carriedStation.Size) ||
                _truck.BlocksDoor(target, _carriedStation.Size)) return false;
            Physics2D.SyncTransforms();
            Physics2D.OverlapBox(target, _carriedStation.Size - Vector2.one * (2f * PlacementInset), 0f,
                ContactFilter2D.noFilter, _placementOverlaps);
            for (int i = 0; i < _placementOverlaps.Count; i++)
                if (!_placementOverlaps[i].isTrigger && _placementOverlaps[i].enabled) return false;
            return true;
        }
        private void LateUpdate()
        {
            if (_carriedStation == null) { HidePlacement(); return; }
            bool valid = TryGetPlacement(out Vector2 target);
            _placementShadow.transform.position = target;
            _placementShadow.enabled = true;
            _placementFailure.transform.position = target;
            _placementFailure.enabled = !valid;
        }
        private void HidePlacement()
        {
            if (_placementShadow != null) _placementShadow.enabled = false;
            if (_placementFailure != null) _placementFailure.enabled = false;
        }
        private void OnDisable() { HidePlacement(); }
    }
}
