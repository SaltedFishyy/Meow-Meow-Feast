using UnityEngine;

namespace AbilityStudio.Playground
{
    /// <summary>Small, unlit wood cutout and soft contact shadow for the two presentation hosts.</summary>
    internal static class BoardSprites
    {
        internal static Sprite Make(bool shadow)
        {
            const int width = 96, height = 56;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < height; ++y)
            for (int x = 0; x < width; ++x)
            {
                float u = (x + .5f) / width * 2 - 1, v = (y + .5f) / height * 2 - 1;
                var color = shadow ? new Color(.06f, .035f, .09f, .48f * Mathf.Clamp01((1 - u*u - v*v) * 2)) : Wood(x, y);
                texture.SetPixel(x, y, color);
            }
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f, shadow ? width : 54, 0, SpriteMeshType.FullRect);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Color Wood(float x, float y)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x - 47.5f) - 40);
            float dy = Mathf.Max(0, Mathf.Abs(y - 27.5f) - 20);
            float edge = 7 - Mathf.Sqrt(dx*dx + dy*dy);
            float hole = Vector2.Distance(new Vector2(x, y), new Vector2(12, 42));
            if (edge < 0 || hole < 3) return Color.clear;
            if (edge < 2 || hole < 5) return new Color(.25f, .105f, .07f);
            if (y < 8) return new Color(.52f, .22f, .11f);
            if (edge < 4) return new Color(1, .86f, .55f);
            float grain = Mathf.Sin(y * .76f + .8f * Mathf.Sin(.12f*x + y*.1f));
            float light = (y % 12 < 1 ? .77f : 1) + .055f * grain;
            return new Color(.94f * light, .61f * light, .28f * light);
        }
    }
}
