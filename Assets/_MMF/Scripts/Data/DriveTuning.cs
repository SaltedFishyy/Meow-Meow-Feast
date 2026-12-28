using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live truck movement settings.</summary>
    [TuningGroup("开车", 24)]
    public sealed class DriveTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("车速"), Min(0f)] private float _speed = 8f;
        [UnityEngine.Serialization.FormerlySerializedAs("_offRoadMultiplier")]
        [SerializeField, TuningLabel("草原里车速（正常的几倍）"), Range(0f, 1f)] private float _grasslandMultiplier = 0.5f;
        [SerializeField, TuningLabel("起步到全速几秒"), Min(0f)] private float _acceleration = 0.4f;
        [SerializeField, TuningLabel("松手到停下几秒"), Min(0f)] private float _braking = 0.3f;
        [SerializeField, TuningLabel("推开时侧滑比例"), Min(0f)] private float _sideSlip = 0.35f;

        [SerializeField, TuningLabel("离驾驶座多近能坐"), Min(0f)] private float _seatRange = 2.2f;
        [SerializeField, TuningLabel("开车时镜头大小"), Min(0.01f)] private float _cameraSize = 14f;

        [SerializeField, TuningLabel("车身晃多高（格，0 = 不晃）"), Min(0f)] private float _bobHeight = 0.05f;
        [SerializeField, TuningLabel("车身一秒晃几下"), Min(0f)] private float _bobsPerSecond = 3f;
        [SerializeField, TuningLabel("车尾隔几秒冒一次烟（0 = 不冒）"), Min(0f)] private float _smokeInterval = 0.25f;
        [SerializeField, TuningLabel("一团烟几秒消失"), Min(0f)] private float _smokeSeconds = 0.8f;

        public float BobHeight => _bobHeight;
        public float BobsPerSecond => _bobsPerSecond;
        public float SmokeInterval => _smokeInterval;
        public float SmokeSeconds => _smokeSeconds;

        public float SeatRange => _seatRange;
        public float CameraSize => _cameraSize;
        public float Speed => _speed;
        public float GrasslandMultiplier => Mathf.Clamp01(_grasslandMultiplier);
        public float Acceleration => _acceleration;
        public float Braking => _braking;
        public float SideSlip => _sideSlip;
    }
}
