using System;
using UnityEngine;
namespace AbilityStudio.Model
{
    /// <summary>Moves hit targets away from the caster on the ground plane.</summary>
    [Serializable, SkillModule("Effects/Knockback", DisplayName = "击退")]
    public sealed class KnockbackEffect : EffectModule
    {
        [SerializeField] private float minDistance = 1;
        /// <summary>Push at zero charge.</summary>
        public float MinDistance { get => minDistance; set => minDistance = value; }
        [SerializeField] private float distance = 3;
        [SerializeField] private int directionMode, easing;
        [SerializeField] private float duration = .3f;
        /// <summary>Zero pushes radially, one uses the captured attack direction.</summary>
        public int DirectionMode { get => directionMode; set => directionMode = value; }
        /// <summary>Zero uses smooth step, one uses cubic ease-out.</summary>
        public int Easing { get => easing; set => easing = value; }
        /// <summary>Time to reach the requested displacement.</summary>
        public float Duration { get => duration; set => duration = value; }
        /// <summary>Distance in metres to push each target.</summary>
        public float Distance { get => distance; set => distance = value; }
    }
}
