using UnityEngine;

namespace MMF.Data
{
    /// <summary>Forest layout sampled once at the start of Play.</summary>
    [TuningGroup("森林", 25)]
    public sealed class ForestTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("小路宽度（下次 Play 生效）"), Min(0.01f)] private float _pathWidth = 2f;
        [SerializeField, TuningLabel("树丛大概多大（下次 Play 生效）"), Min(0.01f)] private float _thicketSize = 4.5f;
        [SerializeField, TuningLabel("边上零散的一圈有多宽（下次 Play 生效）"), Min(0f)] private float _edgeWidth = 2.5f;
        [SerializeField, TuningLabel("零散的树隔几格（下次 Play 生效）"), Min(0.01f)] private float _edgeSpacing = 3f;
        [SerializeField, TuningLabel("越往里越密的程度（越大树丛长大越快，下次 Play 生效）"), Min(0f)] private float _density = 1f;
        [SerializeField, TuningLabel("单棵树碰撞大小（下次 Play 生效）")] private Vector2 _singleSize = new Vector2(0.8f, 0.6f);
        [SerializeField, TuningLabel("开局空地大小（下次 Play 生效）")] private Vector2 _clearingSize = new Vector2(28f, 18f);
        [SerializeField, TuningLabel("树之间几格（下次 Play 生效）"), Min(0.01f)] private float _spacing = 1.5f;
        [SerializeField, TuningLabel("树的样子多高（下次 Play 生效）"), Min(0.01f)] private float _height = 3f;
        [SerializeField, TuningLabel("树的排法编号（下次 Play 生效）")] private int _seed = 1;
        [SerializeField, TuningLabel("挡住玩家时树的透明度"), Range(0f, 1f)] private float _fadeAlpha = 0.35f;
        [SerializeField, TuningLabel("草原边上的草丛隔几格"), Min(0f)] private float _tuftSpacing = 1.2f;

        public float PathWidth => _pathWidth;
        public float ThicketSize => _thicketSize;
        public float EdgeWidth => _edgeWidth;
        public float EdgeSpacing => _edgeSpacing;
        public float Density => _density;
        public Vector2 SingleSize => _singleSize;
        public Vector2 ClearingSize => _clearingSize;
        public float Spacing => _spacing;
        public float Height => _height;
        public int Seed => _seed;
        public float FadeAlpha => _fadeAlpha;
        public float TuftSpacing => _tuftSpacing;
    }
}
