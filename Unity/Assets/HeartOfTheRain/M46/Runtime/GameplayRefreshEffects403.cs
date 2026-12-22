using System.Collections.Generic;
using GoldenHeart.Match3;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        const string RefreshBeam = "refreshLightBeam";
        const string RefreshRing = "refreshLightRing";
        const string RefreshFlame = "refreshRocketFlame";
        const string RefreshLight = "refreshSoftLight";
        const string RefreshSpark = "refreshSpark";
        static readonly Color ember = new Color(1f, .52f, .18f);
        static readonly Color warmWhite = new Color(1f, .88f, .49f);
        static readonly Color[] gemLight = {
            Color.white, new Color(.62f, 1f, .39f), new Color(1f, .43f, .36f),
            Color.white, new Color(1f, .82f, .41f), new Color(.39f, .85f, 1f)
        };
        static readonly string[][] gemChips = {
            null, new[] { "refreshShardLeaf1", "refreshShardLeaf2", "refreshShardLeaf3" },
            new[] { "refreshShardHeart1", "refreshShardHeart2", "refreshShardHeart3" }, null,
            new[] { "refreshShardSun1", "refreshShardSun2", "refreshShardSun3" },
            new[] { "refreshShardDrop1", "refreshShardDrop2", "refreshShardDrop3" }
        };

        internal static IEnumerable<string> RefreshShardKeys()
        {
            foreach (var color in gemChips)
                if (color != null)
                    foreach (string key in color) yield return key;
        }

        static void SetRefreshSprite(DrawSprite sprite, string key)
        {
            sprite.bank = "body";
            sprite.key = key;
        }

        static void RefreshedPowerBody(List<DrawSprite> frames, DrawSprite body, float time, bool idle)
        {
            if (TryRefreshedSeekerBody(frames, body, time, idle)) return;
            int atlas = body.atlas;
            string key = GameplayRefreshArt.IdleBody(atlas);
            if (key == null) return;
            string clip = body.key;
            SetRefreshSprite(body, key);
            float wave = Mathf.Sin(time * 2.62f + body.x * .56f + body.y * .37f);
            if (clip == "Create" && (atlas == 9 || atlas == 10))
            {
                ApprovedRocketCreation(frames, body);
                return;
            }
            if (clip == "Create" || clip == "OR_Create" || clip == "RS_Create" || clip == "GS_Create")
            {
                float duration = atlas == 29 || atlas == 40 ? .30f : .21f;
                float grow = .51f + .49f * Ease(body.age / duration);
                body.sx *= grow;
                body.sy *= grow;
            }
            if (idle && atlas == 19)
            {
                body.y += .041f * wave;
                body.angle += 3f * wave;
            }
            else if (idle && (atlas == 9 || atlas == 10))
            {
                float stretch = 1 + .038f * wave;
                float squash = 1 - .65f * .038f * wave;
                body.sx *= atlas == 9 ? stretch : squash;
                body.sy *= atlas == 10 ? stretch : squash;
            }
            else if (clip == "Charge" && (atlas == 9 || atlas == 10))
            {
                float chargeTime = body.age * (GoldenHeartRocketFlight.LaunchTime / .40f);
                float ignition = GoldenHeartRocketFlight.Ignition(chargeTime);
                var center = new Vector2(body.x, body.y);
                float glow = .48f + .46f * ignition;
                float spark = .23f + .28f * ignition;
                PlaybackLight(frames, RefreshLight, body.age, center, body.order + 1,
                    glow, glow, PlaybackGold, .88f * ignition * body.alpha, masked: body.masked);
                PlaybackLight(frames, RefreshSpark, body.age, center, body.order + 2,
                    spark, spark, PlaybackWhite, .85f * ignition * body.alpha, 17f, body.masked);
            }
            if (atlas != 6) return;
            float charge = clip == "Charge" ? Mathf.Clamp01(body.age / .40f) : 0;
            var fuse = GoldenHeartDynamiteAnimation.Evaluate(charge * GoldenHeartDynamiteAnimation.ImpactPhase);
            body.sx *= fuse.Width * (1 + .014f * wave);
            body.sy *= fuse.Height * (1 + .014f * wave);
            body.angle += fuse.Tilt;
            ApprovedDynamiteFuse(frames, body, time, fuse.Charge, fuse.Fuse);
        }

        bool RefreshedPowerEffect(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, Vector3 pose, float angle, float opacity, bool masked)
        {
            bool rainbowShader = (ActivePowerShaders & ApprovedPowerShader.Rainbow) != 0;
            if (TryApprovedOrbEffect(frames, plan, effect, age, pose, opacity, rainbowShader)) return true;
            if (TryApprovedRocketBombMerge(frames, plan, effect, age, pose, opacity, masked)) return true;

            pose = ApprovedRocketComboLaunchPose(plan, effect, age, pose);
            float phase = Mathf.Clamp01(age / effect.duration);
            string key = GameplayRefreshArt.IdleBody(effect.atlas);
            if (key != null)
            {
                var art = Draw(frames, "body", key, age, pose.x, pose.y, effect.order, pose.z);
                art.angle = angle;
                art.alpha = opacity;
                art.masked = masked;
                if (effect.clip == "Flight" && (effect.atlas == 9 || effect.atlas == 10))
                {
                    var flight = ApprovedRocketPose(effect, age, out _);
                    bool vertical = effect.atlas == 10;
                    art.sx *= vertical ? flight.WidthScale : flight.LengthScale;
                    art.sy *= vertical ? flight.LengthScale : flight.WidthScale;
                    art.alpha *= Mathf.Max(flight.BodyAlpha, .75f * (1 - Ease(age / .016f)));
                }
                return true;
            }

            if (effect.atlas == 1 && effect.clip == "Jet")
            {
                ApprovedRocketTrail(frames, effect, age, new Vector2(pose.x, pose.y), angle, opacity, masked, (ActivePowerShaders & ApprovedPowerShader.Rocket) != 0);
                return true;
            }

            var center = new Vector2(pose.x, pose.y);
            if (effect.clip == "Rays" || effect.clip == "BB_RadialBurst")
            {
                ApprovedDynamiteBurst(frames, effect, age, center, opacity,
                    (ActivePowerShaders & ApprovedPowerShader.Dynamite) != 0);
                return true;
            }
            if (effect.clip == "OR_SpinStars")
            {
                for (int i = 0; i < 5; i++)
                {
                    float progress = Mathf.Clamp01((phase - .054f * i) / (.66f + .05f * (i % 3)));
                    float bearing = i * 137.508f - 101f * progress;
                    Vector2 point = center + EffectDirection(bearing) * Mathf.Lerp(.82f + .091f * (i % 3), .23f, Ease(progress));
                    float starSize = (.13f + .028f * (i % 3)) * (1 - .31f * progress);
                    PlaybackLight(frames, i % 3 == 0 ? ApprovedPowerStar : RefreshSpark, age, point,
                        effect.order, starSize, starSize, PlaybackWhite, opacity * .92f * EffectPulse(progress, 0, .52f, 1), bearing);
                }
                return true;
            }

            if (effect.clip == "OR_Hit")
            {
                float impact = EffectPulse(age, 0, .021f, .107f);
                float impactSize = .76f + .39f * impact;
                Color color = Color.Lerp(RefreshGemLight(plan.targetColor), PlaybackWhite, .28f);
                PlaybackLight(frames, RefreshLight, age, center, effect.order, impactSize, impactSize, color, impact * opacity);
                PlaybackLight(frames, RefreshSpark, age, center, effect.order + 1, .31f + .34f * impact,
                    .31f + .34f * impact, PlaybackWhite, impact * opacity, angle + 26f);
                return true;
            }

            string refreshing = null;
            Color tint = warmWhite;
            float size = pose.z, fade = 1 - Ease(phase);
            switch (effect.clip)
            {
                case "Ignition": case "Flash": case "BB_Flash": case "RB_Flash": case "RR_Flash":
                case "RS_Takeoff":
                    refreshing = RefreshLight;
                    size *= 1.03f + .58f * Ease(phase);
                    fade *= .90f;
                    break;
                case "RB_CrossBurst":
                    refreshing = RefreshRing;
                    size *= .75f + 2.6f * Ease(phase);
                    tint = ember;
                    break;
                case "Wake0": case "Wake1": case "RS_Trail":
                    refreshing = RefreshLight;
                    tint = Color.Lerp(PlaybackWhite, new Color(1f, .67f, .29f), phase);
                    size *= .76f + .27f * phase;
                    fade = .87f * EffectPulse(age, 0, .034f, effect.duration);
                    break;
                case "RS_Impact":
                    refreshing = RefreshRing;
                    size *= .52f + 1.20f * Ease(phase);
                    var flare = Draw(frames, "body", RefreshSpark, age, pose.x, pose.y, effect.order + 1,
                        .65f + .35f * Ease(phase));
                    ColorEffect(flare, warmWhite, opacity * fade);
                    break;
                case "OR_Gather":
                    refreshing = RefreshRing;
                    size *= 1.1f + .52f * Mathf.Sin(phase * Mathf.PI);
                    fade = .74f * EffectPulse(phase, 0, .30f, 1);
                    angle -= 90f * phase;
                    break;
                case "Contact": case "StarTrail": case "StarBurst": case "StarCreate": case "OR_Stars":
                    refreshing = (effect.clip == "StarTrail" || effect.clip == "StarBurst" || effect.clip == "StarCreate" || effect.clip == "OR_Stars") ? ApprovedPowerStar : RefreshSpark;
                    size *= .32f + .30f * Ease(phase);
                    angle += 42f * phase;
                    break;
                case "OR_Target":
                    refreshing = RefreshRing;
                    size *= .68f;
                    tint = RefreshGemLight(plan.targetColor);
                    fade = .72f;
                    break;
            }
            if (refreshing == null) return false;
            var draw = Draw(frames, "body", refreshing, age, pose.x, pose.y, effect.order, size);
            if (effect.clip == "Wake0" || effect.clip == "Wake1") draw.sy *= .49f;
            draw.angle = angle;
            draw.masked = masked;
            ColorEffect(draw, tint, fade * opacity);
            return true;
        }

        static Color RefreshGemLight(int color) => color >= 0 && color < gemLight.Length ? gemLight[color] : warmWhite;

        static void RefreshedTileBreak(List<DrawSprite> frames, Piece piece, float age, bool dense)
        {
            var shards = gemChips[piece.color];
            if (shards == null)
            {
                var clip = Draw(frames, "animation", TileBreakR1[piece.color], age, piece.x, piece.y - TileDebrisDrop(age), 40);
                clip.visualDuration = TileDebrisDuration;
                clip.alpha = 1 - Ease((age - TileDebrisDuration + .22f) / .22f);
                clip.masked = true;
                return;
            }

            int seed = piece.id % 37;
            int count = dense ? 5 : 10;
            for (int i = 0; i < count; i++)
            {
                float elapsed = age - .008f * (i % 3);
                float life = .66f + .038f * ((i + seed) % 5);
                float lifeFraction = elapsed / life;
                if (lifeFraction < 0 || lifeFraction >= 1) continue;

                float direction = i * 2.399963f + seed * .37f;
                float burst = .09f + (1f - Mathf.Exp(-8f * elapsed)) *
                    (.66f + .10f * ((i * 3 + seed) % 6));
                float lift = (.98f + .21f * ((i + seed) % 4)) * elapsed;
                float fall = 4.65f * elapsed * elapsed;
                float x = piece.x + Mathf.Cos(direction) * burst;
                float y = piece.y + Mathf.Sin(direction) * burst * .48f + lift - fall;

                // Keep a few larger pieces readable during the fall, even in busy clears.
                float size = .19f + .022f * ((i + seed) % 5);
                if (i < (dense ? 2 : 3)) size += .075f;
                var shard = Draw(frames, "body", shards[(i + seed) % shards.Length], age, x, y, 40,
                    size * (1 - .16f * lifeFraction));
                shard.angle = direction * Mathf.Rad2Deg + (i % 2 == 0 ? 1 : -1) * (120 + 29 * i) * lifeFraction;
                float face = Mathf.Abs(Mathf.Cos(lifeFraction * 9 + i));
                shard.sx *= .63f + .37f * face;
                shard.red = shard.green = shard.blue = .88f + .12f * face;
                shard.alpha = 1 - Ease((lifeFraction - .66f) / .34f);
            }
        }
    }
}
