using AbilityStudio.Model;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Workshop enemy settings. Size, health and count are sampled on spawn or scene start.</summary>
    [TuningGroup("战斗原型敌人", 5)]
    public sealed class EnemyDefinition : MonsterDefinition
    {
        public enum Strategy { Basic, Swarm, Tank }

        [SerializeField, TuningLabel("名称")] private string _title;
        [SerializeField, TuningLabel("寻敌策略")] private Strategy _strategy;
        [SerializeField, Min(0), TuningLabel("数量（下次 Play）")] private int _count;
        [SerializeField, Min(0), TuningLabel("仇恨锁定秒数")] private float _lockSeconds = 2f;
        [SerializeField, Min(0), TuningLabel("停止命中多久可转移")] private float _quietSeconds = 1.5f;
        [SerializeField, TuningLabel("免疫击退和拉拽")] private bool _immovable;
        [SerializeField, TuningLabel("攻击技能")] private SkillDefinition _skill;
        [SerializeField, Min(0), TuningLabel("前摇内追踪秒数")] private float _trackSeconds;
        [SerializeField, Min(0), TuningLabel("生效阶段前冲距离")] private float _travel;
        [SerializeField, Min(0), TuningLabel("玩家受击距离倍率")] private float _pushScale = 1f;
        [SerializeField, HideInInspector] private DropTable _drops;

        public string Title => _title;
        public Strategy Policy => _strategy;
        public int Count => _count;
        public float LockSeconds => _lockSeconds;
        public float QuietSeconds => _quietSeconds;
        public bool Immovable => _immovable;
        public SkillDefinition Skill => _skill;
        public float TrackSeconds => _trackSeconds;
        public float Travel => _travel;
        public float PushScale => _pushScale;
        public DropTable Drops => _drops;
    }
}
