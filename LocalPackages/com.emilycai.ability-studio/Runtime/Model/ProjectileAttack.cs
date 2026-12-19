using System;
using UnityEngine;
namespace AbilityStudio.Model
{
    /// <summary>A straight projectile that hits the first opposing target.</summary>
    [Serializable, SkillModule("Attacks/Projectile", DisplayName = "投射物")]
    public sealed class ProjectileAttack : AttackModule
    {
        [SerializeField] private float minSpeed = 10;
        /// <summary>Uncharged speed when connected.</summary>
        public float MinSpeed { get => minSpeed; set => minSpeed = value; }
        [SerializeField] private float minRange = 6;
        /// <summary>Uncharged reach when connected.</summary>
        public float MinRange { get => minRange; set => minRange = value; }
        [SerializeField] private float minSize = .25f;
        /// <summary>Uncharged collision radius when connected.</summary>
        public float MinSize { get => minSize; set => minSize = value; }
        [SerializeField] private int aimMode;
        /// <summary>0 locks at press, 1 samples at launch.</summary>
        public int AimMode { get => aimMode; set => aimMode = value; }
        [SerializeField] private int targetMode;
        /// <summary>1 keeps the launch-time world filter for the entire flight.</summary>
        public int TargetMode { get => targetMode; set => targetMode = value; }
        [SerializeField] private float speed = 15;
        [SerializeField] private float range = 12;
        [SerializeField] private float size = 0.5f;
        /// <summary>Travel speed in meters per second.</summary>
        public float Speed { get => speed; set => speed = value; }
        /// <summary>Maximum travel distance.</summary>
        public float Range { get => range; set => range = value; }
        /// <summary>Projectile radius in meters.</summary>
        public float Size { get => size; set => size = value; }
    }
}
