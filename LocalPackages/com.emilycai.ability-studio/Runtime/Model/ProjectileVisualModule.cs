using System;

namespace AbilityStudio.Model
{
    /// <summary>Presentation attached to a projectile through the response port.</summary>
    [Serializable]
    public abstract class ProjectileVisualModule : HitResponseModule
    {
        /// <summary>Detach editable parameters while keeping imported asset references.</summary>
        public ProjectileVisualModule Snapshot() => (ProjectileVisualModule)MemberwiseClone();
    }
}
