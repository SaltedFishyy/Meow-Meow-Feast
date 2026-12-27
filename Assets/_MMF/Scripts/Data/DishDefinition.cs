using System;
using System.Collections.Generic;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Serving effects and ingredients for one dish.</summary>
    [TuningGroup("菜谱", 19)]
    public sealed class DishDefinition : ScriptableObject
    {
        public enum DishKind
        {
            [InspectorName("小食")] Snack,
            [InspectorName("主餐")] Main
        }

        [Flags]
        public enum Tags
        {
            [InspectorName("无")] None = 0,
            [InspectorName("肉")] Meat = 1,
            [InspectorName("菌")] Mushroom = 2,
            [InspectorName("煎")] Fried = 4,
            [InspectorName("汤")] Soup = 8
        }

        [SerializeField, TuningLabel("菜名")] private string _displayName = "";
        [SerializeField, TuningLabel("能分几份"), Min(1)] private int _portions = 1;
        [SerializeField, TuningLabel("类型")] private DishKind _kind = DishKind.Snack;
        [SerializeField, TuningLabel("让进度停几秒"), Min(0f)] private float _pauseSeconds = 0f;
        [SerializeField, TuningLabel("加多少进度"), Range(0f, 100f)] private float _progressGain = 0f;
        [SerializeField, TuningLabel("标签")] private Tags _tags = Tags.None;
        [SerializeField, TuningLabel("汤锅食材")] private List<ItemDefinition> _ingredients = new();

        public string DisplayName => _displayName;
        public int Portions => _portions;
        public DishKind Kind => _kind;
        public float PauseSeconds => _pauseSeconds;
        public float ProgressGain => _progressGain;
        public Tags DishTags => _tags;
        public IReadOnlyList<ItemDefinition> Ingredients => _ingredients;
    }
}
