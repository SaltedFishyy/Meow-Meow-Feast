using System.Collections.Generic;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>Keeps one mushroom at a fixed spot between pickups.</summary>
    [DefaultExecutionOrder(-150)]
    public sealed class MushroomSpot : MonoBehaviour
    {
        [SerializeField] private TruckArea _truck = null;
        private bool _covered;
        private static readonly HashSet<WorldItem> Growing = new();
        internal static bool IsRooted(WorldItem item) => Growing.Contains(item);
        [SerializeField] private ItemDefinition _mushroom = null;
        [SerializeField] private Sprite _sprite = null;
        [SerializeField] private Sprite _circle = null;
        [SerializeField] private ForageTuning _tuning = null;
        private WorldItem _current;
        private float? _pickedAt;

        private void Start()
        {
            _covered = _truck.ExteriorRect.Contains(transform.position);
            Grow();
        }

        private void Update()
        {
            bool covered = _truck.ExteriorRect.Contains(transform.position);
            if (_covered == covered) return;
            _covered = covered;
            if (_current != null) _current.gameObject.SetActive(!covered);
        }

        private void LateUpdate()
        {
            // PlayerBackpack deactivates the item on successful pickup during Update.
            if (_current != null && (_covered || _current.gameObject.activeSelf)) return;
            if (!_pickedAt.HasValue) Growing.Remove(_current);
            _current = null;
            _pickedAt ??= Time.time;
            if (TryRegrow(ref _pickedAt, Time.time, _tuning.MushroomRegrow)) Grow();
        }

        /// <summary>Consumes a pending pickup once the current delay has elapsed.</summary>
        public static bool TryRegrow(ref float? pickedAt, float now, float delay)
        {
            if (!pickedAt.HasValue || now - pickedAt.Value < delay) return false;
            pickedAt = null;
            return true;
        }

        private void OnDestroy() => Growing.Remove(_current);

        private void Grow()
        {
            var item = new GameObject(_mushroom.name);
            item.transform.SetParent(transform, false);
            _current = item.AddComponent<WorldItem>();
            Growing.Add(_current);
            _current.Initialize(_mushroom, _sprite, _circle, 0f, float.PositiveInfinity, 0.4f);
            if (_covered) item.SetActive(false);
        }
    }
}
