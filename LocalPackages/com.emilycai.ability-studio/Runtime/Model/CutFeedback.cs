using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>切割刀痕</summary>
    [Serializable, SkillModule("Feedback/CutFeedback", DisplayName = "切割刀痕")]
    public sealed class CutFeedback : HitFeedbackEffect
    {
        [SerializeField] private float flash = .05f;
        /// <summary>受击闪白时间。</summary>
        public float Flash { get => flash; set => flash = value; }
        [SerializeField] private float duration = .09f;
        /// <summary>刀痕存留时间。</summary>
        public float Duration { get => duration; set => duration = value; }
        [SerializeField] private float width = .075f;
        /// <summary>刀痕宽度。</summary>
        public float Width { get => width; set => width = value; }
    }
}
