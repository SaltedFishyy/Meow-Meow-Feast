using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>连击消耗与收割</summary>
    [Serializable, SkillModule("Responses/ComboFinisher", DisplayName = "连击消耗与收割")]
    public sealed class ComboFinisher : HitResponseModule
    {
        [SerializeField] private float rangeBonus = .5f;
        /// <summary>满层增加的米数。</summary>
        public float RangeBonus { get => rangeBonus; set => rangeBonus = value; }
        [SerializeField] private float angleBonus = 30;
        /// <summary>满层增加的角度。</summary>
        public float AngleBonus { get => angleBonus; set => angleBonus = value; }
        [SerializeField] private float one = 1;
        /// <summary>连击进度 20% 时的额外伤害。</summary>
        public float One { get => one; set => one = value; }
        [SerializeField] private float two = 2;
        /// <summary>连击进度 40% 时的额外伤害。</summary>
        public float Two { get => two; set => two = value; }
        [SerializeField] private float three = 4;
        /// <summary>连击进度 60% 时的额外伤害。</summary>
        public float Three { get => three; set => three = value; }
        [SerializeField] private float four = 6;
        /// <summary>连击进度 80% 时的额外伤害。</summary>
        public float Four { get => four; set => four = value; }
        [SerializeField] private float five = 8;
        /// <summary>连击进度 100% 时的额外伤害。</summary>
        public float Five { get => five; set => five = value; }

        /// <summary>Interpolate the five authored damage steps for any counter limit.</summary>
        public float Bonus(float ratio)
        {
            float step = Mathf.Clamp01(ratio) * 5;
            if (step <= 1) return one * step;
            if (step <= 2) return Mathf.Lerp(one, two, step - 1);
            if (step <= 3) return Mathf.Lerp(two, three, step - 2);
            if (step <= 4) return Mathf.Lerp(three, four, step - 3);
            return Mathf.Lerp(four, five, step - 4);
        }
    }
}
