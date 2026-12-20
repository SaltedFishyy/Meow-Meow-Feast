using System.Linq;
using AbilityStudio.Editor;
using AbilityStudio.Model;
using AbilityStudio.Runtime;
using MMF.Data;
using MMF.Editor.WeaponWorkshop;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace MMF.Tests.Workshop
{
    public sealed class CombatPrototypePlaygroundTests
    {
        private static EnemyDefinition Enemy(string id) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/" + id + ".asset");

        [Test]
        public void BulkTogglesPublishOnlyOnceAndNeverChangeAnotherSelector()
        {
            var types = new[] { Enemy("OfficeWorker"), Enemy("Intern"), Enemy("MiddleManager") };
            var selector = new PlaygroundEnemySelector(types);
            var other = new PlaygroundEnemySelector(types);
            int updates = 0;
            selector.Changed += () => updates++;
            selector.SetAll(true);
            selector.SetAll(true);
            CollectionAssert.AreEqual(types, selector.Selected);
            Assert.That(updates, Is.EqualTo(1));
            Assert.IsEmpty(other.Selected);
            foreach (var type in types) Assert.IsTrue(selector.Q<ToolbarToggle>("enemy-" + type.name).value);
            selector.SetAll(false);
            Assert.That(updates, Is.EqualTo(2));
            Assert.IsEmpty(selector.Selected);
        }

        [TestCase("OfficeWorker")]
        [TestCase("Intern")]
        [TestCase("MiddleManager")]
        public void SelectedGroupClosesDistanceAndUsesItsAttack(string name)
        {
            using var world = new PlaygroundSimulation();
            var data = Enemy(name);
            var selector = new PlaygroundEnemySelector(new[] { data });
            selector.SetAll(true);
            selector.Apply(world);
            Assert.AreEqual(data.Count, world.Targets.Count);
            Assert.IsTrue(world.Targets.All(t => t.MaxHp == data.Health));
            float before = Vector3.Distance(world.Position, world.Targets[0].Position);
            world.Tick(.02f);
            Assert.Less(Vector3.Distance(world.Position, world.Targets[0].Position), before);
            for (int i = 0; i < 800 && world.Health.CurrentHp == world.MaxHp; i++) world.Tick(.02f);
            Assert.AreEqual(world.MaxHp - data.SkillB.Attack.Settings.BaseDamage, world.Health.CurrentHp);
            world.Reset();
            Assert.AreEqual(world.MaxHp, world.Health.CurrentHp);
            Assert.AreEqual(data.Count, world.Targets.Count);
        }

        [Test]
        public void EnemySwitchRestoresDummiesAndLeavesTheSceneAndWeaponAlone()
        {
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            bool dirty = scene.isDirty;
            var weapon = AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/_MMF/Data/Weapons/Demo_Fork.asset");
            string snapshot = EditorJsonUtility.ToJson(weapon);
            using var world = new PlaygroundSimulation();
            world.Bind(weapon);
            world.AddDummy();
            world.SetPracticeHealth(123);
            var original = world.Targets.ToArray();
            var toolbar = PlaygroundWindow.CreateEnemyToolbar();
            var selector = (PlaygroundEnemySelector)toolbar;
            selector.Changed += () => selector.Apply(world);
            selector.SetAll(true);
            Assert.AreEqual(selector.Selected.Sum(e => e.Count), world.Targets.Count);
            Assert.IsTrue(world.FightingEnemies);
            Assert.IsNull(world.AddDummy());
            world.Bind(weapon);
            Assert.AreEqual(Enemy("OfficeWorker").Health, world.Targets[0].MaxHp);
            for (int i = 0; i < 140; i++) world.Tick(.02f);
            selector.SetAll(false);
            Assert.IsFalse(world.FightingEnemies);
            CollectionAssert.AreEqual(original, world.Targets);
            Assert.IsTrue(world.Targets.All(t => t.CurrentHp == 123));
            for (int i = 0; i < 500; i++) world.Tick(.02f);
            Assert.AreEqual(world.MaxHp, world.Health.CurrentHp);
            CollectionAssert.AreEquivalent(roots, scene.GetRootGameObjects());
            Assert.AreEqual(dirty, scene.isDirty);
            Assert.AreEqual(snapshot, EditorJsonUtility.ToJson(weapon));
        }

        [Test]
        public void PreviewWeaponHitsEnabledEnemiesAndResetRestoresThem()
        {
            using var world = new PlaygroundSimulation();
            world.Bind(AssetDatabase.LoadAssetAtPath<SkillDefinition>("Assets/_MMF/Data/Weapons/Demo_FryingPan.asset"));
            var selector = new PlaygroundEnemySelector(new[] { Enemy("MiddleManager") });
            selector.SetAll(true);
            selector.Apply(world);
            var target = world.Targets.Single();
            target.transform.position = world.Position + Vector3.up * 2;
            world.SetAim(target.Position);
            Assert.AreEqual(CastResult.Success, world.Press(SkillKind.NormalAttack));
            for (int i = 0; i < 15; i++) world.Tick(.02f);
            Assert.Less(target.CurrentHp, target.MaxHp);
            world.Reset();
            Assert.IsTrue(world.FightingEnemies);
            Assert.AreEqual(target.MaxHp, target.CurrentHp);
        }

        [Test]
        public void ManagerRejectsForcedMotionAndClearingSelectionCancelsSlam()
        {
            using var world = new PlaygroundSimulation();
            var selector = new PlaygroundEnemySelector(new[] { Enemy("MiddleManager") });
            selector.SetAll(true);
            selector.Apply(world);
            var manager = world.Targets.Single();
            manager.transform.position = world.Position + Vector3.up * 1.2f;
            var position = manager.Position;
            manager.Displace(Vector3.right * 3, .1f);
            for (int i = 0; i < 28; i++) world.Tick(.02f);
            Assert.AreEqual(position, manager.Position);
            selector.SetAll(false);
            selector.Apply(world);
            for (int i = 0; i < 100; i++) world.Tick(.02f);
            Assert.AreEqual(world.MaxHp, world.Health.CurrentHp);
        }
    }
}
