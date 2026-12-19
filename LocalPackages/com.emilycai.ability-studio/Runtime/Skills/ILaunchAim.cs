using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Optional pointer sample for a delayed launch.</summary>
    public interface ILaunchAim
    {
        /// <summary>Current ground point or the last valid aim if the pointer is unavailable.</summary>
        Vector3 LaunchAim(Vector3 fallback);
    }
}
