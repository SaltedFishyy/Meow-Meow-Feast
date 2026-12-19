using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>夹头伤害与消耗标记。</summary>
    [Serializable, SkillModule("Effects/CrushEffect", DisplayName = "夹头伤害与消耗标记")]
    public sealed class CrushEffect : EffectModule
    {
        [SerializeField] private float tipDamage = 15;
        public float TipDamage { get => tipDamage; set => tipDamage = value; }
        [SerializeField] private float minDamage = 20;
        public float MinDamage { get => minDamage; set => minDamage = value; }
        [SerializeField] private float fullDamage = 30;
        public float FullDamage { get => fullDamage; set => fullDamage = value; }
        public CrushEffect Snapshot() => (CrushEffect)MemberwiseClone();
    }
}
