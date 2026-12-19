using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Right-facing fork cutout with a dark rim, wooden grip and three steel tines.</summary>
    internal static class ForkSprite
    {
        internal static Sprite Make()
        {
            const int width = 144, height = 48;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, y, Pixel(x, y - 23.5f));
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, height, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Color Pixel(float x, float y)
        {
            float a = Mathf.Abs(y);
            float grip = 9 - new Vector2(Mathf.Max(0, Mathf.Abs(x - 29) - 19), y).magnitude;
            float neck = Mathf.Min(6 - a, Mathf.Min(x - 40, 101 - x));
            float head = Mathf.Min(22 - a, Mathf.Min(x - 82 - a * .61f, 105 - x));
            float tine = Mathf.Min(a, Mathf.Abs(a - 17));
            float tips = Mathf.Min(Mathf.Min(5 - tine, x - 99), 143 - x - tine * 2.5f);
            float edge = Mathf.Max(Mathf.Max(grip, neck), Mathf.Max(head, tips));
            if (edge < 0) return Color.clear;
            if (edge < 2) return new Color(.12f, .09f, .16f);
            if (x < 50)
            {
                if (x > 42 || (x - 14)*(x - 14) + y*y < 8) return new Color(1, .81f, .31f);
                return y > 2 ? new Color(1, .63f, .33f) : new Color(.74f, .25f, .12f);
            }
            if (edge < 3.6f || Mathf.Abs(x + y * .4f - 98) < 2) return Color.white;
            return y < -3 ? new Color(.51f, .72f, .88f) : new Color(.88f, .97f, 1);
        }
    }
}
