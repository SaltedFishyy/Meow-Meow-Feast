using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>扇形挥击拖尾</summary>
    [Serializable, SkillModule("Feedback/SwingTrail", DisplayName = "扇形挥击拖尾")]
    public sealed class SwingTrail : SwingModule
    {
        [SerializeField] private float width = .16f;
        /// <summary>Width in metres.</summary>
        public float Width { get => width; set => width = value; }
        [SerializeField] private float duration = .12f;
        /// <summary>Trail fade in seconds.</summary>
        public float Duration { get => duration; set => duration = value; }
        [SerializeField] private Color tint = new Color(1, .8f, .38f, .85f);
        /// <summary>Trail tint.</summary>
        public Color Tint { get => tint; set => tint = value; }
    }
}
