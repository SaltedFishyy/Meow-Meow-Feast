using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>蓄力表现</summary>
    [Serializable, SkillModule("Feedback/ProjectileChargePose", DisplayName = "蓄力表现")]
    public sealed class ProjectileChargePose : ProjectileVisualModule
    {
        [SerializeField] private float pullback = .48f;
        /// <summary>How far the held weapon retracts.</summary>
        public float Pullback { get => pullback; set => pullback = value; }
        [SerializeField] private float glow = .5f;
        /// <summary>Intensity of the charge highlight.</summary>
        public float Glow { get => glow; set => glow = value; }
    }
}
