using MMF.Run;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Route generation and station difficulty settings.</summary>
    [TuningGroup("路线", 13)]
    public sealed class RunTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("站数"), Min(1)] private int _stationCount = 3;
        [SerializeField, TuningLabel("中间每列几个点"), Min(1)] private int _middleCount = 3;
        [SerializeField, TuningLabel("最后一列几个点"), Min(1)] private int _lastCount = 2;
        [SerializeField, TuningLabel("难站几率"), Range(0f, 1f)] private float _hardChance = 0.4f;
        [SerializeField, TuningLabel("普通站净化几个顾客"), Min(1)] private int _normalPurifyGoal = 5;
        [SerializeField, TuningLabel("难站净化几个顾客"), Min(1)] private int _hardPurifyGoal = 6;
        [SerializeField, TuningLabel("难站团子复活时间倍率"), Min(0.05f)] private float _hardRespawnMultiplier = 0.5f;

        public int StationCount => _stationCount;
        public int MiddleCount => _middleCount;
        public int LastCount => _lastCount;
        public float HardChance => _hardChance;
        public int NormalPurifyGoal => _normalPurifyGoal;
        public int HardPurifyGoal => _hardPurifyGoal;
        public float HardRespawnMultiplier => _hardRespawnMultiplier;

        /// <summary>Captures the settings for the next map generation.</summary>
        public RouteMapSettings MapSettings => new RouteMapSettings(StationCount, MiddleCount, LastCount, HardChance);
    }
}
