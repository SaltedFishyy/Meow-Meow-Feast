using System;
using System.Collections.Generic;
using System.Linq;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests.Workshop
{
    public sealed class DemoWeaponTests : ISkillCaster, ISkillClock, ITargetProvider
    {
        private sealed class Target : ISkillTarget, IDamageable, ITrackedDisplaceable, IStatusReceiver
        {
            public Vector3 Position { get; set; }
            public float Radius => .1f;
            public int Team => 1;
            public bool IsAlive => CurrentHp > 0;
            public float CurrentHp { get; private set; } = 100;
            public float MaxHp => 100;
            public float Armor => 0;
            public float StunRemaining { get; private set; }
            public bool IsStunned => StunRemaining > 0;
            public Action Complete { get; private set; }
            public void ApplyDamage(float amount, ISkillCaster source) => CurrentHp -= amount;
            public void ApplyStun(float duration) => StunRemaining = duration;
            public void Displace(Vector3 delta, float duration) => Position += delta;
            public void DisplaceTracked(Vector3 delta, float duration, Action completed)
            {
                Displace(delta, duration);
                Complete = completed;
            }
        }

        public int Team => 0;
        public Vector3 Position => Vector3.zero;
        public Quaternion Rotation => Quaternion.identity;
        public double Time { get; private set; }
        public IEnumerable<ISkillTarget> Targets => _targets;
        private readonly List<Target> _targets = new();
        private readonly Vector3 _aim = Vector3.right * 10;
        private SkillExecutor _executor;
        private SkillReleaseSession _session;

        [SetUp]
        public void SetUp()
        {
            Time = 0;
            _targets.Clear();
            _executor = new SkillExecutor(this, this);
            _session = new SkillReleaseSession(_executor);
        }

        private Target Add(float x)
        {
            var target = new Target { Position = Vector3.right * x };
            _targets.Add(target);
            return target;
        }

        private void Tick(float seconds)
        {
            Time += seconds;
            _session.Tick(seconds);
            _executor.Tick(seconds);
        }

        private static SkillDefinition Load(string name)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/_MMF/Data/Weapons/Demo_" + name + ".asset");
            Assert.That(skill, Is.Not.Null);
            Assert.That(SkillValidator.Validate(skill), Is.Empty);
            Assert.That(skill.DualAttack, Is.True);
            return skill;
        }

        [Test]
        public void TongsHitLateEntrantOnceAndLockOnlyUntilRecovery()
        {
            var skill = Load("Tongs");
            var first = Add(1);
            var late = Add(6);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Success));
            Tick(.06f);
            Assert.That(first.CurrentHp, Is.EqualTo(100));
            Tick(.06f);
            late.Position = Vector3.right * 2;
            Tick(.04f);
            Assert.That(first.CurrentHp, Is.EqualTo(90));
            Assert.That(late.CurrentHp, Is.EqualTo(90));
            Tick(.1f);
            Assert.That(_session.Press(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Busy));
            Tick(.11f);
            Assert.That(_session.Press(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Charging));
            _session.Cancel();
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.OnCooldown));
            Tick(.3f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Success));
        }

        [Test]
        public void HookPullsNearestAndStunsOnlyOnCompletion()
        {
            var far = Add(6);
            var near = Add(4);
            _session.Press(Load("Tongs"), this, _aim, SkillKind.SpecialAttack);
            Assert.That(_session.MovementScale, Is.EqualTo(.5f));
            Tick(.5f);
            _session.Release(_aim);
            Tick(.05f);
            Assert.That(near.CurrentHp, Is.EqualTo(85));
            Assert.That(near.Position.x, Is.EqualTo(1.5f));
            Assert.That(far.CurrentHp, Is.EqualTo(100));
            Assert.That(near.IsStunned, Is.False);
            near.Complete();
            Assert.That(near.StunRemaining, Is.EqualTo(2));
        }

        [TestCase(SkillKind.NormalAttack, 3, 12)]
        [TestCase(SkillKind.SpecialAttack, 6, 25)]
        public void ForkPiercesBeyondFirstTarget(SkillKind slot, int hits, float damage)
        {
            for (int i = 1; i <= 7; i++) Add(i);
            _session.Press(Load("Fork"), this, _aim, slot);
            if (_session.IsCharging) { Tick(1.3f); _session.Release(_aim); }
            Tick(.16f);
            Tick(1);
            for (int i = 0; i < _targets.Count; i++)
                Assert.That(_targets[i].CurrentHp, Is.EqualTo(i < hits ? 100 - damage : 100).Within(.001f));
        }

        [Test]
        public void KnifeSingleHitSurvivesLongFrame()
        {
            var far = Add(1.4f);
            var near = Add(1);
            _session.Press(Load("Knife"), this, _aim);
            Tick(.12f);
            Assert.That(near.CurrentHp, Is.EqualTo(94));
            Assert.That(far.CurrentHp, Is.EqualTo(100));
        }

        [Test]
        public void BoardLocksMovementAndResetCancelsWindup()
        {
            var target = Add(-1);
            var skill = Load("ChoppingBoard");
            _session.Press(skill, this, _aim);
            Assert.That(_session.MovementScale, Is.Zero);
            _executor.Reset();
            Tick(1);
            Assert.That(target.CurrentHp, Is.EqualTo(100));
            Assert.That(_session.MovementScale, Is.EqualTo(1));
            _session.Press(skill, this, _aim);
            Tick(.61f);
            Assert.That(target.CurrentHp, Is.EqualTo(65));
            Assert.That(target.IsStunned, Is.True);
        }

        [TestCase(SkillKind.NormalAttack)]
        [TestCase(SkillKind.SpecialAttack)]
        public void PreviewAudioMatchesHit(SkillKind slot)
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            var skill = Load("ChoppingBoard");
            var area = skill.AttacksFor(slot).Single();
            var audio = skill.Effects.OfType<HitAudioFeedback>().Single(effect =>
                skill.BindingSource(effect.ModuleId, BindingRules.Targets) == area.ModuleId);
            world.Bind(skill);
            world.Press(slot);
            world.Tick(area.Windup + .01f);
            Assert.That(world.Root.GetComponents<AudioSource>(), Is.Empty, "A miss should be silent.");
            world.Reset();
            world.AddDummy(world.Position + Vector3.up);
            world.AddDummy(world.Position + Vector3.up * 2);
            world.Press(slot);
            world.Tick(area.Windup / 2);
            Assert.That(world.Root.GetComponents<AudioSource>(), Is.Empty, "Windup should be silent.");
            world.Tick(area.Windup / 2 + .01f);
            var voices = world.Root.GetComponents<AudioSource>();
            Assert.That(voices.Length, Is.EqualTo(1), "Group hits should play one first-hit sound.");
            var source = voices[0];
            Assert.That(source.clip, Is.Not.Null);
            Assert.That(source.clip, Is.SameAs(audio.Clip));
            Assert.That(source.volume, Is.EqualTo(audio.Volume).Within(.001f));
            Assert.That(source.pitch, Is.EqualTo(audio.Pitch).Within(.001f));
            Assert.That(source.spatialBlend, Is.Zero);
            Assert.That(world.Root.GetComponentsInChildren<AudioListener>(), Is.Empty);
            world.Reset();
            Assert.That(source.isPlaying, Is.False);
            Assert.That(source.clip, Is.Null);
        }

        [Test]
        public void BoardBResumesMovementBeforeCooldownAndBuffersOnlyOnePress()
        {
            var skill = Load("ChoppingBoard");
            var target = Add(1);
            int starts = 0;
            _executor.AttackStarted += (_, _, _) => starts++;
            _session.Press(skill, this, _aim);
            Tick(.19f);
            Assert.That(target.CurrentHp, Is.EqualTo(100));
            Tick(.02f);
            Assert.That(target.CurrentHp, Is.EqualTo(65));
            Assert.That(target.Position.x, Is.EqualTo(1));
            Tick(.33f);
            Assert.That(_session.MovementScale, Is.Zero);
            Tick(.02f);
            Assert.That(_session.MovementScale, Is.EqualTo(1));
            Tick(.61f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.OnCooldown));
            Tick(.02f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Buffered));
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.OnCooldown));
            Tick(.1f);
            Assert.That(starts, Is.EqualTo(1));
            Tick(.02f);
            Assert.That(starts, Is.EqualTo(2));
            Tick(.21f);
            Assert.That(target.CurrentHp, Is.EqualTo(30));
            Assert.That(_session.Buffered, Is.False);
        }

        [Test]
        public void LethalSlamLaunchesEachVictimButShakesAndStopsOnce()
        {
            var one = Add(1);
            var two = Add(-1);
            one.ApplyDamage(90, this); two.ApplyDamage(90, this);
            var skill = Load("ChoppingBoard");
            int launches = 0, shakes = 0, stops = 0;
            _executor.FeedbackRequested += hit =>
            {
                if (hit.Effect is LaunchFeedback)
                {
                    launches++;
                    Assert.That(hit.Target.IsAlive, Is.False);
                    Assert.That(hit.Knockback.x, Is.EqualTo(hit.Position.x * 1.5f).Within(.001f));
                }
                if (hit.Effect is CameraShakeFeedback) shakes++;
                if (hit.Effect is HitStopFeedback) stops++;
            };
            _session.Press(skill, this, _aim);
            Tick(.21f); Tick(.05f);
            Assert.That((launches, shakes, stops), Is.EqualTo((2, 1, 1)));
            _executor.Reset();
            _session.Press(skill, this, _aim);
            Tick(.21f);
            Assert.That((launches, shakes, stops), Is.EqualTo((2, 1, 1)));
        }

        [Test]
        public void PushKeepsAimAndOnlyStunsTheTip()
        {
            var near = Add(.6f); near.Position += Vector3.up;
            var far = Add(2.5f); far.Position += Vector3.down;
            var skill = Load("ChoppingBoard");
            _session.Press(skill, this, _aim, SkillKind.SpecialAttack);
            Tick(.11f);
            Assert.That(near.Position, Is.EqualTo(new Vector3(3.6f, 1, 0)));
            Assert.That(far.Position, Is.EqualTo(new Vector3(5.5f, -1, 0)));
            Assert.That(near.IsStunned, Is.False);
            Assert.That(far.IsStunned, Is.True);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void QueuedPushIsDiscardedByResetOrCancel(bool reset)
        {
            var skill = Load("ChoppingBoard");
            var target = Add(2.9f);
            _session.Press(skill, this, _aim);
            Tick(.47f);
            Assert.That(_session.Press(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Buffered));
            if (reset) _executor.Reset();
            else _session.Cancel();
            Tick(.15f); Tick(.2f);
            Assert.That(_session.Buffered, Is.False);
            Assert.That(target.CurrentHp, Is.EqualTo(100));
        }

        [TestCase("Knife", 1f, 12, .21f)]
        [TestCase("ChoppingBoard", 2f, 10, .11f)]
        public void SecondaryHitsGroupAfterWindup(string name, float distance, float damage, float wait)
        {
            var one = Add(distance);
            var two = Add(distance + .3f);
            _session.Press(Load(name), this, _aim, SkillKind.SpecialAttack);
            Assert.That(one.CurrentHp, Is.EqualTo(100));
            Tick(wait);
            Assert.That(one.CurrentHp, Is.EqualTo(100 - damage));
            Assert.That(two.CurrentHp, Is.EqualTo(100 - damage));
        }

        [Test]
        public void PanNormalHasShorterReachThanSpecial()
        {
            var near = Add(2);
            var far = Add(3.8f);
            _session.Press(Load("FryingPan"), this, _aim);
            Tick(.06f);
            Assert.That(near.CurrentHp, Is.EqualTo(90));
            Assert.That(far.CurrentHp, Is.EqualTo(100));
        }

        [Test]
        public void PanFullChargeHasIndependentCooldown()
        {
            var skill = Load("FryingPan");
            var target = Add(3.8f);
            _session.Press(skill, this, _aim, SkillKind.SpecialAttack);
            Tick(1);
            _session.Release(_aim);
            Assert.That(target.CurrentHp, Is.EqualTo(80));
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Success));
        }
    }
}
