using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>定向挤压与致死回收。</summary>
    [Serializable, SkillModule("Feedback/PinchFeedback", DisplayName = "定向挤压与致死回收")]
    public sealed class PinchFeedback : HitFeedbackEffect
    {
        [SerializeField] private float amount = .2f;
        public float Amount { get => amount; set => amount = value; }
        [SerializeField] private float duration = .12f;
        public float Duration { get => duration; set => duration = value; }
        [SerializeField] private float deathTime = .28f;
        public float DeathTime { get => deathTime; set => deathTime = value; }
        [SerializeField] private float height = .36f;
        public float Height { get => height; set => height = value; }
        [SerializeField] private float distance = .4f;
        public float Distance { get => distance; set => distance = value; }
        [SerializeField] private float stop = .03f;
        public float Stop { get => stop; set => stop = value; }
        [SerializeField] private float bodyStop = .015f;
        public float BodyStop { get => bodyStop; set => bodyStop = value; }
        [SerializeField] private float boostStop = .065f;
        public float BoostStop { get => boostStop; set => boostStop = value; }
        [SerializeField] private float shake = .04f;
        public float Shake { get => shake; set => shake = value; }
        [SerializeField] private AudioClip hit;
        public AudioClip Hit { get => hit; set => hit = value; }
        [SerializeField] private AudioClip body;
        public AudioClip Body { get => body; set => body = value; }
        [SerializeField] private AudioClip crush;
        public AudioClip Crush { get => crush; set => crush = value; }
    }
}
