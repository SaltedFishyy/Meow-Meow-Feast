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
        public IEnumerator LoadCombatCopy()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_MMF/Scenes/Combat Prototype.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            _player = Object.FindAnyObjectByType<PlayerHealth>();
            _enemies = Object.FindObjectsByType<EnemyBrain>(FindObjectsInactive.Exclude);
            Object.FindAnyObjectByType<MonsterSpawner>().enabled = false;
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

        private void CheckKnockback(float multiplier)
        {
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerHealthTuning>("Assets/_MMF/Data/Tuning/PlayerHealthTuning.asset");
            float dx = _player.GetComponent<Rigidbody2D>().position.x - 11.2f;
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
        public IEnumerator LungeCanMissAfterLock()
        {
            Isolate("上班族");
            yield return new WaitForSeconds(.2f);
            Place(_player, 10, 2);
            yield return new WaitForSeconds(.6f);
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
            yield return new WaitForSeconds(.85f);
            Assert.AreEqual(_player.Max - 1, _player.Current);
            CheckKnockback(1);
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
                for (int hit = 1; hit <= 2; hit++)
                {
                    while (truck.Current > truck.Max - hit * 8 && Time.time - start < 16)
                        yield return new WaitForFixedUpdate();
                    Assert.AreEqual(truck.Max - hit * 8, truck.Current);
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
        public IEnumerator SlamDamagesBlockerAndTruckOnce()
        {
            var manager = Isolate("中层经理");
            var truck = Object.FindAnyObjectByType<TruckHealth>();
            float end = truck.GetComponent<TruckArea>().ExteriorRect.xMax;
            Place(manager, end + 1.9f, 0);
            Place(_player, end + .6f, 0);
            yield return new WaitForSeconds(1.45f);
            Assert.AreEqual(_player.Max - 2, _player.Current);
            Assert.AreEqual(truck.Max - 8, truck.Current);
        }
    }
}
#endif
