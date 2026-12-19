using System;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Raw ingredient definitions. Each vegetable also defines its primary growing area.</summary>
    [TuningGroup("食材与采集", 8)]
    public sealed class IngredientTuning : ScriptableObject
    {
        public enum Rarity
        {
            [InspectorName("普通")] Common,
            [InspectorName("少见")] Uncommon,
            [InspectorName("稀有")] Rare
        }

        public enum Trait
        {
            [InspectorName("元素 · 恢复")] Recovery,
            [InspectorName("元素 · 火焰")] Fire,
            [InspectorName("元素 · 冰霜")] Frost,
            [InspectorName("形态 · 范围")] Area,
            [InspectorName("形态 · 多重")] Multiple,
            [InspectorName("强化 · 强度")] Strength
        }

        [Serializable]
        public sealed class Meat
        {
            [SerializeField, TuningLabel("肉类")] private ItemDefinition _item;
            [SerializeField, TuningLabel("稀有度")] private Rarity _rarity;
            [SerializeField, Min(0), TuningLabel("基础 Cure")] private int _cure;
        }

        [Serializable]
        public sealed class Vegetable
        {
            [SerializeField, TuningLabel("主作物（下次 Play）")] private ItemDefinition _item;
            [SerializeField, TuningLabel("稀有度")] private Rarity _rarity;
            [SerializeField, TuningLabel("特性")] private Trait _trait;
            [SerializeField, Min(0), TuningLabel("采集秒数（0 为点按）")] private float _holdSeconds;
            [SerializeField, TuningLabel("区域 0～1（下次 Play）")]
            [Tooltip("按地图宽高归一化，左下角为原点。X、Y 是区域左下角，W、H 是宽高。")]
            private Rect _region;
            [SerializeField, Min(1), TuningLabel("主作物株数（下次 Play）")] private int _count;
            [SerializeField, TuningLabel("随机副作物池（下次 Play）")] private ItemDefinition[] _neighbors;

            public ItemDefinition Item => _item;
            public float HoldSeconds => _holdSeconds;
            public Rect Region => _region;
            public int Count => _count;
            public ItemDefinition[] Neighbors => _neighbors;
        }

        [SerializeField, TuningLabel("肉类")] private Meat[] _meats;
        [SerializeField, TuningLabel("蔬菜（增删下次 Play 生效）")] private Vegetable[] _vegetables;
        [SerializeField, Min(0.01f), TuningLabel("采集距离")] private float _reach = 1f;
        [SerializeField, Min(0.01f), TuningLabel("幼苗持续秒数")] private float _seedlingSeconds = 5f;
        [SerializeField, Min(0.01f), TuningLabel("生长到成熟所需秒数")] private float _growingSeconds = 5f;
        [SerializeField, Min(0.01f), TuningLabel("成熟到丰收所需秒数")] private float _bonusSeconds = 10f;
        [SerializeField, Min(1), TuningLabel("成熟产量")] private int _yield = 1;
        [SerializeField, Min(1), TuningLabel("丰收额外产量")] private int _extraYield = 1;
        [SerializeField, Min(0.1f), TuningLabel("植株间隔（下次 Play）")] private float _spacing = 1.5f;
        [SerializeField, Min(0.1f), TuningLabel("避让边界与出生点（下次 Play）")] private float _clearance = 1f;
        [SerializeField, Min(0), TuningLabel("每区副作物株数（下次 Play）")] private int _secondaryCount = 1;

        public Vegetable[] Vegetables => _vegetables;
        public float Reach => _reach;
        public float SeedlingSeconds => _seedlingSeconds;
        public float RipeSeconds => _seedlingSeconds + _growingSeconds;
        public float AbundantSeconds => RipeSeconds + _bonusSeconds;
        public int Yield => _yield;
        public int AbundantYield => _yield + _extraYield;
        public float Spacing => _spacing;
        public float Clearance => _clearance;
        public int SecondaryCount => _secondaryCount;
    }
}
