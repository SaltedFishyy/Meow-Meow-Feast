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
        private ItemDefinition _mushroom;
        private SpeciesDefinition _species;
        private System.Array _meals;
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
            Set(_recipe, "_tags", DishDefinition.Tags.Meat);
            _mushroom = ScriptableObject.CreateInstance<ItemDefinition>();
            var mushroomRecipe = ScriptableObject.CreateInstance<DishDefinition>();
            Set(mushroomRecipe, "_tags", DishDefinition.Tags.Mushroom);
            Set(_mushroom, "_dish", mushroomRecipe);
            _species = ScriptableObject.CreateInstance<SpeciesDefinition>();
            _seats = new TruckSeat[4];
            for (int i = 0; i < _seats.Length; i++) _seats[i] = Child().AddComponent<TruckSeat>();
            var layout = _root.AddComponent<TruckSeats>();
            Set(layout, "_seats", _seats);
            _table = _root.AddComponent<DiningTable>();
            Set(_table, "_tuning", _tuning);
            Set(_table, "_seats", layout);
            InvokeTable("Awake");
            _meals = (System.Array)typeof(DiningTable).GetField("_meals",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_table);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_mushroom.Dish);
            Object.DestroyImmediate(_mushroom);
            Object.DestroyImmediate(_species);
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
            Assert.IsNull(_table.EatingAt(0));
            Assert.AreEqual(10f, guest.Progress);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsTrue(_table.CanServe(_dish));
            Assert.AreSame(_dish, _table.EatingAt(0));
            Assert.AreEqual(10f, guest.Progress);
            Elapse(4);
            Assert.AreEqual(50f, guest.Progress);
        }

        [Test]
        public void ReplacementStartsFromZero()
        {
            Sit(0, 10f);
            _table.TryServe(_dish);
            Elapse(2);
            Object.DestroyImmediate(_seats[0].Occupant.gameObject);
            var next = Sit(0, 20f);
            Elapse(4);
            Assert.AreEqual(20f, next.Progress);
            Assert.AreEqual(0f, _table.ProgressAt(0));
            Elapse(4);
            Assert.AreEqual(60f, next.Progress);
        }

        [Test]
        public void DurationChangesApplyToTheCurrentMeal()
        {
            Sit(0, 10f);
            Assert.IsTrue(_table.TryServe(_dish));
            Elapse(2);
            Set(_tuning, "_eatSeconds", 8f);
            Assert.AreEqual(0.25f, _table.ProgressAt(0), 0.001f);
            Set(_tuning, "_eatSeconds", 2f);
            Assert.IsTrue(_table.TryServe(_dish));
            Set(_tuning, "_eatSeconds", 0f);
            Elapse(0);
            Assert.IsNull(_table.EatingAt(0));
        }

        [Test]
        public void MainAddsFortyToEachGuestsOwnProgress()
        {
            var first = Sit(0, 10f);
            var second = Sit(1, 45f);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.AreEqual(10f, first.Progress);
            Assert.IsTrue(_table.TryServe(_dish));
            Assert.IsTrue(_table.IsEating(0) && _table.IsEating(1));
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
            Assert.IsTrue(_table.TryServe(_dish));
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
            Assert.IsNull(_table.EatingAt(0));
            var guest = Sit(0, 20f);
            Assert.AreEqual(20f, guest.Progress);
            Elapse(0);
            Assert.AreSame(_dish, _table.EatingAt(0));
            Elapse(3.9);
            Assert.IsFalse(_table.CanServe(_dish));
            AgeMeals(4);
            Assert.IsTrue(_table.CanServe(_dish));
            Assert.AreEqual(20f, guest.Progress);
            Assert.IsTrue(_table.TryServe(_mushroom));
            Assert.AreEqual(60f, guest.Progress);
            Assert.AreSame(_mushroom, _table.DishAt(0));
            Assert.IsTrue(_table.IsEating(1));
        }

        [Test]
        public void SinglePortionFeedsOnlyOneGuest()
        {
            var first = Sit(0, 10f);
            var second = Sit(1, 10f);
            _table.TryServe(_dish);
            Elapse(4);
            Assert.AreEqual(60f, first.Progress + second.Progress);
            Assert.IsNull(_table.DishAt(0));
        }

        [TestCase(DishDefinition.Tags.Meat, true, true)]
        [TestCase(DishDefinition.Tags.Mushroom, false, false)]
        [TestCase(DishDefinition.Tags.Soup, true, false)]
        [TestCase(DishDefinition.Tags.Meat | DishDefinition.Tags.Mushroom, false, true)]
        public void PreferenceThenServingOrder(DishDefinition.Tags favorite, bool mushroomFirst, bool eatsMeat)
        {
            _table.TryServe(mushroomFirst ? _mushroom : _dish);
            _table.TryServe(mushroomFirst ? _dish : _mushroom);
            Sit(0, 10f);
            Prefer(favorite);
            Elapse(0);
            Assert.AreSame(eatsMeat ? _dish : _mushroom, _table.EatingAt(0));
        }

        [Test]
        public void FanGetsLastFavoriteBeforeEarlierSeat()
        {
            Sit(0, 10f);
            Sit(1, 10f);
            Prefer(DishDefinition.Tags.Meat, 1);
            _table.TryServe(_dish);
            Assert.IsNull(_table.EatingAt(0));
            Assert.AreSame(_dish, _table.EatingAt(1));
        }

        [Test]
        public void NewFavoriteDoesNotInterruptMeal()
        {
            Sit(0, 10f);
            Prefer(DishDefinition.Tags.Meat);
            _table.TryServe(_mushroom);
            Elapse(2);
            _table.TryServe(_dish);
            Assert.AreSame(_mushroom, _table.EatingAt(0));
            Assert.AreEqual(0.5f, _table.ProgressAt(0), 0.001f);
            Elapse(4);
            Assert.AreSame(_dish, _table.EatingAt(0));
        }

        [Test]
        public void TurningReturnsPortion()
        {
            var guest = Sit(0, 1f);
            _table.TryServe(_dish);
            Elapse(2);
            guest.Tick(2f, 1f);
            Elapse(4);
            Assert.AreEqual(1, _table.RemainingAt(0));
            Assert.IsFalse(_table.IsEating(0));
            Assert.AreEqual(0f, guest.Progress);
        }

        [Test]
        public void PartialSoupDoesNotFreeSlotAtDeadline()
        {
            Sit(0, 10f);
            ServeSoup();
            for (int i = 1; i < 4; i++) Assert.IsTrue(_table.TryServe(_mushroom));
            AgeMeals(4);
            Assert.IsFalse(_table.CanServe(_dish));
            Assert.IsFalse(_table.TryServe(_dish));
            Elapse(4);
            Assert.AreEqual(3, _table.RemainingAt(0));
        }

        [Test]
        public void InstantLimitBelongsToEachGuest()
        {
            Set(_tuning, "_eatSeconds", 0f);
            var first = Sit(0, 10f);
            var second = Sit(1, 20f);
            ServeSoup();
            Assert.AreEqual(25f, first.Progress);
            Assert.AreEqual(35f, second.Progress);
            Object.DestroyImmediate(_seats[0].Occupant.gameObject);
            var next = Sit(0, 30f);
            Elapse(0);
            Assert.AreEqual(45f, next.Progress);
            Assert.AreEqual(35f, second.Progress);
            Assert.AreEqual(1, _table.RemainingAt(0));
        }

        private void ServeSoup()
        {
            Set(_recipe, "_portions", 4);
            Set(_recipe, "_tags", DishDefinition.Tags.Soup);
            Set(_recipe, "_progressGain", 15f);
            Assert.IsTrue(_table.TryServe(_dish));
        }

        [Test]
        public void FourGuestsFinishSoupTogether()
        {
            var guests = new CustomerCondition[4];
            for (int i = 0; i < guests.Length; i++) guests[i] = Sit(i, 10f);
            ServeSoup();
            Assert.AreEqual(4, _table.RemainingAt(0));
            for (int i = 0; i < 4; i++) Assert.AreSame(_dish, _table.EatingAt(i));
            Elapse(4);
            foreach (var guest in guests) Assert.AreEqual(25f, guest.Progress);
            Assert.IsNull(_table.DishAt(0));
        }

        [Test]
        public void OneGuestEatsFourPortionsConsecutively()
        {
            var guest = Sit(0, 10f);
            ServeSoup();
            for (int left = 3; left >= 0; left--)
            {
                Elapse(4);
                Assert.AreEqual(left, _table.RemainingAt(0));
            }
            Assert.AreEqual(70f, guest.Progress);
            Assert.IsNull(_table.DishAt(0));
        }

        [Test]
        public void CureOccursAfterDeductionAndLeavesOtherPortions()
        {
            var guest = Sit(0, 90f);
            int atCure = -1;
            guest.Cured += () => atCure = _table.RemainingAt(0);
            ServeSoup();
            Elapse(2);
            Assert.AreEqual(-1, atCure);
            Elapse(4);
            Assert.AreEqual(3, atCure);
            Assert.IsNull(_table.EatingAt(0));
            Elapse(4);
            Assert.AreEqual(3, _table.RemainingAt(0));
        }

        private void Prefer(DishDefinition.Tags tags, int seat = 0)
        {
            Set(_species, "_favoriteTags", tags);
            typeof(Customer).GetProperty(nameof(Customer.Species)).SetValue(_seats[seat].Occupant, _species);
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
            Assert.IsNull(_table.EatingAt(0));
            Set(_meals.GetValue(0), "InstantFrame", Time.frameCount - 1);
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
            AgeMeals(seconds);
            InvokeTable("Update");
        }

        private void AgeMeals(double seconds)
        {
            foreach (var meal in _meals) Set(meal, "StartedAt", Time.timeAsDouble - seconds);
        }

        private void InvokeTable(string method) =>
            typeof(DiningTable).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_table, null);

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(target, value);
    }
}
