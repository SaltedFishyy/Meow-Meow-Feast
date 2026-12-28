using System.IO;
using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeWorld
    {
        internal static (WorldZones, ForestTrees) Attach(MapBounds map, SpriteRenderer ground, TruckArea truck, TruckDrive drive, UprightVisual player)
        {
            const string layoutPath = "Assets/_MMF/Data/WorldLayout.asset";
            if (!File.Exists(layoutPath) && !AssetDatabase.LoadMainAssetAtPath(layoutPath))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<WorldLayout>(), layoutPath);

            var zones = CreateZones(map, ground);
            var trees = new GameObject("Forest Trees").AddComponent<ForestTrees>();
            SetReference(trees, "_zones", zones);
            var items = trees.gameObject.AddComponent<MMF.Player.ThicketItems>();
            SetReference(items, "_trees", trees);
            SetReference(items, "_map", map);
            SetReference(items, "_truck", truck);
            SetReference(drive, "_zones", zones);
            var tuning = LoadOrCreateTuning<ForestTuning>("ForestTuning");
            var sprite = TreeSprite();
            SetReference(trees, "_tuning", tuning);
            SetReference(trees, "_tree", sprite);
            var fade = trees.gameObject.AddComponent<TreeFade>();
            SetReference(fade, "_trees", trees);
            SetReference(fade, "_tuning", tuning);
            SetReference(fade, "_player", player);
            SetReference(fade, "_truck", truck);
            BakeTreeRows(fade, sprite);
            SetReference(trees, "_circle", AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
            var data = new SerializedObject(drive);
            data.FindProperty("_obstacles").intValue = 1 << ForestTrees.ObstacleLayer;
            data.ApplyModifiedPropertiesWithoutUndo();

            return (zones, trees);
        }

        private static WorldZones CreateZones(MapBounds map, SpriteRenderer ground)
        {
            ground.color = new Color32(207, 201, 127, 255);
            ground.sortingOrder = -4;
            var zones = new GameObject("World Zones").AddComponent<WorldZones>();
            var data = new SerializedObject(zones);
            data.FindProperty("_map").objectReferenceValue = map;
            Add("_forests", "Forest", new Color32(53, 103, 89, 255), -3,
                (-45, 14.5f, 28, 17), (0, -14.5f, 26, 15), (44, 14, 24, 14));
            Add("_grasslands", "Grass", new Color32(155, 174, 96, 255), -3,
                (0, 15, 28, 19), (-45, -15, 29, 19), (45, -15, 29, 19));
            Add("_roads", "Road", new Color32(165, 112, 72, 255), -2,
                (0, 0, 120, 9), (-22, 0, 14, 50), (22, 0, 14, 50));
            data.ApplyModifiedPropertiesWithoutUndo();
            zones.RefreshLayout();
            return zones;

            void Add(string field, string name, Color color, int order,
                params (float x, float y, float width, float height)[] layout)
            {
                var array = data.FindProperty(field);
                array.arraySize = layout.Length;
                for (int i = 0; i < layout.Length; i++)
                {
                    var (x, y, width, height) = layout[i];
                    var surface = CreateSprite($"{name} {i + 1}", ground.sprite, color, order).transform;
                    surface.SetParent(zones.transform, false);
                    surface.localPosition = new Vector3(x, y);
                    surface.localScale = new Vector3(width, height, 1f);
                    array.GetArrayElementAtIndex(i).objectReferenceValue = surface;
                }
            }
        }

        // Store opaque spans in the scene so the sprite can stay non-readable in Play.
        private static void BakeTreeRows(TreeFade fade, Sprite sprite)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                if (!texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite))))
                    throw new IOException("Cannot decode tree sprite.");
                var data = new SerializedObject(fade);
                var rows = data.FindProperty("_rows");
                rows.arraySize = texture.height;
                for (int y = 0; y < texture.height; y++)
                {
                    int left = 0, right = texture.width;
                    while (left < right && texture.GetPixel(left, y).a == 0f) left++;
                    while (right > left && texture.GetPixel(right - 1, y).a == 0f) right--;
                    rows.GetArrayElementAtIndex(y).vector2Value = new Vector2(left, right) / texture.width;
                }
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static Sprite TreeSprite()
        {
            const string path = Root + "/Art/Placeholder/Tree.png";
            const int height = 96;
            if (!File.Exists(path))
            {
                var texture = new Texture2D(64, height, TextureFormat.RGBA32, false);
                try
                {
                    for (int y = 0; y < height; y++)
                        for (int x = 0; x < texture.width; x++)
                            texture.SetPixel(x, y, TreePixel(x - 31.5f, y));
                    texture.Apply();
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = height / 3f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new IOException("Cannot load tree sprite: " + path);
        }

        private static Color TreePixel(float x, int y)
        {
            float u = Mathf.Abs(x);
            if (y < 23)
            {
                if (u > 12f) return Color.clear;
                return x < -7f ? new Color32(192, 129, 69, 255) : new Color32(102, 62, 42, 255);
            }

            int tier = y < 43 ? 0 : y < 63 ? 1 : 2;
            float edge = 32f - tier * 6f - (y - 23 - tier * 20) * 0.6f;
            if (u > edge) return Color.clear;
            if (u > edge - 2f || y == 23 || y == 43 || y == 63) return new Color32(22, 56, 48, 255);
            if (x < -edge * 0.55f) return new Color32(144, 194, 94, 255);
            return new Color32((byte)(36 + tier * 21), (byte)(111 + tier * 22), 74, 255);
        }
    }
}
