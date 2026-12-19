using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>致死切片</summary>
    [Serializable, SkillModule("Feedback/SliceFeedback", DisplayName = "致死切片")]
    public sealed class SliceFeedback : HitFeedbackEffect
    {
        [SerializeField] private float distance = .34f;
        /// <summary>每半片离开切口的距离。</summary>
        public float Distance { get => distance; set => distance = value; }
        [SerializeField] private float duration = .25f;
        /// <summary>分离及消散时间。</summary>
        public float Duration { get => duration; set => duration = value; }
        [SerializeField] private float spin = 25;
        /// <summary>碎片旋转角度。</summary>
        public float Spin { get => spin; set => spin = value; }
        [SerializeField] private float height = .15f;
        /// <summary>弹起高度。</summary>
        public float Height { get => height; set => height = value; }
    }
}
