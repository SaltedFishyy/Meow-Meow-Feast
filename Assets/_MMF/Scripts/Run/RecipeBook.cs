using System;
using System.Collections.Generic;
using MMF.Combat;
using MMF.Data;
using MMF.UI;
using UnityEngine;

namespace MMF.Run
{
    /// <summary>Persistent recipe discoveries and species preferences for the prototype.</summary>
    public sealed class RecipeBook : MonoBehaviour
    {
        [Serializable]
        private struct SpeciesKey
        {
            public SpeciesDefinition Species;
            public string Id;
        }

        [SerializeField] private RecipeBookTuning _tuning = null;
        [SerializeField] private SoupTuning _soup = null;
        [SerializeField] private SpeciesKey[] _species = null;
        private RecipeSave _save;
        private string _path;

        public IEnumerable<RecipeBookTuning.Entry> Entries => _tuning.Entries(_soup);
        public float NoticeSeconds => _tuning.NoticeSeconds;
        public event Action Cleared;
        public event Action<ItemDefinition> Discovered;
        public event Action<ItemDefinition, SpeciesDefinition> FavoriteRecorded;

        private void Awake() => Load(RecipeSave.DefaultPath);

        private void OnEnable()
        {
            StationDragInput.Collected += Collect;
            Customer.FavoriteDishEaten += RecordFavorite;
        }

        private void OnDisable()
        {
            StationDragInput.Collected -= Collect;
            Customer.FavoriteDishEaten -= RecordFavorite;
        }

        /// <summary>Use the specified file for this book and subsequent changes.</summary>
        public void Load(string path)
        {
            _path = path;
            _save = RecipeSave.Load(path);
        }

        /// <summary>Reset both the active book and its file.</summary>
        public void Clear()
        {
            _save = new RecipeSave();
            _save.Save(_path);
            Cleared?.Invoke();
        }

        public bool IsDiscovered(ItemDefinition item) => item != null && _save.HasDish(item.Id);

        public bool Likes(ItemDefinition item, SpeciesDefinition species)
        {
            string id = SpeciesId(species);
            return item != null && id != null && _save.Likes(item.Id, id);
        }

        private string SpeciesId(SpeciesDefinition species)
        {
            foreach (var key in _species)
                if (key.Species == species) return key.Id;
            return null;
        }

        /// <summary>Only configured finished dishes can be discovered.</summary>
        public void Collect(ItemDefinition item)
        {
            if (item == null || IsDiscovered(item)) return;
            foreach (var entry in Entries)
            {
                if (entry.Result != item) continue;
                if (!_save.Discover(item.Id)) return;
                _save.Save(_path);
                Discovered?.Invoke(item);
                return;
            }
        }

        /// <summary>Resolve the served dish to its stable inventory ID.</summary>
        public void RecordFavorite(SpeciesDefinition species, DishDefinition dish)
        {
            string id = SpeciesId(species);
            if (id == null || dish == null) return;
            foreach (var entry in Entries)
            {
                if (entry.Result.Dish != dish) continue;
                if (!_save.RecordFavorite(entry.Result.Id, id)) return;
                _save.Save(_path);
                FavoriteRecorded?.Invoke(entry.Result, species);
                return;
            }
        }
    }
}
