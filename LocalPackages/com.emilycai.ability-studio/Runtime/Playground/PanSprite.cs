using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Right-facing skillet cutout. The grip sits at the left of the sprite.</summary>
    internal static class PanSprite
    {
        internal static Sprite Make()
        {
            const int width = 168, height = 100;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                texture.SetPixel(x, y, Pixel(x, y - 50));
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.08f, .5f), width, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        internal static Sprite MakeGlint()
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; ++y)
            for (int x = 0; x < size; ++x)
            {
                float u = Mathf.Abs(x - 23.5f) / 24, v = Mathf.Abs(y - 23.5f) / 24;
                float rays = 1 - Mathf.Sqrt(u) - Mathf.Sqrt(v);
                float alpha = Mathf.Clamp01(18 * rays) + .35f * Mathf.Clamp01(1 - 4 * (u*u + v*v));
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha)));
            }
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Color Pixel(float x, float y)
        {
            var edge = new Color(.085f, .055f, .11f);
            var steel = new Color(.66f, .8f, .91f);
            var gold = new Color(1, .74f, .21f);
            // Keep the striking centre fixed while leaving nearby targets visible.
            float r = new Vector2(x - 117, y).magnitude * 1.43f;
            if (r < 49)
            {
                if (r > 46) return edge;
                if (r > 40) return y < -22 ? new Color(.56f, .68f, .78f) : y > 9 ? Color.white : steel;
                if (r > 34) return y > -5 ? edge : new Color(.35f, .48f, .61f);
                if (r > 29 && y > 8 && x < 112 || new Vector2(x - 98, Mathf.Abs(y) - 5).sqrMagnitude < 7) return steel;
                return Color.Lerp(new Color(.26f, .31f, .42f), new Color(.42f, .52f, .65f), (y + 30) / 76);
            }
            float grip = new Vector2(Mathf.Max(0, Mathf.Abs(x - 31) - 18), y).magnitude;
            if (grip < 12)
            {
                if (grip > 9) return edge;
                if (x > 50 || new Vector2(x - 14, y).sqrMagnitude < 12) return gold;
                return y > 4 ? new Color(1, .6f, .33f) : new Color(.83f, .22f, .12f);
            }
            if (x < 50 || x > 88 || Mathf.Abs(y) > 8) return Color.clear;
            return Mathf.Abs(y) > 5 ? edge : steel;
        }
    }
}
