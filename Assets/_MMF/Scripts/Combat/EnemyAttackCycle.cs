using System;
using MMF.Data;
using UnityEngine;
using Slot = MMF.Data.EnemyDefinition.Slot;

namespace MMF.Combat
{
    /// <summary>One committed attack and its two independent cooldowns, on the caller's clock.</summary>
    public sealed class EnemyAttackCycle
    {
        private readonly EnemyDefinition _data;
        private double _readyA, _readyB, _shared, _end;
        private float _recovery, _cooldown;
        public Slot Current { get; private set; }
        public bool Busy { get; private set; }
        public bool ChargingForward { get; private set; }
        public bool Rushing => ChargingForward && _data.Policy == EnemyDefinition.Strategy.Swarm;

        public EnemyAttackCycle(EnemyDefinition data) => _data = data;

        /// <summary>There is no fallback to a different attack while a slot is cooling down.</summary>
        public Slot? Select(float gap, double now)
        {
            if (gap > _data.RangeB && gap > _data.AttackRange) return null;
            var slot = gap <= _data.AttackRange ? Slot.A : Slot.B;
            return Ready(slot, now) ? slot : null;
        }

        public bool Ready(Slot slot, double now) => !Busy && now >= _shared &&
            now >= (slot == Slot.A ? _readyA : _readyB) && _data.AttackFor(slot)?.Attack != null;

        internal void Begin(Slot slot, double now)
        {
            var area = _data.AttackFor(slot).Attack;
            Current = slot;
            Busy = true;
            ChargingForward = slot == Slot.B && _data.Policy != EnemyDefinition.Strategy.Tank;
            _cooldown = area.Settings.Cooldown;
            _recovery = area.Recovery;
            _end = now + area.Windup + area.ActiveTime + _recovery;
        }

        /// <summary>Impact ends forward travel and starts recovery immediately.</summary>
        internal void Impact(double now)
        {
            if (!ChargingForward) return;
            ChargingForward = false;
            _end = Math.Min(_end, now + _recovery);
        }

        internal void Advance(double now)
        {
            if (Busy && now >= _end) Finish(_end);
        }

        internal void Interrupt(double now)
        {
            if (Busy) Finish(now);
        }

        private void Finish(double now)
        {
            Busy = ChargingForward = false;
            _shared = now + _data.AttackGap;
            if (Current == Slot.A) _readyA = now + _cooldown;
            else _readyB = now + _cooldown;
        }

        internal void Reset()
        {
            Busy = ChargingForward = false;
            _readyA = _readyB = _shared = 0;
        }

        /// <summary>Integrated constant speed or linear acceleration. Both finish at the graph distance.</summary>
        public static float TravelAt(float elapsed, float duration, float distance, float initialSpeed, bool accelerate)
        {
            if (duration <= 0) return 0;
            float t = Mathf.Clamp01(elapsed / duration);
            return accelerate ? t * (initialSpeed * duration * (1 - t) + distance * t) : distance * t;
        }
    }
}
