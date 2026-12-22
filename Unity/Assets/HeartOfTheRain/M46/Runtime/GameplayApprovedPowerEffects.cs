using System.Collections.Generic;
using GoldenHeart.Match3;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    [System.Flags]
    internal enum ApprovedPowerShader { None = 0, Rocket = 1, Dynamite = 2, Rainbow = 4 }

    public sealed partial class BoardPresentation
    {
        internal const string ApprovedPowerShaderBank = "approvedPowerShader";
        internal ApprovedPowerShader ActivePowerShaders = ApprovedPowerShader.None;
        internal const string ApprovedPowerStar = "refreshRocketStar";
        internal const string ApprovedSuperOrb = "refreshSuperOrb";
        static readonly Color PlaybackAmber = new Color(1f, .63f, .14f);
        static readonly Color PlaybackGold = new Color(1f, .90f, .53f);
        static readonly Color PlaybackWhite = new Color(1f, .986f, .87f);

        static float EffectRamp(float time, float start, float end) => Ease((time - start) / (end - start));

        static float EffectPulse(float time, float start, float peak, float end) =>
            EffectRamp(time, start, peak) * (1 - EffectRamp(time, peak, end));

        static Vector2 EffectDirection(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        static DrawSprite PlaybackLight(List<DrawSprite> frames, string key, float age, Vector2 center,
            int order, float width, float height, Color tint, float opacity, float angle = 0, bool masked = false)
        {
            if (opacity <= .006f) return null;
            var draw = Draw(frames, "body", key, age, center.x, center.y, order, width);
            draw.sy = height;
            draw.angle = angle;
            draw.masked = masked;
            ColorEffect(draw, tint, Mathf.Clamp01(opacity));
            return draw;
        }

        static void ApprovedRocketCreation(List<DrawSprite> frames, DrawSprite body)
        {
            float time = body.age * (GoldenHeartRocketCreation.Duration / .60f);
            var shot = GoldenHeartRocketCreation.Evaluate(time);
            float alpha = body.alpha;
            int order = body.order;
            bool vertical = body.atlas == 10;
            var axis = vertical ? Vector2.up : Vector2.right;
            var normal = vertical ? Vector2.left : Vector2.up;
            var center = new Vector2(body.x, body.y);
            float angle = vertical ? 90 : 0;
            body.sx *= vertical ? shot.AcrossScale : shot.AlongScale;
            body.sy *= vertical ? shot.AlongScale : shot.AcrossScale;
            body.angle += shot.Tilt;
            body.alpha *= shot.Opacity;
            float line = 1 - shot.LineCollapse;
            float flare = .72f + .70f * shot.Flash;
            float ring = .38f + 1.33f * shot.Ring;
            PlaybackLight(frames, RefreshBeam, time, center, order - 2, .58f + 3.04f * line, .20f + .12f * shot.Charge,
                PlaybackGold, alpha * .74f * shot.Charge, angle, body.masked);
            PlaybackLight(frames, RefreshLight, time, center, order - 1, flare, flare,
                PlaybackGold, alpha * (.42f * shot.Charge + .92f * shot.Flash), masked: body.masked);
            PlaybackLight(frames, RefreshRing, time, center, order - 1, ring, ring,
                PlaybackGold, alpha * .84f * shot.RingOpacity, masked: body.masked);
            PlaybackLight(frames, RefreshBeam, time, center, order + 1, .82f + 1.16f * shot.Ring, .12f + .09f * shot.Flash,
                PlaybackWhite, alpha * .94f * shot.Flash, angle, body.masked);
            for (int i = 0; i < GoldenHeartRocketCreation.SparkCount; i++)
            {
                if (!GoldenHeartRocketCreation.TrySpark(time, i, out var glint)) continue;
                var point = center + axis * glint.Along + normal * glint.Across;
                PlaybackLight(frames, glint.Shape == RocketSparkShape.Star ? ApprovedPowerStar : RefreshSpark,
                    time, point, order + 3, glint.Size, glint.Size, Color.Lerp(PlaybackGold, PlaybackWhite, glint.Warmth),
                    alpha * glint.Alpha, glint.Angle, body.masked);
            }
        }

        static RocketFlightFrame ApprovedRocketPose(ReviewFx effect, float age, out float time)
        {
            // The gameplay plan owns gate, turtle and per-cell contact timing.
            // Sample the approved visual at the world distance resolved by that plan.
            float speed = Mathf.Abs(effect.vx) + Mathf.Abs(effect.vy);
            time = GoldenHeartRocketFlight.TimeAtDistance(speed * age + GoldenHeartRocketFlight.FirstSeparation);
            float edge = speed * effect.duration + .22f;
            return GoldenHeartRocketFlight.Evaluate(time, edge, effect.vx + effect.vy < 0 ? 1 : 0);
        }

        static void ApprovedRocketTrail(List<DrawSprite> frames, ReviewFx effect, float age, Vector2 center,
            float angle, float opacity, bool masked, bool shader)
        {
            var flight = ApprovedRocketPose(effect, age, out float time);
            var direction = EffectDirection(angle);
            var nozzle = center - direction * (.40f * flight.LengthScale);
            var origin = new Vector2(effect.x, effect.y);
            int head = effect.vx + effect.vy < 0 ? 1 : 0;
            float edge = (Mathf.Abs(effect.vx) + Mathf.Abs(effect.vy)) * effect.duration + .22f;
            if (shader && !masked && flight.Heat * opacity > .002f)
            {
                int noise = (Mathf.Abs(effect.vy) > 0 ? 27 : 0) + head * 11;
                var flare = Draw(frames, ApprovedPowerShaderBank, "rocketFlare", time,
                    nozzle.x + .024f * direction.x, nozzle.y + .024f * direction.y,
                    effect.order + 3, flight.JetLength, noise);
                flare.sy = GoldenHeartRocketFlight.FlareWidth;
                flare.angle = angle + 180f;
                flare.alpha = flight.Heat * opacity;
                if (opacity >= .98f)
                {
                    var wake = Draw(frames, ApprovedPowerShaderBank, "rocketWake", time,
                        origin.x, origin.y, effect.order - 5, edge, noise);
                    wake.sy = GoldenHeartRocketFlight.WakeWidth;
                    wake.angle = angle;
                }
            }
            else
                PlaybackLight(frames, RefreshFlame, age, nozzle - direction * (flight.JetLength * .39f),
                    effect.order, .37f, flight.JetLength, PlaybackGold, opacity * flight.Heat, angle - 90, masked);
            PlaybackLight(frames, RefreshLight, age, nozzle - direction * .08f, effect.order - 1,
                .44f, .37f, PlaybackGold, opacity * .53f * flight.Heat, angle, masked);
            var normal = new Vector2(-direction.y, direction.x);
            for (int i = 0; i < GoldenHeartRocketFlight.SparkCount; i++)
            {
                if (!GoldenHeartRocketFlight.TrySpark(time, edge, head, i, out var spark)) continue;
                var point = origin + direction * (spark.Along - .22f) + normal * spark.Across;
                string key = spark.Shape == RocketSparkShape.Star ? ApprovedPowerStar
                    : spark.Shape == RocketSparkShape.Glint ? RefreshSpark : RefreshLight;
                PlaybackLight(frames, key, age, point, effect.order - 1, spark.Size, spark.Size,
                    Color.Lerp(PlaybackGold, PlaybackWhite, spark.Warmth), opacity * spark.Alpha, spark.Angle, masked);
            }
        }

        static void ApprovedDynamiteFuse(List<DrawSprite> frames, DrawSprite body, float time, float charge, float progress)
        {
            var local = new Vector2(.158f, .397f) +
                2f * progress * (1f - progress) * new Vector2(-.119f, .032f) +
                progress * progress * new Vector2(-.167f, -.093f);
            var axis = EffectDirection(body.angle);
            var tip = new Vector2(body.x, body.y) + axis * (local.x * body.sx) +
                new Vector2(-axis.y, axis.x) * (local.y * body.sy);
            float size = 1 + .95f * charge;
            float flicker = size * (.85f + .15f * Mathf.Sin(time * 34f) + .08f * Mathf.Sin(time * 59f));
            PlaybackLight(frames, RefreshLight, time, tip, body.order + 1, .27f * flicker, .27f * flicker,
                PlaybackAmber, .88f * body.alpha, masked: body.masked);
            PlaybackLight(frames, RefreshFlame, time, tip, body.order + 2, .22f * flicker, .12f * flicker,
                Color.white, body.alpha, 171f + 9f * Mathf.Sin(time * 17f), body.masked);
            PlaybackLight(frames, RefreshSpark, time, tip, body.order + 2, .114f * flicker, .114f * flicker,
                PlaybackGold, body.alpha, time * 58f, body.masked);
            for (int i = 0; i < 4; i++)
            {
                float age = Mathf.Repeat(time * 3.1f + i * .25f, 1);
                var point = tip + new Vector2(Mathf.Sin(i * 2.4f + time * 6f) * age * .105f, .06f + .23f * age);
                float speck = .062f * size * (1 - .55f * age);
                PlaybackLight(frames, RefreshSpark, time, point, body.order + 2, speck, speck,
                    PlaybackAmber, body.alpha * (1 - age), i * 24f, body.masked);
            }
        }

        static void ApprovedDynamiteBurst(List<DrawSprite> frames, ReviewFx effect, float age, Vector2 center,
            float opacity, bool shader)
        {
            float blastAge = .56f * age / effect.duration;
            bool doubled = effect.clip == "BB_RadialBurst";
            float scale = effect.scale * (doubled ? GoldenHeartDynamiteAnimation.DoubleBlastScale : 1f);
            int order = effect.order;
            float flash = 1 - EffectRamp(blastAge, .028f, .20f);
            if (shader && opacity >= .98f)
                Draw(frames, ApprovedPowerShaderBank, "dynamite", blastAge, center.x, center.y, order,
                    GoldenHeartDynamiteAnimation.BlastWidth * scale);
            else
                ApprovedDynamiteFallback(frames, age, blastAge, center, scale, opacity, order);
            if (doubled)
            {
                float secondRing = 2.65f + 5.10f * EffectRamp(blastAge, .114f, .50f);
                PlaybackLight(frames, RefreshRing, age, center, order + 1, secondRing, secondRing, PlaybackGold,
                    .59f * opacity * EffectPulse(blastAge, .125f, .249f, .56f), 11f);
            }
            float sparkSize = (.67f + .67f * flash) * scale;
            PlaybackLight(frames, RefreshSpark, age, center, order + 2, sparkSize, sparkSize,
                PlaybackWhite, .81f * opacity * flash, 13f);
            for (int i = 0; i < GoldenHeartDynamiteAnimation.SparkCount; i++)
            {
                if (!GoldenHeartDynamiteAnimation.TrySpark(blastAge, i, out var spark)) continue;
                var point = center + new Vector2(spark.X, spark.Y) * scale;
                PlaybackLight(frames, spark.IsStar ? ApprovedPowerStar : RefreshSpark, age, point,
                    order + 3, spark.Size * scale, spark.Size * scale, Color.Lerp(PlaybackAmber, PlaybackWhite, spark.Heat),
                    spark.Opacity * opacity, spark.Rotation);
            }
        }

        internal static Vector2 ApprovedDynamiteRecoil(List<DrawSprite> draws)
        {
            var strongest = Vector2.zero;
            foreach (var draw in draws)
            {
                if (draw.bank != ApprovedPowerShaderBank || draw.key != "dynamite") continue;
                GoldenHeartDynamiteAnimation.EvaluateRecoil(draw.age, out float x, out float y);
                var recoil = new Vector2(x, y);
                if (strongest.sqrMagnitude < recoil.sqrMagnitude) strongest = recoil;
            }
            return strongest;
        }

        static void ApprovedDynamiteFallback(List<DrawSprite> frames, float age, float blastAge, Vector2 center,
            float scale, float opacity, int order)
        {
            float spread = 1 - Mathf.Exp(-22.2f * blastAge);
            float ring = (.85f + 4f * spread) * scale;
            float core = (1.05f + 1.17f * spread) * scale;
            PlaybackLight(frames, RefreshLight, age, center, order, core, core, PlaybackGold,
                .87f * opacity * (1 - EffectRamp(blastAge, .12f, .38f)));
            PlaybackLight(frames, RefreshRing, age, center, order, ring, ring, PlaybackGold,
                .90f * opacity * (1 - EffectRamp(blastAge, .15f, .33f)));

            const int streakCount = 7;
            for (int i = 0; i < streakCount; i++)
            {
                float variation = (i * 3 % streakCount) / (float)(streakCount - 1);
                float elapsed = blastAge - Mathf.Lerp(.004f, .036f, variation);
                float light = EffectRamp(elapsed, 0, .05f) * (1 - EffectRamp(elapsed, .313f, .418f + .04f * variation));
                if (light <= .006f) continue;
                float angle = 21f + 360f * i / streakCount + 19f * (variation - .5f);
                var direction = EffectDirection(angle);
                float head = .28f + (1.70f + .57f * variation) * (1 - Mathf.Exp(-(6.3f + 4.1f * variation) * elapsed));
                float length = Mathf.Min(head, Mathf.Lerp(1.84f, 1.06f, EffectRamp(elapsed, .16f, .39f)));
                var middle = center + direction * ((head - .42f * length) * scale);
                PlaybackLight(frames, RefreshBeam, age, middle, order, length * scale, (.34f + .17f * variation) * scale,
                    PlaybackGold, .91f * light * opacity, angle);
                PlaybackLight(frames, RefreshLight, age, center + direction * (head * scale), order + 1,
                    .63f * scale, (.42f + .13f * variation) * scale, PlaybackWhite, .99f * light * opacity, angle);
            }
        }

        static void ApprovedRainbowBeam(List<DrawSprite> frames, ReviewPlan plan, ReviewBeam beam, float time,
            bool shader, float playbackClock)
        {
            float age = time - beam.start;
            if (age <= 0 || time >= beam.end) return;
            var tint = RefreshGemLight(plan.targetColor);
            if (shader && Mathf.Abs(beam.bend) < .001f)
            {
                var origin = ReviewPlan.BeamPoint(beam, 0);
                var offset = ReviewPlan.BeamPoint(beam, 1) - origin;
                if (offset.sqrMagnitude <= .000625f) return;
                var ray = Draw(frames, ApprovedPowerShaderBank, "rainbow", age,
                    origin.x, origin.y, 16, offset.magnitude, plan.kind == 7 ? 0 : 1);
                ray.sy = beam.travel;
                if (plan.kind == 7) ray.shaderPhase = playbackClock;
                ray.angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
                ColorEffect(ray, tint, 1);
                return;
            }

            float elapsed = age - beam.travel;
            float t = Mathf.Clamp01(age / beam.travel);
            float retract = EffectRamp(elapsed, .011f, .145f);
            float leading = t * (1.34f - .34f * t);
            float trailing = Mathf.Lerp(.05f, 1, retract);
            float glow = EffectRamp(age, 0, .026f) * (1 - retract) * (1 - EffectRamp(time, beam.end - .04f, beam.end));
            var tip = ReviewPlan.BeamPoint(beam, leading);
            var tail = ReviewPlan.BeamPoint(beam, trailing);
            float angle = Mathf.Atan2(tip.y - tail.y, tip.x - tail.x) * Mathf.Rad2Deg;
            if (leading > trailing)
            {
                var center = (tip + tail) * .5f;
                float length = Vector2.Distance(tip, tail);
                float width = plan.kind == 7 ? 1 : .68f;
                PlaybackLight(frames, RefreshBeam, age, center, 16, length, .408f * width,
                    Color.Lerp(PlaybackGold, tint, .70f), glow * .94f, angle);
                PlaybackLight(frames, RefreshBeam, age, center, 17, length, .166f * width, PlaybackWhite, glow, angle);
            }
            PlaybackLight(frames, RefreshLight, age, tip, 18, .48f, .38f, PlaybackWhite, .94f * glow, angle);
        }
    }
}
