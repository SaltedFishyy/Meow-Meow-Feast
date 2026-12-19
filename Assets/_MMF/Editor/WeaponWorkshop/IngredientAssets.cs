using System;
using System.IO;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Data.IngredientTuning;

namespace MMF.Editor.WeaponWorkshop
{
    /// <summary>Creates missing M1 assets without changing the original items or enemy presets.</summary>
    internal static class IngredientAssets
    {
        private const string Root = "Assets/_MMF/Data/";

        internal static IngredientTuning Ensure()
        {
            var meat = Required<ItemDefinition>("Items/MonsterMeat");
            var arm = Required<ItemDefinition>("Items/MonsterArm");
            var leg = Required<ItemDefinition>("Items/MonsterLeg");
            var heart = Item("Heart", "心脏", new Color(.95f, .12f, .45f));
            var mushroom = Required<ItemDefinition>("Items/Mushroom");
            var onion = Item("Onion", "洋葱", new Color(.78f, .43f, .94f));
            var mint = Item("Mint", "薄荷", new Color(.2f, .94f, .78f));
            var pepper = Item("Chili", "辣椒", new Color(1f, .26f, .09f));
            var corn = Item("Corn", "玉米", new Color(1f, .84f, .08f));
            var potato = Item("Potato", "土豆", new Color(.76f, .5f, .22f));

            Drops("Intern", (meat, 1f), (meat, .25f));
            Drops("OfficeWorker", (arm, 1f), (meat, .3f), (leg, .1f));
            Drops("MiddleManager", (leg, 1f), (arm, .5f), (heart, .15f));

            return EnsureAsset<IngredientTuning>("Tuning/M1Ingredients", data =>
            {
                var meats = data.FindProperty("_meats");
                meats.arraySize = 4;
                SetMeat(meats, 0, meat, Rarity.Common, 10);
                SetMeat(meats, 1, arm, Rarity.Common, 20);
                SetMeat(meats, 2, leg, Rarity.Uncommon, 30);
                SetMeat(meats, 3, heart, Rarity.Rare, 60);

                var crops = data.FindProperty("_vegetables");
                crops.arraySize = 6;
                // Two near plots above/below the truck and denser plots along the outer sides.
                SetCrop(crops, 0, mushroom, Trait.Recovery, Rarity.Common, 0, 2,
                    new Rect(.33f, .77f, .34f, .16f), onion, potato);
                SetCrop(crops, 1, onion, Trait.Area, Rarity.Common, 1, 2,
                    new Rect(.33f, .07f, .34f, .16f), mushroom, potato);
                SetCrop(crops, 2, mint, Trait.Frost, Rarity.Uncommon, 0, 3,
                    new Rect(.04f, .55f, .21f, .38f), mushroom, onion);
                SetCrop(crops, 3, pepper, Trait.Fire, Rarity.Uncommon, 1, 3,
                    new Rect(.75f, .55f, .21f, .38f), corn, potato);
                SetCrop(crops, 4, corn, Trait.Multiple, Rarity.Uncommon, 1, 3,
                    new Rect(.75f, .07f, .21f, .38f), pepper, onion);
                SetCrop(crops, 5, potato, Trait.Strength, Rarity.Common, 1, 3,
                    new Rect(.04f, .07f, .21f, .38f), corn, mint);
            });
        }

        internal static T Required<T>(string name) where T : UnityEngine.Object
        {
            string path = Root + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("缺少资产 " + path);
            return asset;
        }

        private static ItemDefinition Item(string id, string label, Color color) =>
            EnsureAsset<ItemDefinition>("Items/" + id, data =>
            {
                data.FindProperty("_id").stringValue = id;
                data.FindProperty("_displayName").stringValue = label;
                data.FindProperty("_color").colorValue = color;
            });

        private static void Drops(string id, params (ItemDefinition item, float chance)[] entries)
        {
            EnsureAsset<DropTable>("Monsters/M1" + id + "Drops", data =>
            {
                var list = data.FindProperty("_entries");
                list.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    var entry = list.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("_item").objectReferenceValue = entries[i].item;
                    entry.FindPropertyRelative("_chance").floatValue = entries[i].chance;
                }
            });
        }

        private static void SetMeat(SerializedProperty list, int index, ItemDefinition item, Rarity rarity, int cure)
        {
            var row = list.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("_item").objectReferenceValue = item;
            row.FindPropertyRelative("_rarity").enumValueIndex = (int)rarity;
            row.FindPropertyRelative("_cure").intValue = cure;
        }

        private static void SetCrop(SerializedProperty list, int index, ItemDefinition item, Trait trait,
            Rarity rarity, float hold, int count, Rect region, params ItemDefinition[] neighbors)
        {
            var row = list.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("_item").objectReferenceValue = item;
            row.FindPropertyRelative("_trait").enumValueIndex = (int)trait;
            row.FindPropertyRelative("_rarity").enumValueIndex = (int)rarity;
            row.FindPropertyRelative("_holdSeconds").floatValue = hold;
            row.FindPropertyRelative("_count").intValue = count;
            row.FindPropertyRelative("_region").rectValue = region;
            var pool = row.FindPropertyRelative("_neighbors");
            pool.arraySize = neighbors.Length;
            for (int i = 0; i < neighbors.Length; i++)
                pool.GetArrayElementAtIndex(i).objectReferenceValue = neighbors[i];
        }

        private static T EnsureAsset<T>(string name, Action<SerializedObject> configure) where T : ScriptableObject
        {
            string path = Root + name + ".asset";
            if (File.Exists(path)) return Required<T>(name);
            var asset = ScriptableObject.CreateInstance<T>();
            try
            {
                using var data = new SerializedObject(asset);
                configure(data);
                data.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(asset, path);
                AssetDatabase.SaveAssetIfDirty(asset);
                return Required<T>(name);
            }
            finally
            {
                if (!AssetDatabase.Contains(asset)) UnityEngine.Object.DestroyImmediate(asset);
            }
        }
    }
}
