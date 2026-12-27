using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live dimensions and outdoor view of the large map.</summary>
    [TuningGroup("大地图", 23)]
    public sealed class WorldTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("地图宽"), Min(1f)] private float _width = 120f;
        [SerializeField, TuningLabel("地图高"), Min(1f)] private float _height = 50f;
        [SerializeField, TuningLabel("车外镜头大小（越大看得越远）"), Min(0.01f)] private float _outsideSize = 11f;

        /// <summary>Map width in world units.</summary>
        public float Width => _width;
        /// <summary>Map height in world units.</summary>
        public float Height => _height;
        /// <summary>Outdoor half-height on the ground plane.</summary>
        public float OutsideSize => _outsideSize;
    }
}
