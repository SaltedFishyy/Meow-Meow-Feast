using MMF.Combat;
using UnityEngine;

namespace MMF.Truck
{
    /// <summary>A one-cell seat freed when its customer is destroyed.</summary>
    public sealed class TruckSeat : MonoBehaviour
    {
        private Customer _occupant;

        /// <summary>Whether a customer occupies this seat.</summary>
        public bool Occupied => _occupant != null;

        /// <summary>Customer currently bound to this seat.</summary>
        public Customer Occupant => _occupant;

        /// <summary>World center of the seat.</summary>
        public Vector2 Position => transform.position;

        /// <summary>Places the customer on this seat permanently.</summary>
        public void Bind(Customer customer)
        {
            if (Occupied || customer.Seated) return;
            _occupant = customer;
            customer.Sit(Position);
        }
    }
}
