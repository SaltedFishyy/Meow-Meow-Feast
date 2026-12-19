using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>连击计数</summary>
    [Serializable, SkillModule("Feedback/ComboCounter", DisplayName = "连击计数")]
    public sealed class ComboCounter : SwingModule
    {
        [SerializeField] private int limit = 5;
        /// <summary>最大连击层数。</summary>
        public int Limit { get => limit; set => limit = value; }
        [SerializeField] private float timeout = 1.2f;
        /// <summary>无新命中时的保留秒数。</summary>
        public float Timeout { get => timeout; set => timeout = value; }
        [SerializeField] private AudioClip ready;
        /// <summary>首次达到上限时的提示音。</summary>
        public AudioClip Ready { get => ready; set => ready = value; }
    }
}
