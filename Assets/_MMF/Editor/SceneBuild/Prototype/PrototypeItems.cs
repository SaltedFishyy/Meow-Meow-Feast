using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeItems
    {
        internal static ItemDefinition LoadItem(string id, string displayName, Color color, ItemDefinition.FoodKind foodKind = ItemDefinition.FoodKind.None)
        {
            string path = Root + "/Data/Items/" + id + ".asset";
            ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item != null)
            {
                SerializedObject existingData = new SerializedObject(item);
                existingData.FindProperty("_foodKind").intValue = (int)foodKind;
                existingData.ApplyModifiedPropertiesWithoutUndo();
                return item;
            }
            item = ScriptableObject.CreateInstance<ItemDefinition>();
            SerializedObject data = new SerializedObject(item);
            data.FindProperty("_id").stringValue = id;
            data.FindProperty("_displayName").stringValue = displayName;
            data.FindProperty("_color").colorValue = color;
            data.FindProperty("_foodKind").intValue = (int)foodKind;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(item, path);
            return item;
        }
    }
}
