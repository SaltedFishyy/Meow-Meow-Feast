using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live truck movement settings.</summary>
    [TuningGroup("开车", 24)]
    public sealed class DriveTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("车速"), Min(0f)] private float _speed = 8f;
        [SerializeField, TuningLabel("起步到全速几秒"), Min(0f)] private float _acceleration = 0.4f;
        [SerializeField, TuningLabel("松手到停下几秒"), Min(0f)] private float _braking = 0.3f;

        public float Speed => _speed;
        public float Acceleration => _acceleration;
        public float Braking => _braking;
    }
}
