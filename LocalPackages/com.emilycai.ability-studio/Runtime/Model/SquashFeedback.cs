using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>短暂压扁目标后弹回，碰撞体保持原状。</summary>
    [Serializable, SkillModule("Feedback/Squash", DisplayName = "受击形变")]
    public sealed class SquashFeedback : HitFeedbackEffect
    {
        [SerializeField] private float minAmount = .15f;
        /// <summary>Compression at zero charge.</summary>
        public float MinAmount { get => minAmount; set => minAmount = value; }
        [SerializeField] private float amount = .32f;
        /// <summary>压扁比例（0–1）</summary>
        public float Amount { get => amount; set => amount = value; }
        [SerializeField] private float duration = .16f;
        /// <summary>回弹时间（秒）</summary>
        public float Duration { get => duration; set => duration = value; }
    }
}
