using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEngine;
namespace MMF.Cooking
{
    /// <summary>Portable cooking station and its visible contents.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CookStation : MonoBehaviour
    {
        private static readonly List<CookStation> Stations = new List<CookStation>();
        [SerializeField] private ItemDefinition _burntItem = null;
        [SerializeField] private SpriteRenderer _food = null;
        [SerializeField] private CookingTuning _tuning = null;
        [SerializeField] private TruckArea _truck = null;
        public enum StartCorner { TopLeft, BottomLeft }
        [SerializeField] private StartCorner _startCorner = StartCorner.TopLeft;
        private FurnitureVisual _visual;
        private BoxCollider2D _collider;
        private ItemDefinition _displayedItem;
        private BoxCollider2D Collider
        {
            get
            {
                if (_collider == null) _collider = GetComponent<BoxCollider2D>();
                return _collider;
            }
        }
        public ItemDefinition BurntItem => _burntItem;
        public Vector2 Size => Vector2.Scale(Collider.size, transform.lossyScale);
        private void Awake()
        {
            _collider = GetComponent<BoxCollider2D>();
            _visual = GetComponent<FurnitureVisual>();
        }
        private void OnEnable() => Stations.Add(this);
        private void OnDisable() => Stations.Remove(this);

        /// <summary>Returns the nearest reachable station by distance to its box.</summary>
        public static CookStation NearestInRange(Vector2 player)
        {
            CookStation nearest = null;
            float best = float.PositiveInfinity;
            foreach (var station in Stations)
            {
                if (!station.InRange(player, out float distanceSquared) || distanceSquared >= best) continue;
                nearest = station;
                best = distanceSquared;
            }
            return nearest;
        }

        /// <summary>Recognizes burnt items even outside interaction range.</summary>
        public static bool IsBurnt(ItemDefinition item)
        {
            if (item == null) return false;
            foreach (var station in Stations)
                if (station.BurntItem == item) return true;
            return false;
        }

        private void Start()
        {
            transform.position = _startCorner == StartCorner.BottomLeft
                ? _truck.BottomLeftCell(Vector2.one) : _truck.TopLeftCell(Vector2.one);
        }
        /// <summary>Checks the configured player-to-station distance.</summary>
        public bool InRange(Vector2 player) => InRange(player, out _);
        private bool InRange(Vector2 player, out float distanceSquared)
        {
            // Calculate from box geometry: disabled colliders have no usable bounds.
            Vector2 local = (Vector2)transform.InverseTransformPoint(player) - Collider.offset;
            Vector2 half = Collider.size * 0.5f;
            Vector2 closest = new Vector2(Mathf.Clamp(local.x, -half.x, half.x), Mathf.Clamp(local.y, -half.y, half.y));
            Vector2 world = transform.TransformPoint(closest + Collider.offset);
            distanceSquared = (player - world).sqrMagnitude;
            return distanceSquared <= _tuning.InteractionDistance * _tuning.InteractionDistance;
        }
        /// <summary>Updates the station's visible food marker.</summary>
        public void SetContents(ItemDefinition item)
        {
            if (_displayedItem == item) return;
            _displayedItem = item;
            _food.enabled = item != null;
            if (item != null) _food.color = item.Color;
        }
        /// <summary>Removes collision while carried.</summary>
        public void SetCarried(bool carried)
        {
            Collider.enabled = !carried;
            if (_visual != null) _visual.SetShadowVisible(!carried);
        }
    }
}
