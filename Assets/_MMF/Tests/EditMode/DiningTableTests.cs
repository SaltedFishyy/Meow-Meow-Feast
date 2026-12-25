using System.Reflection;
using MMF.Combat;
using MMF.Data;
using MMF.Truck;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class DiningTableTests
    {
        private GameObject _root;
        private DiningTable _table;
        private DiningTuning _tuning;
        private CustomerTuning _customers;
        private ItemDefinition _dish;
        private TruckSeat[] _seats;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Table");
            _tuning = ScriptableObject.CreateInstance<DiningTuning>();
            _customers = ScriptableObject.CreateInstance<CustomerTuning>();
            _dish = ScriptableObject.CreateInstance<ItemDefinition>();
            Set(_dish, "_foodKind", ItemDefinition.FoodKind.Main);
            _seats = new[] { Child().AddComponent<TruckSeat>(), Child().AddComponent<TruckSeat>() };
            var layout = _root.AddComponent<TruckSeats>();
            Set(layout, "_seats", _seats);
            _table = _root.AddComponent<DiningTable>();
            Set(_table, "_tuning", _tuning);
            Set(_table, "_seats", layout);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_dish);
            Object.DestroyImmediate(_customers);
            Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void CanServeChecksGuestsFoodAndAvailabilityWithoutServing()
        {
            Assert.IsFalse(_table.CanServe(_dish));
            var guest = Sit(0, 10f);
            Set(_dish, "_foodKind", ItemDefinition.FoodKind.None);
            Assert.IsFalse(_table.CanServe(_dish));
            Set(_dish, "_foodKind", ItemDefinition.FoodKind.Main);
            Assert.IsTrue(_table.CanServe(_dish));
            Assert.IsNull(_table.CurrentDish);
            Assert.AreEqual(10f, guest.Progress);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsFalse(_table.CanServe(_dish));
            Assert.AreSame(_dish, _table.CurrentDish);
            Assert.AreEqual(50f, guest.Progress);
        }

        [Test]
        public void TableStaysBusyEvenAfterEveryoneLeaves()
        {
            Assert.IsNull(_table.CurrentDish);
            Assert.AreEqual(0f, _table.Progress);
            Sit(0, 10f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreSame(_dish, _table.CurrentDish);
            Object.DestroyImmediate(_seats[0].Occupant.gameObject);
            Elapse(2);
            Assert.AreEqual(0.5f, _table.Progress, 0.001f);
            var late = Sit(1, 20f);
            Assert.IsFalse(_table.TryServe(_dish));
            Assert.AreEqual(20f, late.Progress);
            Elapse(4);
            Assert.IsNull(_table.CurrentDish);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreEqual(60f, late.Progress);
        }

        [Test]
        public void DurationChangesApplyToTheCurrentMeal()
        {
            Sit(0, 10f);
            Assert.IsTrue(_table.TryServe(_dish));
            Elapse(2);
            Set(_tuning, "_eatSeconds", 8f);
            Assert.AreEqual(0.25f, _table.Progress, 0.001f);
            Set(_tuning, "_eatSeconds", 2f);
            Assert.IsTrue(_table.TryServe(_dish));
            Set(_tuning, "_eatSeconds", 0f);
            Elapse(0);
            Assert.IsNull(_table.CurrentDish);
        }

        [Test]
        public void MainAddsFortyToEachGuestsOwnProgress()
        {
            var first = Sit(0, 10f);
            var second = Sit(1, 45f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreEqual(50f, first.Progress);
            Assert.AreEqual(85f, second.Progress);
        }

        [Test]
        public void OnlyTheRepeatGuestGetsHalfThePause()
        {
            Set(_dish, "_foodKind", ItemDefinition.FoodKind.Snack);
            var first = Sit(0, 20f);
            Assert.IsTrue(_table.TryServe(_dish));
            first.Tick(30f, 1f);
            Elapse(30);
            var second = Sit(1, 40f);
            Assert.IsTrue(_table.TryServe(_dish));
            first.Tick(15f, 1f);
            second.Tick(15f, 1f);
            Assert.IsFalse(first.IsPaused);
            Assert.IsTrue(second.IsPaused);
            second.Tick(15f, 1f);
            Assert.IsFalse(second.IsPaused);
            Assert.AreEqual(20f, first.Progress);
            Assert.AreEqual(40f, second.Progress);
        }

        [Test]
        public void EmptyOrFullyCuredTableRejectsDish()
        {
            Assert.IsFalse(_table.TryServe(_dish));
            var guest = Sit(0, 70f);
            guest.EatMain(40f);
            Assert.IsFalse(_table.CanServe(_dish));
            Assert.IsFalse(_table.TryServe(_dish));
            Assert.IsNull(_table.CurrentDish);
        }

        private GameObject Child()
        {
            var child = new GameObject();
            child.transform.SetParent(_root.transform);
            return child;
        }

        private CustomerCondition Sit(int index, float progress)
        {
            var body = Child();
            var guest = body.AddComponent<Customer>();
            var condition = new CustomerCondition(progress);
            Set(guest, "_condition", condition);
            Set(guest, "_tuning", _customers);
            Set(guest, "_body", body.AddComponent<Rigidbody2D>());
            Set(guest, "_collider", body.AddComponent<BoxCollider2D>());
            _seats[index].Bind(guest);
            return condition;
        }

        private void Elapse(double seconds)
        {
            Set(_table, "_servedAt", Time.timeAsDouble - seconds);
            typeof(DiningTable).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_table, null);
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
