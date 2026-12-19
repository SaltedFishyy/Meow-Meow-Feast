using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Optional fast-start knockback. Other motion retains its existing interpolation.</summary>
    public interface IBurstDisplaceable : IDisplaceable
    {
        /// <summary>Applies cubic ease-out over the requested ground displacement.</summary>
        void DisplaceBurst(Vector3 delta, float duration);
    }
}
