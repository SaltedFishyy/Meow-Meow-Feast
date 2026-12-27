using System.IO;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;
using Kind = MMF.Data.DishDefinition.DishKind;
using Tags = MMF.Data.DishDefinition.Tags;

namespace MMF.Editor
{
    internal static class PrototypeDishes
    {
        private const string Folder = Root + "/Data/Dishes";

        internal static DishDefinition FriedMeat() => Load("FriedMeat");
        internal static DishDefinition FriedMushroom() => Load("FriedMushroom");

        internal static void CreateSoups(ItemDefinition meat, ItemDefinition mushroom)
        {
            var mushroomSoup = CreateSoup("MushroomSoup", new Color(1f, 0.88f, 0.55f));
            var meatSoup = CreateSoup("MeatMushroomSoup", new Color(0.95f, 0.42f, 0.23f));
            var stew = CreateSoup("Stew", new Color(0.48f, 0.62f, 0.32f));

            using var data = new SerializedObject(LoadOrCreateTuning<SoupTuning>("SoupTuning"));
            var soups = data.FindProperty("_soups");
            if (soups.arraySize == 0) soups.arraySize = 2;
            for (int i = 0; i < soups.arraySize; i++)
            {
                var slot = soups.GetArrayElementAtIndex(i);
                if (slot.objectReferenceValue == null)
                    slot.objectReferenceValue = i == 0 ? mushroomSoup : meatSoup;
            }
            var fallback = data.FindProperty("_stew");
            if (fallback.objectReferenceValue == null) fallback.objectReferenceValue = stew;
            data.ApplyModifiedPropertiesWithoutUndo();

            ItemDefinition CreateSoup(string id, Color color)
            {
                var dish = Load(id, meat, mushroom);
                return PrototypeItems.LoadItem(id, dish.DisplayName, color, dish);
            }
        }

        private static DishDefinition Load(string id, ItemDefinition meat = null, ItemDefinition mushroom = null)
        {
            EnsureFolder(Folder);
            string path = Folder + "/" + id + ".asset";
            var dish = AssetDatabase.LoadAssetAtPath<DishDefinition>(path);
            if (dish != null) return dish;
            if (File.Exists(path)) throw new IOException("Cannot load existing dish: " + path);
            dish = CreateDefault(id, meat, mushroom);
            AssetDatabase.CreateAsset(dish, path);
            return dish;
        }

        private static DishDefinition CreateDefault(string id, ItemDefinition meat, ItemDefinition mushroom)
        {
            return id switch
            {
                "FriedMushroom" => Create("煎蘑菇", Kind.Snack, 30f, 0f, Tags.Mushroom | Tags.Fried),
                "FriedMeat" => Create("煎肉", Kind.Main, 0f, 40f, Tags.Meat | Tags.Fried),
                "MushroomSoup" => Create("蘑菇汤", Kind.Snack, 40f, 10f, Tags.Mushroom | Tags.Soup, mushroom, mushroom),
                "MeatMushroomSoup" => Create("肉菇汤", Kind.Main, 0f, 60f, Tags.Meat | Tags.Mushroom | Tags.Soup, meat, mushroom),
                "Stew" => Create("乱炖", Kind.Main, 0f, 15f, Tags.Soup),
                _ => throw new System.ArgumentException("Unknown dish: " + id)
            };
        }

        private static DishDefinition Create(string name, Kind kind, float pause, float gain, Tags tags,
            params ItemDefinition[] ingredients)
        {
            var dish = ScriptableObject.CreateInstance<DishDefinition>();
            using var data = new SerializedObject(dish);
            data.FindProperty("_displayName").stringValue = name;
            data.FindProperty("_kind").intValue = (int)kind;
            data.FindProperty("_pauseSeconds").floatValue = pause;
            data.FindProperty("_progressGain").floatValue = gain;
            data.FindProperty("_tags").intValue = (int)tags;
            if ((tags & Tags.Soup) != 0) data.FindProperty("_portions").intValue = 4;
            var list = data.FindProperty("_ingredients");
            list.arraySize = ingredients.Length;
            for (int i = 0; i < ingredients.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = ingredients[i];
            data.ApplyModifiedPropertiesWithoutUndo();
            return dish;
        }
    }
}
