using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live tuning for projectile and customer visuals.</summary>
    [TuningGroup("画面", 12)]
    public sealed class VisualTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("子弹高度"), Min(0f)] private float _bulletHeight = 0.4f;
        [SerializeField, TuningLabel("坐着时往下几格"), Min(0f)] private float _seatedDrop = 0.15f;

        /// <summary>Downward offset of the seated body in grid units.</summary>
        public float SeatedDrop => _seatedDrop;

        /// <summary>Gap between the ground and the bottom of a bullet in world units.</summary>
        public float BulletHeight => _bulletHeight;
    }
}
