using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>目标死亡后只保留飞出的外观，沿同一范围的击退方向和距离飞行，不延迟掉落。</summary>
    [Serializable, SkillModule("Feedback/Launch", DisplayName = "致死击飞")]
    public sealed class LaunchFeedback : HitFeedbackEffect
    {
        [SerializeField] private int distanceMode;
        /// <summary>0 follows knockback if present, 1 uses the separate radial flight.</summary>
        public int DistanceMode { get => distanceMode; set => distanceMode = value; }
        [SerializeField] private float minDistance = 1.5f;
        /// <summary>Flight distance at zero charge.</summary>
        public float MinDistance { get => minDistance; set => minDistance = value; }
        [SerializeField] private float minHeight = .35f;
        /// <summary>Initial arc height.</summary>
        public float MinHeight { get => minHeight; set => minHeight = value; }
        [SerializeField] private float minDuration = .25f;
        /// <summary>Initial time to land.</summary>
        public float MinDuration { get => minDuration; set => minDuration = value; }
        [SerializeField] private float spinDegrees = 155;
        /// <summary>Visual rotation until landing.</summary>
        public float SpinDegrees { get => spinDegrees; set => spinDegrees = value; }
        [SerializeField] private float minSpin = 155;
        /// <summary>Rotation at zero charge.</summary>
        public float MinSpin { get => minSpin; set => minSpin = value; }
        [SerializeField] private float bounceHeight;
        /// <summary>Height of a single landing bounce. Zero disables it.</summary>
        public float BounceHeight { get => bounceHeight; set => bounceHeight = value; }
        [SerializeField] private float bounceDuration = .14f;
        /// <summary>Seconds spent bouncing.</summary>
        public float BounceDuration { get => bounceDuration; set => bounceDuration = value; }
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
