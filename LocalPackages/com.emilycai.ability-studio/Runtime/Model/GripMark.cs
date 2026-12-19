using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>抓取标记。</summary>
    [Serializable, SkillModule("Effects/GripMark", DisplayName = "抓取标记")]
    public sealed class GripMark : EffectModule
    {
        [SerializeField] private float duration = 1.5f;
        public float Duration { get => duration; set => duration = value; }
        public GripMark Snapshot() => (GripMark)MemberwiseClone();
    }
}
