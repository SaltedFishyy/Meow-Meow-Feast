using System.IO;
using MMF.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static MMF.Editor.BuildAssets;
using static MMF.Editor.BuildObjects;

namespace MMF.Editor
{
    internal static class PrototypeFurniture
    {
        private const float Projection = 0.7071f;
        private const int PixelsPerUnit = 64;
        private const float ShadowMargin = 0.12f;
        private const int StandingOrder = 2;

        internal static FurnitureVisual Create(Transform root, Vector2 size, float height, Sprite sprite, Color color)
        {
            Transform back = new GameObject("Back Edge").transform;
            back.SetParent(root, false);
            back.localPosition = Vector3.up * (size.y * 0.5f);
            back.gameObject.AddComponent<SortingGroup>().sortingOrder = StandingOrder;

            // Rotate around the front edge without moving the group's rear sorting point.
            Transform card = new GameObject("Card").transform;
            card.SetParent(back, false);
            card.localPosition = Vector3.down * size.y;
            SpriteRenderer body = CreateSprite("Furniture", sprite, color, 0);
            body.transform.SetParent(card, false);
            body.transform.localPosition = Vector3.up * -sprite.bounds.min.y;
            Transform surface = new GameObject("Surface").transform;
            surface.SetParent(card, false);
            surface.localPosition = Vector3.up * ((height + size.y * 0.5f) * Projection);

            SpriteRenderer shadow = CreateSprite("Shadow", AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath),
                new Color(0.05f, 0.04f, 0.09f, 0.28f), StandingOrder - 1);
            shadow.transform.SetParent(root, false);
            shadow.transform.localScale = new Vector3(size.x + 2f * ShadowMargin, size.y + 2f * ShadowMargin, 1f);

            FurnitureVisual visual = root.gameObject.AddComponent<FurnitureVisual>();
            SetReference(visual, "_surface", surface);
            SetReference(visual, "_shadow", shadow);
            return visual;
        }

        internal static Sprite LoadCard(string name, Vector2 size, float height, bool hasLegs = false)
        {
            const string folder = Root + "/Art/Placeholder";
            string path = folder + "/" + name + ".png";
            if (!File.Exists(path))
            {
                EnsureFolder(folder);
                int width = Mathf.RoundToInt(size.x * PixelsPerUnit);
                int top = Mathf.RoundToInt(size.y * Projection * PixelsPerUnit);
                int front = Mathf.RoundToInt(height * Projection * PixelsPerUnit);
                Texture2D texture = new Texture2D(width, top + front, TextureFormat.RGBA32, false);
                try
                {
                    const int apronHeight = 7;
                    const int legWidth = 9;
                    for (int y = 0; y < texture.height; y++)
                    {
                        float gray = y >= front ? 1f : y == front - 1 ? 0.4f : 0.65f;
                        for (int x = 0; x < width; x++)
                        {
                            bool gap = hasLegs && y < front - apronHeight && x >= legWidth && x < width - legWidth;
                            texture.SetPixel(x, y, gap ? Color.clear : new Color(gray, gray, gray));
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
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
