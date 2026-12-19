using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>投射物外观</summary>
    [Serializable, SkillModule("Feedback/ProjectileLook", DisplayName = "投射物外观")]
    public sealed class ProjectileLook : ProjectileVisualModule
    {
        [SerializeField] private Sprite sprite;
        /// <summary>Right-facing art, with a built-in fork fallback.</summary>
        public Sprite Sprite { get => sprite; set => sprite = value; }
        [SerializeField] private float scale = 1;
        /// <summary>Visual width multiplier.</summary>
        public float Scale { get => scale; set => scale = value; }
        [SerializeField] private float angle;
        /// <summary>Degrees relative to flight.</summary>
        public float Angle { get => angle; set => angle = value; }
        [SerializeField] private float spin;
        /// <summary>Rotation in degrees per second.</summary>
        public float Spin { get => spin; set => spin = value; }
    }
}
