using System.IO;
using UnityEditor;
using UnityEngine;

namespace MMF.Editor
{
    internal static class BuildAssets
    {
        internal const string Root = "Assets/_MMF";
        internal const string SpritePath = Root + "/Art/Placeholder/WhiteSquare.png";
        internal const string CirclePath = Root + "/Art/Placeholder/WhiteCircle.png";
        internal const string InputPath = Root + "/Input/MMFControls.inputactions";
        private const int TextureSize = 16;

        internal static T LoadOrCreateTuning<T>(string fileName) where T : ScriptableObject
        {
            EnsureFolder(Root + "/Data/Tuning");
            string path = Root + "/Data/Tuning/" + fileName + ".asset";
            T tuning = AssetDatabase.LoadAssetAtPath<T>(path);
            if (tuning != null) return tuning;
            if (File.Exists(path))
                throw new System.InvalidOperationException("Cannot load existing tuning asset: " + path);
            tuning = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(tuning, path);
            return tuning;
        }

        internal static void SetReference(Object target, string property, Object value)
        {
            SerializedObject data = new SerializedObject(target);
            data.FindProperty(property).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static Sprite LoadPlaceholder(string path)
        {
            if (!File.Exists(path))
            {
                Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
                try
                {
                    Color32[] pixels = new Color32[TextureSize * TextureSize];
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        float x = i % TextureSize + 0.5f - TextureSize * 0.5f;
                        float y = i / TextureSize + 0.5f - TextureSize * 0.5f;
                        if (path != CirclePath || x * x + y * y <= TextureSize * TextureSize * 0.25f)
                            pixels[i] = new Color32(255, 255, 255, 255);
                    }
                    texture.SetPixels32(pixels);
                    texture.Apply();
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = TextureSize;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
