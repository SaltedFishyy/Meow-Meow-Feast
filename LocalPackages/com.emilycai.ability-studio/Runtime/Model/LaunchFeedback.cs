using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>目标死亡后只保留飞出的外观，沿同一范围的击退方向和距离飞行，不延迟掉落。</summary>
    [Serializable, SkillModule("Feedback/Launch", DisplayName = "致死击飞")]
    public sealed class LaunchFeedback : HitFeedbackEffect
    {
        [SerializeField] private float distance = 1.5f;
        /// <summary>Radial flight distance when there is no gameplay knockback.</summary>
        public float Distance { get => distance; set => distance = value; }
        [SerializeField] private float height = 1.2f;
        /// <summary>弧顶高度（米）</summary>
        public float Height { get => height; set => height = value; }
        [SerializeField] private float duration = .36f;
        /// <summary>飞行时间（秒）</summary>
        public float Duration { get => duration; set => duration = value; }
    }
}
