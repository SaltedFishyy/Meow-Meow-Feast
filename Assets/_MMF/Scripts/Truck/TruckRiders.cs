using MMF.Combat;
using MMF.Player;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>Transfers truck motion without changing a rider's own velocity.</summary>
    public sealed class TruckRiders : MonoBehaviour
    {
        [SerializeField] private Rigidbody2D _player = null;
        [SerializeField] private WorkshopWeaponController _weapon = null;
        private RigidbodyInterpolation2D? _playerInterpolation;
        private bool _translating;

        internal void Translate(Rect before, Vector2 delta)
        {
            _translating = true;
            if (_player != null) MoveBody(_player, before, delta, ref _playerInterpolation);
            foreach (var target in MonsterSkillTarget.Active)
            {
                if (MoveBody(target.RiderBody, before, delta, ref target.RiderInterpolation))
                    target.TranslateMotion(delta);
            }

            var customers = CustomerStun.Active;
            for (int i = 0; i < customers.Count; i++)
                MoveTransform(customers[i].transform, before, delta);
            var items = WorldItem.ActiveItems;
            for (int i = 0; i < items.Count; i++)
                MoveTransform(items[i].transform, before, delta);
            foreach (var item in ThrownItem.Active) MoveTransform(item.transform, before, delta);
            if (_weapon != null) _weapon.TranslateShots(before, delta);
        }

        private static bool MoveBody(Rigidbody2D body, Rect before, Vector2 delta,
            ref RigidbodyInterpolation2D? saved)
        {
            if (body == null || !before.Contains(body.position))
            {
                Restore(body, ref saved);
                return false;
            }
            // A delayed physics pose would lag one step behind the truck and its furniture.
            if (body.interpolation != RigidbodyInterpolation2D.None)
            {
                saved = body.interpolation;
                body.interpolation = RigidbodyInterpolation2D.None;
            }
            Vector2 next = body.position + delta;
            body.position = next;
            body.transform.position = new Vector3(next.x, next.y, body.transform.position.z);
            return true;
        }

        private static void MoveTransform(Transform rider, Rect before, Vector2 delta)
        {
            if (before.Contains(rider.position)) rider.position += (Vector3)delta;
        }

        private void OnDisable() => RestoreInterpolation();

        internal void RestoreInterpolation()
        {
            if (!_translating) return;
            _translating = false;
            Restore(_player, ref _playerInterpolation);
            foreach (var target in MonsterSkillTarget.Active)
                Restore(target.RiderBody, ref target.RiderInterpolation);
        }

        private static void Restore(Rigidbody2D body, ref RigidbodyInterpolation2D? saved)
        {
            if (saved.HasValue && body != null) body.interpolation = saved.Value;
            saved = null;
        }
    }
}
