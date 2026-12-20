using System.IO;
using AbilityStudio.Model;
using MMF.Combat;
using MMF.Data;
using MMF.Editor.WeaponWorkshop;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace MMF.Tests.Workshop
{
    public sealed class CombatPrototypeTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void SimultaneousHitsRetainOwnerRegardlessOfOrder(bool ownerFirst)
        {
            var aggro = new EnemyAggro();
            aggro.Select(0, 0, 2);
            aggro.Hit(ownerFirst ? 0 : 1, 3, 1, false);
            aggro.Hit(ownerFirst ? 1 : 0, 3, 1, false);
            Assert.AreEqual(0, aggro.Resolve(EnemyDefinition.Strategy.Basic, 1.5f));
        }

        [Test]
        public void TransferRequiresUnlockQuietTimeAndFreshHitOutsideAttack()
        {
            var aggro = new EnemyAggro();
            aggro.Select(0, 0, 2);
            int Resolve() => aggro.Resolve(EnemyDefinition.Strategy.Basic, 1.5f);
            aggro.Hit(1, 1.99, 1, false);
            Assert.AreEqual(0, Resolve());
            aggro.Hit(0, 2, 1, true);
            aggro.Hit(1, 3.49, 1, false);
            Assert.AreEqual(0, Resolve());
            aggro.Hit(1, 3.5, 1, true);
            Assert.AreEqual(0, Resolve());
            aggro.Hit(1, 3.51, 1, false);
            Assert.AreEqual(1, Resolve());
        }

        [TestCase(EnemyDefinition.Strategy.Swarm)]
        [TestCase(EnemyDefinition.Strategy.Tank)]
        public void DamageDoesNotRedirectOtherPolicies(EnemyDefinition.Strategy strategy)
        {
            var aggro = new EnemyAggro();
            aggro.Select(0, 0, 0);
            aggro.Hit(1, 10, 1, false);
            Assert.AreEqual(0, aggro.Resolve(strategy, 0));
        }

        [TestCase("Intern", 2)]
        [TestCase("OfficeWorker", 2)]
        [TestCase("MiddleManager", 3)]
        public void WarningPulsesFitInsideWindup(string name, int pulses)
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/" + name + ".asset");
            Color orange = new Color(1f, .58f, .08f);
            for (int i = 0; i < pulses; i++)
            {
                Assert.AreEqual(orange, EnemyTelegraph.WarningTint(data, (i + .25f) / pulses));
                Assert.AreEqual(data.Color, EnemyTelegraph.WarningTint(data, (i + .75f) / pulses));
            }
            Assert.AreEqual(data.Color, EnemyTelegraph.WarningTint(data, 1f));
        }

        [Test]
        public void IndependentGraphsUseCompleteAttackCycles()
        {
            var original = File.ReadAllBytes("Assets/_MMF/Scenes/Prototype.unity");
            var copy = File.ReadAllBytes("Assets/_MMF/Scenes/Game Loop Sandbox.unity");
            CombatPrototypeBuilder.Build();
            CollectionAssert.AreEqual(original, File.ReadAllBytes("Assets/_MMF/Scenes/Prototype.unity"));
            CollectionAssert.AreEqual(copy, File.ReadAllBytes("Assets/_MMF/Scenes/Game Loop Sandbox.unity"));
            foreach (string name in new[] { "OfficeWorker", "Intern", "MiddleManager" })
            {
                var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/" + name + ".asset");
                Assert.NotNull(data);
                Assert.IsTrue(AssetDatabase.GetAssetPath(data.Skill).StartsWith("Assets/_MMF/Data/EnemySkills/"));
                Assert.AreEqual(name + "Drops", data.Drops.name);
                Assert.IsEmpty(SkillValidator.Validate(data.Skill));
                Assert.AreNotSame(data.Skill, data.SkillB);
                Assert.IsEmpty(SkillValidator.Validate(data.SkillB));
                var area = data.Skill.Attack;
                Assert.That(area.Windup, Is.GreaterThanOrEqualTo(data.TrackSeconds));
                Assert.That(area.ActiveTime, Is.Positive);
                Assert.That(area.Recovery, Is.Positive);
                Assert.That(area.Settings.Cooldown, Is.Positive);
            }
        }

        [TestCase("OfficeWorker", 1f, 3f, EnemyDefinition.Slot.B)]
        [TestCase("Intern", .6f, 2f, EnemyDefinition.Slot.A)]
        [TestCase("MiddleManager", 1.5f, 4f, EnemyDefinition.Slot.A)]
        public void DistanceBandsAndTruckSlot(string name, float near, float far, EnemyDefinition.Slot truck)
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/" + name + ".asset");
            var cycle = new EnemyAttackCycle(data);
            Assert.AreEqual(EnemyDefinition.Slot.A, cycle.Select(near, 0));
            Assert.AreEqual(EnemyDefinition.Slot.B, cycle.Select(near + .001f, 0));
            Assert.AreEqual(EnemyDefinition.Slot.B, cycle.Select(far, 0));
            Assert.IsNull(cycle.Select(far + .001f, 0));
            Assert.AreEqual(truck, data.TruckSlot);
            Assert.AreEqual(near, data.TruckRange);
        }

        [Test]
        public void InterruptStartsFullCooldownAndSharedGapWithoutFallback()
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/OfficeWorker.asset");
            var attack = new EnemySkillAttack(data, null, (_, _) => Assert.Fail("Cancelled attack hit"));
            attack.PreviewStep(0, .02f, Vector2.zero, Vector2.right * 3, .5f, true, false, true);
            Assert.IsTrue(attack.Secondary && attack.Warning);
            attack.PreviewStep(.1, .02f, Vector2.zero, Vector2.right, .5f, true, true, true);
            Assert.IsNull(attack.Cycle.Select(.3f, .44));
            Assert.AreEqual(EnemyDefinition.Slot.A, attack.Cycle.Select(.3f, .46));
            Assert.IsNull(attack.Cycle.Select(2, 3.09));
            Assert.AreEqual(EnemyDefinition.Slot.B, attack.Cycle.Select(2, 3.11));
        }

        [Test]
        public void RushAcceleratesAndReservesTwoClosestSlotsPerPlayer()
        {
            Assert.That(EnemyAttackCycle.TravelAt(.25f, .5f, 2.25f, 2.2f, true), Is.EqualTo(.8375f).Within(.001f));
            Assert.AreEqual(2.25f, EnemyAttackCycle.TravelAt(.5f, .5f, 2.25f, 2.2f, true));
            var slots = new EnemyRushSlots();
            for (int i = 0; i < 6; i++) slots.Set(slots.Register(), i / 3, 2 - i % 3 * .5f, false);
            for (int i = 0; i < 6; i++) Assert.AreEqual(i % 3 != 0, slots.Granted(i, i / 3, 2));
            slots.Set(0, 0, 2, true);
            Assert.IsFalse(slots.Granted(1, 0, 2));
            slots.Set(0, -1, 0, false);
            Assert.IsTrue(slots.Granted(1, 0, 2));
        }

        [Test]
        public void WavePreviewClipsLeadingEdgeAndStunPreventsLaunch()
        {
            var manager = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/MiddleManager.asset");
            var attack = new EnemySkillAttack(manager, new Rect(-3, -3, 6, 6), (_, _) => Assert.Fail("Interrupted wave hit"));
            Vector2 target = new Vector2(2.5f, 2.5f);
            attack.PreviewStep(0, .02f, Vector2.zero, target, .5f, true, false, true);
            var wave = attack.PreviewWave;
            Assert.IsTrue(attack.Secondary && attack.Warning);
            Assert.That(wave.reach, Is.EqualTo(3 * Mathf.Sqrt(2) - .4f - .8f).Within(.001f));
            for (int i = 1; i <= 75; i++)
            {
                attack.PreviewStep(i * .02, .02f, Vector2.zero, target, .5f, true, i == 20, true);
                Assert.IsFalse(attack.PreviewWave.flying);
            }
        }

        [Test]
        public void SwipeCooldownAndSharedGapStartAfterRecovery()
        {
            var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/OfficeWorker.asset");
            int hits = 0;
            var attack = new EnemySkillAttack(data, null, (_, _) => hits++);
            for (int i = 0; i <= 46; i++)
                attack.PreviewStep(i * .02, .02f, Vector2.zero, Vector2.right * 1.2f, .5f, true, false, true);
            Assert.AreEqual(1, hits);
            Assert.IsNull(attack.Cycle.Select(2, 1.24));
            Assert.AreEqual(EnemyDefinition.Slot.B, attack.Cycle.Select(2, 1.26));
            Assert.IsNull(attack.Cycle.Select(.3f, 1.99));
            Assert.AreEqual(EnemyDefinition.Slot.A, attack.Cycle.Select(.3f, 2.01));
        }

        private const string SessionKey = "MMF.CombatPrototype.Tests";

        [MenuItem("MMF/测试 Game Loop Sandbox")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            RunMode(TestMode.EditMode);
        }

        private static void RunMode(TestMode mode)
        {
            SessionState.SetBool(SessionKey + ".Play", mode == TestMode.PlayMode);
            SessionState.SetBool(SessionKey, true);
            Register();
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.Execute(new ExecutionSettings(new Filter
            {
                testMode = mode,
                groupNames = new[] { @"^MMF\.Tests\.Workshop\.CombatPrototype", @"^MMF\.Tests\.Monster(Targeting|Avoidance)Tests\." }
            }));
        }

        private static Results _results;
        [InitializeOnLoadMethod]
        private static void Register()
        {
            if (!SessionState.GetBool(SessionKey, false) || _results != null) return;
            _results = new Results();
            TestRunnerApi.RegisterTestCallback(_results);
        }

        private sealed class Results : ICallbacks
        {
            public void RunStarted(ITestAdaptor test) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                SessionState.EraseBool(SessionKey);
                TestRunnerApi.UnregisterTestCallback(this);
                _results = null;
                bool play = SessionState.GetBool(SessionKey + ".Play", false);
                SessionState.EraseBool(SessionKey + ".Play");
                string path = Path.Combine(Path.GetTempPath(), play ? "MMF-GameLoopSandbox-Play.xml" : "MMF-GameLoopSandbox-Tests.xml");
                TestRunnerApi.SaveResultToFile(result, path);
                Debug.Log($"Game Loop Sandbox 测试通过 {result.PassCount}，失败 {result.FailCount}。{path}");
                if (!play) EditorApplication.delayCall += () => RunMode(TestMode.PlayMode);
            }
        }
    }
}
