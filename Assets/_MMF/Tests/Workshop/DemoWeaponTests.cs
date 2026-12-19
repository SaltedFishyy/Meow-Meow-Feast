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

        // Open a private copy to exercise the actual truck bounds and monster death path.
        // Edit mode does not run the scene lifecycle, so activate only the required adapters.
        [TestCase(false)]
        [TestCase(true)]
        public void ForkInIsolatedPrototype(bool inside)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/_MMF/Scenes/Prototype.unity");
            MMF.Combat.Monster monster = null;
            MMF.Combat.MonsterSkillTarget target = null;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            void Lifecycle(Component component, string method) => component.GetType().GetMethod(method, flags).Invoke(component, null);
            try
            {
                var roots = scene.GetRootGameObjects();
                T Find<T>() where T : Component => roots.SelectMany(go => go.GetComponentsInChildren<T>(true)).First();
                var truck = Find<MMF.Truck.TruckArea>();
                truck.RefreshLayout();
                var attack = Find<MMF.Combat.PlayerAttack>();
                var controller = attack.gameObject.AddComponent<MMF.Combat.WorkshopWeaponController>();
                typeof(MMF.Combat.WorkshopWeaponController).GetField("_attack", flags).SetValue(controller, attack);
                monster = Find<MMF.Combat.Monster>();
                monster.gameObject.SetActive(true);
                Lifecycle(monster, "Awake"); Lifecycle(monster, "OnEnable");
                target = monster.GetComponent<MMF.Combat.MonsterSkillTarget>();
                Lifecycle(target, "Awake"); Lifecycle(target, "OnEnable");
                int deaths = 0;
                monster.Died += _ => deaths++;
                var center = truck.transform.position;
                var outside = center + Vector3.up * (truck.InteriorRect.height + 2);
                controller.transform.position = inside ? center : outside;
                var origin = controller.Position;
                monster.transform.position = origin + Vector3.right * 4;
                _executor = new SkillExecutor(this, controller);
                Assert.That(target.IsAlive, Is.True);
                Assert.That(controller.Targets.Contains(target), Is.EqualTo(!inside));
                var skill = Load("Fork");
                Assert.That(_executor.TryCast(skill, controller, origin + _aim, 1, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Success));
                controller.transform.position = inside ? outside : center;
                Assert.That(controller.Targets.Contains(target), Is.EqualTo(inside));
                Tick(.4f);
                Assert.That(deaths, Is.EqualTo(inside ? 0 : 1));
                Assert.That(target.IsAlive, Is.EqualTo(inside));
            }
            finally
            {
                if (target != null) Lifecycle(target, "OnDisable");
                if (monster != null) Lifecycle(monster, "OnDisable");
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private sealed class ForkWorld : ITargetProvider, ILaunchTargets
        {
            internal bool Inside;
            internal readonly List<ISkillTarget> Enemies = new();
            public IEnumerable<ISkillTarget> Targets => CaptureLaunchTargets();
            public IEnumerable<ISkillTarget> CaptureLaunchTargets() => Inside ? Array.Empty<ISkillTarget>() : Enemies;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ForkKeepsLaunchPermissionWhileRosterChanges(bool firedInside)
        {
            var world = new ForkWorld { Inside = firedInside };
            _executor = new SkillExecutor(this, world);
            _session = new SkillReleaseSession(_executor);
            Assert.That(_session.Press(Load("Fork"), this, _aim), Is.EqualTo(CastResult.Success));
            Tick(.081f);
            Assert.That(_executor.Projectiles.Count, Is.EqualTo(1));
            world.Inside = !firedInside;
            var newcomer = Add(4);
            world.Enemies.Add(newcomer);
            Tick(.3f);
            Assert.That(newcomer.CurrentHp, Is.EqualTo(firedInside ? 100 : 88));
        }

        [Test]
        public void ForkUsesLaunchPointerAndOneBufferedPress()
        {
            using var world = new AbilityStudio.Editor.PlaygroundSimulation();
            var skill = Load("Fork");
            world.Bind(skill);
            world.SetAim(world.Position + Vector3.up);
            Assert.That(world.Press(SkillKind.NormalAttack), Is.EqualTo(CastResult.Success));
            world.Tick(.07f);
            Assert.That(world.Executor.Projectiles, Is.Empty);
            world.SetAim(world.Position + Vector3.right);
            world.Tick(.011f);
            var shot = world.Executor.Projectiles.Single();
            Assert.That(shot.Direction, Is.EqualTo(Vector3.right));
            Assert.That(shot.Speed, Is.EqualTo(16));
            world.SetAim(world.Position + Vector3.down);
            world.Tick(.1f);
            Assert.That(shot.Position.x, Is.EqualTo(1.6f).Within(.001f));
            world.Tick(.33f);
            Assert.That(world.Press(SkillKind.NormalAttack), Is.EqualTo(CastResult.Buffered));
            Assert.That(world.Press(SkillKind.NormalAttack), Is.EqualTo(CastResult.OnCooldown));
            world.Tick(.1f);
            world.SetAim(world.Position + Vector3.left);
            world.Tick(.081f);
            Assert.That(world.Executor.Projectiles.Single().Direction, Is.EqualTo(Vector3.left));
        }

        [TestCase(0f, 14f, 8f, .3f, 2, 12f)]
        [TestCase(.4f, 19f, 10f, .45f, 4, 18.5f)]
        [TestCase(.8f, 24f, 12f, .6f, 6, 25f)]
        public void ForkScalesAndRoutesImpactFeedback(float hold, float speed, float range, float radius, int hits, float damage)
        {
            var skill = Load("Fork");
            var sounds = new List<string>();
            var feedback = new List<HitFeedbackRequest>();
            _executor.ProjectileSound += audio => sounds.Add(audio.Clip.name);
            _executor.FeedbackRequested += feedback.Add;
            for (int i = 1; i <= 7; i++) Add(i);
            Assert.That(_session.Press(skill, this, Vector3.up, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Charging));
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Busy));
            Assert.That(_session.MovementScale, Is.EqualTo(1));
            Tick(hold);
            bool full = hold >= .8f;
            if (full) Tick(.5f);
            Assert.That(_session.Release(_aim), Is.EqualTo(CastResult.Success));
            Assert.That(sounds, Is.EqualTo(full ? new[] { "ForkReady", "ForkThrow" } : new[] { "ForkThrow" }));
            var shot = _executor.Projectiles.Single();
            Assert.That(shot.Speed, Is.EqualTo(speed).Within(.001f));
            Assert.That(shot.OriginalRange, Is.EqualTo(range).Within(.001f));
            Assert.That(shot.Radius, Is.EqualTo(radius).Within(.001f));
            Assert.That(_executor.CooldownRemaining(skill, this, SkillKind.SpecialAttack), Is.EqualTo(2.5f));
            Tick(.5f);
            for (int i = 0; i < 7; i++)
                Assert.That(_targets[i].CurrentHp, Is.EqualTo(i < hits ? 100 - damage : 100).Within(.001f));
            Assert.That(feedback.Count(f => f.Effect is CameraShakeFeedback), Is.EqualTo(full ? 1 : 0));
            Assert.That(feedback.Count(f => f.Effect is HitStopFeedback), Is.EqualTo(full ? 1 : 0));
            if (full)
            {
                var stop = feedback.Single(f => f.Effect is HitStopFeedback);
                Assert.That(stop.Target, Is.SameAs(_targets[0]));
                Assert.That(((HitStopFeedback)stop.Effect).Duration, Is.EqualTo(.04f));
            }
            var clips = feedback.Select(f => f.Effect).OfType<HitAudioFeedback>().Select(a => a.Clip.name);
            Assert.That(clips, Is.EqualTo(Enumerable.Repeat("ForkPierce", hits - 1).Append("ForkStop")));
        }

        [TestCase(SkillKind.NormalAttack)]
        [TestCase(SkillKind.SpecialAttack)]
        public void ForkSkewersOnlyLethalHitsAndClearsPreview(SkillKind slot)
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            world.Bind(Load("Fork"));
            world.SetPracticeHealth(10);
            var first = world.AddDummy(world.Position + Vector3.right * 1.5f);
            var second = world.AddDummy(world.Position + Vector3.right * 2.5f);
            var live = world.AddDummy(world.Position + Vector3.right * 3.5f);
            live.SetPracticeHealth(100);
            world.SetAim(world.Position + Vector3.right * 9);
            world.Press(slot);
            if (world.IsCharging)
            {
                world.Tick(.81f); renderer.Feedback.DrawWeapons();
                world.Release();
            }
            else world.Tick(.081f);
            world.Tick(.21f);
            renderer.Feedback.DrawWeapons();
            SpriteRenderer[] Copies() => world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<SpriteRenderer>()).Where(s => s.name == "串烧残影").ToArray();
            Assert.That(first.IsAlive || second.IsAlive, Is.False);
            Assert.That(live.CurrentHp, Is.EqualTo(slot == SkillKind.NormalAttack ? 88 : 75));
            Assert.That(Copies().Length, Is.EqualTo(2));
            var copy = Copies()[0];
            float x = copy.transform.position.x;
            Assert.That(world.Root.GetComponents<AudioSource>().Any(a => a.clip != null && a.clip.name == "ForkPierce"), Is.True);
            world.Tick(.09f); renderer.Feedback.DrawWeapons();
            Assert.That(copy.transform.position.x, Is.GreaterThan(x));
            world.Tick(.5f); renderer.Feedback.DrawWeapons();
            world.Tick(.3f); renderer.Feedback.DrawWeapons();
            Assert.That(Copies(), Is.Empty);
            world.Reset();
            Assert.That(world.Root.GetComponents<AudioSource>().All(a => a.clip == null), Is.True);
        }

        [Test]
        public void ForkChargeCancelAndMissDoNotTriggerImpact()
        {
            var skill = Load("Fork");
            int impacts = 0, sounds = 0;
            _executor.ProjectileSound += _ => sounds++;
            _executor.FeedbackRequested += _ => impacts++;
            _session.Press(skill, this, _aim, SkillKind.SpecialAttack);
            Tick(.4f);
            _session.Cancel();
            Tick(.6f);
            Assert.That(sounds, Is.Zero);
            Assert.That(_executor.Projectiles, Is.Empty);
            Assert.That(_session.Press(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Charging));
            Tick(.81f);
            _session.Release(_aim);
            Tick(.6f);
            Assert.That(sounds, Is.EqualTo(2));
            Assert.That(impacts, Is.Zero);
        }

        [Test]
        public void ForkChargePortsCanBeDisconnectedIndependently()
        {
            var skill = UnityEngine.Object.Instantiate(Load("Fork"));
            try
            {
                var shot = (ProjectileAttack)skill.AttacksFor(SkillKind.SpecialAttack).Single();
                var pierce = skill.Responses.OfType<PierceResponse>().Single(p => skill.BindingSource(p.ModuleId, BindingRules.Projectile) == shot.ModuleId);
                var damage = new DamageEffect();
                skill.AddEffect(damage);
                Assert.That(BindingRules.CanConnect(skill, shot.ModuleId, damage.ModuleId, BindingRules.Targets), Is.True);
                Assert.That(BindingRules.CanConnect(skill, shot.ModuleId, damage.ModuleId, BindingRules.Targets, BindingRules.FullFirst), Is.False);
                skill.SetBinding(null, shot.ModuleId, BindingRules.Charge);
                Assert.That(SkillChargeGeometry.Ballistics(skill, shot, 0).speed, Is.EqualTo(24));
                Assert.That(SkillChargeGeometry.Pierces(skill, pierce, 0), Is.EqualTo(1));
                skill.SetBinding(null, pierce.ModuleId, BindingRules.Charge);
                Assert.That(SkillChargeGeometry.Pierces(skill, pierce, 0), Is.EqualTo(5));
                Assert.That(SkillValidator.Validate(skill), Is.Empty);
            }
            finally { UnityEngine.Object.DestroyImmediate(skill); }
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
            float untilReady = _executor.CooldownRemaining(skill, this);
            float buffer = skill.Attack.InputBuffer;
            Tick(untilReady - buffer - .01f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.OnCooldown));
            Tick(.02f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Buffered));
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.OnCooldown));
            Tick(buffer - .02f);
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
            _session.Press(skill, this, _aim);
            Tick(.47f);
            var target = Add(2.9f);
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
