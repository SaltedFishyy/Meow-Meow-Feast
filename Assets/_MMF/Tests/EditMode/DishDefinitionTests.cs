using System.Reflection;
using MMF.Combat;
using MMF.Data;
using NUnit.Framework;
using UnityEngine;
using Kind = MMF.Data.DishDefinition.DishKind;
using Tags = MMF.Data.DishDefinition.Tags;

namespace MMF.Tests
{
    public sealed class DishDefinitionTests
    {
        [TestCase("FriedMushroom", "煎蘑菇", Kind.Snack, 30f, 0f, Tags.Mushroom | Tags.Fried)]
        [TestCase("FriedMeat", "煎肉", Kind.Main, 0f, 40f, Tags.Meat | Tags.Fried)]
        [TestCase("MushroomSoup", "蘑菇汤", Kind.Snack, 40f, 10f, Tags.Mushroom | Tags.Soup)]
        [TestCase("MeatMushroomSoup", "肉菇汤", Kind.Main, 0f, 60f, Tags.Meat | Tags.Mushroom | Tags.Soup)]
        [TestCase("Stew", "乱炖", Kind.Main, 0f, 15f, Tags.Soup)]
        public void DefaultsMatchRecipe(string id, string name, Kind kind, float pause, float gain, Tags tags)
        {
            var meat = ScriptableObject.CreateInstance<ItemDefinition>();
            var mushroom = ScriptableObject.CreateInstance<ItemDefinition>();
            DishDefinition dish = null;
            try
            {
                // The EditMode assembly references only the runtime assembly.
                var builder = System.Type.GetType("MMF.Editor.PrototypeDishes, MMF.Editor", true);
                var factory = builder.GetMethod("CreateDefault", BindingFlags.Static | BindingFlags.NonPublic);
                dish = (DishDefinition)factory.Invoke(null, new object[] { id, meat, mushroom });
                Assert.AreEqual(name, dish.DisplayName);
                Assert.AreEqual(kind, dish.Kind);
                Assert.AreEqual(pause, dish.PauseSeconds);
                Assert.AreEqual(gain, dish.ProgressGain);
                Assert.AreEqual(tags, dish.DishTags);
                if (id == "MushroomSoup")
                    CollectionAssert.AreEqual(new[] { mushroom, mushroom }, dish.Ingredients);
                else if (id == "MeatMushroomSoup")
                    CollectionAssert.AreEqual(new[] { meat, mushroom }, dish.Ingredients);
                else
                    Assert.IsEmpty(dish.Ingredients);
            }
            finally
            {
                Object.DestroyImmediate(dish);
                Object.DestroyImmediate(meat);
                Object.DestroyImmediate(mushroom);
            }
        }

        [Test]
        public void MushroomSoupHalvesBothEffectsAndMainRestoresThem()
        {
            var condition = new CustomerCondition(10f);
            condition.EatSnack(40f, 10f, 0.5f);
            AssertPause(40f, 20f);
            condition.EatSnack(40f, 10f, 0.5f);
            AssertPause(20f, 25f);
            condition.EatMain(40f, 3f);
            AssertPause(3f, 65f);
            condition.EatSnack(40f, 10f, 0.5f);
            AssertPause(40f, 75f);

            void AssertPause(float seconds, float progress)
            {
                Assert.AreEqual(progress, condition.Progress);
                condition.Tick(seconds - 1f, 1f);
                Assert.IsTrue(condition.IsPaused);
                condition.Tick(1f, 1f);
                Assert.IsFalse(condition.IsPaused);
                Assert.AreEqual(progress, condition.Progress);
            }
        }

        [Test]
        public void SnackCuresImmediatelyAtFullProgress()
        {
            var condition = new CustomerCondition(90f);
            int cured = 0;
            condition.Cured += () => cured++;
            condition.EatSnack(40f, 10f, 0.5f);
            Assert.AreEqual(1, cured);
            Assert.IsFalse(condition.IsPaused);
            condition.Tick(200f, 1f);
            Assert.AreEqual(100f, condition.Progress);
            Assert.AreEqual(1, cured);
        }
    }
}
