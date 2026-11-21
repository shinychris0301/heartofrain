using UnityEngine;
using HeartOfTheRain.App.Home;

namespace HeartOfTheRain.App.Shop
{
    // A small nine-slice surface keeps the corner radius and bevel fixed at every
    // Shop button width. It is generated once and does not alter shared UI art.
    public static class ShopButtonSkin
    {
        const int Width = 96, Height = 48;
        static readonly Sprite[] sprites = new Sprite[3];

        public static bool Is(string id) => Index(id) >= 0;

        public static Sprite Resolve(string id)
        {
            int index = Index(id);
            if (index < 0) return null;
            if (!sprites[index]) sprites[index] = Create(index);
            return sprites[index];
        }

        static int Index(string id)
        {
            if (id == ShopButtonStyle.Action) return 0;
            if (id == ShopButtonStyle.Preview) return 1;
            if (id == ShopButtonStyle.Disabled) return 2;
            return -1;
        }

        static Sprite Create(int index)
        {
            Color top = index == 2 ? Color.Lerp(BlueSwatch395.Top,Hex("#89959B"),.6f) : BlueSwatch395.Top;
            Color bottom = index == 2 ? Color.Lerp(BlueSwatch395.Bottom,Hex("#5C6870"),.6f) : BlueSwatch395.Bottom;
            Color rimTop = Hex(index == 2 ? "#BCC0B9" : "#EACB8C");
            Color rimBottom = Hex(index == 2 ? "#777E7B" : "#A4773B");
            Color innerRim = Hex(index == 2 ? "#D0D1C8" : "#F5E5BB");
            Color shade = Hex("#0A2D3D");
            var pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float px = x + .5f, py = y + .5f;
                Color result = Color.clear;
                Paint(ref result, shade, Coverage(px, py, 1, 4, 94, 43, 12) * .72f);
                Paint(ref result, Color.Lerp(rimTop, rimBottom, y / 43f), Coverage(px, py, 1, 1, 94, 43, 12));
                Paint(ref result, innerRim, Coverage(px, py, 3, 3, 90, 39, 10));
                float face = Coverage(px, py, 5, 5, 86, 35, 8);
                Paint(ref result, Color.Lerp(top, bottom, Mathf.Clamp01((y - 5f) / 35f)), face);
                Paint(ref result, Color.white, face * Mathf.Clamp01((12f - y) / 7f) * (index == 2 ? .08f : .19f));
                Paint(ref result, shade, face * Mathf.Clamp01((y - 31f) / 9f) * .13f);
                pixels[(Height - 1 - y) * Width + x] = result;
            }
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.name = "Shop button " + index;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect,
                new Vector4(14, 14, 14, 14));
            sprite.name = texture.name;
            return sprite;
        }

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out Color color);
            return color;
        }

        static float Coverage(float x, float y, float left, float top, float width, float height, float radius)
        {
            float dx = Mathf.Abs(x - left - width * .5f) - (width * .5f - radius);
            float dy = Mathf.Abs(y - top - height * .5f) - (height * .5f - radius);
            float outsideX = Mathf.Max(dx, 0), outsideY = Mathf.Max(dy, 0);
            float distance = Mathf.Min(Mathf.Max(dx, dy), 0) +
                Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY) - radius;
            return Mathf.Clamp01(.5f - distance);
        }

        static void Paint(ref Color background, Color foreground, float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            float remaining = background.a * (1f - alpha), opacity = alpha + remaining;
            if (opacity <= 0) return;
            background = new Color((foreground.r * alpha + background.r * remaining) / opacity,
                (foreground.g * alpha + background.g * remaining) / opacity,
                (foreground.b * alpha + background.b * remaining) / opacity, opacity);
        }
    }
}
