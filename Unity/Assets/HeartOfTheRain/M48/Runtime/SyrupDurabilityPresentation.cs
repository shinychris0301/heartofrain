using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        internal const string SyrupDurabilityKey = "syrupBottleDurability";
        internal bool SyrupBottleDamageEffects;

        static void DrawSyrupDurability(List<DrawSprite> list, Piece bottle, DrawSprite body, int hp, float time)
        {
            float baseOffset = -.64f * body.sy;
            var marker = Draw(list, "primitive", SyrupDurabilityKey, time,
                body.x + (bottle.horizontal ? baseOffset : 0),
                body.y + (bottle.horizontal ? 0 : baseOffset), 12, body.sx, Mathf.Clamp(hp, 0, 3));
            marker.sy = body.sy;
            marker.angle = body.angle;
            marker.pieceId = bottle.id;
            marker.masked = true;
        }
    }

    internal static class SyrupDurabilityArtwork
    {
        public static Texture2D Create(int lit, int beads = 3)
        {
            int width = 144 + (beads - 3) * 38;
            const int height = 50;
            var pixels = new Color32[width * height];
            Color outline = new Color32(40, 24, 19, 255);
            Color antiqueBrass = new Color32(136, 77, 36, 255);
            Color polishedBrass = new Color32(244, 194, 108, 255);
            Color plate = new Color32(67, 41, 31, 255);
            Color rim = new Color32(30, 30, 26, 255);
            Color glass = new Color32(30, 143, 160, 255);
            Color light = new Color32(128, 239, 246, 255);
            Color sparkle = new Color32(226, 252, 247, 255);
            Color dullGlass = new Color32(66, 68, 60, 255);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var point = new Vector2(x + .5f - width * .5f, y + .5f - height * .5f);
                    var corner = new Vector2(Mathf.Abs(point.x) - (width * .5f - 17), Mathf.Abs(point.y) - 7);
                    float edge = new Vector2(Mathf.Max(0, corner.x), Mathf.Max(0, corner.y)).magnitude +
                        Mathf.Min(0, Mathf.Max(corner.x, corner.y)) - 14;
                    float polish = Mathf.Clamp01((point.y + 14) / 28);
                    Color pixel = outline;
                    Paint(ref pixel, Color.Lerp(antiqueBrass, polishedBrass, polish), edge + 2f);
                    Paint(ref pixel, plate, edge + 7f);
                    for (int bead = 0; bead < beads; bead++)
                    {
                        var center = point - new Vector2((bead - (beads - 1) * .5f) * 38, 0);
                        float distance = center.magnitude;
                        Paint(ref pixel, antiqueBrass, distance - 16.5f);
                        Paint(ref pixel, Color.Lerp(antiqueBrass, polishedBrass, Mathf.Clamp01((center.y + 12) / 24)),
                            distance - 15f);
                        Paint(ref pixel, rim, distance - 12.7f);
                        if (bead < lit)
                        {
                            float reflection = Mathf.Clamp01(1 - (center + new Vector2(4, -4)).magnitude / 15f);
                            Paint(ref pixel, Color.Lerp(glass, light, .25f + .75f * reflection), distance - 10.8f);
                            Paint(ref pixel, sparkle, (center + new Vector2(4, -4)).magnitude - 3f);
                        }
                        else
                        {
                            Paint(ref pixel, dullGlass, distance - 9.6f);
                            Paint(ref pixel, rim, (center - new Vector2(1, 1)).magnitude - 5.8f);
                        }
                    }
                    pixel.a = Mathf.Clamp01(.5f - edge);
                    pixels[y * width + x] = pixel;
                }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = beads == 3 ? "Syrup Bottle durability " + lit : "Reservoir pressure " + lit + " of " + beads,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static void Paint(ref Color pixel, Color color, float edge)
        {
            pixel = Color.Lerp(pixel, color, Mathf.Clamp01(.5f - edge));
        }
    }
}
