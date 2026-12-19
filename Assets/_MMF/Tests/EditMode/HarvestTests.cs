using MMF.Cooking;
using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class HarvestTests
    {
        private IngredientTuning _tuning;
        private ItemDefinition _item;
        private CropPlant _plant;

        [SetUp]
        public void SetUp()
        {
            _tuning = ScriptableObject.CreateInstance<IngredientTuning>();
            _item = ScriptableObject.CreateInstance<ItemDefinition>();
            using var data = new SerializedObject(_tuning);
            var crops = data.FindProperty("_vegetables");
            crops.arraySize = 1;
            var row = crops.GetArrayElementAtIndex(0);
            row.FindPropertyRelative("_item").objectReferenceValue = _item;
            row.FindPropertyRelative("_region").rectValue = new Rect(0, 0, 1, 1);
            row.FindPropertyRelative("_count").intValue = 3;
            row.FindPropertyRelative("_holdSeconds").floatValue = 1f;
            data.ApplyModifiedPropertiesWithoutUndo();
            _plant = NewPlant();
        }

        private CropPlant NewPlant() => new CropPlant(_tuning, _tuning.Vegetables[0], Vector2.zero, 0);

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_tuning);
            UnityEngine.Object.DestroyImmediate(_item);
        }

        [TestCase(0, CropPlant.Stage.Seedling, 0)]
        [TestCase(5, CropPlant.Stage.Growing, 0)]
        [TestCase(9.99, CropPlant.Stage.Growing, 0)]
        [TestCase(10, CropPlant.Stage.Ripe, 1)]
        [TestCase(19.99, CropPlant.Stage.Ripe, 1)]
        [TestCase(20, CropPlant.Stage.Abundant, 2)]
        public void StageAndQuantityAgree(double time, CropPlant.Stage stage, int count)
        {
            Assert.That(_plant.StageAt(time), Is.EqualTo(stage));
            Assert.That(_plant.YieldAt(time), Is.EqualTo(count));
        }

        [Test]
        public void RejectsUnripeShortAndDistantAttemptsWithoutReset()
        {
            Assert.That(_plant.Harvest(5, 6, Vector2.zero), Is.Zero);
            Assert.That(_plant.Harvest(10, 10.9, Vector2.zero), Is.Zero);
            Assert.That(_plant.Harvest(10, 11, Vector2.right * 2), Is.Zero);
            Assert.That(_plant.Harvest(10, 11, Vector2.right), Is.EqualTo(1));
        }

        [Test]
        public void OneWinnerPerCropAndIndependentRegrowth()
        {
            var other = NewPlant();
            Assert.That(_plant.Harvest(19, 20, Vector2.zero), Is.EqualTo(2));
            Assert.That(_plant.Harvest(19, 20, Vector2.zero), Is.Zero);
            Assert.That(_plant.StageAt(20), Is.EqualTo(CropPlant.Stage.Seedling));
            Assert.That(other.StageAt(20), Is.EqualTo(CropPlant.Stage.Abundant));
            Assert.That(_plant.Harvest(19, 31, Vector2.zero), Is.Zero);
            Assert.That(_plant.Harvest(30, 31, Vector2.zero), Is.EqualTo(1));
        }

        [Test]
        public void LiveGrowthAndYieldChangesAlsoSupportTapHarvest()
        {
            using var data = new SerializedObject(_tuning);
            data.FindProperty("_growingSeconds").floatValue = 1f;
            data.FindProperty("_yield").intValue = 3;
            data.FindProperty("_vegetables").GetArrayElementAtIndex(0)
                .FindPropertyRelative("_holdSeconds").floatValue = 0f;
            data.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(_plant.Harvest(6, 6, Vector2.zero), Is.EqualTo(3));
        }

        [Test]
        public void LayoutRespectsRegionTruckSpacingAndBlockedSites()
        {
            var map = new Rect(-16, -9, 32, 18);
            var truck = new Rect(-6, -3.5f, 12, 7);
            for (int seed = 0; seed < 32; seed++)
            {
                var plants = CropLayout.Create(_tuning, map, truck, point => point.x < 0,
                    new System.Random(seed), 0);
                Assert.That(plants.Count, Is.EqualTo(3));
                for (int i = 0; i < plants.Count; i++)
                {
                    var p = plants[i].Position;
                    Assert.That(plants[i].Item, Is.SameAs(_item));
                    Assert.That(p.x, Is.InRange(0f, 15f));
                    Assert.That(p.y, Is.InRange(-8f, 8f));
                    Assert.IsFalse(truck.Contains(p));
                    for (int j = 0; j < i; j++)
                        Assert.That(Vector2.Distance(p, plants[j].Position), Is.GreaterThanOrEqualTo(_tuning.Spacing));
                }
            }
        }
    }
}
