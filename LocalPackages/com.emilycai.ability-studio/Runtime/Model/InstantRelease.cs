using System;
namespace AbilityStudio.Model
{
    /// <summary>Casts immediately on button press.</summary>
    [Serializable, SkillModule("Release/Instant", DisplayName = "瞬发")]
    public sealed class InstantRelease : ReleaseModule
    {
        [UnityEngine.SerializeField] private int repeat;
        /// <summary>Repeat normal attacks while the input remains held.</summary>
        public int Repeat { get => repeat; set => repeat = value; }
    }
}
