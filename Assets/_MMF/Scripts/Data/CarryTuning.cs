using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live pickup distance and walking speed while carrying a customer.</summary>
    [TuningGroup("搬人", 15)]
    public sealed class CarryTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("多近能扛起顾客（格）"), Min(0f)] private float _pickupRange = 1f;
        [SerializeField, TuningLabel("扛着时走路速度倍率"), Range(0.05f, 1f)] private float _carrySpeed = 0.6f;

        [SerializeField, TuningLabel("多近能绑到座位上（格，从餐桌边算）"), Min(0f)] private float _seatRange = 1f;
        [SerializeField, TuningLabel("桌边几个座位（下次 Play 生效）"), Range(1, 4)] private int _seatCount = 4;

        /// <summary>Maximum distance from the dining area edge.</summary>
        public float SeatRange => _seatRange;

        /// <summary>Seats requested at the start of Play.</summary>
        public int SeatCount => _seatCount;

        /// <summary>Maximum distance in cells.</summary>
        public float PickupRange => _pickupRange;

        /// <summary>Walking speed factor while carrying.</summary>
        public float CarrySpeed => _carrySpeed;
    }
}
