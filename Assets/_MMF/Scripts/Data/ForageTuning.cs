using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live tuning for wild ingredients.</summary>
    [TuningGroup("野外食材", 17)]
    [CreateAssetMenu(menuName = "MMF/Forage Tuning")]
    public sealed class ForageTuning : ScriptableObject
    {
        [SerializeField, Min(0), TuningLabel("地图上一共几个蘑菇（下次 Play 生效）")]
        private int _mushroomCount = 8;
        [SerializeField, Min(0), TuningLabel("蘑菇点有几个（下次 Play 生效）")]
        private int _mushroomSpotCount = 24;
        [SerializeField, Min(0), TuningLabel("每块森林至少几个蘑菇点（下次 Play 生效）")]
        private int _minimumSpotsPerForest = 3;
        [SerializeField, Min(0f), TuningLabel("越深越多的程度（下次 Play 生效）")]
        private float _mushroomDepth = 2f;
        [SerializeField, Min(0f), TuningLabel("蘑菇点之间最近几格（下次 Play 生效）")]
        private float _spotSpacing = 3f;
        [SerializeField, TuningLabel("蘑菇的排法编号（下次 Play 生效）")]
        private int _mushroomSeed = 1;

        [SerializeField, Min(0f), TuningLabel("蘑菇摘掉后几秒再长出来")]
        private float _mushroomRegrow = 30f;

        [SerializeField, Min(0), TuningLabel("动物有几只（下次 Play 生效）")]
        private int _animalCount = 6;
        [SerializeField, Min(0f), TuningLabel("动物死后几秒再出现")]
        private float _animalRespawn = 15f;
        [SerializeField, Min(0f), TuningLabel("动物出现时离玩家最近几格")]
        private float _animalDistance = 6f;
        [SerializeField, Min(0f), TuningLabel("动物被打后逃跑几秒")]
        private float _fleeSeconds = 4f;
        [SerializeField, Min(0f), TuningLabel("动物逃跑速度")]
        private float _fleeSpeed = 3.5f;

        internal const float MushroomClearance = 1f;

        public int MushroomCount => _mushroomCount;
        public int MushroomSpotCount => _mushroomSpotCount;
        public int MinimumSpotsPerForest => _minimumSpotsPerForest;
        public float MushroomDepth => _mushroomDepth;
        public float MushroomSpacing => _spotSpacing;
        public int MushroomSeed => _mushroomSeed;
        public int AnimalCount => _animalCount;
        public float AnimalRespawn => _animalRespawn;
        public float AnimalDistance => _animalDistance;
        public float FleeSeconds => _fleeSeconds;
        public float FleeSpeed => _fleeSpeed;

        /// <summary>Seconds from pickup to regrowth.</summary>
        public float MushroomRegrow => _mushroomRegrow;
    }
}
