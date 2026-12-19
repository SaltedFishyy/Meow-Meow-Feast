using System;
using UnityEngine;

namespace AbilityStudio.Model
{
    /// <summary>扇形挥击动作</summary>
    [Serializable, SkillModule("Feedback/SwingMotion", DisplayName = "扇形挥击动作")]
    public sealed class SwingMotion : SwingModule
    {
        [SerializeField] private int shape;
        /// <summary>Fallback silhouette, pan or cleaver.</summary>
        public int Shape { get => shape; set => shape = value; }
        [SerializeField] private Sprite sprite;
        /// <summary>Optional weapon pointing right, handle at left.</summary>
        public Sprite Sprite { get => sprite; set => sprite = value; }
        [SerializeField] private float scale = 1;
        /// <summary>Visual size multiplier.</summary>
        public float Scale { get => scale; set => scale = value; }
        [SerializeField] private float reach = .82f;
        /// <summary>Pan face distance as a fraction of reach.</summary>
        public float Reach { get => reach; set => reach = value; }
        [SerializeField] private int alternate = 1;
        /// <summary>Alternate the presenting hand on accepted swings.</summary>
        public int Alternate { get => alternate; set => alternate = value; }
        [SerializeField] private float settle = .14f;
        /// <summary>Return time after contact, in seconds.</summary>
        public float Settle { get => settle; set => settle = value; }
    }
}
