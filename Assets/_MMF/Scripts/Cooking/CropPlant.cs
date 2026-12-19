using MMF.Data;
using UnityEngine;

namespace MMF.Cooking
{
    /// <summary>One fixed plant with a separate growth clock, shared by all harvesters.</summary>
    public sealed class CropPlant
    {
        public enum Stage { Seedling, Growing, Ripe, Abundant }

        private readonly IngredientTuning _tuning;
        private double _plantedAt;

        public ItemDefinition Item { get; }
        public Vector2 Position { get; }

        /// <summary>SerializedObject edits can replace inline crop records while the scene is running.</summary>
        public float HoldSeconds
        {
            get
            {
                foreach (var crop in _tuning.Vegetables)
                    if (crop.Item == Item) return crop.HoldSeconds;
                return _initialHoldSeconds;
            }
        }

        private readonly float _initialHoldSeconds;

        public CropPlant(IngredientTuning tuning, IngredientTuning.Vegetable crop, Vector2 position, double now)
        {
            _tuning = tuning;
            Item = crop.Item;
            _initialHoldSeconds = crop.HoldSeconds;
            Position = position;
            _plantedAt = now;
        }

        /// <summary>Reads live thresholds, including after a designer edit during Play.</summary>
        public Stage StageAt(double now)
        {
            double age = now - _plantedAt;
            if (age < _tuning.SeedlingSeconds) return Stage.Seedling;
            if (age < _tuning.RipeSeconds) return Stage.Growing;
            return age < _tuning.AbundantSeconds ? Stage.Ripe : Stage.Abundant;
        }

        /// <summary>Returns zero before maturity.</summary>
        public int YieldAt(double now)
        {
            switch (StageAt(now))
            {
                case Stage.Ripe: return _tuning.Yield;
                case Stage.Abundant: return _tuning.AbundantYield;
                default: return 0;
            }
        }

        /// <summary>Commits only a complete interaction in this growth cycle, before any drops spawn.</summary>
        public int Harvest(double startedAt, double now, Vector2 player)
        {
            if (startedAt < _plantedAt || now - startedAt < HoldSeconds ||
                (player - Position).sqrMagnitude > _tuning.Reach * _tuning.Reach) return 0;
            int count = YieldAt(now);
            if (count > 0) _plantedAt = now;
            return count;
        }
    }
}
