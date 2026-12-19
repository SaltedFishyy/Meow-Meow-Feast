using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live tuning for projectile visuals.</summary>
    [TuningGroup("画面", 12)]
    public sealed class VisualTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("子弹高度"), Min(0f)] private float _bulletHeight = 0.4f;

        /// <summary>Gap between the ground and the bottom of a bullet in world units.</summary>
        public float BulletHeight => _bulletHeight;
    }
}
