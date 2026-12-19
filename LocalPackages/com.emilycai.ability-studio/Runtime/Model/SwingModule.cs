using System;

namespace AbilityStudio.Model
{
    /// <summary>Presentation driven by a sector swing, including attacks that miss.</summary>
    [Serializable]
    public abstract class SwingModule : HitResponseModule
    {
        /// <summary>Freeze the editable values for a single action.</summary>
        public SwingModule Snapshot() => (SwingModule)MemberwiseClone();
    }
}
