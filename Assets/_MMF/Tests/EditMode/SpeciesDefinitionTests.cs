using MMF.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class SpeciesDefinitionTests
    {
        [TestCase(1f, 1f, 50)]
        [TestCase(3f, 0f, 100)]
        [TestCase(0f, 0f, 50)]
        public void PickSplitsSamplesByWeight(float first, float second, int expectedFirst)
        {
            var cat = ScriptableObject.CreateInstance<SpeciesDefinition>();
            var rabbit = ScriptableObject.CreateInstance<SpeciesDefinition>();
            try
            {
                SetWeight(cat, first);
                SetWeight(rabbit, second);
                var species = new[] { cat, rabbit };
                for (int i = 0; i <= 100; i++)
                {
                    var expected = i < expectedFirst || expectedFirst == 100 ? cat : rabbit;
                    Assert.AreSame(expected, SpeciesDefinition.Pick(species, i / 100f), $"Sample {i}");
                }
            }
            finally
            {
                Object.DestroyImmediate(cat);
                Object.DestroyImmediate(rabbit);
            }
        }

        [Test]
        public void EmptyListKeepsTemplateAppearance()
        {
            Assert.IsNull(SpeciesDefinition.Pick(System.Array.Empty<SpeciesDefinition>(), 0.5f));
            Assert.IsNull(SpeciesDefinition.Pick(null, 0.5f));
        }

        private static void SetWeight(SpeciesDefinition species, float weight)
        {
            var data = new SerializedObject(species);
            data.FindProperty("_weight").floatValue = weight;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
