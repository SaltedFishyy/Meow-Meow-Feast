using System.IO;
using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeWorld
    {
        internal static (WorldZones, ForestTrees) Attach(MapBounds map, SpriteRenderer ground, TruckArea truck, TruckDrive drive, UprightVisual player)
        {
            const string layoutPath = "Assets/_MMF/Data/WorldLayout.asset";
            if (!File.Exists(layoutPath) && !AssetDatabase.LoadMainAssetAtPath(layoutPath))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<WorldLayout>(), layoutPath);

            var zones = CreateZones(map, ground, AssetDatabase.LoadAssetAtPath<WorldLayout>(layoutPath));
            var trees = new GameObject("Forest Trees").AddComponent<ForestTrees>();
            SetReference(trees, "_zones", zones);
            var items = trees.gameObject.AddComponent<MMF.Player.ThicketItems>();
            SetReference(items, "_trees", trees);
            SetReference(items, "_map", map);
            SetReference(items, "_truck", truck);
            SetReference(drive, "_zones", zones);
            SetReference(drive, "_trees", trees);
            var tuning = LoadOrCreateTuning<ForestTuning>("ForestTuning");
            var tufts = zones.gameObject.AddComponent<GrassTufts>();
            SetReference(tufts, "_tuning", tuning);
            SetReference(tufts, "_texture", TuftTexture());
            tufts.ReloadLayout();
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

        private static WorldZones CreateZones(MapBounds map, SpriteRenderer ground, WorldLayout layout)
        {
            ground.color = new Color32(165, 112, 72, 255);
            ground.sortingOrder = -4;
            var zones = new GameObject("World Zones").AddComponent<WorldZones>();
            var data = new SerializedObject(zones);
            data.FindProperty("_map").objectReferenceValue = map;
            data.FindProperty("_layout").objectReferenceValue = layout;
            data.ApplyModifiedPropertiesWithoutUndo();
            zones.gameObject.AddComponent<RegionGround>();
            return zones;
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

        private static Texture2D TuftTexture()
        {
            const string path = Root + "/Art/Placeholder/GrassTuft.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(24, 20, TextureFormat.RGBA32, false);
                try
                {
                    texture.SetPixels32(new Color32[texture.width * texture.height]);
                    Blade(8, 0, 11);
                    Blade(14, 23, 9);
                    Blade(10, 7, 19);
                    Blade(13, 18, 16);
                    texture.Apply();
                    File.WriteAllBytes(path, texture.EncodeToPNG());

                    void Blade(int root, int tip, int height)
                    {
                        for (int y = 0; y <= height; y++)
                        {
                            float t = (float)y / height;
                            float center = Mathf.Lerp(root, tip, t * t);
                            for (int x = 0; x < texture.width; x++)
                                if (Mathf.Abs(x - center) <= 2.5f - 2f * t)
                                    texture.SetPixel(x, y, x < center && y > 3
                                        ? new Color32(133, 158, 73, 255) : new Color32(94, 133, 62, 255));
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path)
                ?? throw new IOException("Cannot load grass tuft: " + path);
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
