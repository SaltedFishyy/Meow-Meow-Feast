using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live dining duration and serving distance.</summary>
    [TuningGroup("餐桌", 18)]
    public sealed class DiningTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("整桌吃一份菜要几秒"), Min(0f)] private float _eatSeconds = 4f;
        [SerializeField, TuningLabel("多近能上菜（格，从餐桌边算）"), Min(0f)] private float _serveRange = 1f;

        public float EatSeconds => _eatSeconds;
        public float ServeRange => _serveRange;
    }
}
