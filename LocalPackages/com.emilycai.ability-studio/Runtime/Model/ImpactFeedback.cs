using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>圆形攻击沿地面扩散，直线攻击沿出手方向画出冲击线。</summary>
    [Serializable, SkillModule("Feedback/Impact", DisplayName = "地面冲击")]
    public sealed class ImpactFeedback : HitFeedbackEffect
    {
        public ImpactFeedback() { TriggerMode = 1; }
        [SerializeField] private float duration = .18f;
        /// <summary>消散时间（秒）</summary>
        public float Duration { get => duration; set => duration = value; }
    }
}
