using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>只停留在武器接触姿势，不暂停其他玩家、计时或输入。</summary>
    [Serializable, SkillModule("Feedback/HitStop", DisplayName = "局部顿帧")]
    public sealed class HitStopFeedback : HitFeedbackEffect
    {
        public HitStopFeedback() { TriggerMode = 1; }
        [SerializeField] private float duration = .07f;
        /// <summary>停顿时间（秒）</summary>
        public float Duration { get => duration; set => duration = value; }
    }
}
