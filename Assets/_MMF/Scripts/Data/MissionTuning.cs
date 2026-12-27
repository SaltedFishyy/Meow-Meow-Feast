using UnityEngine;

namespace MMF.Data
{
    /// <summary>Mission settings sampled when the scene starts.</summary>
    [TuningGroup("任务", 13)]
    [CreateAssetMenu(menuName = "MMF/Mission Tuning", fileName = "MissionTuning")]
    public sealed class MissionTuning : ScriptableObject
    {
        [SerializeField, TuningLabel("救好几个顾客算完成（下次 Play 生效）"), Min(1)] private int _rescueGoal = 5;

        [SerializeField, TuningLabel("变丧尸几个算失败（下次 Play 生效）"), Min(1)] private int _turnedLimit = 3;

        /// <summary>Number of turned customers that ends the mission.</summary>
        public int TurnedLimit => _turnedLimit;

        /// <summary>Number of customers needed to complete the mission.</summary>
        public int RescueGoal => _rescueGoal;
    }
}
