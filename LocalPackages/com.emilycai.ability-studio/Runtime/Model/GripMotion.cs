using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>伸缩夹击动作。</summary>
    [Serializable, SkillModule("Feedback/GripMotion", DisplayName = "伸缩夹击动作")]
    public sealed class GripMotion : HitResponseModule
    {
        [SerializeField] private float openWidth = 1;
        public float OpenWidth { get => openWidth; set => openWidth = value; }
        [SerializeField] private float settle = .12f;
        public float Settle { get => settle; set => settle = value; }
        [SerializeField] private AudioClip open;
        public AudioClip Open { get => open; set => open = value; }
        [SerializeField] private AudioClip extend;
        public AudioClip Extend { get => extend; set => extend = value; }
        [SerializeField] private AudioClip ready;
        public AudioClip Ready { get => ready; set => ready = value; }
        [SerializeField] private AudioClip miss;
        public AudioClip Miss { get => miss; set => miss = value; }
        [SerializeField] private AudioClip reel;
        public AudioClip Reel { get => reel; set => reel = value; }
        public GripMotion Snapshot() => (GripMotion)MemberwiseClone();
    }
}
