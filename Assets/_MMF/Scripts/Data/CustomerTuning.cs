using UnityEngine;

namespace MMF.Data
{
    /// <summary>Controls when customers may appear and how many can be active.</summary>
    [TuningGroup("顾客", 6)]
    public sealed class CustomerTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("开局有几个（只用于队友的测试场景）"), Min(0)] private int _initialCount = 1;
        [SerializeField, TuningLabel("每隔几秒来一个"), Min(0f)] private float _interval = 35f;
        [SerializeField, TuningLabel("场上最多几个（只用于队友的测试场景）"), Min(0)] private int _maxCount = 2;
        [SerializeField, TuningLabel("出现和走动时离餐车最近几格"), Min(0f)] private float _truckDistance = 3f;
        [SerializeField, TuningLabel("走到后停几秒"), Min(0f)] private float _wanderPause = 1f;

        [SerializeField, TuningLabel("打几下会晕"), Min(1)] private int _hitsToStun = 3;
        [SerializeField, TuningLabel("几秒内连着打中只算一下"), Min(0f)] private float _hitSpacing = 0.2f;

        [SerializeField, TuningLabel("连着吃小食，每次效果剩多少（0.5 = 减半）"), Range(0f, 1f)] private float _snackRepeat = 0.5f;
        [SerializeField, TuningLabel("吃到喜欢的菜，效果乘几"), Min(0f)] private float _favoriteMultiplier = 1.5f;
        [SerializeField, TuningLabel("爱心显示几秒"), Min(0f)] private float _heartSeconds = 1.5f;
        [SerializeField, TuningLabel("治愈后几秒消失"), Min(0f)] private float _purifySeconds = 1f;

        [SerializeField, TuningLabel("出现时的进度（0 变丧尸，100 治愈）"), Range(0f, 100f)] private float _startProgress = 50f;
        [SerializeField, TuningLabel("每秒往丧尸走多少"), Min(0f)] private float _turnPerSecond = 0.15f;

        /// <summary>Direct hits required to stun a customer.</summary>
        public int HitsToStun => _hitsToStun;

        /// <summary>Minimum seconds between counted hits.</summary>
        public float HitSpacing => _hitSpacing;

        /// <summary>Progress sampled when a customer appears.</summary>
        public float StartProgress => _startProgress;

        /// <summary>Progress lost per second while decay is active.</summary>
        public float TurnPerSecond => _turnPerSecond;

        /// <summary>Effect multiplier for successive snacks.</summary>
        public float SnackRepeat => _snackRepeat;

        /// <summary>Scales both pause and progress for a favorite dish.</summary>
        public float FavoriteMultiplier => _favoriteMultiplier;

        /// <summary>Seconds the favorite reaction remains visible.</summary>
        public float HeartSeconds => _heartSeconds;

        /// <summary>Time from cure to disappearance, in seconds.</summary>
        public float PurifySeconds => _purifySeconds;

        /// <summary>Customers created at run start (next Play).</summary>
        public int InitialCount => _initialCount;

        /// <summary>Minimum distance from the truck for new points.</summary>
        public float TruckDistance => _truckDistance;

        /// <summary>Seconds to rest after arrival.</summary>
        public float WanderPause => _wanderPause;

        /// <summary>Delay between later customers, in seconds.</summary>
        public float Interval => _interval;

        /// <summary>Maximum number of customers allowed on the field.</summary>
        public int MaxCount => _maxCount;
    }
}
