using System.IO;
using MMF.Combat;
using MMF.Data;
using MMF.Run;
using MMF.UI;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeClues
    {
        internal static void Attach(CustomerSpawner spawner, Customer customer, CustomerTuning tuning,
            Transform bar, Vector2 size)
        {
            var knowledge = spawner.gameObject.AddComponent<SpeciesKnowledge>();
            var view = customer.gameObject.AddComponent<CustomerClueView>();
            var heart = Load("Heart", Heart);
            SetReference(view, "_customer", customer);
            SetReference(view, "_knowledge", knowledge);
            SetReference(view, "_tuning", tuning);
            SetReference(view, "_heart", Marker("Heart", heart, bar, 0.46f, 0f, size.y / 2f + 0.31f));
            // The disabled renderer receives the actual species sprite before display.
            SetReference(view, "_icon", Marker("Preference", PreferenceIcon(false), bar, 0.4f, size.x / 2f + 0.26f, 0f));
        }

        private static SpriteRenderer Marker(string name, Sprite sprite, Transform bar, float scale, float x, float y)
        {
            var marker = CreateSprite(name, sprite, Color.white, 4);
            marker.transform.SetParent(bar, false);
            marker.transform.localPosition = new Vector3(x, y, 0f);
            marker.transform.localScale = Vector3.one * scale;
            marker.enabled = false;
            return marker;
        }

        internal static Sprite PreferenceIcon(bool rabbit) =>
            rabbit ? Load("MushroomIcon", Mushroom) : Load("MeatIcon", Meat);

        private static Sprite Load(string name, System.Func<float, float, Color> pixel)
        {
            const string folder = Root + "/Art/Placeholder";
            const int side = 64;
            string path = folder + "/" + name + ".png";
            if (!File.Exists(path))
            {
                EnsureFolder(folder);
                var texture = new Texture2D(side, side, TextureFormat.RGBA32, false);
                try
                {
                    for (int y = 0; y < side; y++)
                        for (int x = 0; x < side; x++)
                            texture.SetPixel(x, y, pixel(x - 31.5f, y - 31.5f));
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
                importer.spritePixelsPerUnit = side;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new IOException("Cannot load clue sprite: " + path);
        }

        private static Color Heart(float x, float y)
        {
            float u = Mathf.Abs(x);
            float edge = y > 0f ? Mathf.Sqrt((u - 14f) * (u - 14f) + (y - 10f) * (y - 10f)) - 17f
                : u - y - 28f;
            if (edge > 0f) return Color.clear;
            if (edge > -3f) return new Color32(130, 17, 43, 255);
            return (x + 16f) * (x + 16f) + (y - 17f) * (y - 17f) < 20f
                ? Color.white : new Color32(255, 42, 66, 255);
        }

        private static Color Mushroom(float x, float y)
        {
            Color ink = new Color32(99, 56, 30, 255);
            float cap = x * x + y * y;
            if (y >= -3f && cap <= 900f)
            {
                if (y < 1f || cap > 690f) return ink;
                return y > 15f ? new Color32(255, 225, 149, 255) : new Color32(234, 174, 83, 255);
            }
            if (y > 0f || y < -28f || Mathf.Abs(x) > 14f) return Color.clear;
            return Mathf.Abs(x) > 10f || y < -24f ? ink : new Color32(255, 241, 191, 255);
        }

        private static Color Meat(float x, float y)
        {
            // Diagonal drumstick with two rounded bone tips.
            float u = (x + y) * 0.7071f;
            float v = Mathf.Abs(x - y) * 0.7071f;
            float meat = (u - 10f) * (u - 10f) + v * v * 1.35f;
            Color ink = new Color32(91, 37, 24, 255);
            if (meat < 529f)
            {
                if (meat > 361f) return ink;
                return y > 12f ? new Color32(239, 115, 65, 255) : new Color32(177, 61, 33, 255);
            }
            float tip = (u + 28f) * (u + 28f) + (v - 5f) * (v - 5f);
            if (tip < 36f || (u > -28f && u < 0f && v < 5f)) return new Color32(255, 242, 204, 255);
            if (tip < 64f || (u > -28f && u < 0f && v < 8f)) return ink;
            return Color.clear;
        }
    }
}
