using System.Collections.Generic;

namespace AbilityStudio.Runtime
{
    /// <summary>Allows the world to capture firing permissions without freezing the enemy roster.</summary>
    public interface ILaunchTargets
    {
        /// <summary>Returns a live view filtered according to the firing location.</summary>
        IEnumerable<ISkillTarget> CaptureLaunchTargets();
    }
}
