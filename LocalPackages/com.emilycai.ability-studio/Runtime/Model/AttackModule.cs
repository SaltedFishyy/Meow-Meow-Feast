using System;
namespace AbilityStudio.Model
{
    /// <summary>Defines how a skill reaches targets.</summary>
    [Serializable] public abstract class AttackModule : SkillModule
    {
        [UnityEngine.SerializeField] private UnityEngine.Vector3 castOriginOffset;
        /// <summary>Local XY cast offset owned by this area.</summary>
        public UnityEngine.Vector3 CastOriginOffset { get => castOriginOffset; set => castOriginOffset = value; }
        [UnityEngine.SerializeField] private float windup, activeTime, recovery;
        [UnityEngine.SerializeField] private float movePercent = 100, chargedDamagePercent = 100;
        [UnityEngine.SerializeField] private int maxTargets;
        [UnityEngine.SerializeField] private int motion;
        [UnityEngine.SerializeField] private float inputBuffer;
        /// <summary>Presentation only. 0 none, 1 board slam, 2 board push.</summary>
        public int Motion { get => motion; set => motion = value; }
        /// <summary>Seconds before an instant attack becomes available when one press can be queued.</summary>
        public float InputBuffer { get => inputBuffer; set => inputBuffer = value; }
        /// <summary>Seconds before the first hit sample.</summary>
        public float Windup { get => windup; set => windup = value; }
        /// <summary>Seconds to check for new melee targets. Zero samples once.</summary>
        public float ActiveTime { get => activeTime; set => activeTime = value; }
        /// <summary>Seconds locked after the last hit, before cooldown.</summary>
        public float Recovery { get => recovery; set => recovery = value; }
        /// <summary>Voluntary movement speed while charging or attacking.</summary>
        public float MovePercent { get => movePercent; set => movePercent = value; }
        /// <summary>Damage at full charge as a percentage of base damage.</summary>
        public float ChargedDamagePercent { get => chargedDamagePercent; set => chargedDamagePercent = value; }
        /// <summary>Nearest melee targets across the whole swing. Zero means unlimited.</summary>
        public int MaxTargets { get => maxTargets; set => maxTargets = value; }
        [UnityEngine.SerializeField] private int releaseMode;
        [UnityEngine.SerializeReference] private ChargeRelease settings = new ChargeRelease();
        [NonSerialized] private InstantRelease instantSettings;
        /// <summary>Zero is instant, one is held charge. Both retain the same authored settings.</summary>
        public int ReleaseMode { get => releaseMode; set => releaseMode = value; }
        /// <summary>Authored damage, cooldown, endpoint distance and charge time.</summary>
        public ChargeRelease Settings => settings;
        /// <summary>Whether this integrated attack charges on hold.</summary>
        public bool IsCharged => releaseMode == 1;
        /// <summary>Adapter to the shared release lifecycle without a separate board node.</summary>
        public ReleaseModule ReleaseSettings
        {
            get
            {
                if (IsCharged) return settings;
                if (instantSettings == null) instantSettings = new InstantRelease();
                instantSettings.BaseDamage=settings.BaseDamage; instantSettings.Cooldown=settings.Cooldown; instantSettings.Distance=settings.Distance;
                return instantSettings;
            }
        }
        [UnityEngine.SerializeField] private DamageMode damageMode;
        /// <summary>Defaults to legacy automatic base damage.</summary>
        public DamageMode DamageMode { get => damageMode; set => damageMode = value; }
    }
}
