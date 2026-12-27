using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live timing, population and spawn limits for zombie waves.</summary>
    [TuningGroup("丧尸波次", 16)]
    public sealed class WaveTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("开局几秒后来第一波"), Min(0f)] private float _firstDelay = 60f;
        [SerializeField, TuningLabel("之后每几秒来一波"), Min(1f)] private float _interval = 60f;
        [SerializeField, TuningLabel("第一波几只"), Min(0)] private int _firstCount = 2;
        [SerializeField, TuningLabel("每波多几只"), Min(0)] private int _growth = 1;
        [SerializeField, TuningLabel("场上最多几只"), Min(0)] private int _maxAlive = 8;
        [SerializeField, TuningLabel("出现时离玩家最近几格"), Min(0f)] private float _playerDistance = 6f;
        [SerializeField, TuningLabel("出现时离餐车几格"), Min(0f)] private float _truckDistance = 15f;
        [SerializeField, TuningLabel("走向餐车的速度"), Min(0f)] private float _approachSpeed = 1.5f;

        public float FirstDelay => _firstDelay;
        public float Interval => Mathf.Max(1f, _interval);
        public int FirstCount => _firstCount;
        public int Growth => _growth;
        public int MaxAlive => _maxAlive;
        public float PlayerDistance => _playerDistance;
        public float TruckDistance => _truckDistance;
        public float ApproachSpeed => _approachSpeed;
        public const float SpawnBandWidth = 5f;
    }
}
