using MMF.Data;
using MMF.Player;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>Keeps one mushroom at a fixed spot between pickups.</summary>
    public sealed class MushroomSpot : MonoBehaviour
    {
        [SerializeField] private ItemDefinition _mushroom = null;
        [SerializeField] private Sprite _sprite = null;
        [SerializeField] private Sprite _circle = null;
        [SerializeField] private ForageTuning _tuning = null;
        private WorldItem _current;
        private float? _pickedAt;

        private void Start() => Grow();

        private void LateUpdate()
        {
            // PlayerBackpack deactivates the item on successful pickup during Update.
            if (_current != null && _current.gameObject.activeSelf) return;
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

        private void Grow()
        {
            var item = new GameObject(_mushroom.name);
            item.transform.SetParent(transform, false);
            _current = item.AddComponent<WorldItem>();
            _current.Initialize(_mushroom, _sprite, _circle, 0f, float.PositiveInfinity, 0.4f);
        }
    }
}
