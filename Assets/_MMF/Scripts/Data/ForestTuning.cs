using UnityEngine;

namespace MMF.Data
{
    /// <summary>Forest layout sampled once at the start of Play.</summary>
    [TuningGroup("森林", 25)]
    public sealed class ForestTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("树有几棵（下次 Play 生效）"), Min(0)] private int _count = 22;
        [SerializeField, TuningLabel("一丛最多几棵（下次 Play 生效）"), Range(2, 3)] private int _maxGroup = 3;
        [SerializeField, TuningLabel("树干大小（下次 Play 生效）"), Min(0.01f)] private float _trunkSize = 0.8f;
        [SerializeField, TuningLabel("树的样子多高（下次 Play 生效）"), Min(0.01f)] private float _height = 3f;
        [SerializeField, TuningLabel("树的排法编号（下次 Play 生效）")] private int _seed = 1;

        internal const float WalkingGap = 1.6f;
        internal const float DrivingMargin = 1f;
        internal const float StartMargin = 3f;

        public int Count => _count;
        public int MaxGroup => _maxGroup;
        public float TrunkSize => _trunkSize;
        public float Height => _height;
        public int Seed => _seed;
    }
}
