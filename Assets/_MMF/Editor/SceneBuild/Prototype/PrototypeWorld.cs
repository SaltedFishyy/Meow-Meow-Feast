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
        internal static (WorldZones, ForestTrees) Attach(MapBounds map, SpriteRenderer ground, TruckArea truck, TruckDrive drive)
        {
            ground.sortingOrder = -2;
            var zones = new GameObject("World Zones").AddComponent<WorldZones>();
            SetReference(zones, "_map", map);
            SetReference(zones, "_forest", Ground("Forest", new Color32(53, 103, 89, 255)));
            SetReference(zones, "_grass", Ground("Grass", new Color32(155, 174, 96, 255)));
            zones.RefreshLayout();

            var trees = new GameObject("Forest Trees").AddComponent<ForestTrees>();
            SetReference(trees, "_zones", zones);
            SetReference(trees, "_truck", truck);
            SetReference(trees, "_tuning", LoadOrCreateTuning<ForestTuning>("ForestTuning"));
            SetReference(trees, "_tree", TreeSprite());
            SetReference(trees, "_circle", AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
            var data = new SerializedObject(drive);
            data.FindProperty("_obstacles").intValue = 1 << ForestTrees.ObstacleLayer;
            data.ApplyModifiedPropertiesWithoutUndo();

            return (zones, trees);

            Transform Ground(string name, Color color)
            {
                var surface = CreateSprite(name, ground.sprite, color, -1);
                surface.transform.SetParent(zones.transform, false);
                return surface.transform;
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
