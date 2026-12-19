using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Right-facing cleaver with a lacquer grip, brass pins and a polished bevel.</summary>
    internal static class CleaverSprite
    {
        internal static Sprite Make()
        {
            const int w = 160, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) tex.SetPixel(x, y, Pixel(x, y));
            tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .68f), w, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Color Pixel(float x, float y)
        {
            var dark = new Color(.13f, .09f, .16f);
            if (x < 58)
            {
                float edge = Mathf.Min(Mathf.Min(y - 31, 56 - y), x - 2 - Mathf.Abs(y - 43) * .18f);
                if (edge < 0) return Color.clear;
                if (edge < 3) return dark;
                if (x > 48 || Mathf.Abs(y - 43) <= 3 && (Mathf.Abs(x - 14) <= 3 || Mathf.Abs(x - 38) <= 3))
                    return new Color(1, .73f, .32f);
                return y > 49 ? new Color(.98f, .43f, .24f) : new Color(.64f, .17f, .14f);
            }
            float hole = Vector2.Distance(new Vector2(x, y), new Vector2(141, 47));
            float bottom = y - 3 - Mathf.Pow(Mathf.Max(0, x - 129) / 8, 2);
            float border = Mathf.Min(Mathf.Min(157 - x, 61 - y), Mathf.Min(x - 58, bottom));
            if (border < 0 || hole < 4) return Color.clear;
            if (border < 3 || hole < 6) return dark;
            if (bottom < 10 || y > 55 || Mathf.Abs(x - y * .5f - 79) < 5) return Color.white;
            return Color.Lerp(new Color(.49f, .72f, .85f), new Color(.86f, .95f, 1), y / 60);
        }
    }
}
