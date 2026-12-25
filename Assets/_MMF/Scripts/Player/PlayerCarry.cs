using System.Collections.Generic;
using MMF.Combat;
using MMF.Data;
using MMF.Truck;
using UnityEngine;

namespace MMF.Player
{
    /// <summary>Handles pickup and release of one stunned customer.</summary>
    public sealed class PlayerCarry : MonoBehaviour
    {
        [SerializeField] private CarryTuning _tuning = null;
        [SerializeField] private TruckSeats _seats = null;
        private PlayerHealth _health;
        private PlayerInteractor _interactor;
        private PlayerMovement _movement;
        private Customer _customer;
        private float _headHeight;

        /// <summary>Whether this player holds a customer.</summary>
        public bool Carrying => _customer != null;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _interactor = GetComponent<PlayerInteractor>();
            _movement = GetComponent<PlayerMovement>();
            var body = GetComponentInChildren<MMF.Core.UprightVisual>().Body;
            _headHeight = body.sprite.bounds.size.y * body.transform.lossyScale.y;
        }

        private void OnEnable() => _health.Downed += Drop;

        private void OnDisable()
        {
            _health.Downed -= Drop;
            Drop();
        }

        internal Transform InteractionTarget()
        {
            if (!isActiveAndEnabled || _health.IsDown) return null;
            if (Carrying) return FreeSeat()?.transform;
            return PickupTarget()?.transform;
        }

        private TruckSeat FreeSeat() => _seats.NearestFree(transform.position, _tuning.SeatRange);

        private Customer PickupTarget() => _interactor.CanDrop
            ? Nearest(transform.position, _tuning.PickupRange, CustomerStun.Active) : null;

        /// <summary>Handles pickup, seating or a drop at the player's feet.</summary>
        public bool TryInteract()
        {
            if (!isActiveAndEnabled || _health.IsDown) return false;
            if (Carrying)
            {
                TruckSeat seat = FreeSeat();
                if (seat != null) seat.Bind(_customer);
                else Drop();
                return true;
            }
            _customer = PickupTarget();
            if (!Carrying) return false;

            _customer.CarryEnded += ClearCarry;
            _customer.PickUp(transform, _headHeight);
            _movement.SetCarry(_tuning);
            return true;
        }

        /// <summary>Returns the customer to the player's feet without waking them.</summary>
        public void Drop()
        {
            if (Carrying) _customer.PutDown();
        }

        private void ClearCarry()
        {
            _customer.CarryEnded -= ClearCarry;
            _customer = null;
            _movement.SetCarry(null);
        }

        /// <summary>Selects the closest available customer from the stunned list.</summary>
        public static Customer Nearest(Vector2 origin, float range, IReadOnlyList<Customer> stunned)
        {
            Customer nearest = null;
            float best = range * range;
            for (int i = 0; i < stunned.Count; i++)
            {
                Customer candidate = stunned[i];
                if (candidate == null || !candidate.isActiveAndEnabled || candidate.Carried || candidate.Seated) continue;
                float distance = ((Vector2)candidate.transform.position - origin).sqrMagnitude;
                if (distance > best) continue;
                nearest = candidate;
                best = distance;
            }
            return nearest;
        }
    }
}
