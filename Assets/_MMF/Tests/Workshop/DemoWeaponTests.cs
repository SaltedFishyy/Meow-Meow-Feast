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

        [TestCase("ChoppingBoard")]
        [TestCase("Tongs")]
        [TestCase("Knife")]
        [TestCase("FryingPan")]
        public void CoverFiltersMeleeTargetsIndividually(string weapon)
        {
            _executor.Walls.Solids = new[] { new Rect(.5f, -.15f, .1f, .3f) };
            var hidden = Add(1);
            var exposed = Add(.4f);
            _executor.FeedbackRequested += hit => Assert.That(hit.Target, Is.Not.SameAs(hidden));
            Assert.That(_session.Press(Load(weapon), this, _aim), Is.EqualTo(CastResult.Success));
            Tick(.3f);
            Assert.That(exposed.CurrentHp, Is.LessThan(100));
            Assert.That(hidden.CurrentHp, Is.EqualTo(100));
            Assert.That(hidden.Position, Is.EqualTo(Vector3.right));
        }

        [Test]
        public void BoardStopsAtWallForBothLiveAndLethalTargets()
        {
            _executor.Walls.Solids = new[] { new Rect(1.5f, -2, .1f, 4) };
            var target = Add(1);
            target.ApplyDamage(90, this);
            var skill = Load("ChoppingBoard");
            float distance = -1;
            _executor.FeedbackRequested += hit => { if (hit.Effect is LaunchFeedback) distance = hit.Knockback.x; };
            _session.Press(skill, this, _aim);
            Tick(.3f);
            Assert.That(target.IsAlive, Is.False);
            Assert.That(distance, Is.EqualTo(.4f).Within(.001f));
            Tick(1);
            var live = Add(1);
            var hidden = Add(2.5f);
            _session.Press(skill, this, _aim, SkillKind.SpecialAttack);
            Tick(.11f);
            Assert.That(live.Position.x, Is.EqualTo(1.4f).Within(.001f));
            Assert.That(hidden.IsStunned, Is.False);
            Assert.That(hidden.CurrentHp, Is.EqualTo(100));
        }

        [Test]
        public void WallStopsPiercingForkAndItsSkewersInOneFrame()
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            world.Bind(Load("Fork"));
            world.SetPracticeHealth(10);
            var first = world.AddDummy(world.Position + Vector3.right * 1.5f);
            var behind = world.AddDummy(world.Position + Vector3.right * 3.5f);
            world.Executor.Walls.Solids = new[] { new Rect(3, world.Position.y - 1, .01f, 2) };
            world.SetAim(world.Position + _aim);
            world.Press(SkillKind.NormalAttack);
            world.Tick(.081f);
            var shot = world.Executor.Projectiles.Single();
            world.Tick(1);
            Assert.That(first.IsAlive, Is.False);
            Assert.That(behind.IsAlive, Is.True);
            Assert.That(shot.HitWall, Is.True);
            Assert.That(shot.Position.x, Is.EqualTo(3 - shot.Radius).Within(.001f));
            Assert.That(world.Executor.Projectiles, Is.Empty);
            renderer.Feedback.DrawWeapons();
            var copy = world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<SpriteRenderer>()).Single(s => s.name == "串烧残影");
            float x = copy.transform.position.x;
            world.Tick(.08f); renderer.Feedback.DrawWeapons();
            Assert.That(copy.transform.position.x, Is.EqualTo(x).Within(.001f));
            Assert.That(x, Is.LessThan(3));
        }

        [Test]
        public void DoorCentersAndSideWallsBlockInPrototype()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/_MMF/Scenes/Prototype.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                T Find<T>() where T : Component => roots.SelectMany(go => go.GetComponentsInChildren<T>(true)).First();
                var truck = Find<MMF.Truck.TruckArea>();
                var map = Find<MMF.Core.MapBounds>();
                truck.RefreshLayout();
                map.RefreshLayout();
                var walls = _executor.Walls;
                walls.Solids = truck.CombatWalls;
                walls.Arena = map.PlayableRect;
                // T022c removed the raised backpack wall: the lower wall sits on the map edge.
                Assert.That(map.PlayableRect.yMin, Is.EqualTo(map.WorldRect.yMin));
                var center = truck.transform.position;
                foreach (var dir in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right })
                {
                    float half = (dir.x == 0 ? truck.ExteriorRect.height : truck.ExteriorRect.width) / 2;
                    var outside = center + dir * (half + 1);
                    Assert.That(walls.Distance(outside, -dir, .3f), Is.EqualTo(.7f).Within(.001f));
                    Assert.That(walls.Blocked(center, outside), Is.True);
                    Assert.That(walls.Blocked(outside, center), Is.True);
                }
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MouseAreaAndOffsetProjectileCannotStartBehindCover(bool projectile)
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            try
            {
                skill.SetAttack(projectile ? (AttackModule)new ProjectileAttack { Range = 8, Speed = 10, Size = .1f }
                    : new CircleAttack { Radius = 1 });
                skill.Distance = 10;
                skill.BaseDamage = 10;
                if (projectile) skill.CastOriginOffset = Vector3.right * 2;
                _executor.Walls.Solids = new[] { new Rect(1, -1, .1f, 2) };
                var target = Add(4);
                Assert.That(_executor.TryCast(skill, this, target.Position), Is.EqualTo(CastResult.Success));
                Assert.That(_executor.Projectiles, Is.Empty);
                Tick(1);
                Assert.That(target.CurrentHp, Is.EqualTo(100));
            }
            finally { UnityEngine.Object.DestroyImmediate(skill); }
        }

        [Test]
        public void ReturnAndChainRespectCover()
        {
            var skill = ScriptableObject.CreateInstance<SkillDefinition>();
            try
            {
                skill.SetAttack(new ProjectileAttack { Range = 8, Speed = 10, Size = .1f });
                skill.Distance = 10;
                skill.BaseDamage = 10;
                foreach (var response in new HitResponseModule[] { new ChainResponse { Count = 1, Distance = 5 },
                    new ReturnResponse { SpeedMultiplier = 1 } })
                {
                    skill.AddResponse(response);
                    skill.SetBinding(skill.Attack.ModuleId, response.ModuleId, BindingRules.Projectile);
                }
                var first = Add(4);
                var behind = Add(4); behind.Position += Vector3.up * 2;
                _executor.Walls.Solids = new[] { new Rect(3, 1, 2, .1f) };
                Assert.That(_executor.TryCast(skill, this, _aim), Is.EqualTo(CastResult.Success));
                var shot = _executor.Projectiles.Single();
                Tick(.4f);
                Assert.That(shot.Returning, Is.True);
                Assert.That(first.CurrentHp, Is.LessThan(100));
                _executor.Walls.Solids = new[] { new Rect(2, -1, .1f, 2) };
                Tick(1);
                Assert.That(shot.HitWall, Is.True);
                Assert.That(shot.Position.x, Is.EqualTo(2.2f).Within(.001f));
                Assert.That(behind.CurrentHp, Is.EqualTo(100));
                Assert.That(_executor.Projectiles, Is.Empty);
            }
            finally { UnityEngine.Object.DestroyImmediate(skill); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PointBlankForkCanOnlyLaunchAwayFromCover(bool toward)
        {
            _executor.Walls.Solids = new[] { new Rect(.2f, -1, .1f, 2) };
            var behind = Add(.35f);
            var open = Add(-2);
            _session.Press(Load("Fork"), this, toward ? _aim : -_aim);
            Tick(.081f);
            Assert.That(_executor.Projectiles.Count, Is.EqualTo(toward ? 0 : 1));
            Tick(1);
            Assert.That(behind.CurrentHp, Is.EqualTo(100));
            Assert.That(open.CurrentHp, Is.EqualTo(toward ? 100 : 88));
        }

        [Test]
        public void FullChargeForkStopsAtPreviewBoundaryWithoutImpact()
        {
            using var world = new AbilityStudio.Editor.PlaygroundSimulation();
            world.Bind(Load("Fork"));
            world.SetAim(world.Position + Vector3.down * 10);
            world.Executor.FeedbackRequested += _ => Assert.Fail("A wall must not fire target effects.");
            world.Press(SkillKind.SpecialAttack);
            world.Tick(.81f);
            world.Release();
            var shot = world.Executor.Projectiles.Single();
            world.Tick(1);
            Assert.That(shot.HitWall, Is.True);
            Assert.That(shot.Position.y, Is.EqualTo(world.Executor.Walls.Arena.Value.yMin + shot.Radius).Within(.001f));
            Assert.That(world.Executor.Projectiles, Is.Empty);
        }

        [Test]
        public void SweptRadiusChecksCornersAndArenaEdges()
        {
            var walls = _executor.Walls;
            walls.Solids = new[] { new Rect(2, .4f, 1, 1) };
            Assert.That(walls.Distance(Vector2.zero, Vector2.right, .5f), Is.EqualTo(1.7f).Within(.001f));
            Assert.That(walls.Distance(Vector2.zero, Vector2.right, .3f), Is.EqualTo(float.PositiveInfinity));
            walls.Arena = new Rect(-5, -5, 10, 10);
            Assert.That(walls.Distance(Vector2.zero, Vector2.down, .6f), Is.EqualTo(4.4f).Within(.001f));
            Assert.That(walls.Distance(new Vector2(1.9f, 1), Vector2.left, .3f), Is.GreaterThan(5));
        }

        [TestCase(SkillKind.NormalAttack)]
        [TestCase(SkillKind.SpecialAttack)]
        public void CooldownClickUsesOnlyTheRequestedSlotAndNeverRepeatsAutomatically(SkillKind slot)
        {
            var skill = Load("Knife");
            var other = slot == SkillKind.NormalAttack ? SkillKind.SpecialAttack : SkillKind.NormalAttack;
            var clicks = new List<(Vector3 point, double until)>();
            _executor.CooldownHint += (point, until) => clicks.Add((point, until));
            _executor.ShowCooldownAt(skill, this, slot, _aim);
            Assert.That(_session.PressHeld(skill, this, _aim, slot), Is.EqualTo(CastResult.Success));
            _executor.ShowCooldownAt(skill, this, other, _aim);
            Assert.That(clicks, Is.Empty);
            Tick(.02f);
            _executor.ShowCooldownAt(skill, this, slot, Vector3.up);
            Assert.That(clicks.Single().point, Is.EqualTo(Vector3.up));
            Assert.That(clicks.Single().until, Is.EqualTo(Time + _executor.CooldownRemaining(skill, this, slot)).Within(.0001));
            Tick(.2f); Tick(.2f);
            Assert.That(clicks.Count, Is.EqualTo(1));
        }

        [Test]
        public void CooldownCountdownStaysAtClickAndReusesOneLabelUntilReady()
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            var skill = Load("Knife");
            world.Bind(skill);
            var camera = renderer.Camera;
            camera.orthographic = true; camera.orthographicSize = 9;
            TextMesh[] Labels() => world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<TextMesh>()).Where(text => text.name == "冷却提示").ToArray();
            var slot = SkillKind.SpecialAttack;
            world.SetAim(Vector3.right * 3);
            Assert.That(world.Press(slot), Is.EqualTo(CastResult.Success));
            world.Tick(.2f);
            world.Executor.ShowCooldownAt(skill, world, slot, world.Aim);
            renderer.Feedback.DrawWeapons();
            var label = Labels().Single();
            var anchor = camera.WorldToViewportPoint(label.transform.position);
            var click = camera.WorldToViewportPoint(world.Aim);
            Assert.That(anchor.x, Is.EqualTo(click.x).Within(.001f));
            Assert.That(anchor.y - click.y, Is.EqualTo(.05f).Within(.001f));
            Assert.That(label.text, Is.EqualTo("1.5s"));
            world.SetAim(Vector3.left * 3);
            camera.transform.position += Vector3.right;
            world.Tick(.4f); renderer.Feedback.DrawWeapons();
            Assert.That(camera.WorldToViewportPoint(label.transform.position).x, Is.EqualTo(anchor.x).Within(.001f));
            Assert.That(label.text, Is.EqualTo("1.1s"));
            world.Executor.ShowCooldownAt(skill, world, slot, world.Aim);
            renderer.Feedback.DrawWeapons();
            Assert.That(Labels().Single(), Is.SameAs(label));
            Assert.That(camera.WorldToViewportPoint(label.transform.position).x, Is.LessThan(.5f));
            world.Tick(1.02f); renderer.Feedback.DrawWeapons();
            Assert.That(label.text, Is.EqualTo("0.1s"));
            world.Tick(.06f); renderer.Feedback.DrawWeapons();
            Assert.That(Labels(), Is.Empty);
        }

        [Test]
        public void CooldownHintPreservesBufferedPressAndClearsOnSwitchOrReset()
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            var skill = Load("Fork");
            world.Bind(skill);
            world.SetAim(world.Position + _aim);
            int LabelCount() => world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<TextMesh>()).Count(text => text.name == "冷却提示");
            world.Press(SkillKind.NormalAttack); world.Tick(.081f); world.Tick(.43f);
            world.Executor.ShowCooldownAt(skill, world, SkillKind.NormalAttack, world.Aim);
            Assert.That(world.Press(SkillKind.NormalAttack), Is.EqualTo(CastResult.Buffered));
            renderer.Feedback.DrawWeapons();
            Assert.That(LabelCount(), Is.EqualTo(1));
            world.Executor.ClearCooldownHint();
            Assert.That(LabelCount(), Is.Zero);
            world.Tick(.1f); world.Tick(.081f);
            Assert.That(world.Executor.Projectiles.Count, Is.EqualTo(1));
            world.Executor.ShowCooldownAt(skill, world, SkillKind.NormalAttack, world.Aim);
            renderer.Feedback.DrawWeapons();
            Assert.That(LabelCount(), Is.EqualTo(1));
            world.Reset();
            Assert.That(LabelCount(), Is.Zero);
        }

        [Test]
        public void TongsWallAndFrontBodyInterceptTheAimedTarget()
        {
            var skill = Load("Tongs");
            var back = Add(6);
            var front = Add(3); front.Position += Vector3.up * .08f;
            _executor.TryCast(skill, this, _aim, 1, SkillKind.SpecialAttack);
            Tick(.081f);
            Assert.That(back.CurrentHp, Is.EqualTo(100));
            Assert.That(front.CurrentHp, Is.EqualTo(80));
            _executor.Reset();
            _executor.Walls.Solids = new[] { new Rect(1, -2, .1f, 4) };
            _executor.TryCast(skill, this, _aim, 1, SkillKind.SpecialAttack);
            Tick(.081f);
            Assert.That((front.CurrentHp, back.CurrentHp), Is.EqualTo((80f, 100f)));
        }

        [Test]
        public void TongsHoldPausesDuringChargeAndResumesAfterReel()
        {
            using var world = new AbilityStudio.Editor.PlaygroundSimulation();
            world.Bind(Load("Tongs"));
            world.SetPracticeHealth(50);
            var victim = world.AddDummy(world.Position + Vector3.right * 5);
            world.SetAim(victim.Position);
            world.Press(SkillKind.NormalAttack);
            world.Tick(.27f);
            Assert.That(world.Press(SkillKind.SpecialAttack), Is.EqualTo(CastResult.Charging));
            world.Tick(.66f);
            Assert.That(world.Repeating, Is.True);
            world.Release();
            world.Tick(.081f);
            world.Tick(.30f); world.Tick(.01f); world.Tick(.081f);
            Assert.That(victim.CurrentHp, Is.Zero);
            world.StopRepeat();
        }

        [Test]
        public void TongsBoardOnlyAcceptsFrontDamageAndSuccessfulMarks()
        {
            var skill = Load("Tongs");
            var left = skill.AttacksFor(SkillKind.NormalAttack).Single();
            var crush = skill.Effects.OfType<CrushEffect>().Single();
            var mark = skill.Effects.OfType<GripMark>().Single();
            Assert.That(BindingRules.CanConnect(skill, left.ModuleId, crush.ModuleId, BindingRules.Targets, BindingRules.BodyTargets), Is.False);
            Assert.That(BindingRules.CanConnect(skill, left.ModuleId, mark.ModuleId, BindingRules.Targets), Is.False);
            Assert.That(skill.BindingSource(crush.ModuleId, BindingRules.Mark), Is.EqualTo(mark.ModuleId));
            Assert.That(skill.BindingOutput(crush.ModuleId, BindingRules.Targets), Is.EqualTo(BindingRules.TipTargets));
        }

        [Test]
        public void DamageNumbersAlsoTrackKnifeBleedOverkillAndReset()
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            world.Bind(Load("Knife"));
            world.SetPracticeHealth(9);
            var target = world.AddDummy(world.Position + Vector3.right * 1.4f);
            world.SetAim(target.Position);
            world.Press(SkillKind.NormalAttack);
            world.StopRepeat();
            world.Tick(.031f); renderer.Feedback.DrawWeapons();
            string[] Numbers() => world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<TextMesh>()).Where(s => s.name == "扣血").Select(s => s.text).ToArray();
            Assert.That(Numbers(), Is.EqualTo(new[] { "-6 HP" }));
            target.ApplyBleed(50, .1f, world);
            world.Tick(.11f); renderer.Feedback.DrawWeapons();
            Assert.That(Numbers(), Is.EquivalentTo(new[] { "-6 HP", "-3 HP" }));
            world.Reset();
            Assert.That(Numbers(), Is.Empty);
        }

        [Test]
        public void TongsOnPrototypeDumplingResolveDamageAndDieOnce()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/_MMF/Scenes/Prototype.unity");
            MMF.Combat.Monster monster = null;
            MMF.Combat.MonsterSkillTarget target = null;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            void Lifecycle(Component component, string method) => component.GetType().GetMethod(method, flags).Invoke(component, null);
            try
            {
                var roots = scene.GetRootGameObjects();
                monster = roots.SelectMany(go => go.GetComponentsInChildren<MMF.Combat.Monster>(true))
                    .First(m => m.name.StartsWith("Cursed Dumpling", StringComparison.Ordinal));
                monster.gameObject.SetActive(true);
                Lifecycle(monster, "Awake"); Lifecycle(monster, "OnEnable");
                target = monster.GetComponent<MMF.Combat.MonsterSkillTarget>();
                Lifecycle(target, "Awake"); Lifecycle(target, "OnEnable");
                var body = monster.GetComponent<Rigidbody2D>();
                monster.transform.position = Vector3.right * 5;
                body.position = Vector2.right * 5;
                var roster = new ListTargetProvider();
                roster.Add(target);
                _executor = new SkillExecutor(this, roster);
                _session = new SkillReleaseSession(_executor);
                int deaths = 0;
                monster.Died += _ => deaths++;
                var skill = Load("Tongs");
                Assert.That(target.CurrentHp, Is.EqualTo(50));
                _executor.TryCast(skill, this, _aim, 1, SkillKind.SpecialAttack);
                Tick(.081f);
                Assert.That(target.CurrentHp, Is.EqualTo(30));
                Assert.That(target.HeldBy, Is.Not.Null);
                // In edit mode the physics scene does not simulate MovePosition. Apply the queued displacement.
                var shove = typeof(MMF.Combat.Monster).GetField("_shove", flags);
                for (int i = 0; i < 32 && target.HeldBy != null; i++)
                {
                    Lifecycle(target, "FixedUpdate");
                    if (target.HeldBy != null)
                    {
                        Vector2 next = body.position + (Vector2)shove.GetValue(monster);
                        monster.transform.position = next;
                        body.position = next;
                    }
                    Tick(UnityEngine.Time.fixedDeltaTime);
                }
                Assert.That(target.Position.x, Is.EqualTo(1.8f).Within(.01f));
                Assert.That(target.IsStunned, Is.True);
                _session.Press(skill, this, _aim);
                Tick(.081f);
                Assert.That(target.CurrentHp, Is.Zero);
                Assert.That(deaths, Is.EqualTo(1));
            }
            finally
            {
                if (target != null) Lifecycle(target, "OnDisable");
                if (monster != null) Lifecycle(monster, "OnDisable");
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void TongsHitLateEntrantOnceAndLockOnlyUntilRecovery()
        {
            var skill = Load("Tongs");
            var first = Add(.8f);
            var late = Add(6);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Success));
            Tick(.06f);
            Assert.That(first.CurrentHp, Is.EqualTo(100));
            Tick(.03f);
            late.Position = Vector3.right * 2;
            Tick(.04f);
            Assert.That(first.CurrentHp, Is.EqualTo(90));
            Assert.That(late.CurrentHp, Is.EqualTo(85));
            Tick(.07f);
            Assert.That(_session.Press(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Busy));
            Tick(.06f);
            Assert.That(_session.Press(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Charging));
            _session.Cancel();
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.OnCooldown));
            Tick(.3f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Success));
        }

        [TestCase(0f, 4f, 1.2f, 10f, .8f, 20f)]
        [TestCase(.5f, 6f, 1.6f, 15f, 1f, 25f)]
        [TestCase(1f, 8f, 2f, 20f, 1.2f, 30f)]
        public void TongsChargeScalesBothAxesDamageStunAndOneTip(float ratio, float length, float width, float damage, float stun, float bonus)
        {
            var skill = Load("Tongs");
            var far = Add(length);
            var near = Add(length - 1);
            var side = Add(2);
            side.Position += Vector3.up * .55f;
            int shakes = 0;
            _executor.FeedbackRequested += hit => { if (hit.Effect is CameraShakeFeedback) shakes++; };
            _session.Press(skill, this, _aim, SkillKind.SpecialAttack);
            Assert.That(_session.MovementScale, Is.EqualTo(.7f));
            Tick(.65f * ratio);
            _session.Release(_aim);
            var hook = (LineThrustAttack)skill.AttacksFor(SkillKind.SpecialAttack).Single();
            Assert.That(SkillChargeGeometry.Length(skill, hook, ratio), Is.EqualTo(length).Within(.001f));
            Assert.That(SkillChargeGeometry.Width(skill, hook, ratio), Is.EqualTo(width).Within(.001f));
            Tick(.07f);
            Assert.That(near.CurrentHp, Is.EqualTo(100));
            Tick(.011f);
            Assert.That(near.CurrentHp, Is.EqualTo(100 - damage));
            Assert.That(near.Position.x, Is.EqualTo(1.8f).Within(.001f));
            Assert.That(far.CurrentHp, Is.EqualTo(100));
            Assert.That(side.CurrentHp, Is.EqualTo(100));
            Assert.That(near.IsStunned, Is.False);
            Tick(.2f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Buffered));
            Tick(.105f);
            Assert.That(_session.Buffered, Is.True);
            near.Complete();
            Assert.That(near.StunRemaining, Is.EqualTo(stun).Within(.001f));
            Tick(.01f); Tick(.081f);
            Assert.That(near.CurrentHp, Is.EqualTo(100 - damage - bonus));
            Assert.That(side.CurrentHp, Is.EqualTo(85));
            Assert.That(shakes, Is.EqualTo(1));
            Tick(.48f);
            _session.Press(skill, this, _aim);
            Tick(.081f);
            Assert.That(near.CurrentHp, Is.EqualTo(85 - damage - bonus));
            Assert.That(shakes, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TongsBlockedOrCancelledReturnDropsQueuedAttack(bool cancelled)
        {
            var skill = Load("Tongs");
            var target = Add(5);
            _executor.TryCast(skill, this, _aim, 1, SkillKind.SpecialAttack);
            Tick(.081f); Tick(.18f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Buffered));
            if (cancelled) _executor.CancelGrip(this);
            else target.Position += Vector3.right * .45f;
            target.Complete();
            Tick(.13f); Tick(.1f);
            Assert.That(target.CurrentHp, Is.EqualTo(80));
            Assert.That(target.IsStunned || _session.Buffered, Is.False);
        }

        [Test]
        public void TongsExpireAndNeverPushCloseGrabsOutward()
        {
            var target = Add(.8f);
            var skill = Load("Tongs");
            _executor.TryCast(skill, this, _aim, 1, SkillKind.SpecialAttack);
            Tick(.081f);
            Assert.That(target.Position.x, Is.EqualTo(.8f));
            target.Complete();
            target.Position = Vector3.right * 2;
            Tick(1.51f);
            _session.Press(skill, this, _aim); Tick(.081f);
            Assert.That(target.CurrentHp, Is.EqualTo(65));
        }

        [Test]
        public void TongsRepeatTracksAimAtEveryBiteAndStopsOnRelease()
        {
            using var world = new AbilityStudio.Editor.PlaygroundSimulation();
            world.Bind(Load("Tongs"));
            world.SetPracticeHealth(50);
            var a = world.AddDummy(world.Position + Vector3.right * 2);
            var b = world.AddDummy(world.Position + Vector3.left * 2);
            Assert.That(a.Radius, Is.EqualTo(.4f).Within(.001f));
            world.SetAim(b.Position);
            world.Press(SkillKind.NormalAttack);
            world.SetAim(a.Position);
            world.Tick(.081f);
            world.Tick(.48f);
            world.SetAim(b.Position);
            world.Tick(.081f); world.StopRepeat();
            world.Tick(.6f); world.Tick(.1f);
            Assert.That((a.CurrentHp, b.CurrentHp), Is.EqualTo((35f, 35f)));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TongsPreviewKeepsLethalGhostOrCrushesAfterFullCombo(bool lethalGrab)
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            world.Bind(Load("Tongs"));
            world.SetPracticeHealth(lethalGrab ? 12 : 50);
            var target = world.AddDummy(world.Position + Vector3.right * 7);
            world.SetAim(target.Position);
            world.Press(SkillKind.SpecialAttack);
            world.Tick(.66f);
            world.Release();
            world.SetAim(world.Position + Vector3.left * 8);
            world.Tick(.081f); renderer.Feedback.DrawWeapons();
            Assert.That(target.CurrentHp, Is.EqualTo(lethalGrab ? 0 : 30));
            string[] Numbers() => world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<TextMesh>()).Where(s => s.name == "扣血").Select(s => s.text).ToArray();
            Assert.That(Numbers(), Is.EqualTo(new[] { lethalGrab ? "-12 HP" : "-20 HP" }));
            if (!lethalGrab)
            {
                world.Tick(.16f);
                Assert.That(world.Press(SkillKind.NormalAttack), Is.EqualTo(CastResult.Buffered));
                world.StopRepeat();
                world.Tick(.15f); world.Tick(.02f);
                Assert.That(target.IsStunned, Is.True);
                world.Tick(.081f); renderer.Feedback.DrawWeapons();
                Assert.That(Numbers(), Does.Contain("-30 HP"));
            }
            Assert.That(target.IsAlive, Is.False);
            string label = lethalGrab ? "夹回残影" : "夹碎残影";
            SpriteRenderer[] Copies() => world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<SpriteRenderer>()).Where(s => s.name == label).ToArray();
            var ghost = Copies().Single();
            float x = ghost.transform.position.x;
            world.Tick(.16f); renderer.Feedback.DrawWeapons();
            if (lethalGrab) Assert.That(ghost.transform.position.x, Is.LessThan(x - 1));
            else Assert.That(ghost.transform.localScale.x, Is.LessThan(.1f));
            world.Tick(.8f); renderer.Feedback.DrawWeapons();
            Assert.That(Copies(), Is.Empty);
            Assert.That(Numbers(), Is.Empty);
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
                // Since T020 the scene builder already adds the controller (DisallowMultipleComponent).
                var controller = attack.GetComponent<MMF.Combat.WorkshopWeaponController>();
                if (controller == null) controller = attack.gameObject.AddComponent<MMF.Combat.WorkshopWeaponController>();
                typeof(MMF.Combat.WorkshopWeaponController).GetField("_attack", flags).SetValue(controller, attack);
                monster = Find<MMF.Combat.Monster>();
                monster.gameObject.SetActive(true);
                Lifecycle(monster, "Awake"); Lifecycle(monster, "OnEnable");
                target = monster.GetComponent<MMF.Combat.MonsterSkillTarget>();
                Lifecycle(target, "Awake"); Lifecycle(target, "OnEnable");
                // Exercise the lethal route independently of the current enemy health tuning.
                if (target.CurrentHp > 10) target.ApplyDamage(target.CurrentHp - 10, this);
                int deaths = 0;
                monster.Died += _ => deaths++;
                var center = truck.transform.position;
                var outside = center + Vector3.up * (truck.InteriorRect.height + 2);
                controller.transform.position = inside ? center : outside;
                var origin = controller.Position;
                monster.transform.position = origin + Vector3.right * 4;
                _executor = new SkillExecutor(this, controller);
                _executor.Walls.Solids = truck.CombatWalls;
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

        [TestCase(0, 12)]
        [TestCase(1, 13)]
        [TestCase(2, 14)]
        [TestCase(3, 16)]
        [TestCase(4, 18)]
        [TestCase(5, 20)]
        public void KnifeFinisherConsumesOnceAndScalesEveryTarget(int layers, int damage)
        {
            var skill = Load("Knife");
            var target = Add(1);
            int ready = 0;
            _executor.SwingSound += sound => { if (sound.Clip.name == "KnifeReady") ready++; };
            for (int i = 0; i < layers; ++i)
            {
                Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Success));
                Tick(.031f); Tick(.17f);
                Assert.That(target.CurrentHp, Is.EqualTo(100 - (i + 1) * 6));
            }
            Assert.That(ready, Is.EqualTo(layers == 5 ? 1 : 0));
            var other = Add(1.8f);
            var feedback = new List<HitFeedbackRequest>();
            _executor.FeedbackRequested += feedback.Add;
            Assert.That(_session.Press(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Success));
            var swing = _executor.PendingSwing(this);
            var sweep = (ConeAttack)skill.AttacksFor(SkillKind.SpecialAttack).Single();
            Assert.That(swing.Range, Is.EqualTo(sweep.Range + .1f * layers).Within(.001f));
            Assert.That(swing.Angle, Is.EqualTo(150 + 6 * layers).Within(.001f));
            Tick(.11f);
            Assert.That(_executor.ComboHits(this, skill), Is.EqualTo(layers));
            Assert.That(feedback, Is.Empty);
            Tick(.011f);
            Assert.That(_executor.ComboHits(this, skill), Is.Zero);
            Assert.That(target.CurrentHp, Is.EqualTo(100 - layers * 6 - damage));
            Assert.That(other.CurrentHp, Is.EqualTo(100 - damage));
            Assert.That(other.Position.x, Is.EqualTo(2.1f + .06f * layers).Within(.001f));
            Assert.That(feedback.Count(h => h.Effect is CameraShakeFeedback), Is.EqualTo(layers == 5 ? 1 : 0));
            Assert.That(feedback.Count(h => h.Effect is HitStopFeedback), Is.EqualTo(1));
            Assert.That(feedback.Count(h => h.Effect is HitAudioFeedback), Is.EqualTo(1));
            Assert.That(other.IsStunned, Is.False);
        }

        [Test]
        public void KnifeReaimsEachCutAcrossTargetsAndStopsOnRelease()
        {
            using var world = new AbilityStudio.Editor.PlaygroundSimulation();
            var skill = Load("Knife");
            world.Bind(skill);
            world.SetPracticeHealth(50);
            var a = world.AddDummy(world.Position + Vector3.right * 1.5f);
            var b = world.AddDummy(world.Position + Vector3.left * 1.5f);
            Assert.That(a.Radius, Is.EqualTo(.4f).Within(.001f));
            world.SetAim(b.Position);
            world.Press(SkillKind.NormalAttack);
            world.SetAim(a.Position);
            world.Tick(.031f);
            Assert.That(a.CurrentHp, Is.EqualTo(44));
            Assert.That(a.FlashRemaining, Is.Positive);
            world.Tick(.17f);
            world.SetAim(b.Position);
            world.Tick(.031f);
            Assert.That(b.CurrentHp, Is.EqualTo(44));
            Assert.That(world.Executor.ComboHits(world, skill), Is.EqualTo(2));
            world.StopRepeat();
            world.Tick(.21f); world.Tick(.1f);
            Assert.That(b.CurrentHp, Is.EqualTo(44));
            Assert.That(a.Position.x, Is.EqualTo(1.55f).Within(.001f));
            world.Tick(1);
            Assert.That(world.Executor.ComboHits(world, skill), Is.Zero);
        }

        [Test]
        public void KnifePrefersAimAndDoesNotBuildThroughCoverOrAfterUnequip()
        {
            var skill = Load("Knife");
            var side = Add(1); side.Position += Vector3.up * .45f;
            var aimed = Add(1.6f);
            _session.Press(skill, this, _aim);
            Tick(.04f);
            Assert.That(side.CurrentHp, Is.EqualTo(100));
            Assert.That(aimed.CurrentHp, Is.EqualTo(94));
            Tick(.17f);
            _executor.Walls.Solids = new[] { new Rect(.5f, -1, .1f, 2) };
            _session.Press(skill, this, _aim);
            Tick(.21f);
            Assert.That(_executor.ComboHits(this, skill), Is.EqualTo(1));
            _session.Press(skill, this, _aim, SkillKind.SpecialAttack);
            Tick(.18f);
            Assert.That(_executor.ComboHits(this, skill), Is.Zero);
            _executor.Walls.Solids = Array.Empty<Rect>();
            _session.Press(skill, this, _aim);
            _executor.ClearCombo(this);
            Tick(.04f);
            Assert.That(_executor.ComboHits(this, skill), Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KnifePreviewSlicesIntoTwoComplementaryHalves(bool finisher)
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            var skill = Load("Knife");
            world.Bind(skill);
            world.SetPracticeHealth(finisher ? 50 : 6);
            var enemy = world.AddDummy(world.Position + Vector3.right * 1.3f + Vector3.up * .3f);
            world.SetAim(enemy.Position);
            var sounds = new List<string>();
            world.Executor.FeedbackRequested += hit => { if (hit.Effect is HitAudioFeedback audio) sounds.Add(audio.Clip.name); };
            world.Press(SkillKind.NormalAttack);
            world.Tick(.031f);
            renderer.Feedback.DrawWeapons();
            if (finisher)
            {
                for (int i = 1; i < 5; ++i)
                {
                    world.Tick(.17f); world.Tick(.031f);
                    renderer.Feedback.DrawWeapons();
                }
                Assert.That(enemy.CurrentHp, Is.EqualTo(20));
                Assert.That(sounds.Distinct().Count(), Is.EqualTo(3));
                Assert.That(world.Press(SkillKind.SpecialAttack), Is.EqualTo(CastResult.Buffered));
                world.Tick(.071f);
                world.Tick(.121f);
                Assert.That(sounds.Last(), Is.EqualTo("KnifeFinish"));
                Assert.That(world.Executor.ComboHits(world, skill), Is.Zero);
            }
            world.StopRepeat();
            Assert.That(enemy.IsAlive, Is.False);
            world.Tick(.04f); renderer.Feedback.DrawWeapons();
            MeshFilter[] Halves() => world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<MeshFilter>()).Where(s => s.name == "致死切片").ToArray();
            var pieces = Halves();
            Assert.That(pieces.Length, Is.EqualTo(2));
            var camera = renderer.Camera.transform;
            Vector2 tangent = camera.InverseTransformDirection(Vector3.Cross(world.Aim - world.Position, Vector3.forward));
            Vector2 normal = new Vector2(-tangent.y, tangent.x).normalized;
            float previous = 0;
            Assert.That(Vector3.Distance(pieces[0].transform.position, pieces[1].transform.position), Is.GreaterThan(.05f));
            foreach (var piece in pieces)
            {
                var vertices = piece.sharedMesh.vertices;
                // Equal areas alone would also pass if two copies of the same half were drawn.
                float min = vertices.Min(v => Vector2.Dot(v, normal));
                float max = vertices.Max(v => Vector2.Dot(v, normal));
                Assert.That(Mathf.Min(Mathf.Abs(min), Mathf.Abs(max)), Is.LessThan(.001f));
                float side = Mathf.Sign(min + max);
                Assert.That(side, Is.Not.EqualTo(previous));
                previous = side;
                var indices = piece.sharedMesh.triangles;
                float area = 0;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var a = vertices[indices[i]];
                    area += Mathf.Abs(Vector3.Cross(vertices[indices[i + 1]] - a, vertices[indices[i + 2]] - a).z) * .5f;
                }
                Assert.That(area, Is.EqualTo(.5f).Within(.01f), string.Join(", ", vertices) + " / " + string.Join(", ", indices));
            }
            var meshes = pieces.Select(p => p.sharedMesh).ToArray();
            float size = pieces[0].transform.localScale.x;
            world.Tick(.18f); renderer.Feedback.DrawWeapons();
            Assert.That(pieces[0].transform.localScale.x, Is.InRange(.001f, size * .99f));
            world.Tick(.08f); renderer.Feedback.DrawWeapons();
            Assert.That(Halves(), Is.Empty);
            Assert.That(meshes.All(m => m == null), Is.True);
        }

        [Test]
        public void KnifeSweepResetsAllPiecesAndRespectsWalls()
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            world.Bind(Load("Knife"));
            world.SetPracticeHealth(12);
            var first = world.AddDummy(world.Position + new Vector3(1.5f, .6f, 0));
            var second = world.AddDummy(world.Position + new Vector3(1.5f, -.6f, 0));
            var covered = world.AddDummy(world.Position + Vector3.right * 2.6f);
            world.Executor.Walls.Solids = new[] { new Rect(1.95f, world.Position.y - 2, .1f, 4) };
            world.SetAim(covered.Position);
            world.Press(SkillKind.SpecialAttack);
            world.Tick(.121f);
            world.Tick(.12f);
            renderer.Feedback.DrawWeapons();
            Assert.That(first.IsAlive || second.IsAlive, Is.False);
            Assert.That(covered.IsAlive, Is.True);
            var pieces = world.Scene.GetRootGameObjects().SelectMany(go =>
                go.GetComponentsInChildren<MeshFilter>()).Where(s => s.name == "致死切片").ToArray();
            Assert.That(pieces.Length, Is.EqualTo(4));
            // At this point an unrestricted piece would have travelled beyond the wall clearance.
            Assert.That(pieces.Max(p => p.transform.position.x), Is.InRange(1.51f, 1.75f));
            var meshes = pieces.Select(p => p.sharedMesh).ToArray();
            // Scene teardown can remove a renderer before the presentation receives Reset.
            UnityEngine.Object.DestroyImmediate(pieces[0].gameObject);
            world.Reset();
            Assert.That(pieces.All(p => p == null) && meshes.All(m => m == null), Is.True);
        }

        [Test]
        public void KnifeComboKillsOneRealDumplingAndClearsOnReset()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/_MMF/Scenes/Prototype.unity");
            MMF.Combat.Monster monster = null;
            MMF.Combat.MonsterSkillTarget target = null;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            void Lifecycle(Component component, string method) => component.GetType().GetMethod(method, flags).Invoke(component, null);
            try
            {
                monster = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<MMF.Combat.Monster>(true))
                    .First(m => m.name.StartsWith("Cursed Dumpling", StringComparison.Ordinal));
                monster.gameObject.SetActive(true);
                Lifecycle(monster, "Awake"); Lifecycle(monster, "OnEnable");
                target = monster.GetComponent<MMF.Combat.MonsterSkillTarget>();
                Lifecycle(target, "Awake"); Lifecycle(target, "OnEnable");
                monster.transform.position = Vector3.right * 1.4f;
                var roster = new ListTargetProvider();
                roster.Add(target);
                _executor = new SkillExecutor(this, roster);
                _session = new SkillReleaseSession(_executor);
                var skill = Load("Knife");
                int deaths = 0, slices = 0;
                monster.Died += _ => deaths++;
                _executor.FeedbackRequested += hit => { if (hit.Effect is SliceFeedback) slices++; };
                Assert.That(target.CurrentHp, Is.EqualTo(50));
                _session.PressHeld(skill, this, _aim, SkillKind.NormalAttack);
                for (int i = 0; i < 5; ++i)
                {
                    if (i > 0) Tick(.17f);
                    Tick(.031f);
                }
                Assert.That(target.CurrentHp, Is.EqualTo(20));
                Assert.That(_session.PressHeld(skill, this, _aim, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Buffered));
                Tick(.071f); Tick(.121f);
                Assert.That((deaths, slices), Is.EqualTo((1, 1)));
                Assert.That(target.IsAlive, Is.False);
                _executor.Reset();
                Tick(.5f);
                Assert.That(_session.Repeating, Is.False);
                Assert.That(_executor.ComboHits(this, skill), Is.Zero);
                Assert.That(_executor.PendingSwing(this), Is.Null);
            }
            finally
            {
                if (target != null) Lifecycle(target, "OnDisable");
                if (monster != null) Lifecycle(monster, "OnDisable");
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void KnifeRejectsCrossBranchFeedbackAndInvalidMeter()
        {
            var skill = UnityEngine.Object.Instantiate(Load("Knife"));
            try
            {
                var meter = skill.Responses.OfType<ComboCounter>().Single();
                meter.Timeout = 0;
                Assert.That(SkillValidator.HasErrors(skill), Is.True);
                meter.Timeout = 1.2f;
                var shake = skill.Effects.OfType<CameraShakeFeedback>().Single();
                skill.SetBinding(meter.ModuleId, shake.ModuleId, BindingRules.Combo, BindingRules.Combo);
                Assert.That(SkillValidator.HasErrors(skill), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(skill); }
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

        [TestCase(SkillKind.NormalAttack, 1.3f)]
        [TestCase(SkillKind.SpecialAttack, 4f)]
        public void PanLethalStrikeInPrototype(SkillKind slot, float distance)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/_MMF/Scenes/Prototype.unity");
            MMF.Combat.Monster monster = null;
            MMF.Combat.MonsterSkillTarget target = null;
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            void Lifecycle(Component component, string method) => component.GetType().GetMethod(method, flags).Invoke(component, null);
            try
            {
                monster = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<MMF.Combat.Monster>(true))
                    .First(m => m.name.StartsWith("Cursed Dumpling", StringComparison.Ordinal));
                monster.gameObject.SetActive(true);
                Lifecycle(monster, "Awake"); Lifecycle(monster, "OnEnable");
                target = monster.GetComponent<MMF.Combat.MonsterSkillTarget>();
                Lifecycle(target, "Awake"); Lifecycle(target, "OnEnable");
                var point = new Vector3(2, 1, 0);
                monster.transform.position = point;
                // Exercise the lethal route independently of the current enemy health tuning.
                if (target.CurrentHp > 10) target.ApplyDamage(target.CurrentHp - 10, this);
                int deaths = 0;
                monster.Died += _ => deaths++;
                var roster = new ListTargetProvider();
                roster.Add(target);
                _executor = new SkillExecutor(this, roster);
                var feedback = new List<HitFeedbackRequest>();
                _executor.FeedbackRequested += feedback.Add;
                Assert.That(_executor.TryCast(Load("FryingPan"), this, _aim, slot == SkillKind.SpecialAttack ? 1 : 0, slot),
                    Is.EqualTo(CastResult.Success));
                Tick(.05f);
                Assert.That(deaths, Is.Zero);
                Tick(.011f);
                Assert.That(deaths, Is.EqualTo(1));
                Assert.That(target.IsAlive, Is.False);
                var flight = feedback.Single(hit => hit.Effect is LaunchFeedback);
                Assert.That(Vector3.Distance(flight.Knockback, point.normalized * distance), Is.LessThan(.001f));
                Assert.That(monster.transform.position, Is.EqualTo(point));
                Tick(.8f);
                Assert.That(deaths, Is.EqualTo(1));
            }
            finally
            {
                if (target != null) Lifecycle(target, "OnDisable");
                if (monster != null) Lifecycle(monster, "OnDisable");
                UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCase(0f, 3f, 100f, 10, 1f, .03f)]
        [TestCase(.4f, 3.5f, 125f, 15, 2f, .0525f)]
        [TestCase(.8f, 4f, 150f, 20, 3f, .075f)]
        public void PanChargeScalesSectorAndEachRadialPush(float hold, float range, float angle, int damage, float push, float stop)
        {
            var skill = Load("FryingPan");
            var a = Add(1); a.Position += Vector3.up;
            var b = Add(1); b.Position += Vector3.down;
            var feedback = new List<HitFeedbackRequest>();
            var sounds = new List<string>();
            _executor.FeedbackRequested += feedback.Add;
            _executor.SwingSound += s => sounds.Add(s.Clip.name);
            _executor.ConeCast += (_, _, r, degrees) =>
            {
                Assert.That(r, Is.EqualTo(range).Within(.001f));
                Assert.That(degrees, Is.EqualTo(angle).Within(.001f));
            };
            Assert.That(_session.Press(skill, this, Vector3.up, SkillKind.SpecialAttack), Is.EqualTo(CastResult.Charging));
            Assert.That(_session.MovementScale, Is.EqualTo(1));
            Tick(hold);
            if (hold >= .8f) Tick(.6f);
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Busy));
            Assert.That(_session.Buffered, Is.False);
            Assert.That(_session.Release(_aim), Is.EqualTo(CastResult.Success));
            Tick(.05f);
            Assert.That(feedback, Is.Empty);
            Tick(.011f);
            Assert.That(a.CurrentHp, Is.EqualTo(100 - damage));
            Assert.That(b.CurrentHp, Is.EqualTo(100 - damage));
            Assert.That(a.Position.magnitude, Is.EqualTo(Mathf.Sqrt(2) + push).Within(.001f));
            Assert.That(a.Position.y, Is.EqualTo(-b.Position.y).Within(.001f));
            Assert.That(sounds.Count(s => s == "PanReady"), Is.EqualTo(hold >= .8f ? 1 : 0));
            Assert.That(sounds.Count(s => s == "PanSwish"), Is.EqualTo(1));
            var effects = feedback.Select(f => f.Effect).ToList();
            Assert.That(effects.OfType<HitStopFeedback>().Single().Duration, Is.EqualTo(stop).Within(.0001f));
            Assert.That(effects.OfType<HitAudioFeedback>().Single().Clip.name, Is.EqualTo(hold >= .8f ? "PanSlam" : "PanClang"));
            Assert.That(effects.OfType<CameraShakeFeedback>().Count(), Is.EqualTo(hold > 0 ? 1 : 0));
            Assert.That(effects.OfType<LaunchFeedback>(), Is.Empty);
            Assert.That(effects.OfType<SquashFeedback>().Count(), Is.EqualTo(2));
            Assert.That(_executor.CooldownRemaining(skill, this, SkillKind.SpecialAttack), Is.EqualTo(1.999f).Within(.002f));
        }

        [Test]
        public void PanTracksUntilContactThenLocksAndBuffersOnePress()
        {
            using var world = new AbilityStudio.Editor.PlaygroundSimulation();
            world.Bind(Load("FryingPan"));
            world.SetPracticeHealth(100);
            var side = world.AddDummy(world.Position + Vector3.right * 2);
            var back = world.AddDummy(world.Position + Vector3.left * 2);
            world.SetAim(world.Position + Vector3.up);
            world.Press(SkillKind.NormalAttack);
            world.Tick(.05f);
            world.SetAim(side.Position);
            world.Tick(.011f);
            Assert.That(side.CurrentHp, Is.EqualTo(90));
            world.SetAim(back.Position);
            world.Tick(.04f);
            Assert.That(back.CurrentHp, Is.EqualTo(100));
            Assert.That(side.CurrentHp, Is.EqualTo(90));
            world.Tick(.21f);
            Assert.That(world.Press(SkillKind.NormalAttack), Is.EqualTo(CastResult.Buffered));
            Assert.That(world.Press(SkillKind.NormalAttack), Is.EqualTo(CastResult.OnCooldown));
            world.Tick(.1f);
            world.Tick(.061f);
            Assert.That(back.CurrentHp, Is.EqualTo(90));
        }

        [TestCase(0f, 1.5f, .35f, 155f, .25f)]
        [TestCase(.4f, 2.75f, .675f, 302.5f, .35f)]
        [TestCase(.8f, 4f, 1f, 450f, .45f)]
        public void PanPreviewLethalFlightBouncesOnce(float hold, float distance, float height, float spin, float duration)
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            world.Bind(Load("FryingPan"));
            world.SetPracticeHealth(10);
            var a = world.AddDummy(world.Position + Vector3.right * 2 + Vector3.up);
            var b = world.AddDummy(world.Position + Vector3.right * 2 + Vector3.down);
            var flights = new List<HitFeedbackRequest>();
            world.Executor.FeedbackRequested += hit => { if (hit.Effect is LaunchFeedback) flights.Add(hit); };
            world.SetAim(world.Position + Vector3.up);
            world.Press(SkillKind.SpecialAttack);
            world.Tick(hold);
            renderer.Feedback.DrawWeapons();
            world.Release();
            world.SetAim(world.Position + Vector3.right);
            world.Tick(.061f);
            renderer.Feedback.DrawWeapons();
            Assert.That(a.IsAlive || b.IsAlive, Is.False);
            Assert.That(flights.Count, Is.EqualTo(2));
            Assert.That(flights[0].Knockback.y * flights[1].Knockback.y, Is.LessThan(0));
            var launch = (LaunchFeedback)flights[0].Effect;
            Assert.That(flights[0].Knockback.magnitude, Is.EqualTo(distance).Within(.001f));
            Assert.That(launch.Height, Is.EqualTo(height).Within(.001f));
            Assert.That(launch.SpinDegrees, Is.EqualTo(spin).Within(.001f));
            Assert.That(launch.Duration, Is.EqualTo(duration).Within(.001f));
            Assert.That(world.PreviewSlot, Is.EqualTo(SkillKind.NormalAttack));
            SpriteRenderer[] Copies() => world.Scene.GetRootGameObjects().SelectMany(root =>
                root.GetComponentsInChildren<SpriteRenderer>()).Where(s => s.name == "致死击飞").ToArray();
            Assert.That(Copies().Length, Is.EqualTo(2));
            var copy = Copies()[0];
            world.Tick(duration); renderer.Feedback.DrawWeapons();
            var landed = copy.transform.position;
            world.Tick(launch.BounceDuration * .5f); renderer.Feedback.DrawWeapons();
            Assert.That(Vector3.Distance(copy.transform.position, landed), Is.EqualTo(launch.BounceHeight).Within(.002f));
            world.Tick(launch.BounceDuration * .51f); renderer.Feedback.DrawWeapons();
            Assert.That(Copies(), Is.Empty);
            world.Reset();
            Assert.That(world.Root.GetComponents<AudioSource>().All(s => s.clip == null), Is.True);
        }

        [Test]
        public void PanMissAlternatesAndChargeCancelIsSilent()
        {
            using var renderer = new AbilityStudio.Editor.PlaygroundPreviewRenderer();
            var world = renderer.Simulation;
            world.Bind(Load("FryingPan"));
            int impacts = 0;
            world.Executor.FeedbackRequested += _ => impacts++;
            world.Press(SkillKind.SpecialAttack);
            world.Tick(.35f); world.Cancel(); renderer.Feedback.DrawWeapons();
            Assert.That(world.Root.GetComponents<AudioSource>(), Is.Empty);
            world.SetAim(world.Position + Vector3.right * 3);
            float Rotation()
            {
                world.Press(SkillKind.NormalAttack);
                world.Tick(.01f); renderer.Feedback.DrawWeapons();
                var pan = world.Scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>())
                    .Single(s => s.name == "扇形挥击");
                Assert.That(pan.enabled, Is.True);
                return Vector3.Dot(pan.transform.right, renderer.Camera.transform.up);
            }
            var sign = Rotation();
            world.Tick(.4f); renderer.Feedback.DrawWeapons();
            Assert.That(sign * Rotation(), Is.LessThan(0));
            world.Tick(.1f);
            Assert.That(impacts, Is.Zero);
            Assert.That(world.Root.GetComponents<AudioSource>().Any(s => s.clip != null && s.clip.name == "PanSwish"), Is.True);
        }

        [Test]
        public void PanChargePortsAreIndependentAndRejectCrossBranchWiring()
        {
            var skill = UnityEngine.Object.Instantiate(Load("FryingPan"));
            try
            {
                var heavy = (ConeAttack)skill.AttacksFor(SkillKind.SpecialAttack).Single();
                var push = skill.Effects.OfType<KnockbackEffect>().Single(e => skill.BindingSource(e.ModuleId, BindingRules.Targets) == heavy.ModuleId);
                skill.SetBinding(null, heavy.ModuleId, BindingRules.AngleCharge);
                Assert.That(SkillChargeGeometry.Angle(skill, heavy, 0), Is.EqualTo(150));
                Assert.That(SkillChargeGeometry.Range(skill, heavy, 0), Is.EqualTo(3));
                skill.SetBinding(null, push.ModuleId, BindingRules.Charge);
                var target = Add(1);
                _session.Press(skill, this, _aim, SkillKind.SpecialAttack);
                _session.Release(_aim); Tick(.061f);
                Assert.That(target.Position.x, Is.EqualTo(4).Within(.001f));
                skill.SetBinding(skill.ReleaseFor(SkillKind.SpecialAttack).ModuleId, skill.Attack.ModuleId,
                    BindingRules.AngleCharge, BindingRules.Charge);
                Assert.That(SkillValidator.HasErrors(skill), Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(skill); }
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
            Assert.That(target.CurrentHp, Is.EqualTo(100));
            Tick(.061f);
            Assert.That(target.CurrentHp, Is.EqualTo(80));
            Assert.That(_session.Press(skill, this, _aim), Is.EqualTo(CastResult.Success));
        }
    }
}
