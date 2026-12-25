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

        /// <summary>Seconds from pickup to regrowth.</summary>
        public float MushroomRegrow => _mushroomRegrow;
    }
}
