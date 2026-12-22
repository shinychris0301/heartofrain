using System;
using System.Collections.Generic;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        static readonly Color SuperOrbGold = new Color(1f, .78f, .32f);

        static bool TryApprovedOrbEffect(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, Vector3 pose, float opacity, bool shaders)
        {
            float phase = age / effect.duration;
            var center = new Vector2(pose.x, pose.y);
            switch (effect.clip)
            {
                case "OR_Charge" when plan.kind == 7:
                case "OR_Channel" when plan.kind == 7:
                case "OR_Release" when plan.kind == 7:
                    DrawStandaloneSwirl(frames, plan, effect, age, center, opacity);
                    return true;
                case "OR_Target" when plan.kind == 7:
                    float arrival = EffectPulse(age, 0, .018f, effect.duration);
                    Color targetTint = RefreshGemLight(plan.targetColor);
                    OrbLight(frames, RefreshRing, age, center, effect.order, .56f + .20f * phase,
                        targetTint, .78f * arrival * opacity);
                    OrbLight(frames, RefreshLight, age, center, effect.order + 1, .40f + .14f * arrival,
                        targetTint, .48f * arrival * opacity);
                    return true;
                case "OR_Hit" when plan.kind == 7:
                    float impact = EffectPulse(age, 0, .017f, .103f);
                    Color hitTint = RefreshGemLight(plan.targetColor);
                    OrbLight(frames, RefreshLight, age, center, effect.order, .59f + .37f * impact,
                        hitTint, .92f * impact * opacity);
                    OrbLight(frames, RefreshRing, age, center, effect.order + 1, .57f + .31f * phase,
                        hitTint, .63f * impact * opacity);
                    OrbLight(frames, RefreshSpark, age, center, effect.order + 2, .23f + .34f * impact,
                        PlaybackWhite, impact * opacity, effect.angle);
                    return true;
                case "OR_Stars" when plan.kind == 7:
                    var direction = EffectDirection(effect.angle);
                    var across = new Vector2(-direction.y, direction.x);
                    float travel = Ease(phase);
                    var glint = center + direction * (.39f * travel) + across * (.19f * travel);
                    OrbLight(frames, ApprovedPowerStar, age, glint, effect.order, .27f - .11f * travel,
                        PlaybackWhite, EffectPulse(phase, 0, .21f, 1) * opacity, effect.angle - 54f * travel);
                    return true;

                case "DO_Merge_Right": case "DO_Merge_Left":
                    DrawDoubleOrbMerge(frames, plan, effect, age, phase, center, opacity);
                    return true;
                case "DO_Charge":
                    DrawSuperOrb(frames, age, center, effect.order, phase * .29f, 0,
                        1 - EffectRamp(phase, 0, .35f), EffectPulse(phase, .16f, .65f, 1), 0, opacity);
                    return true;
                case "DO_Channel":
                    DrawSuperOrb(frames, age, center, effect.order, .29f + .38f * phase, 0, 0,
                        EffectPulse(phase, 0, .52f, 1), .4f * EffectPulse(phase, .68f, .94f, 1.10f), opacity);
                    return true;
                case "DO_Wave":
                    DrawDoubleOrbRelease(frames, plan, effect, age, center, opacity, shaders);
                    return true;
                case "DO_Gather": case "DO_Pulse": case "DO_SpinLight": case "DO_SpinStars":
                case "DO_Flash": case "DO_Release":
                    return true; // The merged body and beams own these poses.

                case "ORC_Merge_Left": case "ORC_Merge_Right": case "OB_Merge_Left": case "OB_Merge_Right":
                    DrawOrbPowerMerge(frames, plan, effect, age, phase, center, opacity);
                    return true;
                case "ORC_Charge": case "OB_Charge":
                    DrawOrbChannelBody(frames, age, center, effect.order, phase, 0, 0, -48f * (1 - Ease(phase)), opacity);
                    return true;
                case "ORC_Gather": case "OB_Gather": case "ORC_Convert": case "OB_Convert":
                case "ORC_Launch": case "OB_Shock":
                    return true; // The converted bodies and their live launch use the supplied effects.
                case "OS_Convert":
                    float conversion = EffectPulse(age, 0, .027f, .144f) * opacity;
                    Color light = plan.kind == 20 ? SuperOrbGold : new Color(.55f, .89f, 1f);
                    OrbLight(frames, RefreshLight, age, center, effect.order, .77f + .29f * phase,
                        light, .74f * conversion);
                    OrbLight(frames, RefreshRing, age, center, effect.order + 1, .47f + .48f * phase,
                        PlaybackWhite, .53f * conversion, 14f);
                    return true;
                case "ORC_ArmPulse": case "OB_ArmPulse":
                    float arming = EffectPulse(phase, .38f, .86f, 1.08f) * opacity;
                    PlaybackLight(frames, RefreshLight, age, center, effect.order, .56f, .56f,
                        PlaybackGold, .56f * arming);
                    return true;

                case "OR_Idle":
                    if (plan.kind != 15 && plan.kind != 20) return false;
                    float absorption = Mathf.Clamp01((effect.start + age - .45f) / .40f);
                    DrawOrbAbsorber(frames, age, center, effect.order, absorption, opacity);
                    return true;
                case "OR_Charge":
                    DrawOrbChannelBody(frames, age, center, effect.order, phase, 0, 0,
                        (plan.kind == 15 || plan.kind == 20) ? Mathf.Lerp(-48f, 0, Ease(phase)) : 0f, opacity);
                    return true;
                case "OR_Channel":
                    float launch = EffectPulse(phase, 0, .19f, .60f);
                    DrawOrbChannelBody(frames, age, center, effect.order, 1, launch, 0,
                        -207f * Ease(phase), opacity);
                    return true;
                case "OR_Release":
                    DrawOrbChannelBody(frames, age, center, effect.order, 1,
                        EffectPulse(phase, 0, .18f, .81f), Ease(phase), -207f - 19f * phase, opacity);
                    return true;
                case "OR_Pulse": case "OR_Orbit": case "OR_Flash": case "OS_Gather":
                    return true; // Supplied core glows are drawn with the body.
                default:
                    return false;
            }
        }

        static void DrawStandaloneSwirl(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, Vector2 center, float opacity)
        {
            float clock = effect.start + age;
            float charge = Mathf.Clamp01(1 + (clock - plan.activation) / ReviewPlan.RainbowSwirlChargeSeconds);
            float sweep = Mathf.Max(0, clock - plan.activation) * ReviewPlan.RainbowSwirlPlaybackScale;
            float release = Mathf.Max(0, clock - plan.primary) * ReviewPlan.RainbowSwirlPlaybackScale;
            float buildup = Ease(charge);
            float rebound = EffectPulse(charge, 0, .18f, .47f);
            float collapse = Ease(release / .155f);
            float pulse = 0;
            for (int i = plan.beams.Length - 1; i >= 0; i--)
            {
                float sinceLaunch = clock - plan.beams[i].start;
                if (sinceLaunch > .086f) break;
                pulse = Mathf.Max(pulse, EffectPulse(sinceLaunch, -.008f, .014f, .086f));
            }

            var pivot = center + Vector2.up * ((.036f * buildup - .014f * pulse) * (1 - collapse));
            float angle = -48f * charge * charge - 320f * sweep - 34f * collapse;
            float size = Mathf.Lerp(1 + .072f * buildup + .079f * pulse, .30f, collapse);
            var body = Draw(frames, "body", "powerIdle7", age, pivot.x, pivot.y, effect.order, size);
            body.sx *= 1 + .084f * rebound + .025f * pulse;
            body.sy *= 1 - .092f * rebound - .028f * pulse;
            body.angle = angle;
            body.alpha = opacity * (1 - EffectRamp(release, .068f, .170f));

            float corona = buildup * Mathf.Lerp(.25f, .54f, Mathf.Clamp01(sweep / .92f)) + .44f * pulse;
            float light = opacity * (1 - EffectRamp(release, .07f, .188f));
            OrbLight(frames, RefreshLight, age, pivot, effect.order - 1, (1.16f + .44f * corona) * (1 - .46f * collapse),
                PlaybackGold, .64f * corona * light);
            OrbLight(frames, RefreshRing, age, pivot, effect.order + 1, (1.12f + .26f * corona) * (1 - .43f * collapse),
                PlaybackGold, .86f * corona * light, angle * .55f);
            OrbLight(frames, RefreshLight, age, pivot, effect.order + 2, .38f + .29f * pulse,
                PlaybackWhite, (.11f * buildup + .51f * pulse) * light);
            float finish = EffectPulse(release, 0, .052f, .194f);
            OrbLight(frames, RefreshLight, age, pivot, effect.order + 4, .45f + .44f * finish,
                PlaybackWhite, .91f * finish * opacity);
            OrbLight(frames, RefreshSpark, age, pivot, effect.order + 5, .28f + .35f * finish,
                PlaybackWhite, .98f * finish * opacity, angle);
        }

        static void DrawOrbPowerMerge(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, float phase, Vector2 center, float opacity)
        {
            ReviewPower payload = null;
            foreach (var power in plan.powers)
                if (power.begin == 0 && (power.x != plan.originX || power.y != plan.originY))
                {
                    payload = power;
                    break;
                }

            DrawOrbAbsorber(frames, age, center, effect.order, phase, opacity);
            if (payload == null) return;
            Vector2 start = new Vector2(payload.x, payload.y);
            float approach = Ease(phase);
            Vector2 position = Vector2.Lerp(start, center, approach) + Vector2.up * (.19f * Mathf.Sin(Mathf.PI * phase));
            float size = Mathf.Lerp(1, .14f, approach);
            float fade = 1 - EffectRamp(phase, .88f, 1f);
            var incoming = Draw(frames, "body", GameplayRefreshArt.IdleBody(payload.atlas), age,
                position.x, position.y, effect.order + 1, size);
            incoming.alpha = opacity * fade;
        }

        static void DrawOrbAbsorber(List<DrawSprite> frames, float age, Vector2 center, int order,
            float phase, float opacity)
        {
            float pull = EffectRamp(phase, .12f, .82f);
            float flash = EffectPulse(phase, .44f, .88f, 1.16f);
            var pivot = center + Vector2.up * (.065f * pull);
            float size = 1 + .14f * flash;
            var orb = Draw(frames, "body", "powerIdle7", age, pivot.x, pivot.y, order, size);
            orb.angle = -48f * pull;
            orb.alpha = opacity;
            OrbLight(frames, RefreshLight, age, pivot, order + 2, .96f + .57f * pull, PlaybackGold, .79f * flash * opacity);
            OrbLight(frames, RefreshRing, age, pivot, order + 3, .61f + .66f * pull, PlaybackWhite,
                .92f * flash * opacity, -22f * pull);
            OrbLight(frames, ApprovedPowerStar, age, pivot + Vector2.up * .16f, order + 4, .24f + .35f * flash,
                PlaybackWhite, .91f * flash * opacity, 21f - 63f * pull);
        }

        static void DrawOrbChannelBody(List<DrawSprite> frames, float age, Vector2 center, int order,
            float phase, float launch, float fade, float angle, float opacity)
        {
            float gather = EffectPulse(phase, .02f, .58f, 1);
            float flash = Mathf.Max(.64f * launch, EffectPulse(phase, .42f, .74f, 1.24f));
            var orb = Draw(frames, "body", "powerIdle7", age, center.x, center.y, order,
                1f - .047f * gather + .109f * flash - .23f * fade);
            orb.angle = angle;
            orb.alpha = opacity * (1 - fade);
            OrbLight(frames, RefreshLight, age, center, order - 1, 1.09f + .61f * flash, PlaybackGold,
                (.31f * gather + .72f * flash) * orb.alpha);
            OrbLight(frames, RefreshRing, age, center, order + 1, 1.04f + .42f * flash, PlaybackGold,
                .82f * flash * orb.alpha, angle);
            OrbLight(frames, RefreshSpark, age, center, order + 2, .19f + .31f * flash, PlaybackWhite,
                .91f * flash * orb.alpha, angle * .71f);
        }

        static void DrawDoubleOrbMerge(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, float phase, Vector2 center, float opacity)
        {
            var origin = new Vector2(plan.originX, plan.originY);
            var partner = center * 2 - origin;
            foreach (var clip in plan.effects)
                if (clip.atlas == 19 && clip.clip == "OR_Idle" && (clip.x != origin.x || clip.y != origin.y))
                {
                    partner = new Vector2(clip.x, clip.y);
                    break;
                }
            var midpoint = (origin + partner) * .5f;
            float pull = Ease(phase * phase);
            var pivot = Vector2.Lerp(midpoint, center, pull);
            float angle = -172f * phase * (.60f + .40f * phase);
            float radians = angle * Mathf.Deg2Rad;
            var radial = origin - midpoint;
            var offset = new Vector2(radial.x * Mathf.Cos(radians) - radial.y * Mathf.Sin(radians),
                radial.x * Mathf.Sin(radians) + radial.y * Mathf.Cos(radians)) * (1 - pull);
            float tightening = EffectRamp(phase, .30f, 1f);
            float form = EffectRamp(phase, .82f, 1f);
            for (int i = 0; i < 2; i++)
            {
                var point = i == 0 ? pivot + offset : pivot - offset;
                var orb = Draw(frames, "body", "powerIdle7", age, point.x, point.y, effect.order, 1 - .23f * tightening);
                orb.angle = angle * .60f;
                orb.alpha = opacity * (1 - form);
                OrbLight(frames, RefreshLight, age, point, effect.order - 1, .77f + .48f * tightening,
                    SuperOrbGold, .62f * tightening * orb.alpha);
            }
            if (form > 0) DrawSuperOrb(frames, age, pivot, effect.order, 0, 0, 1, 0, 0, opacity * form);
        }

        static void DrawSuperOrb(List<DrawSprite> frames, float age, Vector2 center, int order,
            float rotation, float fade, float formation, float charge, float flash, float opacity)
        {
            float angle = -307f * Ease(rotation);
            float size = 1.58f + .16f * formation + .14f * charge + .071f * flash - .38f * fade;
            var orb = Draw(frames, "body", ApprovedSuperOrb, age, center.x, center.y, order, size);
            orb.angle = angle;
            orb.alpha = opacity * (1 - fade);
            float light = Mathf.Max(.71f * formation, Mathf.Max(.53f * charge, flash));
            OrbLight(frames, RefreshLight, age, center, order - 1, 1.88f + .63f * light, SuperOrbGold,
                .81f * light * orb.alpha);
            OrbLight(frames, RefreshRing, age, center, order + 1, 1.38f + .47f * light, PlaybackGold,
                .64f * light * orb.alpha);
            OrbLight(frames, RefreshSpark, age, center, order + 2, .27f + .38f * light, PlaybackWhite,
                .90f * light * orb.alpha, angle * .48f);
        }

        static void DrawDoubleOrbRelease(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, Vector2 origin, float opacity, bool shaders)
        {
            float clock = effect.start + age;
            float finalContact = 0;
            float release = 0;
            foreach (var target in plan.tiles)
            {
                if (target.reserved || target.hit < effect.start) continue;
                var point = new Vector2(target.x, target.y);
                float elapsed = clock - target.hit;
                float travel = Mathf.Clamp(.042f + .009f * Vector2.Distance(origin, point), .042f, .112f);
                finalContact = Mathf.Max(finalContact, target.hit - effect.start);
                if (elapsed <= -travel || elapsed >= .12f) continue;
                release = Mathf.Max(release, EffectPulse(elapsed, -travel, 0, .075f));
                DrawSuperOrbRay(frames, origin, point, elapsed + travel, travel,
                    target.wood ? PlaybackGold : RefreshGemLight(target.tile), shaders);
            }

            float fadeStart = Mathf.Min(finalContact, effect.duration - .015f);
            float fade = EffectRamp(age, fadeStart, Mathf.Min(effect.duration, fadeStart + .091f));
            DrawSuperOrb(frames, age, origin - Vector2.up * .24f, effect.order - 6, .67f + .33f * age / effect.duration,
                fade, 0, 0, Mathf.Max(.68f * release, EffectPulse(age, 0, .021f, .105f)), opacity);
        }

        static void DrawSuperOrbRay(List<DrawSprite> frames, Vector2 origin, Vector2 target,
            float age, float travel, Color tint, bool shaders)
        {
            Vector2 direction = target - origin;
            float distance = direction.magnitude;
            if (distance <= .025f) return;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            if (shaders)
            {
                var ray = Draw(frames, ApprovedPowerShaderBank, "rainbow", age,
                    origin.x, origin.y, 16, distance, 1);
                ray.sy = travel;
                ray.angle = angle;
                ColorEffect(ray, tint, 1);
                return;
            }

            float progress = Mathf.Clamp01(age / travel);
            float tip = progress * (1.34f - .34f * progress);
            float fade = EffectRamp(age - travel, .011f, .12f);
            float tail = Mathf.Lerp(.05f, 1, fade);
            if (tip <= tail) return;
            Vector2 center = origin + direction * ((tip + tail) * .5f);
            float glow = (1 - fade) * EffectRamp(age, 0, .026f);
            float length = distance * (tip - tail);
            PlaybackLight(frames, RefreshBeam, age, center, 16, length, .241f,
                Color.Lerp(PlaybackGold, tint, .70f), glow * .94f, angle);
            PlaybackLight(frames, RefreshBeam, age, center, 17, length, .098f, PlaybackWhite, glow, angle);
        }

        static bool TryApprovedConvertedPower(List<DrawSprite> frames, ReviewPlan plan, ReviewPower power, float time)
        {
            if ((plan.kind != 8 && plan.kind != 9) || power.begin <= 0) return false;
            bool bomb = power.atlas == 6;
            float duration = bomb ? .245f : .235f;
            float age = (time - power.begin) * duration / Mathf.Min(duration, power.end - power.begin);
            float reveal = EffectRamp(age, .006f, .139f);
            float flash = EffectPulse(age, -.022f, .023f, .143f);
            float pop = EffectPulse(age, .022f, .111f, duration);
            var center = new Vector2(power.x, power.y + .048f * pop);
            var body = Draw(frames, "body", GameplayRefreshArt.IdleBody(power.atlas), age, center.x, center.y, 20,
                .65f + .35f * reveal + .13f * pop);
            body.alpha = reveal;
            body.masked = true;
            OrbLight(frames, RefreshLight, age, center, 22, .87f + .54f * pop, PlaybackGold, .94f * flash);
            OrbLight(frames, RefreshRing, age, center, 23, .57f + .85f * reveal, PlaybackGold,
                .76f * EffectPulse(age, 0, .058f, .194f), 14f);
            OrbLight(frames, ApprovedPowerStar, age, center, 24, .31f + .38f * flash, PlaybackWhite,
                .91f * flash, 19f + 32f * reveal);
            if (bomb) ApprovedDynamiteFuse(frames, body, age, .43f * pop, 0);
            return true;
        }

        static void OrbLight(List<DrawSprite> frames, string key, float age, Vector2 center,
            int order, float size, Color tint, float opacity, float angle = 0)
        {
            PlaybackLight(frames, key, age, center, order, size, size, tint, opacity, angle);
        }
    }
}
