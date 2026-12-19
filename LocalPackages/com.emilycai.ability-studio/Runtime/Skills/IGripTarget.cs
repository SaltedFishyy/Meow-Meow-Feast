using UnityEngine;

namespace AbilityStudio.Runtime
{
    /// <summary>Versioned target with interruptible forced movement and a physical arrival position.</summary>
    public interface IGripTarget : ITrackedDisplaceable
    {
        int Life { get; }
        GripCast HeldBy { get; }
        Vector3 GripPosition { get; }
        void BeginGrip(GripCast grip, Vector3 delta, float duration, System.Action completed);
        void ReleaseGrip();
    }
}
