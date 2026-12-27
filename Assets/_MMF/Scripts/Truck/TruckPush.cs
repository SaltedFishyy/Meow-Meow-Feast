using System.Collections.Generic;
using MMF.Combat;
using MMF.Cooking;
using MMF.Player;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Separates outside objects from the moving shell without invoking combat.</summary>
    public sealed class TruckPush : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D _player = null;
        private Collider2D _playerCollider;
        private const float Skin = 0.03f; // OverlapBox still reports contact at a 0.02 gap.
        private readonly List<Contact> _contacts = new(128);

        private struct Contact
        {
            internal Transform Transform;
            internal Rigidbody2D Body;
            internal MonsterSkillTarget Target;
            internal Vector2 Point;
            internal float Radius;
            internal int Axis;
        }

        private void Awake()
        {
            if (_player != null) _playerCollider = _player.GetComponent<Collider2D>();
        }

        // A rider can end up in exactly the same strip as an outside contact.
        internal void Collect(Rect before, Rect after)
        {
            _contacts.Clear();
            if (_player != null)
            {
                Vector2 extent = _playerCollider.bounds.extents;
                Add(before, after, _player.transform, Mathf.Max(extent.x, extent.y), _player);
            }
            foreach (var target in MonsterSkillTarget.Active)
                Add(before, after, target.transform, target.Radius, target.RiderBody, target);

            var customers = CustomerStun.Active;
            for (int i = 0; i < customers.Count; i++)
            {
                var customer = customers[i];
                if (!customer.Carried && !customer.Seated)
                    Add(before, after, customer.transform, customer.transform.lossyScale.x * 0.5f);
            }
            var items = WorldItem.ActiveItems;
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (!MushroomSpot.IsRooted(item))
                    Add(before, after, item.transform, item.transform.lossyScale.x * 0.5f);
            }
        }

        private void Add(Rect before, Rect after, Transform obj, float radius,
            Rigidbody2D body = null, MonsterSkillTarget target = null)
        {
            Vector2 p = body != null ? body.position : (Vector2)obj.position;
            if (before.Contains(p)) return;
            Vector2 gap = new Vector2(Mathf.Abs(p.x - after.center.x), Mathf.Abs(p.y - after.center.y))
                - after.size * 0.5f;
            if (gap.x >= radius || gap.y >= radius) return;

            // Use the entering face, even when a large step crosses the centre line.
            bool outsideX = p.x < before.xMin || p.x >= before.xMax;
            bool outsideY = p.y < before.yMin || p.y >= before.yMax;
            int axis = outsideX && (!outsideY || gap.x >= gap.y) ? 0 : 1;
            if ((after.center[axis] - before.center[axis]) * (p[axis] - before.center[axis]) <= 0f)
                return;
            _contacts.Add(new Contact { Transform = obj, Body = body, Target = target,
                Point = p, Axis = axis, Radius = radius });
        }

        internal void Apply(Rect truck, Vector2 delta, Rect map, LayerMask obstacles, float slip)
        {
            foreach (var contact in _contacts)
            {
                Vector2 next = Resolve(contact.Point, contact.Radius, contact.Axis, truck, delta, map, obstacles, slip);
                if (contact.Body != null) contact.Body.position = next;
                contact.Transform.position = new Vector3(next.x, next.y, contact.Transform.position.z);
                if (contact.Target != null) contact.Target.TranslateMotion(next - contact.Point);
            }
            _contacts.Clear();
        }

        private static Vector2 Resolve(Vector2 p, float radius, int axis, Rect truck, Vector2 delta,
            Rect map, LayerMask obstacles, float slip)
        {
            Vector2 pad = Vector2.one * (radius + Skin);
            Rect rim = Rect.MinMaxRect(truck.xMin - pad.x, truck.yMin - pad.y,
                truck.xMax + pad.x, truck.yMax + pad.y);
            Vector2 min = map.min + pad;
            Vector2 max = map.max - pad;
            int tangent = 1 - axis;
            float front = delta[axis] > 0 ? rim.max[axis] : rim.min[axis];
            Vector2 desired = p;
            desired[axis] = front;
            float side = Mathf.Sign(p[tangent] - truck.center[tangent]);
            if (rim.max[tangent] > max[tangent]) side = -1f;
            else if (rim.min[tangent] < min[tangent]) side = 1f;
            desired[tangent] += side * Mathf.Abs(delta[axis]) * slip;
            desired[tangent] = Mathf.Clamp(desired[tangent], min[tangent], max[tangent]);
            Vector2 size = Vector2.one * (2f * radius);
            if (front >= min[axis] && front <= max[axis] &&
                (obstacles.value == 0 || Physics2D.OverlapBox(desired, size, 0f, obstacles) == null))
                return desired;

            // When squeezed, compare legal positions on both adjoining sides and the front.
            Vector2 best = p;
            float distance = float.PositiveInfinity;
            Search(axis, front);
            Search(tangent, rim.min[tangent]);
            Search(tangent, rim.max[tangent]);
            if (float.IsPositiveInfinity(distance))
                Search(axis, delta[axis] > 0 ? rim.min[axis] : rim.max[axis]);
            // If even the rear is sealed, search parallel lines beyond the blocked rim.
            if (float.IsPositiveInfinity(distance))
            {
                for (int normal = 0; normal < 2; normal++)
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        float edge = sign > 0 ? rim.max[normal] : rim.min[normal];
                        while (edge >= min[normal] && edge <= max[normal] &&
                            (edge - p[normal]) * (edge - p[normal]) < distance)
                        {
                            Search(normal, edge, true);
                            edge += sign * pad[normal];
                        }
                    }
                }
            }
            return best;

            void Search(int normal, float edge, bool extend = false)
            {
                if (edge < min[normal] || edge > max[normal]) return;
                int along = 1 - normal;
                float low = extend ? min[along] : Mathf.Max(min[along], rim.min[along]);
                float high = extend ? max[along] : Mathf.Min(max[along], rim.max[along]);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector2 q = p;
                    q[normal] = edge;
                    q[along] = Mathf.Clamp(p[along], low, high);
                    while (q[along] >= low && q[along] <= high && (q - p).sqrMagnitude < distance)
                    {
                        var wall = obstacles.value == 0 ? null : Physics2D.OverlapBox(q, size, 0f, obstacles);
                        if (wall == null)
                        {
                            best = q;
                            distance = (q - p).sqrMagnitude;
                            break;
                        }
                        Bounds bounds = wall.bounds;
                        float next = sign > 0 ? bounds.max[along] + radius + Skin :
                            bounds.min[along] - radius - Skin;
                        if ((next - q[along]) * sign <= 0f) break;
                        q[along] = next;
                    }
                }
            }
        }
    }
}
