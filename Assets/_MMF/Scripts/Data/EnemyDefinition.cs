using AbilityStudio.Model;
using UnityEngine;

namespace MMF.Data
{
    /// <summary>Workshop enemy settings. Size, health and count are sampled on spawn or scene start.</summary>
    [TuningGroup("战斗原型敌人", 5)]
    public sealed class EnemyDefinition : MonsterDefinition
    {
        public enum Strategy { Basic, Swarm, Tank }
        public enum Slot { A, B }

        [SerializeField, TuningLabel("名称")] private string _title;
        [SerializeField, TuningLabel("寻敌策略")] private Strategy _strategy;
        [SerializeField, Min(0), TuningLabel("数量（下次 Play）")] private int _count;
        [SerializeField, Min(0), TuningLabel("仇恨锁定秒数")] private float _lockSeconds = 2f;
        [SerializeField, Min(0), TuningLabel("停止命中多久可转移")] private float _quietSeconds = 1.5f;
        [SerializeField, TuningLabel("免疫击退和拉拽")] private bool _immovable;
        [SerializeField, TuningLabel("技能 A（近身）")] private SkillDefinition _skill;
        [SerializeField, TuningLabel("技能 B（中距离）")] private SkillDefinition _skillB;
        [SerializeField, Min(0), TuningLabel("技能 B 距离上限")] private float _rangeB;
        [SerializeField, Min(0), TuningLabel("公共攻击间隔（秒）")] private float _attackGap = .35f;
        [SerializeField, TuningLabel("打车技能")] private Slot _truckSlot;
        [SerializeField, Min(0), TuningLabel("打车触发距离")] private float _truckRange;
        [SerializeField, Min(1), TuningLabel("每名玩家同时遭受冲撞上限")] private int _rushLimit = 2;
        [SerializeField, Min(0), TuningLabel("前摇闪烁次数（0 用默认值，经理 3 次，其余 2 次）")] private int _warningFlashes;
        [SerializeField, Min(0), TuningLabel("前摇内追踪秒数")] private float _trackSeconds;
        [SerializeField, Min(0), TuningLabel("技能 A 击退倍率")] private float _pushScale = 1f;
        [SerializeField, Min(0), TuningLabel("技能 B 击退倍率")] private float _pushScaleB;
        [SerializeField, HideInInspector] private bool _dualConfigured;
        [SerializeField, HideInInspector] private DropTable _drops;

        public string Title => _title;
        public Strategy Policy => _strategy;
        public int Count => _count;
        public float LockSeconds => _lockSeconds;
        public float QuietSeconds => _quietSeconds;
        public bool Immovable => _immovable;
        public SkillDefinition Skill => _skill;
        /// <summary>Zero keeps existing assets on their strategy's default warning rhythm.</summary>
        public int WarningFlashes => _warningFlashes > 0 ? _warningFlashes : (_strategy == Strategy.Tank ? 3 : 2);
        public float TrackSeconds => _trackSeconds;
        public SkillDefinition SkillB => _skillB;
        public float RangeB => _rangeB;
        public float AttackGap => _attackGap;
        public Slot TruckSlot => _truckSlot;
        public float TruckRange => _truckRange;
        public int RushLimit => _rushLimit;
        /// <summary>Skill and knockback come from the committed slot, even if the target moves.</summary>
        public SkillDefinition AttackFor(Slot slot) => slot == Slot.A ? _skill : _skillB;
        public float PushScaleFor(Slot slot) => slot == Slot.A ? _pushScale : _pushScaleB;
        public DropTable Drops => _drops;
    }
}
