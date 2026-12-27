using System.Reflection;
using MMF.Combat;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Tags = MMF.Data.DishDefinition.Tags;

namespace MMF.Tests
{
    public sealed class CustomerPreferenceTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const float Start = 5f; // Leave room to observe the full +90.
        private Customer _customer;
        private CustomerTuning _tuning;
        private SpeciesDefinition _species;
        private MonsterDefinition _monster;
        private int _events;

        [SetUp]
        public void SetUp()
        {
            var root = new GameObject("Customer", typeof(SpriteRenderer), typeof(Monster),
                typeof(MonsterAttack), typeof(MonsterTargeting), typeof(Customer));
            _customer = root.GetComponent<Customer>();
            _tuning = ScriptableObject.CreateInstance<CustomerTuning>();
            _species = ScriptableObject.CreateInstance<SpeciesDefinition>();
            _monster = ScriptableObject.CreateInstance<MonsterDefinition>();
            typeof(Monster).GetField("_definition", Private).SetValue(root.GetComponent<Monster>(), _monster);
            var data = new SerializedObject(_tuning);
            data.FindProperty("_startProgress").floatValue = Start;
            data.ApplyModifiedPropertiesWithoutUndo();
            typeof(Customer).GetField("_tuning", Private).SetValue(_customer, _tuning);
            typeof(Customer).GetMethod("Awake", Private).Invoke(_customer, null);
            _events = 0;
            _customer.FavoriteEaten += () => _events++;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_customer.gameObject);
            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_tuning);
            Object.DestroyImmediate(_monster);
        }

        [TestCase(Tags.Meat, "FriedMeat", 60, 0, 1)]
        [TestCase(Tags.Mushroom, "FriedMeat", 40, 0, 0)]
        [TestCase(Tags.Mushroom, "FriedMushroom", 0, 45, 1)]
        [TestCase(Tags.Mushroom, "MushroomSoup", 15, 60, 1)]
        [TestCase(Tags.Meat, "MeatMushroomSoup", 90, 0, 1)]
        [TestCase(Tags.Mushroom, "MeatMushroomSoup", 90, 0, 1)]
        [TestCase(Tags.Meat, "Stew", 15, 0, 0)]
        [TestCase(Tags.Mushroom, "Stew", 15, 0, 0)]
        [TestCase(Tags.Meat | Tags.Soup, "FriedMeat", 60, 0, 1)]
        [TestCase(Tags.Meat | Tags.Soup, "MeatMushroomSoup", 90, 0, 1)]
        public void DishEffects(Tags favorites, string name, float gain, float pause, int events)
        {
            SetFavorites(favorites);
            Seat();
            _customer.TryFeed(Dish(name));
            Assert.That(_customer.Progress, Is.EqualTo(Start + gain));
            Assert.That(_events, Is.EqualTo(events));
            AssertPause(pause);
        }

        [Test]
        public void NoSpeciesUsesBaseEffects()
        {
            Seat();
            _customer.TryFeed(Dish("MushroomSoup"));
            Assert.That(_customer.Progress, Is.EqualTo(Start + 10f));
            Assert.That(_events, Is.Zero);
            AssertPause(40f);
        }

        [Test]
        public void SecondFavoriteSnackAddsHalfOfBothEffects()
        {
            SetFavorites(Tags.Mushroom);
            Seat();
            var soup = Dish("MushroomSoup");
            _customer.TryFeed(soup);
            _customer.TryFeed(soup);
            Assert.That(_customer.Progress, Is.EqualTo(Start + 22.5f));
            Assert.That(_events, Is.EqualTo(2));
            AssertPause(90f);
        }

        [Test]
        public void OnlyAcceptedFavoritesFireIncludingTheCuringBiteBeforePurification()
        {
            SetFavorites(Tags.Meat);
            var meat = Dish("FriedMeat");
            var collider = _customer.GetComponent<BoxCollider2D>();
            _customer.FavoriteEaten += () => Assert.That(collider.enabled, Is.True);
            _customer.TryFeed(meat);
            Seat();
            _customer.TryFeed(null);
            Assert.That(_events, Is.Zero);
            _customer.TryFeed(meat);
            Assert.That(_events, Is.EqualTo(1));
            _customer.TryFeed(meat);
            Assert.That(_events, Is.EqualTo(2));
            Assert.That(collider.enabled, Is.False);
            _customer.TryFeed(meat);
            Assert.That(_events, Is.EqualTo(2));
        }

        private void SetFavorites(Tags tags)
        {
            var data = new SerializedObject(_species);
            data.FindProperty("_favoriteTags").intValue = (int)tags;
            data.ApplyModifiedPropertiesWithoutUndo();
            typeof(Customer).GetProperty(nameof(Customer.Species)).SetValue(_customer, _species);
        }

        private void Seat() => typeof(Customer).GetMethod("Sit", Private)
            .Invoke(_customer, new object[] { Vector2.zero });

        private static DishDefinition Dish(string name)
        {
            var dish = AssetDatabase.LoadAssetAtPath<DishDefinition>($"Assets/_MMF/Data/Dishes/{name}.asset");
            Assert.That(dish, Is.Not.Null, name);
            return dish;
        }

        private void AssertPause(float seconds)
        {
            float progress = _customer.Progress;
            var condition = (CustomerCondition)typeof(Customer).GetField("_condition", Private).GetValue(_customer);
            if (seconds > 0f)
            {
                condition.Tick(seconds - 0.5f, 1f);
                Assert.That(_customer.IsPaused, Is.True);
                condition.Tick(0.5f, 1f);
            }
            Assert.That(_customer.IsPaused, Is.False);
            Assert.That(_customer.Progress, Is.EqualTo(progress));
        }
    }
}
