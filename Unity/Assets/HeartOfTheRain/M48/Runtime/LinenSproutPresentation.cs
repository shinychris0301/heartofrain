using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    internal static class LinenSproutArtwork
    {
        internal const string Family = "mummy";
        internal const string Wrapped = "mummy_3";
        internal const string Free = "mummy_free";
        internal const string Band = "mummy_band";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        internal static bool Has(string key) => key == Wrapped || key == "mummy_2" ||
            key == "mummy_1" || key == Free || key == Band;

        internal static Sprite Get(string key)
        {
            if (!sprites.TryGetValue(key, out var sprite) || !sprite)
                sprites[key] = sprite = Resources.Load<Sprite>("HOTR_ChapterSix/" + key);
            return sprite;
        }

        internal static void Warm()
        {
            Get(Wrapped);
            Get("mummy_2");
            Get("mummy_1");
            Get(Free);
            Get(Band);
        }
    }

    public sealed partial class BoardPresentation
    {
        const float LinenBandDuration = .64f;
        static readonly string[] tornLinen = { LinenSproutArtwork.Band };

        void DrawLinenBand(List<DrawSprite> list, Damage hit, float age)
        {
            if (age >= LinenBandDuration) return;
            if (hit.afterHP == 0)
            {
                var origin = new Vector2(hit.x, hit.y + .05f);
                DrawChapterSevenDebris(list, origin, Vector2.zero, age, hit.id, tornLinen,
                    ChapterFourReducedMotion ? 3 : 7, .52f, LinenBandDuration, ChapterFourReducedMotion);
            }
            const float unwrap = .48f;
            if (age >= unwrap) return;
            float t = Mathf.Clamp01(age / unwrap);
            float side = hit.beforeHP == 2 ? -1 : 1;
            float lift = ChapterFourReducedMotion ? 0 : Mathf.Sin(t * Mathf.PI);
            float travel = ChapterFourReducedMotion ? 0 : Ease(t);
            var band = Draw(list, "body", LinenSproutArtwork.Band, age,
                hit.x + side * .47f * travel, hit.y + .08f + .38f * lift, 42,
                .44f + .24f * lift);
            band.angle = side * (12 + 45 * travel);
            band.alpha = 1 - Ease(t);
            band.masked = true;
        }
    }
}
