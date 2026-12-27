using System.IO;
using MMF.Combat;
using MMF.Data;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class PrototypeSpecies
    {
        private const int Face = 64;

        internal static void Assign(CustomerSpawner spawner)
        {
            var cat = Load("CatCustomer", "猫族", new Color(0.55f, 0.8f, 1f), false);
            var rabbit = Load("RabbitCustomer", "兔族", new Color(1f, 0.72f, 0.82f), true);
            var data = new SerializedObject(spawner);
            var list = data.FindProperty("_species");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = cat;
            list.GetArrayElementAtIndex(1).objectReferenceValue = rabbit;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SpeciesDefinition Load(string name, string label, Color color, bool rabbit)
        {
            Sprite sprite = LoadSprite(name, rabbit);
            Sprite icon = PrototypeClues.PreferenceIcon(rabbit);
            const string folder = Root + "/Data/Species";
            string path = folder + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<SpeciesDefinition>(path);
            var favorite = rabbit ? DishDefinition.Tags.Mushroom : DishDefinition.Tags.Meat;
            var area = rabbit ? CustomerWander.Area.Forest : CustomerWander.Area.Grass;
            if (existing != null)
            {
                var saved = new SerializedObject(existing);
                if (existing.KnownIcon == null)
                {
                    saved.FindProperty("_knownIcon").objectReferenceValue = icon;
                    saved.ApplyModifiedPropertiesWithoutUndo();
                }
                var tags = saved.FindProperty("_favoriteTags");
                if (tags.intValue == (int)DishDefinition.Tags.None)
                {
                    tags.intValue = (int)favorite;
                    saved.ApplyModifiedPropertiesWithoutUndo();
                }
                if (!saved.FindProperty("_areaInitialized").boolValue)
                {
                    saved.FindProperty("_mainArea").intValue = (int)area;
                    saved.FindProperty("_areaInitialized").boolValue = true;
                    saved.ApplyModifiedPropertiesWithoutUndo();
                }
                return existing;
            }
            if (File.Exists(path)) throw new IOException("Cannot load species: " + path);

            EnsureFolder(folder);
            var species = ScriptableObject.CreateInstance<SpeciesDefinition>();
            var data = new SerializedObject(species);
            data.FindProperty("_displayName").stringValue = label;
            data.FindProperty("_color").colorValue = color;
            data.FindProperty("_sprite").objectReferenceValue = sprite;
            data.FindProperty("_knownIcon").objectReferenceValue = icon;
            data.FindProperty("_mainArea").intValue = (int)area;
            data.FindProperty("_areaInitialized").boolValue = true;
            data.FindProperty("_favoriteTags").intValue = (int)favorite;
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(species, path);
            return species;
        }

        private static Sprite LoadSprite(string name, bool rabbit)
        {
            const string folder = Root + "/Art/Placeholder";
            string path = folder + "/" + name + ".png";
            if (!File.Exists(path))
            {
                EnsureFolder(folder);
                int height = Face + (rabbit ? 35 : 19);
                var texture = new Texture2D(Face, height, TextureFormat.RGBA32, false);
                try
                {
                    for (int y = 0; y < height; y++)
                        for (int x = 0; x < Face; x++)
                            texture.SetPixel(x, y, Pixel(Mathf.Min(x, Face - 1 - x), y, rabbit));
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
                importer.spritePixelsPerUnit = Face;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, Face * 0.5f / height);
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new IOException("Cannot load customer sprite: " + path);
        }

        // Draw the left half and mirror it across the face.
        private static Color Pixel(int x, int y, bool rabbit)
        {
            Color ink = new Color(0.16f, 0.16f, 0.16f);
            Color gray = new Color(0.72f, 0.72f, 0.72f);
            if (y >= Face)
            {
                int h = y - Face;
                if (rabbit)
                {
                    int dx = Mathf.Abs(x - 17);
                    int dy = Mathf.Max(0, h - 27);
                    if (dx * dx + dy * dy > 49) return Color.clear;
                    return dx <= 3 && h >= 3 && h <= 29 ? gray : Color.white;
                }
                int edge = Mathf.Abs(x - 12) * 3 + h * 2;
                if (edge > 37) return Color.clear;
                return edge < 25 && h > 1 ? gray : Color.white;
            }

            if (x >= 15 && x <= 20 && y >= 32 && y <= 40)
                return x <= 16 && y >= 38 ? Color.white : ink;
            if (y >= 22 && y <= 26 && x >= 53 - y) return ink;
            if (rabbit && x >= 26 && y >= 12 && y <= 21)
                return x == 26 || x == 31 || y == 12 || y == 21 ? ink : Color.white;
            if (!rabbit && x >= 3 && x <= 17 && Mathf.Abs(Mathf.Abs(y - 22) - (7 - x / 3)) <= 1)
                return ink;
            return Color.white;
        }
    }
}
