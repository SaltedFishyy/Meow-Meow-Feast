using System;
using System.IO;
using UnityEngine;

namespace MMF.Camp
{
    /// <summary>Persistent camp balance.</summary>
    [Serializable]
    public sealed class CampSave
    {
        public int Coins;
        public int PlayerHealthLevel;
        public int MoveSpeedLevel;
        public int TruckHealthLevel;
        public int WeaponDamageLevel;
    }

    /// <summary>Reads and replaces the camp save on disk.</summary>
    public static class CampSaveStore
    {
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "camp.json");

        /// <summary>Returns an empty balance for missing or unreadable saves.</summary>
        public static CampSave Load(string path)
        {
            if (!File.Exists(path)) return new CampSave();
            try
            {
                return JsonUtility.FromJson<CampSave>(File.ReadAllText(path))
                    ?? throw new InvalidDataException("Empty camp save.");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                      e is ArgumentException || e is InvalidDataException)
            {
                Debug.LogWarning($"Cannot read camp save '{path}': {e.Message}");
                return new CampSave();
            }
        }

        /// <summary>Publishes the new balance only after writing the complete JSON.</summary>
        public static void Save(CampSave save, string path)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(save));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
