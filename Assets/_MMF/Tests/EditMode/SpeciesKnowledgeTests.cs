using MMF.Data;
using MMF.Run;
using NUnit.Framework;
using UnityEngine;

namespace MMF.Tests
{
    public sealed class SpeciesKnowledgeTests
    {
        private SpeciesKnowledge _knowledge;
        private SpeciesDefinition _cat;
        private SpeciesDefinition _rabbit;

        [SetUp]
        public void SetUp()
        {
            _knowledge = new GameObject().AddComponent<SpeciesKnowledge>();
            _cat = ScriptableObject.CreateInstance<SpeciesDefinition>();
            _rabbit = ScriptableObject.CreateInstance<SpeciesDefinition>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_knowledge.gameObject);
            Object.DestroyImmediate(_cat);
            Object.DestroyImmediate(_rabbit);
        }

        [Test]
        public void OnlyFirstFavoriteAnnouncesDiscovery()
        {
            int count = 0;
            _knowledge.Discovered += species =>
            {
                Assert.AreSame(_cat, species);
                Assert.IsTrue(_knowledge.IsKnown(species));
                count++;
            };
            _knowledge.RecordFavorite(_cat);
            _knowledge.RecordFavorite(_cat);
            Assert.AreEqual(1, count);
        }

        [Test]
        public void SpeciesAreTrackedIndependently()
        {
            Assert.IsFalse(_knowledge.IsKnown(_cat));
            _knowledge.RecordFavorite(_cat);
            Assert.IsFalse(_knowledge.IsKnown(_rabbit));
            _knowledge.RecordFavorite(_rabbit);
            Assert.IsTrue(_knowledge.IsKnown(_cat));
            Assert.IsTrue(_knowledge.IsKnown(_rabbit));
        }

        [Test]
        public void MissingSpeciesIsIgnored()
        {
            _knowledge.Discovered += _ => Assert.Fail("Missing species was announced");
            Assert.DoesNotThrow(() => _knowledge.RecordFavorite(null));
            Assert.IsFalse(_knowledge.IsKnown(null));
        }
    }
}
