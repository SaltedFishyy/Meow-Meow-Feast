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
        private DishDefinition _recipe;
        private TruckSeat[] _seats;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Table");
            _tuning = ScriptableObject.CreateInstance<DiningTuning>();
            _customers = ScriptableObject.CreateInstance<CustomerTuning>();
            _recipe = ScriptableObject.CreateInstance<DishDefinition>();
            Set(_recipe, "_kind", DishDefinition.DishKind.Main);
            Set(_recipe, "_progressGain", 40f);
            _dish = ScriptableObject.CreateInstance<ItemDefinition>();
            Set(_dish, "_dish", _recipe);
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
            Object.DestroyImmediate(_recipe);
            Object.DestroyImmediate(_customers);
            Object.DestroyImmediate(_tuning);
        }

        [Test]
        public void CanServeChecksFoodAndSpaceWithoutServing()
        {
            Assert.IsTrue(_table.CanServe(_dish));
            Assert.IsFalse(_table.CanServe(null));
            var guest = Sit(0, 10f);
            Set(_dish, "_dish", null);
            Assert.IsFalse(_table.CanServe(_dish));
            Set(_dish, "_dish", _recipe);
            Assert.IsTrue(_table.CanServe(_dish));
            Assert.AreEqual(-1, _table.CurrentSlot);
            Assert.AreEqual(10f, guest.Progress);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsTrue(_table.CanServe(_dish));
            Assert.AreSame(_dish, _table.DishAt(_table.CurrentSlot));
            Assert.AreEqual(10f, guest.Progress);
            Elapse(4);
            Assert.AreEqual(50f, guest.Progress);
        }

        [Test]
        public void TableStaysBusyEvenAfterEveryoneLeaves()
        {
            Assert.AreEqual(-1, _table.CurrentSlot);
            Assert.AreEqual(0f, _table.Progress);
            Sit(0, 10f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreSame(_dish, _table.DishAt(_table.CurrentSlot));
            Object.DestroyImmediate(_seats[0].Occupant.gameObject);
            Elapse(2);
            Assert.AreEqual(0.5f, _table.Progress, 0.001f);
            var late = Sit(1, 20f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreEqual(20f, late.Progress);
            Elapse(4);
            Assert.IsNull(_table.DishAt(0));
            Assert.AreEqual(1, _table.CurrentSlot);
            Assert.AreSame(_dish, _table.DishAt(_table.CurrentSlot));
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
            Assert.AreEqual(-1, _table.CurrentSlot);
        }

        [Test]
        public void MainAddsFortyToEachGuestsOwnProgress()
        {
            var first = Sit(0, 10f);
            var second = Sit(1, 45f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreEqual(10f, first.Progress);
            Assert.AreEqual(45f, second.Progress);
            Elapse(4);
            Assert.AreEqual(50f, first.Progress);
            Assert.AreEqual(85f, second.Progress);
        }

        [Test]
        public void OnlyTheRepeatGuestGetsHalfThePause()
        {
            Set(_recipe, "_kind", DishDefinition.DishKind.Snack);
            Set(_recipe, "_progressGain", 0f);
            Set(_recipe, "_pauseSeconds", 30f);
            var first = Sit(0, 20f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsFalse(first.IsPaused);
            Elapse(4);
            Assert.IsTrue(first.IsPaused);
            first.Tick(30f, 1f);
            var second = Sit(1, 40f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsFalse(first.IsPaused);
            Assert.IsFalse(second.IsPaused);
            Elapse(4);
            Assert.IsTrue(first.IsPaused);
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
        public void EmptyTableHoldsFourUntilSomeoneCanEat()
        {
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(_table.TryServe(_dish));
                Assert.AreSame(_dish, _table.DishAt(i));
            }
            Assert.IsFalse(_table.CanServe(_dish));
            Assert.IsFalse(_table.TryServe(_dish));
            Elapse(10);
            Assert.AreEqual(-1, _table.CurrentSlot);
            var guest = Sit(0, 20f);
            Assert.AreEqual(20f, guest.Progress);
            Elapse(0);
            Assert.AreEqual(0, _table.CurrentSlot);
            Assert.AreEqual(20f, guest.Progress);
            Elapse(3.9);
            Assert.AreEqual(20f, guest.Progress);
            Assert.IsFalse(_table.CanServe(_dish));
            Elapse(4);
            Assert.AreEqual(60f, guest.Progress);
            Assert.AreEqual(1, _table.CurrentSlot);
            Assert.IsNull(_table.DishAt(0));
            Elapse(4);
            Assert.AreEqual(-1, _table.CurrentSlot);
            Assert.AreEqual(100f, guest.Progress);
            Assert.IsNull(_table.DishAt(1));
            Assert.IsTrue(_table.CanServe(_dish));
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreEqual(-1, _table.CurrentSlot);
            Assert.AreSame(_dish, _table.DishAt(2));
            Assert.AreSame(_dish, _table.DishAt(3));
            var next = Sit(1, 10f);
            Elapse(0);
            Assert.AreEqual(2, _table.CurrentSlot);
            Assert.AreEqual(10f, next.Progress);
            Elapse(4);
            Assert.AreEqual(50f, next.Progress);
        }

        [Test]
        public void DepartedGuestMissesTheMeal()
        {
            var leaving = Sit(0, 10f);
            var staying = Sit(1, 20f);
            Assert.IsTrue(_table.TryServe(_dish));
            Elapse(2);
            Object.DestroyImmediate(_seats[0].Occupant.gameObject);
            Elapse(4);
            Assert.AreEqual(10f, leaving.Progress);
            Assert.AreEqual(60f, staying.Progress);
        }

        [Test]
        public void ServingAtDeadlineFinishesOnceBeforeStartingNextDish()
        {
            var first = Sit(0, 90f);
            var second = Sit(1, 10f);
            bool removedAtCure = false;
            first.Cured += () => removedAtCure = _table.DishAt(0) == null;
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsTrue(_table.TryServe(_dish));
            Elapse(3.9);
            Assert.AreEqual(90f, first.Progress);
            Assert.AreEqual(10f, second.Progress);
            Set(_table, "_servedAt", Time.timeAsDouble - 4);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsTrue(removedAtCure);
            Assert.AreEqual(100f, first.Progress);
            Assert.IsFalse(_seats[0].Occupant.CanEat);
            Assert.AreEqual(50f, second.Progress);
            Assert.AreEqual(1, _table.CurrentSlot);
            Elapse(0);
            Assert.AreEqual(50f, second.Progress);
            Elapse(4);
            Assert.AreEqual(90f, second.Progress);
            Assert.AreEqual(0, _table.CurrentSlot);
        }

        [Test]
        public void WaitingDishStaysWhenEveryoneLeaves()
        {
            Sit(0, 10f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsTrue(_table.TryServe(_dish));
            Object.DestroyImmediate(_seats[0].Occupant.gameObject);
            Elapse(4);
            Assert.IsNull(_table.DishAt(0));
            Assert.AreSame(_dish, _table.DishAt(1));
            Assert.AreEqual(-1, _table.CurrentSlot);
        }

        [Test]
        public void InstantMealsAreLimitedAcrossInputAndUpdate()
        {
            Set(_tuning, "_eatSeconds", 0f);
            var guest = Sit(0, 10f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsNull(_table.DishAt(0));
            Assert.IsTrue(_table.TryServe(_dish));
            Elapse(0);
            Assert.AreEqual(50f, guest.Progress);
            Assert.AreSame(_dish, _table.DishAt(0));
            Assert.AreEqual(-1, _table.CurrentSlot);
            Set(_table, "_instantMealFrame", Time.frameCount - 1);
            Elapse(0);
            Assert.AreEqual(90f, guest.Progress);
            Assert.IsNull(_table.DishAt(0));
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
