using MMF.Cooking;
using MMF.Data;
using MMF.Player;
using MMF.Truck;
using MMF.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeSoup
    {
        internal static void Create(Sprite sprite, PlayerBackpack backpack, TruckArea truck, RectTransform row, Camera camera)
        {
            var burnt = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Root + "/Data/Items/Burnt.asset");
            var station = PrototypeCooking.CreateStation("Soup", sprite, truck, burnt,
                new Color(0.08f, 0.72f, 0.67f), CookStation.StartCorner.BottomLeft);
            var pot = station.gameObject.AddComponent<SoupPot>();
            SetReference(pot, "_station", station);
            SetReference(pot, "_tuning", LoadOrCreateTuning<SoupTuning>("SoupTuning"));
            var drag = backpack.gameObject.AddComponent<SoupDragInput>();
            SetReference(drag, "_pot", pot);
            PrototypeCooking.CreateViews<SoupPotView>("Soup", station, backpack, camera, row, drag,
                new Color(0.08f, 0.35f, 0.36f), (view, rect, food) =>
                {
                    SetReference(view, "_pot", pot);
                    Image broth = PrototypeHud.UiRect("Broth", rect, Vector2.one * 224f, Vector2.zero).gameObject.AddComponent<Image>();
                    broth.sprite = rect.GetComponent<Image>().sprite;
                    broth.color = new Color(0.67f, 0.42f, 0.2f);
                    broth.rectTransform.SetAsFirstSibling();
                    rect.Find("Cooking Progress/Ring Center").GetComponent<Image>().color = broth.color;
                    food.sprite = broth.sprite;
                    food.rectTransform.sizeDelta = Vector2.one * 128f;
                    using var data = new SerializedObject(view);
                    var blocks = data.FindProperty("_blocks");
                    blocks.arraySize = 3;
                    for (int i = 0; i < blocks.arraySize; i++)
                    {
                        var block = PrototypeHud.UiRect("Ingredient " + (i + 1), food.transform, Vector2.one * 32f, Vector2.zero);
                        blocks.GetArrayElementAtIndex(i).objectReferenceValue = block.gameObject.AddComponent<Image>();
                    }
                    data.ApplyModifiedPropertiesWithoutUndo();
                    var hint = PrototypeHud.UiText("Soup Hint", rect, new Vector2(210f, 36f), Vector2.down * 97f, 23);
                    var dish = PrototypeHud.UiText("Dish Name", rect, new Vector2(210f, 36f), Vector2.up * 97f, 23);
                    SetReference(view, "_hint", hint);
                    SetReference(view, "_dish", dish);
                });
        }
    }
}
