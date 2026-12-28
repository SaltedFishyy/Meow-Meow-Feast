using UnityEngine;

namespace MMF.Data
{
    /// <summary>Starting cells sampled on the next Play.</summary>
    [TuningGroup("车内布局", 22)]
    public sealed class TruckLayoutTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("煎锅：左起第几格（0 = 最左，不在 Play 时马上看到）"), Min(0)] private int _fryingX = 0;
        [SerializeField, TuningLabel("煎锅：上起第几格（0 = 最上，不在 Play 时马上看到）"), Min(0)] private int _fryingY = 0;
        [SerializeField, TuningLabel("汤锅：左起第几格（0 = 最左，不在 Play 时马上看到）"), Min(0)] private int _soupX = 0;
        [SerializeField, TuningLabel("汤锅：上起第几格（0 = 最上，不在 Play 时马上看到）"), Min(0)] private int _soupY = 5;
        [SerializeField, TuningLabel("餐桌（左上角那格）：左起第几格（0 = 最左，不在 Play 时马上看到）"), Min(0)] private int _tableX = 8;
        [SerializeField, TuningLabel("餐桌（左上角那格）：上起第几格（0 = 最上，不在 Play 时马上看到）"), Min(0)] private int _tableY = 2;

        [SerializeField, TuningLabel("驾驶座：驾驶室里左起第几格（0 = 最左，不在 Play 时马上看到）"), Min(0)] private int _driverX = 1;
        [SerializeField, TuningLabel("驾驶座：驾驶室里上起第几格（0 = 最上，不在 Play 时马上看到）"), Min(0)] private int _driverY = 1;

        public Vector2Int Driver => new Vector2Int(_driverX, _driverY);
        public Vector2Int Frying => new Vector2Int(_fryingX, _fryingY);
        public Vector2Int Soup => new Vector2Int(_soupX, _soupY);
        public Vector2Int Table => new Vector2Int(_tableX, _tableY);
    }
}
