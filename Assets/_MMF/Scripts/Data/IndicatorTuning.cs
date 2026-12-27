using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live settings for off-screen customer markers.</summary>
    [TuningGroup("屏幕边提示", 28)]
    public sealed class IndicatorTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("离餐车几格以内会提示"), Min(0f)] private float _radius = 30f;
        [SerializeField, TuningLabel("图标大小（像素）"), Min(1f)] private float _size = 44f;

        public float Radius => _radius;
        public float Size => _size;
    }
}
