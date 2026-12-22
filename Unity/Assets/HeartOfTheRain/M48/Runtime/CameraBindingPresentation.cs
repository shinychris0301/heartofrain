using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        const string CameraBinding = "cameraBinding";
        const string CameraBindSourcePrefix = "camera_bind/";
        internal const string CameraBindingLatchKey = "cameraBindingLatch";
        internal const string CameraBindingGrilleKey = "cameraBindingGrille";
        internal const string CameraBindingTargetKey = "cameraBindingTarget";
        internal const string CameraBindingBeamKey = "cameraBindingBeam";
        internal const string CameraBindingHaloKey = "cameraBindingHalo";
        internal const string CameraBindingFittingKey = "cameraBindingFitting";
        const float LensLead = .32f;
        const float PulseTravel = .22f;
        const float ClosureLead = .10f;
        const float ClosureTime = .17f;
        const float ReleaseTime = .27f;
        static readonly Color RainGlass = new Color(.36f, .83f, .98f);
        static readonly Color LampLight = new Color(1f, .86f, .57f);

        void DrawCameraBindingMarker(List<DrawSprite> list, Piece power, Damage contact, float time,
            float x, float y)
        {
            int state = contact?.family == CameraBinding ? contact.afterCoverHP :
                power.CameraBound ? 1 : power.CameraTargeted ? 2 : 0;
            if (state == 0) return;

            string key = state == 2 ? CameraBindingTargetKey :
                StrongObstacleFeedback ? CameraBindingGrilleKey : CameraBindingLatchKey;
            var latch = Draw(list, "primitive", key, time, x, y, 14);
            latch.masked = true;
            latch.pieceId = power.id;
        }

        void CameraBindingEffect(List<DrawSprite> list, Damage contact, float since, BoardStep step)
        {
            if (contact.afterCoverHP == 0)
            {
                if (StrongObstacleFeedback && contact.beforeCoverHP == 1 && since >= 0)
                    CageRailRelease(list, contact, since);
                if (contact.beforeCoverHP == 1 && since >= 0 && since < ReleaseTime)
                {
                    float progress = since / ReleaseTime;
                    BindingFittings(list, contact, since, progress, releasing: true);
                    float spread = Ease(progress);
                    BindingLight(list, contact.id, since, contact.x, contact.y, .47f + .50f * spread,
                        .47f * (1f - spread), RainGlass);
                }
                return;
            }

            if (contact.afterCoverHP == 1)
            {
                if (since >= -ClosureLead && since < 0)
                    BindingFittings(list, contact, since, 1f + since / ClosureLead, releasing: false);
                if (since >= 0 && since < ClosureTime)
                {
                    float amount = Mathf.Clamp01(since / ClosureTime);
                    BindingLight(list, contact.id, since, contact.x + .31f, contact.y - .33f,
                        .21f + .32f * amount, .8f * Mathf.Sin(amount * Mathf.PI), LampLight);
                }
                return;
            }

            if (since < -LensLead || since >= .15f) return;
            if (since >= 0)
            {
                float amount = Mathf.Clamp01(since / .15f);
                BindingLight(list, contact.id, since, contact.x, contact.y,
                    .52f + .66f * Ease(amount), .64f * (1f - Ease(amount)), RainGlass);
                return;
            }

            if (contact.activation == null ||
                !contact.activation.StartsWith(CameraBindSourcePrefix, StringComparison.Ordinal) ||
                !int.TryParse(contact.activation.Substring(CameraBindSourcePrefix.Length), out int cameraId))
                return;

            foreach (var camera in step.before.pieces)
            {
                if (camera.id != cameraId || camera.family != "camera") continue;
                var source = new Vector2(camera.x + .5f, camera.y + .5f);
                float charge = Ease((since + LensLead) / (LensLead - PulseTravel));
                float afterLaunch = Mathf.Clamp01((since + PulseTravel) / PulseTravel);
                BindingLight(list, cameraId, since, source.x, source.y, .48f + .19f * charge,
                    (.15f + .65f * charge) * (1f - afterLaunch), RainGlass);
                if (since > -PulseTravel)
                    BindingPulse(list, contact, since, source, afterLaunch);
                break;
            }
        }

        static void CageRailRelease(List<DrawSprite> list, Damage contact, float age)
        {
            const float duration = .46f;
            if (age >= duration) return;
            float u = age / duration;
            float spread = u * (2 - u);
            for (int rail = -1; rail <= 1; rail++)
            {
                float x = contact.x + rail * (.20f + .62f * spread);
                float y = contact.y + (.28f - .15f * Mathf.Abs(rail)) * spread - .58f * u * u;
                var strip = Draw(list, "chapterCut", "cameraFrame", age, x, y, 46, .22f);
                strip.pieceId = contact.id;
                strip.sx *= .61f + .39f * Mathf.Abs(Mathf.Cos(rail + 8 * u));
                strip.sy *= 1.65f - .55f * u;
                strip.angle = 90 + (rail == 0 ? 138 : rail * 117) * u;
                strip.alpha = 1 - Ease((u - .49f) / .51f);
            }
        }

        static void BindingPulse(List<DrawSprite> list, Damage contact, float since, Vector2 source, float progress)
        {
            var target = new Vector2(contact.x, contact.y);
            var front = Vector2.Lerp(source, target, progress);
            var back = Vector2.Lerp(source, target, Mathf.Max(0, progress - .32f));
            var center = (front + back) * .5f;
            var span = front - back;
            float alpha = .86f * Mathf.Min(progress * 7f, 1f);
            float angle = Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg;
            var beam = Draw(list, "primitive", CameraBindingBeamKey, since, center.x, center.y, 24);
            ColorBindingSprite(beam, contact.id, RainGlass, alpha);
            beam.sx = span.magnitude;
            beam.sy = .095f;
            beam.angle = angle;
            var core = Draw(list, "primitive", CameraBindingBeamKey, since, center.x, center.y, 25);
            ColorBindingSprite(core, contact.id, Color.white, alpha);
            core.sx = beam.sx;
            core.sy = .032f;
            core.angle = angle;
            BindingLight(list, contact.id, since, front.x, front.y, .25f, alpha, RainGlass);
        }

        static void BindingFittings(List<DrawSprite> list, Damage contact, float since, float progress, bool releasing)
        {
            float travel = Ease(progress);
            float spread = releasing ? travel : 1f - travel;
            float distance = .53f + .30f * spread;
            float alpha = releasing ? 1f - Ease(Mathf.InverseLerp(.28f, 1f, progress)) : .25f + .75f * travel;
            float fall = releasing ? -.24f * progress * progress : .04f * spread;
            for (int corner = 0; corner < 4; corner++)
            {
                float turn = corner * 90f;
                float radians = (turn + 45f) * Mathf.Deg2Rad;
                float x = contact.x + Mathf.Cos(radians) * distance;
                float y = contact.y + Mathf.Sin(radians) * distance + fall;
                var plate = Draw(list, "primitive", CameraBindingFittingKey, since, x, y, 26, .25f - .07f * spread);
                ColorBindingSprite(plate, contact.id, Color.white, alpha);
                plate.angle = turn + (corner % 2 == 0 ? 48f : -48f) * spread;
            }
        }

        static void BindingLight(List<DrawSprite> list, int id, float age, float x, float y,
            float scale, float alpha, Color color)
        {
            var halo = Draw(list, "primitive", CameraBindingHaloKey, age, x, y, 27, scale);
            ColorBindingSprite(halo, id, color, alpha);
        }

        static void ColorBindingSprite(DrawSprite sprite, int id, Color color, float alpha)
        {
            sprite.masked = true;
            sprite.pieceId = id;
            sprite.red = color.r;
            sprite.green = color.g;
            sprite.blue = color.b;
            sprite.alpha = alpha;
        }
    }

    internal static class CameraBindingArtwork
    {
        const int LatchSize = 96;

        public static Texture2D CreateMarker(bool targeted, bool grille = false)
        {
            const int size = LatchSize;
            Color outline = new Color32(52, 34, 24, 255);
            Color gold = new Color32(204, 139, 57, 255);
            Color highlight = new Color32(255, 227, 155, 255);
            Color oak = new Color32(108, 61, 31, 255);
            Color teal = new Color32(70, 190, 220, 255);
            Color ice = new Color32(179, 239, 251, 255);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var point = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                    var corner = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y));
                    float grip = Mathf.Min(
                        BoxDistance(corner, .359f, .429f, .096f, .031f, .020f),
                        BoxDistance(corner, .429f, .359f, .031f, .096f, .020f));
                    if (!targeted)
                        grip = Mathf.Min(grip, BoxDistance(corner, .429f, .155f, .021f, .204f, .014f));
                    var pixel = Color.clear;
                    Paint(ref pixel, outline, grip - .012f);
                    if (targeted)
                    {
                        Paint(ref pixel, teal, grip + .003f);
                        Paint(ref pixel, ice, grip + .013f);
                    }

                    if (!targeted)
                    {
                        if (grille)
                        {
                            float arch = BoxDistance(corner, .0f, .0f, .366f, .395f, .075f);
                            Paint(ref pixel, oak, Mathf.Abs(arch) - .019f);
                            Paint(ref pixel, gold, Mathf.Abs(arch) - .009f);
                            float barX = Mathf.Min(corner.x, Mathf.Abs(corner.x - .204f));
                            float bars = BoxDistance(new Vector2(barX, point.y), 0, -.01f, .022f, .362f, .013f);
                            Paint(ref pixel, outline, bars - .009f);
                            Paint(ref pixel, gold, bars + .002f);
                            Paint(ref pixel, highlight, Mathf.Max(bars + .005f, barX - .007f));
                        }
                        Paint(ref pixel, oak, grip + .001f);
                        Paint(ref pixel, gold, grip + .008f);
                        Paint(ref pixel, highlight, Mathf.Max(grip + .012f, .428f - corner.y));
                        float rivet = Vector2.Distance(corner, new Vector2(.424f, .424f));
                        Paint(ref pixel, oak, rivet - .023f);
                        Paint(ref pixel, highlight, rivet - .014f);
                        var badge = new Vector2(.306f, -.324f);
                        float badgeEdge = BoxDistance(point, badge.x, badge.y, .140f, .136f, .056f);
                        Paint(ref pixel, outline, badgeEdge - .009f);
                        Paint(ref pixel, gold, badgeEdge + .002f);
                        Paint(ref pixel, oak, badgeEdge + .024f);
                        float ring = Vector2.Distance(point, new Vector2(.306f, -.287f));
                        Paint(ref pixel, highlight, Mathf.Max(ring - .056f, .031f - ring));
                        float body = BoxDistance(point, .306f, -.350f, .075f, .057f, .018f);
                        Paint(ref pixel, gold, body);
                        Paint(ref pixel, highlight, Mathf.Max(body, -.343f - point.y));
                        Paint(ref pixel, outline, BoxDistance(point, .306f, -.350f, .013f, .021f, .011f));
                    }
                    pixels[y * size + x] = pixel;
                }
            return Texture(targeted ? "Camera target corners" : "Forged Camera restraints", size, pixels);
        }

        public static Texture2D CreateHalo()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                    float radius = p.magnitude;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(radius - .346f) / .052f);
                    float fringe = .28f * Mathf.Clamp01(1f - Mathf.Abs(radius - .346f) / .13f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Max(ring * ring, fringe));
                }
            return Texture("Camera ring light", size, pixels);
        }

        public static Texture2D CreateFitting()
        {
            const int size = 64;
            Color outline = new Color32(66, 41, 26, 255);
            Color dark = new Color32(128, 77, 37, 255);
            Color brass = new Color32(212, 151, 72, 255);
            Color bevel = new Color32(255, 224, 150, 255);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                    float edge = Mathf.Min(
                        BoxDistance(p, -.04f, .22f, .35f, .13f, .09f),
                        BoxDistance(p, .22f, -.04f, .13f, .35f, .09f));
                    var pixel = Color.clear;
                    Paint(ref pixel, outline, edge - .045f, size);
                    Paint(ref pixel, dark, edge - .012f, size);
                    Paint(ref pixel, brass, edge + .035f, size);
                    Paint(ref pixel, bevel, Mathf.Max(edge + .057f, .20f - p.y), size);
                    float pin = Vector2.Distance(p, new Vector2(.22f, .22f));
                    Paint(ref pixel, dark, pin - .080f, size);
                    Paint(ref pixel, bevel, pin - .042f, size);
                    pixels[y * size + x] = pixel;
                }
            return Texture("Forged Camera fitting", size, pixels);
        }

        static Texture2D Texture(string name, int size, Color32[] pixels)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static float BoxDistance(Vector2 point, float x, float y, float halfWidth, float halfHeight, float radius)
        {
            float dx = Mathf.Abs(point.x - x) - halfWidth + radius;
            float dy = Mathf.Abs(point.y - y) - halfHeight + radius;
            var outside = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0));
            return outside.magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - radius;
        }

        static void Paint(ref Color pixel, Color pigment, float distance, int size = LatchSize)
        {
            float coverage = Mathf.Clamp01(.5f - distance * size);
            if (coverage <= 0) return;
            float remaining = pixel.a * (1f - coverage);
            float alpha = coverage + remaining;
            pixel = (pigment * coverage + pixel * remaining) / alpha;
            pixel.a = alpha;
        }
    }
}
