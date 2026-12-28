using System.IO;
using MMF.Data;
using MMF.Run;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeRecipes
    {
        internal static void Create()
        {
            bool first = !File.Exists(Root + "/Data/Tuning/RecipeBookTuning.asset");
            var tuning = LoadOrCreateTuning<RecipeBookTuning>("RecipeBookTuning");
            if (first)
            {
                using var data = new SerializedObject(tuning);
                var list = data.FindProperty("_fryable");
                list.arraySize = 2;
                list.GetArrayElementAtIndex(0).objectReferenceValue = Ingredient("Mushroom");
                list.GetArrayElementAtIndex(1).objectReferenceValue = Ingredient("MonsterMeat");
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            var book = new GameObject("RecipeBook").AddComponent<RecipeBook>();
            SetReference(book, "_tuning", tuning);
            SetReference(book, "_soup", LoadOrCreateTuning<SoupTuning>("SoupTuning"));
            using var serialized = new SerializedObject(book);
            var keys = serialized.FindProperty("_species");
            var ids = AssetDatabase.FindAssets("t:SpeciesDefinition", new[] { Root + "/Data/Species" });
            keys.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                var key = keys.GetArrayElementAtIndex(i);
                key.FindPropertyRelative("Id").stringValue = ids[i];
                key.FindPropertyRelative("Species").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<SpeciesDefinition>(AssetDatabase.GUIDToAssetPath(ids[i]));
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static ItemDefinition Ingredient(string name) =>
            AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root + "/Data/Items/" + name + ".asset")
            ?? throw new IOException("Missing ingredient: " + name);
    }
}
