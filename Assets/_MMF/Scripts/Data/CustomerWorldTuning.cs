using UnityEngine;

namespace MMF.Data
{
    /// <summary>Population and placement rules for the world map.</summary>
    [TuningGroup("顾客分布", 26)]
    public sealed class CustomerWorldTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("开局有几个（下次 Play 生效）"), Min(0)] private int _initialCount = 6;
        [SerializeField, TuningLabel("场上最多几个（不算车上的）"), Min(0)] private int _maxCount = 6;
        [SerializeField, TuningLabel("出现时离餐车最近几格"), Min(0f)] private float _truckDistance = 15f;
        [SerializeField, TuningLabel("到处走的几率"), Range(0f, 1f)] private float _everywhereChance = 0.3f;
        [SerializeField, TuningLabel("出现在区域边上或泥土地的几率"), Range(0f, 1f)] private float _edgeChance = 0.7f;
        [SerializeField, TuningLabel("离边几格以内算边上"), Min(0f)] private float _edgeDistance = 4f;

        public int InitialCount => _initialCount;
        public int MaxCount => _maxCount;
        public float TruckDistance => _truckDistance;
        public float EverywhereChance => _everywhereChance;
        public float EdgeChance => _edgeChance;
        public float EdgeDistance => _edgeDistance;
    }
}
