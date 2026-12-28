using System.Collections.Generic;
using MMF.Core;
using MMF.Truck;
using UnityEngine;

namespace MMF.Combat
{
    /// <summary>Reserves a stable waiting place while a customer follows cooking scent.</summary>
    public sealed class CustomerScent : MonoBehaviour
    {
        [SerializeField] private TruckScent _source = null;
        [SerializeField] private MapBounds _map = null;
        private const float MinVerticalSpacing = 1.6f;
        private static readonly List<CustomerScent> _followers = new();
        private Customer _customer;
        private CustomerStun _stun;
        private ForestTrees _forest;
        private Vector2 _spot;
        private Rect _truck;
        private float _size;
        private bool _reserved;

        internal float Speed => _source.Speed;

        private void Awake()
        {
            _customer = GetComponent<Customer>();
            _stun = GetComponent<CustomerStun>();
            _forest = FindAnyObjectByType<ForestTrees>();
        }

        private void OnEnable() => _followers.Add(this);

        private void OnDisable()
        {
            _reserved = false;
            _followers.Remove(this);
        }

        private bool Walking => !_stun.Provoked && !_stun.Stunned && !_customer.Carried && !_customer.Seated;

        internal bool TryTarget(Vector2 position, Rect truck, float size, out Vector2 spot)
        {
            spot = position;
            if (!isActiveAndEnabled || !Walking || !_source.Reaches(position))
            {
                _reserved = false;
                return false;
            }

            if (!_reserved || _truck != truck || _size != size)
            {
                _truck = truck;
                _size = size;
                _reserved = TryReserve(position, out _spot);
            }
            if (_reserved) spot = _spot;
            return true;
        }

        /// <summary>Projects the body center onto the nearest edge of the padded truck.</summary>
        public static Vector2 NearestPoint(Vector2 position, Rect truck, float size)
        {
            Rect bounds = Padded(truck, size);
            Vector2 nearest = Edge(position, bounds, 0);
            for (int i = 1; i < 4; i++)
            {
                Vector2 point = Edge(position, bounds, i);
                if ((point - position).sqrMagnitude < (nearest - position).sqrMagnitude) nearest = point;
            }
            return nearest;
        }

        private static Rect Padded(Rect truck, float size)
        {
            float pad = size * 0.5f + MonsterTargeting.WallClearance;
            return Rect.MinMaxRect(truck.xMin - pad, truck.yMin - pad, truck.xMax + pad, truck.yMax + pad);
        }

        private static Vector2 Edge(Vector2 p, Rect bounds, int side) => side < 2
            ? new Vector2(side == 0 ? bounds.xMin : bounds.xMax, Mathf.Clamp(p.y, bounds.yMin, bounds.yMax))
            : new Vector2(Mathf.Clamp(p.x, bounds.xMin, bounds.xMax), side == 2 ? bounds.yMin : bounds.yMax);

        private bool TryReserve(Vector2 position, out Vector2 spot)
        {
            spot = NearestPoint(position, _truck, _size);
            if (Free(spot)) return true;

            Rect bounds = Padded(_truck, _size);
            float best = float.PositiveInfinity;
            float spacing = _size + MonsterTargeting.WallClearance;
            for (int side = 0; side < 4; side++)
            {
                float step = side < 2 ? Mathf.Max(spacing, MinVerticalSpacing) : spacing;
                Vector2 origin = Edge(position, bounds, side);
                Vector2 axis = side < 2 ? Vector2.up : Vector2.right;
                float length = side < 2 ? bounds.height : bounds.width;
                int count = Mathf.CeilToInt(length / step);
                for (int i = -count; i <= count; i++)
                {
                    Vector2 point = Edge(origin + axis * (step * i), bounds, side);
                    float distance = (point - position).sqrMagnitude;
                    if (distance >= best || !Free(point)) continue;
                    best = distance;
                    spot = point;
                }
            }
            return best < float.PositiveInfinity;
        }

        private bool Free(Vector2 point)
        {
            float pad = _size * 0.5f + MonsterTargeting.WallClearance;
            Rect map = _map.WorldRect;
            if (!map.Contains(point - Vector2.one * pad) || !map.Contains(point + Vector2.one * pad)) return false;
            if (_forest != null)
            {
                var trees = _forest.Thickets;
                for (int i = 0; i < trees.Count; i++)
                {
                    Rect tree = trees[i];
                    if (point.x > tree.xMin - pad && point.x < tree.xMax + pad &&
                        point.y > tree.yMin - pad && point.y < tree.yMax + pad) return false;
                }
            }
            foreach (var other in _followers)
            {
                if (other == this || other._source != _source || !other._reserved ||
                    other._truck != _truck || !other.Walking) continue;
                if (!HasSpacing(point - other._spot, _size, other._size)) return false;
            }
            return true;
        }

        /// <summary>Upright customers need extra vertical clearance in the angled view.</summary>
        public static bool HasSpacing(Vector2 delta, float size, float otherSize)
        {
            float spacing = (size + otherSize) * 0.5f + MonsterTargeting.WallClearance * 0.5f;
            return Mathf.Abs(delta.x) >= spacing ||
                Mathf.Abs(delta.y) + 0.00001f >= Mathf.Max(spacing, MinVerticalSpacing);
        }
    }
}
