using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>挥击音效</summary>
    [Serializable, SkillModule("Feedback/SwingAudio", DisplayName = "挥击音效")]
    public sealed class SwingAudio : SwingModule
    {
        [SerializeField] private AudioClip clip;
        /// <summary>Optional one-shot clip.</summary>
        public AudioClip Clip { get => clip; set => clip = value; }
        [SerializeField] private float volume = .6f;
        /// <summary>Gain from zero to one.</summary>
        public float Volume { get => volume; set => volume = value; }
        [SerializeField] private float pitch = 1;
        /// <summary>Playback pitch.</summary>
        public float Pitch { get => pitch; set => pitch = value; }
    }
}
