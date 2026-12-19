using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>发射音效</summary>
    [Serializable, SkillModule("Feedback/ProjectileLaunchSound", DisplayName = "发射音效")]
    public sealed class ProjectileLaunchSound : ProjectileVisualModule
    {
        [SerializeField] private AudioClip clip;
        /// <summary>Optional one-shot sound.</summary>
        public AudioClip Clip { get => clip; set => clip = value; }
        [SerializeField] private float volume = .6f;
        /// <summary>2D gain.</summary>
        public float Volume { get => volume; set => volume = value; }
        [SerializeField] private float pitch = 1;
        /// <summary>Playback speed.</summary>
        public float Pitch { get => pitch; set => pitch = value; }
    }
}
