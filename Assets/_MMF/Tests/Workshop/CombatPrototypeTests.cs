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

        [Test]
        public void IndependentGraphsUseCompleteAttackCycles()
        {
            var original = File.ReadAllBytes("Assets/_MMF/Scenes/Prototype.unity");
            var copy = File.ReadAllBytes("Assets/_MMF/Scenes/Combat Prototype.unity");
            CombatPrototypeBuilder.Build();
            CollectionAssert.AreEqual(original, File.ReadAllBytes("Assets/_MMF/Scenes/Prototype.unity"));
            CollectionAssert.AreEqual(copy, File.ReadAllBytes("Assets/_MMF/Scenes/Combat Prototype.unity"));
            foreach (string name in new[] { "OfficeWorker", "Intern", "MiddleManager" })
            {
                var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/" + name + ".asset");
                Assert.NotNull(data);
                Assert.IsTrue(AssetDatabase.GetAssetPath(data.Skill).StartsWith("Assets/_MMF/Data/EnemySkills/"));
                Assert.AreEqual(name + "Drops", data.Drops.name);
                Assert.IsEmpty(SkillValidator.Validate(data.Skill));
                var area = data.Skill.Attack;
                Assert.That(area.Windup, Is.GreaterThanOrEqualTo(data.TrackSeconds));
                Assert.That(area.ActiveTime, Is.Positive);
                Assert.That(area.Recovery, Is.Positive);
                Assert.That(area.Settings.Cooldown, Is.Positive);
            }
        }

        private const string SessionKey = "MMF.CombatPrototype.Tests";

        [MenuItem("MMF/测试战斗原型")]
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
                string path = Path.Combine(Path.GetTempPath(), play ? "MMF-CombatPrototype-Play.xml" : "MMF-CombatPrototype-Tests.xml");
                TestRunnerApi.SaveResultToFile(result, path);
                Debug.Log($"战斗原型测试通过 {result.PassCount}，失败 {result.FailCount}。{path}");
                if (!play) EditorApplication.delayCall += () => RunMode(TestMode.PlayMode);
            }
        }
    }
}
