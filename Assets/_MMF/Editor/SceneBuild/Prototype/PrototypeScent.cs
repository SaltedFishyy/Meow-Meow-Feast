using System.IO;
using MMF.Cooking;
using MMF.Core;
using MMF.Data;
using MMF.Truck;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeScent
    {
        internal static void Attach(TruckArea truck, Transform frying, Transform soup,
            SpriteRenderer ground, WorldZones zones)
        {
            // Leave one sorting order between the zones and the truck floor.
            ground.sortingOrder = -3;
            foreach (var surface in zones.GetComponentsInChildren<SpriteRenderer>())
                surface.sortingOrder = -2;
            var circle = CreateSprite("Cooking Scent", ScentSprite(),
                new Color(1f, 0.77f, 0.32f, 0f), -1);
            circle.transform.SetParent(truck.transform, false);
            circle.enabled = false;
            var scent = truck.GetComponent<TruckScent>();
            SetReference(scent, "_tuning", LoadOrCreateTuning<ScentTuning>("ScentTuning"));
            SetReference(scent, "_pan", frying.GetComponent<PanCooking>());
            SetReference(scent, "_pot", soup.GetComponent<SoupPot>());
            SetReference(scent, "_circle", circle);
        }

        internal static Sprite ScentSprite()
        {
            const string path = Root + "/Art/Placeholder/ScentCircle.png";
            const int size = 512;
            const float radius = size * 0.5f;
            const float rim = radius * 0.015f;
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                try
                {
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float inset = radius - new Vector2(x + 0.5f - radius, y + 0.5f - radius).magnitude;
                            float alpha = Mathf.SmoothStep(1f, TruckScent.FillAlpha, inset - rim + 0.5f);
                            texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * Mathf.SmoothStep(0f, 1f, inset)));
                        }
                    }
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
                importer.spritePixelsPerUnit = size;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new IOException("Cannot load scent sprite: " + path);
        }
    }
}
