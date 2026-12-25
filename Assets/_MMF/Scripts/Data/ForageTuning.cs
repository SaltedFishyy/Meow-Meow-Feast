using UnityEngine;

namespace MMF.Data
{
    /// <summary>Live tuning for wild ingredients.</summary>
    [TuningGroup("野外食材", 17)]
    [CreateAssetMenu(menuName = "MMF/Forage Tuning")]
    public sealed class ForageTuning : ScriptableObject
    {
        [SerializeField, Min(0f), TuningLabel("蘑菇摘掉后几秒再长出来")]
        private float _mushroomRegrow = 30f;

        [SerializeField, Min(0), TuningLabel("动物有几只（下次 Play 生效）")]
        private int _animalCount = 3;
        [SerializeField, Min(0f), TuningLabel("动物死后几秒再出现")]
        private float _animalRespawn = 30f;
        [SerializeField, Min(0f), TuningLabel("动物出现时离玩家最近几格")]
        private float _animalDistance = 6f;
        [SerializeField, Min(0f), TuningLabel("动物被打后逃跑几秒")]
        private float _fleeSeconds = 4f;
        [SerializeField, Min(0f), TuningLabel("动物逃跑速度")]
        private float _fleeSpeed = 3.5f;

        public int AnimalCount => _animalCount;
        public float AnimalRespawn => _animalRespawn;
        public float AnimalDistance => _animalDistance;
        public float FleeSeconds => _fleeSeconds;
        public float FleeSpeed => _fleeSpeed;

        /// <summary>Seconds from pickup to regrowth.</summary>
        public float MushroomRegrow => _mushroomRegrow;
    }
}
