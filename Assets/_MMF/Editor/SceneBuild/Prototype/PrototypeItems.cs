using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeItems
    {
        internal static ItemDefinition LoadItem(string id, string displayName, Color color, DishDefinition dish = null)
        {
            string path = Root + "/Data/Items/" + id + ".asset";
            ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item != null)
            {
                if (dish != null && item.Dish == null) SetReference(item, "_dish", dish);
                return item;
            }
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            SerializedObject data = new SerializedObject(item);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_displayName").stringValue = displayName;
            data.FindProperty("_color").colorValue = color;
            data.FindProperty("_dish").objectReferenceValue = dish;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(item, path);
            return item;
        }
    }
}
