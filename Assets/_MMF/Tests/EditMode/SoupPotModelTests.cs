using System.Collections.Generic;
using MMF.Cooking;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using State = MMF.Cooking.SoupPotModel.CookingState;

namespace MMF.Tests.EditMode
{
    public sealed class SoupPotModelTests
    {
        private readonly List<ScriptableObject> _assets = new();
        private SoupTuning _tuning;
        private SoupPotModel _pot;
        private ItemDefinition _meat, _mushroom, _fried, _burnt, _mushroomSoup, _meatSoup, _stew;

        [SetUp]
        public void SetUp()
        {
            _tuning = Create<SoupTuning>();
            _fried = Create<ItemDefinition>();
            _burnt = Create<ItemDefinition>();
            _mushroom = Create<ItemDefinition>();
            _meat = Create<ItemDefinition>();
            SetReference(_mushroom, "_fryingResult", _fried);
            SetReference(_meat, "_fryingResult", _fried);
            _mushroomSoup = Soup(_mushroom, _mushroom);
            _meatSoup = Soup(_meat, _mushroom);
            _stew = Soup();
            SetList(_tuning, "_soups", Soup(), _mushroomSoup, _meatSoup);
            SetReference(_tuning, "_stew", _stew);
            _pot = new SoupPotModel(_tuning, _burnt);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets) Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [TestCase(0f, 12f)]
        [TestCase(0.5f, 6f)]
        [TestCase(1f, 4f)]
        public void CookingInterpolatesRates(float strength, float seconds)
        {
            _pot.TryPlace(_meat);
            _pot.Tick(seconds - 1f, strength);
            Assert.AreEqual(State.Cooking, _pot.State);
            _pot.Tick(1f, strength);
            Assert.AreEqual(State.Ready, _pot.State);
            Assert.AreEqual(1f, _pot.Progress);
            Assert.AreEqual(0f, _pot.ReadyElapsed, 1e-6f);
        }

        [TestCase("菇菇", "蘑菇汤")]
        [TestCase("肉菇", "肉菇汤")]
        [TestCase("菇肉", "肉菇汤")]
        [TestCase("菇", "乱炖")]
        [TestCase("肉菇菇", "乱炖")]
        [TestCase("肉肉", "乱炖")]
        public void MatchesExactIngredientsAtCompletion(string ingredients, string result)
        {
            foreach (char ingredient in ingredients)
                Assert.IsTrue(_pot.TryPlace(ingredient == '菇' ? _mushroom : _meat));
            _pot.Tick(12f, 0f);
            var expected = result == "蘑菇汤" ? _mushroomSoup : result == "肉菇汤" ? _meatSoup : _stew;
            Assert.AreSame(expected, _pot.Item);
            Assert.IsFalse(_pot.TryPlace(_meat));
            Assert.IsTrue(_pot.TryTakeBack(out var soup));
            Assert.AreSame(expected, soup);
            Assert.AreEqual(State.Empty, _pot.State);
            Assert.IsNull(_pot.Item);
        }

        [Test]
        public void OnlyThreeRawItemsFit()
        {
            Assert.IsFalse(_pot.TryPlace(null));
            Assert.IsFalse(_pot.TryPlace(_fried));
            Assert.IsFalse(_pot.TryPlace(_stew));
            Assert.IsFalse(_pot.TryPlace(_burnt));
            for (int i = 0; i < 3; i++) Assert.IsTrue(_pot.TryPlace(_meat));
            Assert.IsFalse(_pot.TryPlace(_mushroom));
            Assert.AreEqual(3, _pot.Ingredients.Count);
        }

        [Test]
        public void LastInFirstOutPreservesProgressUntilEmpty()
        {
            int changes = 0;
            _pot.StateChanged += () => changes++;
            _pot.TryPlace(_meat);
            _pot.Tick(6f, 0f);
            _pot.TryPlace(_mushroom);
            Assert.AreEqual(0.5f, _pot.Progress);
            Assert.IsTrue(_pot.TryTakeBack(out var last));
            Assert.AreSame(_mushroom, last);
            Assert.AreSame(_meat, _pot.Item);
            Assert.AreEqual(0.5f, _pot.Progress);
            Assert.IsTrue(_pot.TryTakeBack(out var first));
            Assert.AreSame(_meat, first);
            Assert.AreEqual(State.Empty, _pot.State);
            Assert.AreEqual(0f, _pot.Progress);
            Assert.IsEmpty(_pot.Ingredients);
            Assert.IsFalse(_pot.TryTakeBack(out _));
            Assert.AreEqual(4, changes);
        }

        [Test]
        public void LateIngredientAndLiveSettingsAffectCurrentBatch()
        {
            _pot.TryPlace(_meat);
            _pot.Tick(6f, 0f);
            _pot.TryPlace(_mushroom);
            using var data = new SerializedObject(_tuning);
            data.FindProperty("_cookSeconds").floatValue = 8f;
            data.ApplyModifiedPropertiesWithoutUndo();
            _pot.Tick(5f, 0f);
            Assert.AreSame(_meatSoup, _pot.Item);
            Assert.AreEqual(1f, _pot.ReadyElapsed);
            data.FindProperty("_burnSeconds").floatValue = 2f;
            data.ApplyModifiedPropertiesWithoutUndo();
            _pot.Tick(1f, 0f);
            Assert.AreEqual(State.Burnt, _pot.State);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BurnsAfterSixReadySecondsEvenInOneTick(bool singleTick)
        {
            _pot.TryPlace(_meat);
            if (singleTick) _pot.Tick(18f, 0f);
            else
            {
                _pot.Tick(14f, 0f);
                Assert.AreEqual(2f, _pot.ReadyElapsed);
                _pot.Tick(3f, 1f);
                Assert.AreEqual(State.Ready, _pot.State);
                _pot.Tick(1f, 1f);
            }
            Assert.AreEqual(State.Burnt, _pot.State);
            Assert.IsFalse(_pot.TryPlace(_meat));
            Assert.IsTrue(_pot.TryTakeBack(out var item));
            Assert.AreSame(_burnt, item);
            Assert.AreEqual(State.Empty, _pot.State);
            Assert.AreEqual(0f, _pot.ReadyElapsed);
        }

        private T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        private ItemDefinition Soup(params ItemDefinition[] ingredients)
        {
            var dish = Create<DishDefinition>();
            SetList(dish, "_ingredients", ingredients);
            var item = Create<ItemDefinition>();
            SetReference(item, "_dish", dish);
            return item;
        }

        private static void SetReference(Object target, string field, Object value)
        {
            using var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetList(Object target, string field, params ItemDefinition[] items)
        {
            using var data = new SerializedObject(target);
            var list = data.FindProperty(field);
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
