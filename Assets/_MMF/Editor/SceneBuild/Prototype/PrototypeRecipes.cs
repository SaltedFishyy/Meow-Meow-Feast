using System.IO;
using MMF.Data;
using MMF.Player;
using MMF.Run;
using MMF.Truck;
using MMF.UI;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeRecipes
    {
        internal static void Create(Transform canvas, PlayerInputReader input, TruckHealth health, RescueGoal goal)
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

            var view = canvas.gameObject.AddComponent<RecipeBookView>();
            SetReference(view, "_book", book);
            SetReference(view, "_input", input);
            SetReference(view, "_health", health);
            SetReference(view, "_goal", goal);
            using var display = new SerializedObject(view);
            var species = display.FindProperty("_species");
            species.arraySize = keys.arraySize;
            for (int i = 0; i < keys.arraySize; i++)
                species.GetArrayElementAtIndex(i).objectReferenceValue =
                    keys.GetArrayElementAtIndex(i).FindPropertyRelative("Species").objectReferenceValue;
            display.ApplyModifiedPropertiesWithoutUndo();

            var wave = canvas.Find("Truck Health Bar/Mission Progress/Wave Notice");
            var label = PrototypeHud.UiText("Recipe Notice", wave, new Vector2(360f, 36f), new Vector2(0f, -8f), 24);
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 1f);
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = label.fontSize;
            var notice = label.gameObject.AddComponent<RecipeNotice>();
            SetReference(notice, "_book", book);
            SetReference(notice, "_health", health);
            SetReference(notice, "_goal", goal);
        }

        private static ItemDefinition Ingredient(string name) =>
            AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root + "/Data/Items/" + name + ".asset")
            ?? throw new IOException("Missing ingredient: " + name);
    }
}
