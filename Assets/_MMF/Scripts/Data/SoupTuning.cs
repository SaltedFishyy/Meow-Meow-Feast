using System.Collections.Generic;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live soup cooking settings and recipe references.</summary>
    [TuningGroup("汤锅", 20)]
    public sealed class SoupTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("最多放几样"), Min(1)] private int _maxIngredients = 3;
        [SerializeField, TuningLabel("不搅几秒煮好"), Min(0.01f)] private float _cookSeconds = 12f;
        [SerializeField, TuningLabel("一直搅几秒煮好"), Min(0.01f)] private float _stirredCookSeconds = 4f;
        [SerializeField, TuningLabel("煮好后几秒煮干"), Min(0f)] private float _burnSeconds = 6f;
        [SerializeField, TuningLabel("快煮干提前几秒提示"), Min(0f)] private float _burnWarningSeconds = 2f;
        [SerializeField, TuningLabel("每秒搅几圈算一直搅"), Min(0.01f)] private float _turnsPerSecond = 1f;
        [SerializeField, TuningLabel("能煮出的汤")] private List<ItemDefinition> _soups = new();
        [SerializeField, TuningLabel("对不上时的乱炖")] private ItemDefinition _stew = null;

        public int MaxIngredients => _maxIngredients;
        public float CookSeconds => _cookSeconds;
        public float StirredCookSeconds => _stirredCookSeconds;
        public float BurnSeconds => _burnSeconds;
        public float BurnWarningSeconds => _burnWarningSeconds;
        public float TurnsPerSecond => _turnsPerSecond;
        public IReadOnlyList<ItemDefinition> Soups => _soups;
        public ItemDefinition Stew => _stew;
    }
}
