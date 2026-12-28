using UnityEngine;

namespace MMF.Data
{
    /// <summary>Forest layout sampled once at the start of Play.</summary>
    [TuningGroup("森林", 25)]
    public sealed class ForestTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("小路宽度（下次 Play 生效）"), Min(0.01f)] private float _pathWidth = 2f;
        [SerializeField, TuningLabel("树丛大概多大（下次 Play 生效）"), Min(0.01f)] private float _thicketSize = 4.5f;
        [SerializeField, TuningLabel("树之间几格（下次 Play 生效）"), Min(0.01f)] private float _spacing = 1.5f;
        [SerializeField, TuningLabel("树的样子多高（下次 Play 生效）"), Min(0.01f)] private float _height = 3f;
        [SerializeField, TuningLabel("树的排法编号（下次 Play 生效）")] private int _seed = 1;

        public float PathWidth => _pathWidth;
        public float ThicketSize => _thicketSize;
        public float Spacing => _spacing;
        public float Height => _height;
        public int Seed => _seed;
    }
}
