using System;
using System.Collections.Generic;
using MMF.Core;
using MMF.Data;
using UnityEngine;
namespace MMF.Player
{
    /// <summary>Connects inventory rules to ground items and the held marker.</summary>
    public sealed class PlayerBackpack : MonoBehaviour
    {
        [SerializeField] private BackpackTuning _tuning = null;
        [SerializeField] private BoxCollider2D[] _walls = Array.Empty<BoxCollider2D>();
        private SpriteRenderer _body;
        private Transform _camera;
        [SerializeField] private List<ItemDefinition> _startingItems = new List<ItemDefinition>();
        [SerializeField, Min(0.01f)] private float _worldItemSize = 0.4f;
        [SerializeField] private Sprite _itemSprite = null;
        [SerializeField] private Sprite _shadowSprite = null;
        [SerializeField] private SpriteRenderer _heldIcon = null;
        [SerializeField] private bool _showHeldIcon = true;
        [SerializeField] private Vector3 _iconOffset = new Vector3(0f, 0.85f, 0f);
        [SerializeField, Min(0.01f)] private float _iconSize = 0.25f;
        [SerializeField] private Sprite _failureSprite = null;
        private float _failureUntil;
        private ItemDefinition _initialWorkshopItem;
        private readonly Dictionary<string, ItemDefinition> _definitions = new Dictionary<string, ItemDefinition>();
        public BackpackModel Model { get; private set; }
        public event Action ContentsChanged;
        public event Action SelectionChanged;
        private void Awake()
        {
            _body = GetComponentInChildren<UprightVisual>().Body;
            _camera = Camera.main.transform;
            Model = new BackpackModel(_tuning.SlotCount, _tuning.StackLimit);
            Model.ContentsChanged += OnContentsChanged; Model.SelectionChanged += OnSelectionChanged;
            var loadout = Resources.Load<WorkshopLoadout>(WorkshopLoadout.ResourceName);
            if (loadout != null && loadout.PlayerOne != null)
            {
                _initialWorkshopItem = ItemDefinition.CreateWorkshopWeapon(loadout.PlayerOne);
                TryAdd(_initialWorkshopItem);
            }
            foreach (ItemDefinition item in _startingItems) TryAdd(item);
            RefreshIcon();
        }
        private void OnDestroy()
        {
            if (_initialWorkshopItem != null) Destroy(_initialWorkshopItem);
        }
        public ItemDefinition ItemAt(int slot)
        {
            string id = Model.ItemAt(slot);
            return id != null && _definitions.TryGetValue(id, out ItemDefinition item) ? item : null;
        }
        public void SelectSlot(int slot) => Model.Select(slot);
        public void ScrollSlot(float direction) => Model.Scroll(direction);
        private void Update()
        {
            if (_failureUntil > 0f && Time.time >= _failureUntil) { _failureUntil = 0f; RefreshIcon(); }
            var items = WorldItem.ActiveItems;
            if (items.Count == 0) return;
            Vector2 feet = transform.position;
            Vector2 playerSize = Vector3.Scale(_body.sprite.bounds.size, _body.transform.lossyScale);
            playerSize.x = Mathf.Abs(playerSize.x);
            float groundScale = _camera.up.y;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                WorldItem world = items[i];
                if (!world.CanPickUp || world.Item == null) continue;
                Vector2 offset = (Vector2)world.transform.position - feet;
                if (!PickupTouch.Overlaps(offset, playerSize, world.ImageSize, groundScale, _tuning.PickupMargin)
                    || WallBetween(feet, offset)) continue;
                if (!TryAdd(world.Item)) continue;
                world.gameObject.SetActive(false); Destroy(world.gameObject);
            }
        }
        private bool WallBetween(Vector2 feet, Vector2 offset)
        {
            // The truck and map walls are axis-aligned. Test the finite segment in XY.
            Vector2 half = offset * 0.5f;
            Vector2 middle = feet + half;
            float x = Mathf.Abs(half.x);
            float y = Mathf.Abs(half.y);
            foreach (BoxCollider2D wall in _walls)
            {
                if (wall == null || !wall.isActiveAndEnabled) continue;
                Bounds bounds = wall.bounds;
                Vector2 delta = middle - (Vector2)bounds.center;
                Vector2 extent = bounds.extents;
                if (Mathf.Abs(delta.x) > extent.x + x || Mathf.Abs(delta.y) > extent.y + y) continue;
                // Also check the segment normal to reject near misses at door corners.
                if (Mathf.Abs(delta.x * half.y - delta.y * half.x) <= extent.x * y + extent.y * x)
                    return true;
            }
            return false;
        }
        /// <summary>Drops one item at the player position with a pickup cooldown.</summary>
        public void Drop(int slot)
        {
            ItemDefinition item = ItemAt(slot);
            if (item == null || !Model.TryTakeOne(slot, out _)) return;
            DropItem(item);
        }
        private int StackLimitFor(ItemDefinition item) =>
            item.Dish != null || item.WorkshopWeapon != null ? 1 : Model.StackLimit;
        /// <summary>Checks capacity using the same item limit as pickup.</summary>
        public bool CanAdd(ItemDefinition item) => item != null && Model.CanAdd(item.Id, StackLimitFor(item));
        /// <summary>Registers definitions before inventory change notifications.</summary>
        public bool TryAdd(ItemDefinition item)
        {
            if (item == null) return false;
            _definitions[item.Id] = item; return Model.TryAdd(item.Id, StackLimitFor(item));
        }
        /// <summary>Temporarily replaces the held marker with a red failure mark.</summary>
        public void ShowFailure() { _failureUntil = Time.time + _tuning.FailureSeconds; RefreshIcon(); }
        /// <summary>Creates a ground item with the same pickup delay as Q.</summary>
        public void DropItem(ItemDefinition item)
        {
            DropItem(item, transform.position);
        }
        /// <summary>Creates a drop at a position, optionally sliding before its pickup timers start.</summary>
        public void DropItem(ItemDefinition item, Vector3 position, ThrowTuning throwTuning = null,
            Vector2 velocity = default, BoxCollider2D[] walls = null, float airTime = 0f)
        {
            GameObject drop = new GameObject("Dropped " + item.name);
            drop.transform.position = position;
            if (throwTuning != null)
            {
                drop.AddComponent<ThrownItem>().Initialize(item, _itemSprite, _shadowSprite, _worldItemSize,
                    this, throwTuning, velocity, walls, airTime);
                return;
            }
            float lifetime = item.NeverExpiresOnGround ? float.PositiveInfinity : _tuning.WorldLifetime;
            drop.AddComponent<WorldItem>().Initialize(item, _itemSprite, _shadowSprite, _tuning.DropPickupDelay, lifetime, _worldItemSize);
        }
        private void OnContentsChanged() { RefreshIcon(); ContentsChanged?.Invoke(); }
        private void OnSelectionChanged() { RefreshIcon(); SelectionChanged?.Invoke(); }
        private void RefreshIcon()
        {
            if (_heldIcon == null) return;
            ItemDefinition item = ItemAt(Model.SelectedSlot);
            _heldIcon.enabled = _showHeldIcon && item != null;
            _heldIcon.transform.localPosition = _iconOffset;
            _heldIcon.transform.localScale = Vector3.one * _iconSize;
            if (item != null) _heldIcon.color = item.Color;
            bool failure = Time.time < _failureUntil;
            _heldIcon.sprite = failure ? _failureSprite : _itemSprite;
            if (failure) { _heldIcon.enabled = true; _heldIcon.color = Color.red; }
        }
    }
}

