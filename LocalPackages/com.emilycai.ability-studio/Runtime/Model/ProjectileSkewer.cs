using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>致死串烧</summary>
    [Serializable, SkillModule("Feedback/ProjectileSkewer", DisplayName = "致死串烧")]
    public sealed class ProjectileSkewer : ProjectileVisualModule
    {
        [SerializeField] private float spacing = .32f;
        /// <summary>Maximum separation along the shaft.</summary>
        public float Spacing { get => spacing; set => spacing = value; }
        [SerializeField] private float distance = .85f;
        /// <summary>Extra visual travel after flight.</summary>
        public float Distance { get => distance; set => distance = value; }
        [SerializeField] private float duration = .19f;
        /// <summary>Time until the silhouettes disappear.</summary>
        public float Duration { get => duration; set => duration = value; }
    }
}
