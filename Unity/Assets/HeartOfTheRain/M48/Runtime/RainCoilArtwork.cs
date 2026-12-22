using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    internal static class RainCoilArtwork
    {
        internal const string FillKey = "rainCoilFill";
        internal const int Size = 256;
        internal const int StageCount = 4;
        const float WindowLeft = 57, WindowRight = 197, WindowTop = 65, WindowBottom = 185;
        const float FullWaterline = 72;
        static readonly Color32 WaterDepth = new Color32(22, 111, 176, 255);
        static readonly Color32 WaterSurface = new Color32(101, 218, 234, 255);
        static readonly Color32 Meniscus = new Color32(199, 255, 248, 255);
        static readonly Color32 GaugeMark = new Color32(239, 209, 146, 255);

        internal static Texture2D Create()
        {
            var texture = new Texture2D(Size, Size * StageCount, TextureFormat.RGBA32, false)
            {
                name = "Rain Coil reservoir fill",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[Size * Size * StageCount];
            for (int stage = 0; stage < StageCount; stage++)
                PaintLevel(pixels, stage);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static float Waterline(int stage) => Mathf.Lerp(WindowBottom, FullWaterline, stage / 3f);

        static float GlassCoverage(float x, float y)
        {
            const float radius = 14;
            float dx = Mathf.Abs(x - (WindowLeft + WindowRight) * .5f) - (WindowRight - WindowLeft) * .5f + radius;
            float dy = Mathf.Abs(y - (WindowTop + WindowBottom) * .5f) - (WindowBottom - WindowTop) * .5f + radius;
            float inset = radius - new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude - Mathf.Min(Mathf.Max(dx, dy), 0);
            return Mathf.Clamp01(inset);
        }

        // The reused layers share the entire body's pivot. The clipping follows
        // the rounded glass and keeps both tick marks in fixed positions.
        static void PaintLevel(Color32[] pixels, int stage)
        {
            int offset = stage * Size * Size;
            for (int x = (int)WindowLeft; x <= WindowRight; x++)
            {
                float across = Mathf.InverseLerp(WindowLeft, WindowRight, x + .5f);
                float surface = Waterline(stage) + 1.65f * Mathf.Sin(across * 2 * Mathf.PI + .65f);
                float reflection = Mathf.Exp(-120 * (across - .17f) * (across - .17f));
                for (int y = (int)WindowTop; y <= WindowBottom; y++)
                {
                    float clip = GlassCoverage(x + .5f, y + .5f);
                    if (clip <= 0) continue;
                    float depth = y + .5f - surface;
                    var color = new Color32(0, 0, 0, 0);
                    if (stage > 0 && depth > 0)
                    {
                        color = Color32.Lerp(WaterSurface, WaterDepth, Mathf.InverseLerp(8, 76, depth));
                        color = Color32.Lerp(color, Meniscus, .24f * reflection + .68f * (1 - Mathf.Clamp01(depth / 4)));
                        color.a = (byte)Mathf.RoundToInt(242 * clip * Mathf.Clamp01(depth));
                    }
                    float mark = Mathf.Min(Mathf.Abs(y + .5f - Waterline(1)), Mathf.Abs(y + .5f - Waterline(2)));
                    if (x >= 174 && x <= 190 && mark < 2.4f)
                    {
                        color = GaugeMark;
                        color.a = (byte)Mathf.RoundToInt(235 * clip * Mathf.Clamp01(2.4f - mark));
                    }
                    pixels[offset + x + (Size - 1 - y) * Size] = color;
                }
            }
        }
    }

    public sealed partial class BoardPresentation
    {
        void CoilCharge(List<DrawSprite> list, Piece piece, BoardStep step, Damage hit, float age, DrawSprite body)
        {
            bool exhausted = piece.color == 0;
            int charge = 3 - piece.hp;
            if (hit != null)
                charge = 3 - (age >= hit.time + .055f ? hit.afterHP : hit.beforeHP);

            if (hit != null && hit.beforeHP == 1 && hit.afterHP == 3)
            {
                // Hold the full reservoir through the release from this hit.
                float reset = hit.time + .27f;
                if (step.emissions != null)
                    foreach (var flight in step.emissions)
                        if (flight.payload == ChapterPayload.Volt && flight.sourceId == piece.id &&
                            Mathf.Abs(flight.contact - hit.time) < .001f)
                            reset = Mathf.Max(reset, flight.launch + .06f);
                if (age >= hit.time + .055f && age < reset)
                    charge = RainCoilArtwork.StageCount - 1;
            }

            if (exhausted)
            {
                body.red = .55f;
                body.green = .68f;
                body.blue = .75f;
                charge = 0;
            }
            var water = Draw(list, "primitive", RainCoilArtwork.FillKey, age, body.x, body.y, 11, 1, charge);
            water.masked = true;
            water.pieceId = piece.id;
            water.angle = body.angle;
            water.sx = body.sx;
            water.sy = body.sy;
            if (exhausted) water.alpha = .42f;

            if (StrongObstacleFeedback && !exhausted)
            {
                // A lit cap distinguishes an empty reservoir that can still
                // charge from an exhausted Coil that remains an obstacle.
                var lamp = Draw(list,"body","collectionGlint",age,body.x+.025f,body.y+.37f,12,.18f+.025f*charge);
                lamp.masked = true;
                lamp.pieceId = piece.id;
                ColorEffect(lamp,aqua,.81f);
            }
        }
    }
}
