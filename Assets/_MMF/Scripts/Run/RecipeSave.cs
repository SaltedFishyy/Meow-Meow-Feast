using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MMF.Run
{
    /// <summary>Retains all IDs, including entries absent from the current catalog.</summary>
    [Serializable]
    public sealed class RecipeSave
    {
        [Serializable]
        private struct Favorite
        {
            public string Dish;
            public string Species;
        }

        [SerializeField] private List<string> _discovered = new();
        [SerializeField] private List<Favorite> _favorites = new();

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "recipes.json");

        public bool HasDish(string id) => _discovered.Contains(id);

        public bool Likes(string id, string species)
        {
            foreach (var pair in _favorites)
                if (pair.Dish == id && pair.Species == species) return true;
            return false;
        }

        /// <summary>Returns true only for the first discovery.</summary>
        public bool Discover(string id)
        {
            if (string.IsNullOrEmpty(id) || HasDish(id)) return false;
            _discovered.Add(id);
            return true;
        }

        /// <summary>Records a preference independently of discovery.</summary>
        public bool RecordFavorite(string id, string species)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(species) || Likes(id, species)) return false;
            _favorites.Add(new Favorite { Dish = id, Species = species });
            return true;
        }

        /// <summary>Missing or unreadable files start an empty book.</summary>
        public static RecipeSave Load(string path)
        {
            if (!File.Exists(path)) return new RecipeSave();
            try
            {
                var save = JsonUtility.FromJson<RecipeSave>(File.ReadAllText(path));
                if (save?._discovered == null || save._favorites == null)
                    throw new InvalidDataException("Incomplete recipe save.");
                return save;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                      e is ArgumentException || e is InvalidDataException)
            {
                Debug.LogWarning($"Cannot read recipe save '{path}': {e.Message}");
                return new RecipeSave();
            }
        }

        /// <summary>Replace the previous file only after writing the full save.</summary>
        public void Save(string path)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(this));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
