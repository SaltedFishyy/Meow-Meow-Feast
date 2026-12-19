using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>投射物拖尾</summary>
    [Serializable, SkillModule("Feedback/ProjectileTrail", DisplayName = "投射物拖尾")]
    public sealed class ProjectileTrail : ProjectileVisualModule
    {
        [SerializeField] private float length = 1.4f;
        /// <summary>Maximum trail length.</summary>
        public float Length { get => length; set => length = value; }
        [SerializeField] private float width = .13f;
        /// <summary>Width at the tip.</summary>
        public float Width { get => width; set => width = value; }
        [SerializeField] private float fade = .09f;
        /// <summary>Fade time after flight.</summary>
        public float Fade { get => fade; set => fade = value; }
        [SerializeField] private Color tint = new Color(1, .75f, .32f, .8f);
        /// <summary>Trail color.</summary>
        public Color Tint { get => tint; set => tint = value; }
    }
}
