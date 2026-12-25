using MMF.Cooking;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeForage
    {
        internal static void CreateMushrooms(Sprite sprite)
        {
            var tuning = LoadOrCreateTuning<ForageTuning>("ForageTuning");
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            EnsureFolder(Root + "/Data/Items");
            ItemDefinition mushroom = PrototypeItems.LoadItem("Mushroom", "蘑菇", new Color(0.85f, 0.75f, 0.55f));
            Vector2[] positions =
            {
                new Vector2(2f, 6f), new Vector2(-11f, -3f),
                new Vector2(12f, 6f), new Vector2(-13f, 7f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                var root = new GameObject(mushroom.name + " " + i);
                root.transform.position = (Vector3)positions[i];
                var spot = root.AddComponent<MushroomSpot>();
                SetReference(spot, "_mushroom", mushroom);
                SetReference(spot, "_sprite", sprite);
                SetReference(spot, "_circle", circle);
                SetReference(spot, "_tuning", tuning);
            }
        }
    }
}
