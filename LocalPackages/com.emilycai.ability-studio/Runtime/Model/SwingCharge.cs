using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>挥击蓄力表现</summary>
    [Serializable, SkillModule("Feedback/SwingCharge", DisplayName = "挥击蓄力表现")]
    public sealed class SwingCharge : SwingModule
    {
        [SerializeField] private float pullback = 32;
        /// <summary>Extra windup angle at full charge.</summary>
        public float Pullback { get => pullback; set => pullback = value; }
        [SerializeField] private float flash = .18f;
        /// <summary>Single glint duration.</summary>
        public float Flash { get => flash; set => flash = value; }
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
