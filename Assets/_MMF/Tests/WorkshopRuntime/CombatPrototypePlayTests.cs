#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using MMF.Combat;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MMF.Tests.Workshop
{
    public sealed class CombatPrototypePlayTests
    {
        private PlayerHealth _player;
        private EnemyBrain[] _enemies;

        [UnitySetUp]
        public IEnumerator LoadSandbox()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_MMF/Scenes/Game Loop Sandbox.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            _player = Object.FindAnyObjectByType<PlayerHealth>();
            _enemies = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude);
            Object.FindAnyObjectByType<MonsterSpawner>().enabled = false;
        }

        [UnityTest]
        public IEnumerator SandboxKeepsGameplayWithoutSettlement()
        {
            Assert.AreEqual("Game Loop Sandbox", _player.gameObject.scene.name);
            Assert.IsNull(Object.FindAnyObjectByType<MMF.UI.GameOverScreen>(FindObjectsInactive.Include));
            Assert.IsNull(Object.FindAnyObjectByType<MMF.Run.RunController>(FindObjectsInactive.Include));
            Assert.IsNull(Object.FindAnyObjectByType<MMF.Camp.RunCoins>(FindObjectsInactive.Include));
            Assert.IsNull(Object.FindAnyObjectByType<PurifyGoal>(FindObjectsInactive.Include));
            Assert.IsNotNull(Object.FindAnyObjectByType<CustomerSpawner>());
            Assert.IsNotNull(Object.FindAnyObjectByType<MMF.Cooking.PanCooking>());
            Assert.IsNotNull(Object.FindAnyObjectByType<MMF.Cooking.HarvestField>());
            Assert.IsNotNull(Object.FindAnyObjectByType<MMF.UI.HarvestPrompt>());
            Assert.IsNotNull(Object.FindAnyObjectByType<MMF.UI.TruckHealthBar>());
            yield return null;
            Assert.Greater(Time.timeScale, 0);
        }

        [UnityTest]
        public IEnumerator TruckRefillsRepeatedlyWithoutEndingOrReloadingSandbox()
        {
            var truck = Object.FindAnyObjectByType<TruckHealth>();
            var pan = Object.FindAnyObjectByType<MMF.Cooking.PanCooking>();
            var backpack = _player.GetComponent<PlayerBackpack>();
            int destructions = 0, displayed = -1;
            truck.Destroyed += () => destructions++;
            truck.Changed += (current, _) => displayed = current;
            truck.TakeHit(1);
            Assert.AreEqual(truck.Max - 1, truck.Current);
            Assert.AreEqual(truck.Current, displayed);
            truck.TakeHit(truck.Current);
            Assert.AreEqual(truck.Max, truck.Current);
            Assert.AreEqual(truck.Max, displayed);
            truck.TakeHit(truck.Max + 1);
            Assert.AreEqual(truck.Max, truck.Current);
            Assert.AreEqual(0, destructions);
            Assert.IsTrue(truck.CanBeHit);
            yield return new WaitForFixedUpdate();
            Assert.Greater(Time.timeScale, 0);
            Assert.IsTrue(_player.GetComponent<PlayerInputReader>().enabled);
            Assert.AreSame(backpack, Object.FindAnyObjectByType<PlayerBackpack>());
            Assert.AreSame(pan, Object.FindAnyObjectByType<MMF.Cooking.PanCooking>());
            Assert.AreSame(truck, Object.FindAnyObjectByType<TruckHealth>());
            truck.TakeHit(1);
            Assert.AreEqual(truck.Max - 1, truck.Current);
        }

        [UnityTest]
        public IEnumerator TruckWithoutSandboxSettingStillTriggersDefeat()
        {
            var host = new GameObject("Standard truck health test");
            host.SetActive(false);
            try
            {
                var health = host.AddComponent<TruckHealth>();
                using var settings = new SerializedObject(health);
                settings.FindProperty("_tuning").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<TruckTuning>("Assets/_MMF/Data/Tuning/TruckTuning.asset");
                settings.ApplyModifiedPropertiesWithoutUndo();
                int defeats = 0;
                health.Destroyed += () => defeats++;
                host.SetActive(true);
                health.TakeHit(health.Max);
                health.TakeHit(1);
                Assert.AreEqual(1, defeats);
                Assert.AreEqual(0, health.Current);
                Assert.IsFalse(health.CanBeHit);
            }
            finally { Object.Destroy(host); }
            yield return null;
        }

        private EnemyBrain Isolate(string name)
        {
            var actor = _enemies.First(e => e.name.StartsWith(name));
            foreach (var other in _enemies)
                if (actor != other) other.gameObject.SetActive(false);
            Place(actor, 10, 0);
            Place(_player, 11.2f, 0);
            return actor;
        }

        private static void Place(Component actor, float x, float y)
        {
            actor.GetComponent<Rigidbody2D>().position = new Vector2(x, y);
            Physics2D.SyncTransforms();
        }

        private void CheckKnockback(float multiplier, float origin = 11.2f)
        {
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerHealthTuning>("Assets/_MMF/Data/Tuning/PlayerHealthTuning.asset");
            float dx = _player.GetComponent<Rigidbody2D>().position.x - origin;
            Assert.That(dx, Is.EqualTo(tuning.KnockbackDistance * multiplier).Within(.025f));
        }

        [UnityTest]
        public IEnumerator RosterAndManagerImmunity()
        {
            Assert.AreEqual(3, _enemies.Count(e => e.name.StartsWith("上班族")));
            Assert.AreEqual(6, _enemies.Count(e => e.name.StartsWith("实习生")));
            Assert.AreEqual(1, _enemies.Count(e => e.name.StartsWith("中层经理")));
            var manager = Isolate("中层经理");
            var receiver = manager.GetComponent<MonsterSkillTarget>();
            receiver.Displace(Vector3.right, .1f);
            receiver.ApplyStun(.8f);
            yield return new WaitForSeconds(.25f);
            Assert.IsTrue(receiver.IsStunned);
            Assert.That(manager.transform.position.x, Is.EqualTo(10).Within(.025f));
        }

        [UnityTest]
        public IEnumerator EveryEnemyHasOneBarAndRespawnsWithFullHealth()
        {
            foreach (var enemy in _enemies)
                Assert.AreEqual(1, enemy.GetComponents<MMF.UI.EnemyHealthBar>().Length);
            var actor = Isolate("中层经理");
            var target = actor.GetComponent<MonsterSkillTarget>();
            var fill = actor.transform.Find("Enemy HP/Fill");
            Assert.AreEqual(1f, fill.localScale.x);
            target.ApplyDamage(10, null);
            yield return null;
            Assert.That(fill.localScale.x, Is.EqualTo(target.CurrentHp / target.MaxHp).Within(.001f));
            Assert.That(fill.localPosition.x - fill.localScale.x * .5f, Is.EqualTo(-.5f).Within(.001f));
            target.ApplyDamage(target.CurrentHp, null);
            Assert.IsFalse(fill.gameObject.activeInHierarchy);
            actor.gameObject.SetActive(true);
            Assert.IsTrue(fill.gameObject.activeInHierarchy);
            Assert.AreEqual(1f, fill.localScale.x);
        }

        [UnityTest]
        public IEnumerator SlamFlashesYieldToHitAndClearOnInterrupt()
        {
            var actor = Isolate("中层经理");
            var target = actor.GetComponent<MonsterSkillTarget>();
            var body = actor.GetComponentInChildren<MMF.Core.UprightVisual>().Body;
            var data = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_MMF/Data/Monsters/MiddleManager.asset");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(EnemyTelegraph.WarningTint(data, 0), body.color);
            target.Flash(.1f);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(Color.white, body.color);
            target.Flash(0);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(EnemyTelegraph.WarningTint(data, 0), body.color);
            target.ApplyStun(.5f);
            Assert.AreEqual(data.Color, body.color);
        }

        [UnityTest]
        public IEnumerator LungeCanMissAfterLock()
        {
            Isolate("上班族");
            Place(_player, 12.8f, 0);
            yield return new WaitForSeconds(.2f);
            Place(_player, 10, 2);
            yield return new WaitForSeconds(.9f);
            Assert.AreEqual(_player.Max, _player.Current);
        }

        [UnityTest]
        public IEnumerator KnockbackCancelsBumpBeforeContact()
        {
            var intern = Isolate("实习生");
            yield return new WaitForSeconds(.12f);
            intern.GetComponent<MonsterSkillTarget>().Displace(Vector3.left * .1f, .1f);
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(_player.Max, _player.Current);
        }

        [UnityTest]
        public IEnumerator KilledCasterCannotFinishItsSlam()
        {
            var actor = Isolate("中层经理");
            yield return new WaitForSeconds(.5f);
            var target = actor.GetComponent<MonsterSkillTarget>();
            target.ApplyDamage(target.CurrentHp, _player.GetComponent<WorkshopWeaponController>());
            Assert.IsFalse(actor.gameObject.activeSelf);
            yield return new WaitForSeconds(.85f);
            Assert.AreEqual(_player.Max, _player.Current);
        }

        [UnityTest]
        public IEnumerator LungeHitsOnce()
        {
            Isolate("上班族");
            Place(_player, 12.8f, 0);
            yield return new WaitForSeconds(1.15f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
            CheckKnockback(1, 12.8f);
        }

        [UnityTest]
        public IEnumerator DiagonalLungeHitsOnBoxCornerContact()
        {
            Isolate("上班族");
            Place(_player, 12, 2);
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
        }

        [UnityTest]
        public IEnumerator SwipeHitsWithoutAdvancing()
        {
            var actor = Isolate("上班族");
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(_player.Max, _player.Current);
            yield return new WaitForSeconds(.43f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
            Assert.That(actor.transform.position.x, Is.EqualTo(10).Within(.025f));
            CheckKnockback(.5f);
        }

        [UnityTest]
        public IEnumerator RushStopsOnFirstPlayer()
        {
            var actor = Isolate("实习生");
            Place(_player, 12.5f, 0);
            yield return new WaitForSeconds(.55f);
            Assert.AreEqual(_player.Max, _player.Current);
            yield return new WaitForSeconds(.6f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
            Assert.Less(actor.transform.position.x, 12);
            CheckKnockback(.5f, 12.5f);
        }

        [UnityTest]
        public IEnumerator LaunchedWaveTravelsAfterManagerDies()
        {
            var actor = Isolate("中层经理");
            Place(actor, 9, 0);
            Place(_player, 12, 0);
            yield return new WaitForSeconds(.91f);
            Assert.AreEqual(_player.Max, _player.Current);
            var target = actor.GetComponent<MonsterSkillTarget>();
            target.ApplyDamage(target.CurrentHp, null);
            Assert.IsFalse(actor.gameObject.activeSelf);
            yield return new WaitForSeconds(.6f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
            CheckKnockback(1.5f, 12);
        }

        [UnityTest]
        public IEnumerator WaveCanBeSidesteppedAfterLock()
        {
            Isolate("中层经理");
            Place(_player, 13, 0);
            yield return new WaitForSeconds(.35f);
            Place(_player, 13, 2);
            yield return new WaitForSeconds(1.1f);
            Assert.AreEqual(_player.Max, _player.Current);
        }

        [UnityTest]
        public IEnumerator BumpHasWindupAndOneHit()
        {
            Isolate("实习生");
            yield return new WaitForSeconds(.12f);
            Assert.AreEqual(_player.Max, _player.Current);
            yield return new WaitForSeconds(.45f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
            CheckKnockback(.5f);
        }

        [UnityTest]
        public IEnumerator SlamUsesStrongKnockback()
        {
            Isolate("中层经理");
            yield return new WaitForSeconds(1.4f);
            CheckKnockback(2);
        }

        [UnityTest]
        public IEnumerator LockedTruckLungeCanBeIntercepted()
        {
            var actor = Isolate("上班族");
            var truck = Object.FindAnyObjectByType<TruckHealth>();
            var area = truck.GetComponent<TruckArea>();
            bool front = actor.GetComponent<MonsterTargeting>().TargetsFront;
            float sign = front ? 1 : -1;
            float wall = area.EndPoint(front).x;
            Place(_player, 0, 0);
            Place(actor, wall + sign * 1.39f, 0);
            float limit = Time.time + 13;
            var routine = actor.GetComponent<MonsterTruckRoutine>();
            while (!routine.CanAttackTruck && Time.time < limit) yield return new WaitForFixedUpdate();
            Assert.IsTrue(routine.CanAttackTruck);
            yield return new WaitForSeconds(.1f);
            Place(_player, wall + sign * .5f, 0);
            yield return new WaitForSeconds(.8f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
            Assert.AreEqual(truck.Max, truck.Current);
        }

        [UnityTest]
        public IEnumerator ManagerWaitsAtTruckAndHitsAgainWithoutWandering()
        {
            var manager = Isolate("中层经理");
            var truck = Object.FindAnyObjectByType<TruckHealth>();
            bool front = manager.GetComponent<MonsterTargeting>().TargetsFront;
            float wall = truck.GetComponent<TruckArea>().EndPoint(front).x;
            float x = wall + (front ? 1 : -1);
            Place(_player, 0, 0);
            Place(manager, x, 0);
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 3;
                float start = Time.time;
                // The first slam refills the truck. It must still consume the manager's attack timer.
                truck.TakeHit(truck.Max - 8);
                for (int hit = 0; hit <= 1; hit++)
                {
                    int expected = truck.Max - hit * 8;
                    while (truck.Current != expected && Time.time - start < 16)
                        yield return new WaitForFixedUpdate();
                    Assert.AreEqual(expected, truck.Current);
                    Assert.IsFalse(manager.GetComponent<MonsterTruckRoutine>().CanAttackTruck);
                    Assert.That(Time.time - start, Is.GreaterThanOrEqualTo(8));
                    Assert.That(manager.transform.position.x, Is.EqualTo(x).Within(.025f));
                    Assert.IsFalse(manager.GetComponent<MonsterTruckRoutine>().IsWandering);
                    start = Time.time;
                }
            }
            finally { Time.timeScale = scale; }
        }

        [UnityTest]
        public IEnumerator SlamTracksThenFreezesAndCanMiss()
        {
            var manager = Isolate("中层经理");
            yield return new WaitForSeconds(.12f);
            var ring = manager.GetComponent<LineRenderer>();
            Assert.IsTrue(ring.enabled);
            var before = ring.GetPosition(0);
            Place(_player, 10, 1.2f);
            yield return new WaitForSeconds(.34f);
            var locked = ring.GetPosition(0);
            Assert.Greater(locked.y, before.y + .5f);
            Place(_player, 10, -2.5f);
            yield return new WaitForSeconds(.32f);
            Assert.AreEqual(locked, ring.GetPosition(0));
            yield return new WaitForSeconds(.55f);
            Assert.AreEqual(_player.Max, _player.Current);
            Assert.IsFalse(ring.enabled);
        }

        [UnityTest]
        public IEnumerator StunCancelsPendingSlam()
        {
            var manager = Isolate("中层经理");
            yield return new WaitForSeconds(.55f);
            manager.GetComponent<MonsterSkillTarget>().ApplyStun(.7f);
            yield return new WaitForSeconds(1);
            Assert.IsFalse(manager.GetComponent<LineRenderer>().enabled);
            Assert.AreEqual(_player.Max, _player.Current);
        }

        [UnityTest]
        public IEnumerator EarlySlamDamagesBlockerWithoutBypassingTruckWait()
        {
            var manager = Isolate("中层经理");
            var truck = Object.FindAnyObjectByType<TruckHealth>();
            float end = truck.GetComponent<TruckArea>().ExteriorRect.xMax;
            Place(manager, end + 1.9f, 0);
            Place(_player, end + .6f, 0);
            yield return new WaitForSeconds(1.45f);
            Assert.AreEqual(_player.Max - 2, _player.Current);
            Assert.AreEqual(truck.Max, truck.Current);
        }

        [UnityTest]
        public IEnumerator ReadySlamDamagesTruckAndBlockerOnce()
        {
            var manager = Isolate("中层经理");
            var truck = Object.FindAnyObjectByType<TruckHealth>();
            bool front = manager.GetComponent<MonsterTargeting>().TargetsFront;
            float sign = front ? 1 : -1;
            float end = truck.GetComponent<TruckArea>().EndPoint(front).x;
            Place(manager, end + sign * 1.8f, 0);
            Place(_player, 0, 0);
            var routine = manager.GetComponent<MonsterTruckRoutine>();
            float limit = Time.time + 13;
            while (!routine.CanAttackTruck && Time.time < limit) yield return new WaitForFixedUpdate();
            Assert.IsTrue(routine.CanAttackTruck);
            Place(_player, end + sign * .6f, 0);
            yield return new WaitForSeconds(1.4f);
            Assert.AreEqual(_player.Max - 2, _player.Current);
            Assert.AreEqual(truck.Max - 8, truck.Current);
            Assert.IsFalse(routine.CanAttackTruck);
            Assert.IsFalse(routine.IsWandering);
        }
    }
}
#endif
