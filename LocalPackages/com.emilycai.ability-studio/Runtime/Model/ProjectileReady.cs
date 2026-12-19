using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>蓄满反馈</summary>
    [Serializable, SkillModule("Feedback/ProjectileReady", DisplayName = "蓄满反馈")]
    public sealed class ProjectileReady : ProjectileVisualModule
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
        [SerializeField] private float duration = .16f;
        /// <summary>Highlight flash duration.</summary>
        public float Duration { get => duration; set => duration = value; }
    }
}
