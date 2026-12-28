using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MMF.Data;
using MMF.Run;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace MMF.Tests
{
    public sealed class RecipeBookTests
    {
        private readonly List<Object> _objects = new();
        private string _path;
        private RecipeBook _book;
        private ItemDefinition _raw, _fried, _soup, _stew;
        private SpeciesDefinition _species;

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _objects.Add(asset);
            return asset;
        }

        private ItemDefinition Item(string id)
        {
            var item = Make<ItemDefinition>();
            using var data = new SerializedObject(item);
            data.FindProperty("_id").stringValue = id;
            data.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        private static void Set(Object target, string field, params Object[] values)
        {
            using var data = new SerializedObject(target);
            var property = data.FindProperty(field);
            if (property.isArray)
            {
                property.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            else property.objectReferenceValue = values[0];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            _raw = Item("raw");
            _fried = Item("fried");
            _soup = Item("soup");
            _stew = Item("stew");
            _species = Make<SpeciesDefinition>();
            Set(_raw, "_fryingResult", _fried);
            Set(_soup, "_dish", Make<DishDefinition>());
            Set(_soup.Dish, "_ingredients", _raw, _raw);
            var tuning = Make<RecipeBookTuning>();
            Set(tuning, "_fryable", _raw);
            var soup = Make<SoupTuning>();
            Set(soup, "_soups", _soup);
            Set(soup, "_stew", _stew);

            var host = new GameObject();
            host.SetActive(false); // Never invoke Awake with the player's path.
            _objects.Add(host);
            _book = host.AddComponent<RecipeBook>();
            Set(_book, "_tuning", tuning);
            Set(_book, "_soup", soup);
            using var data = new SerializedObject(_book);
            var keys = data.FindProperty("_species");
            keys.arraySize = 1;
            var key = keys.GetArrayElementAtIndex(0);
            key.FindPropertyRelative("Species").objectReferenceValue = _species;
            key.FindPropertyRelative("Id").stringValue = "cat";
            data.ApplyModifiedPropertiesWithoutUndo();
            _book.Load(_path);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _objects) Object.DestroyImmediate(obj);
            _objects.Clear();
            File.Delete(_path);
            File.Delete(_path + ".tmp");
        }

        [Test]
        public void EntriesFollowStationOrderAndUseCookingData()
        {
            var entries = _book.Entries.ToArray();
            CollectionAssert.AreEqual(new[] { _fried, _soup, _stew }, entries.Select(e => e.Result));
            Assert.AreEqual(RecipeBookTuning.Station.Pan, entries[0].Pot);
            CollectionAssert.AreEqual(new[] { _raw }, entries[0].Ingredients);
            Assert.AreEqual(RecipeBookTuning.Station.SoupPot, entries[1].Pot);
            CollectionAssert.AreEqual(new[] { _raw, _raw }, entries[1].Ingredients);
            Assert.AreEqual(RecipeBookTuning.Station.SoupPot, entries[2].Pot);
            CollectionAssert.AreEqual(new[] { false, false, true }, entries.Select(e => e.IsStew));
            Assert.IsEmpty(entries[2].Ingredients);
        }

        [Test]
        public void OnlyFinishedDishesTriggerDiscoveryOnce()
        {
            var found = new List<ItemDefinition>();
            _book.Discovered += found.Add;
            _book.Collect(_raw);
            _book.Collect(Item("burnt"));
            _book.Collect(_fried);
            _book.Collect(_fried);
            CollectionAssert.AreEqual(new[] { _fried }, found);
        }

        [Test]
        public void PreferencesAndDiscoveryRoundTripIndependently()
        {
            int count = 0;
            _book.FavoriteRecorded += (item, species) =>
            {
                Assert.AreSame(_soup, item);
                Assert.AreSame(_species, species);
                count++;
            };
            _book.RecordFavorite(_species, _soup.Dish);
            _book.Collect(_stew);
            _book.Load(_path);
            _book.RecordFavorite(_species, _soup.Dish);
            Assert.AreEqual(1, count);
            Assert.IsTrue(_book.Likes(_soup, _species));
            Assert.IsFalse(_book.IsDiscovered(_soup));
            Assert.IsTrue(_book.IsDiscovered(_stew));
        }

        [Test]
        public void CorruptSaveWarnsAndStartsEmpty()
        {
            File.WriteAllText(_path, "{broken");
            LogAssert.Expect(LogType.Warning, new Regex("^Cannot read recipe save"));
            _book.Load(_path);
            Assert.IsFalse(_book.IsDiscovered(_fried));
        }

        [Test]
        public void UnknownIdsSurviveKnownChanges()
        {
            var save = new RecipeSave();
            save.Discover("future");
            save.RecordFavorite("soup", "futureSpecies");
            save.Save(_path);
            _book.Load(_path);
            Assert.IsFalse(_book.Entries.Any(e => _book.IsDiscovered(e.Result)));
            Assert.IsFalse(_book.Likes(_soup, _species));
            _book.Collect(_fried);
            var loaded = RecipeSave.Load(_path);
            Assert.IsTrue(loaded.HasDish("future"));
            Assert.IsTrue(loaded.Likes("soup", "futureSpecies"));
            Assert.IsTrue(loaded.HasDish("fried"));
        }

        [Test]
        public void ClearResetsMemoryAndDisk()
        {
            _book.Collect(_soup);
            _book.RecordFavorite(_species, _soup.Dish);
            _book.Clear();
            Assert.IsFalse(_book.IsDiscovered(_soup));
            Assert.IsFalse(_book.Likes(_soup, _species));
            _book.Load(_path);
            Assert.IsFalse(_book.IsDiscovered(_soup));
            Assert.IsFalse(_book.Likes(_soup, _species));
        }
    }
}
