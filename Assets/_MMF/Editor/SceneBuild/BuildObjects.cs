using MMF.Core;
using UnityEditor;
using UnityEngine;
using static MMF.Editor.BuildAssets;

namespace MMF.Editor
{
    internal static class BuildObjects
    {
        internal static SpriteRenderer CreateSprite(string name, Sprite sprite, Color color, int order)
        {
            SpriteRenderer renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        internal static BoxCollider2D CreateWall(string name, Transform parent)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            return wall.AddComponent<BoxCollider2D>();
        }

        internal static SpriteRenderer CreateUprightVisual(Transform root, string name, Sprite sprite, Color color)
        {
            return UprightVisual.Create(root, name, sprite, color, AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath));
        }
    }
}
