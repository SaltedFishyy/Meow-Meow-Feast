using UnityEngine;

namespace MMF.Data
{
    /// <summary>Shared truck health and layout tuning.</summary>
    [TuningGroup("餐车", 10)]
    public sealed class TruckTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("餐车最多几滴血（下次 Play 生效）"), Min(1)] private int _maxHealth = 100;

        [SerializeField, TuningLabel("车长（左右，下次 Play 生效）"), Min(4f)] private float _length = 12f;
        [SerializeField, TuningLabel("车宽（上下，下次 Play 生效）"), Min(3f)] private float _width = 7f;
        [SerializeField, TuningLabel("门宽（下次 Play 生效）"), Min(1.02f)] private float _doorWidth = 2f;
        [SerializeField, TuningLabel("车墙高度（下次 Play 生效）"), Min(0.01f)] private float _wallHeight = 1.5f;
        [SerializeField, TuningLabel("进车时前墙透明度（0 = 看不见）"), Range(0f, 1f)] private float _frontWallAlpha = 0.15f;
        [SerializeField, TuningLabel("前墙淡入淡出时间（秒）"), Min(0f)] private float _frontFadeSeconds = 0.3f;

        /// <summary>Wall height sampled at the start of Play.</summary>
        public float WallHeight => _wallHeight;
        /// <summary>Opacity of the near walls while inside.</summary>
        public float FrontWallAlpha => _frontWallAlpha;
        /// <summary>Duration of a full fade in either direction.</summary>
        public float FrontFadeSeconds => _frontFadeSeconds;

        [SerializeField, TuningLabel("驾驶室长（左右，下次 Play 生效）"), Min(3f)] private float _cabLength = 3f;
        [SerializeField, TuningLabel("驾驶室里面宽（上下，下次 Play 生效）"), Min(2f)] private float _cabWidth = 4f;
        [SerializeField, TuningLabel("驾驶室墙高（厨房墙的几倍，下次 Play 生效）"), Range(0.1f, 1f)] private float _cabWallScale = 0.6f;

        /// <summary>Length added in front of the kitchen.</summary>
        public float CabLength => _cabLength;
        /// <summary>Requested clear width inside the cab.</summary>
        public float CabWidth => _cabWidth;
        /// <summary>Cab wall height relative to the kitchen walls.</summary>
        public float CabWallScale => _cabWallScale;

        /// <summary>Horizontal exterior length sampled at the start of Play.</summary>
        public float Length => _length;
        /// <summary>Vertical exterior width sampled at the start of Play.</summary>
        public float Width => _width;
        /// <summary>Width of both door openings sampled at the start of Play.</summary>
        public float DoorWidth => _doorWidth;

        /// <summary>Full health sampled at the start of Play.</summary>
        public int MaxHealth => _maxHealth;
    }
}
