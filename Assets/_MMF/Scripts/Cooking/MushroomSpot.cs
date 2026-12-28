using System.Collections.Generic;
using MMF.Data;
using MMF.Player;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>Tracks only the rooted item created at this spot.</summary>
    public sealed class MushroomSpot : MonoBehaviour
    {
        private static readonly HashSet<WorldItem> Growing = new();
        internal static bool IsRooted(WorldItem item) => Growing.Contains(item);
        [SerializeField] private ItemDefinition _mushroom = null;
        [SerializeField] private Sprite _sprite = null;
        [SerializeField] private Sprite _circle = null;
        private WorldItem _current;

        internal bool WasPicked()
        {
            // PlayerBackpack deactivates the item on successful pickup during Update.
            if (_current != null && _current.gameObject.activeSelf) return false;
            Growing.Remove(_current);
            _current = null;
            return true;
        }

        private void OnDestroy() => Growing.Remove(_current);

        internal void Grow()
        {
            var item = new GameObject(_mushroom.name);
            item.transform.SetParent(transform, false);
            _current = item.AddComponent<WorldItem>();
            Growing.Add(_current);
            _current.Initialize(_mushroom, _sprite, _circle, 0f, float.PositiveInfinity, 0.4f);
        }
    }
}
