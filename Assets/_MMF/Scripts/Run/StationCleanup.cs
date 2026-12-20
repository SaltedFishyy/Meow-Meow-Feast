using MMF.Player;
using UnityEngine;

namespace MMF.Run
{
    /// <summary>Removes ground and airborne items when leaving a station.</summary>
    public sealed class StationCleanup : MonoBehaviour
    {
        [SerializeField] private RunController _run = null;

        private void OnEnable()
        {
            _run.StationStarted += ClearItems;
        }

        private void OnDisable()
        {
            _run.StationStarted -= ClearItems;
        }

        private void ClearItems()
        {
            if (_run.Map.CurrentColumn == 0) return;

            // Disabling a WorldItem removes it from ActiveItems immediately.
            var items = WorldItem.ActiveItems;
            for (int i = items.Count - 1; i >= 0; i--)
                RemoveItem(items[i].gameObject);

            foreach (var item in FindObjectsByType<ThrownItem>(FindObjectsInactive.Exclude))
                RemoveItem(item.gameObject);
        }

        private static void RemoveItem(GameObject item)
        {
            item.SetActive(false);
            Destroy(item);
        }
    }
}
