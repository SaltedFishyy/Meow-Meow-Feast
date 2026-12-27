using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live cooking scent settings.</summary>
    [TuningGroup("香味", 27)]
    public sealed class ScentTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("香味半径"), Min(0f)] private float _radius = 18f;
        [SerializeField, TuningLabel("闻到后走路速度"), Min(0f)] private float _speed = 1f;
        [SerializeField, TuningLabel("圈的透明度"), Range(0f, 1f)] private float _opacity = 0.12f;

        public float Radius => _radius;
        public float Speed => _speed;
        public float Opacity => _opacity;
    }
}
