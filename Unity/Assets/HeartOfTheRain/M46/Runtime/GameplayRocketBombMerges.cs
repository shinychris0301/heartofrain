using System.Collections.Generic;
using GoldenHeart.Match3;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        const string MergeHorizontalRocket = "powerIdle4";
        const string MergeVerticalRocket = "powerIdle5";
        const string MergeDynamite = "powerIdle21";
        internal const string RocketMergeCrest = "tile4";
        const float DoubleRocketLaneDelay = .035f;
        const float RocketDynamiteLaneDelay = .08f;
        const float RocketDynamiteSpread = .73f; // .30 base + .37 swell + .06 release

        static bool TryApprovedRocketBombMerge(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, Vector3 pose, float opacity, bool masked)
        {
            int bodyAtlas;
            switch (plan.kind)
            {
                case 2: bodyAtlas = 13; break;
                case 3: bodyAtlas = 15; break;
                case 6: bodyAtlas = 17; break;
                default: return false;
            }

            // The approved poses include their own charge light and sparks.
            // Keep the plan's impact flash, blast, and flights on their original clocks.
            switch (effect.clip)
            {
                case "RB_Gather":
                case "RB_Pulse":
                case "BB_Gather":
                case "BB_Pulse":
                case "RR_Gather":
                case "RR_Pulse":
                case "RR_Launch":
                case "StarCreate":
                    return true;
            }
            if (effect.atlas != bodyAtlas || !TryRocketBombSources(plan, out var receiver, out var incoming))
                return false;

            var center = new Vector2(pose.x, pose.y);
            var from = new Vector2(incoming.x, incoming.y);
            float phase = Mathf.InverseLerp(receiver.end, plan.primary, effect.start + age);
            bool releasing = effect.start >= plan.primary;
            float bodyFade = releasing ? 1f - EffectRamp(age, 0f, effect.duration) : 1f;
            int order = effect.order;

            if (plan.kind == 6)
            {
                DrawRocketMerge(frames, age, phase, center, from, receiver.atlas, incoming.atlas,
                    order, opacity, bodyFade, releasing, masked);
                return true;
            }

            float take = EffectRamp(phase, 0f, .47f);
            var partnerPoint = Vector2.Lerp(from, center, take) + Vector2.up * (.16f * Mathf.Sin(Mathf.PI * take));
            float partnerSize = 1f - take;
            string partnerSprite = GameplayRefreshArt.IdleBody(incoming.atlas);
            if (partnerSprite != null && partnerSize > .006f)
                PlaybackLight(frames, partnerSprite, age, partnerPoint, order + 2, partnerSize, partnerSize,
                    Color.white, opacity, masked: masked);

            if (plan.kind == 2)
                DrawRocketDynamiteMerge(frames, age, phase, center, take, order, opacity,
                    bodyFade, releasing, masked);
            else
                DrawDoubleDynamiteMerge(frames, age, phase, center, order, opacity * bodyFade, masked);
            return true;
        }

        static bool TryRocketBombSources(ReviewPlan plan, out ReviewPower receiver, out ReviewPower incoming)
        {
            receiver = incoming = null;
            if (plan.powers == null) return false;
            foreach (var power in plan.powers)
            {
                if (power.begin != 0 || power.end > .8f) continue;
                if (power.x == plan.originX && power.y == plan.originY) receiver = power;
                else incoming = power;
            }
            return receiver != null && incoming != null;
        }

        static void DrawRocketMerge(List<DrawSprite> frames, float age, float phase, Vector2 center, Vector2 from,
            int receiverAtlas, int incomingAtlas, int order, float opacity, float bodyFade, bool releasing, bool masked)
        {
            float approach = EffectRamp(phase, 0f, .53f);
            float fold = EffectRamp(phase, .32f, .55f);
            var delta = center - from;
            var arc = new Vector2(-delta.y, delta.x);
            var moving = Vector2.Lerp(from, center, approach) + arc * (.145f * Mathf.Sin(Mathf.PI * approach));
            float movingSize = 1f - fold;
            float turn = incomingAtlas == receiverAtlas ? (incomingAtlas == 9 ? 90f : -90f) * approach : 0f;
            if (movingSize > .006f)
                PlaybackLight(frames, GameplayRefreshArt.IdleBody(incomingAtlas), age, moving, order + 1,
                    movingSize, movingSize, Color.white, opacity, turn, masked);

            float joined = EffectRamp(phase, .35f, .56f);
            float flash = EffectPulse(phase, .38f, .52f, .72f);
            float charge = EffectRamp(phase, .54f, .98f);
            float ignition = EffectRamp(phase, .84f, 1f);
            float length = 1f - .09f * joined;
            float width = 1f + .0585f * joined;
            bool vertical = receiverAtlas == 10;
            PlaybackLight(frames, GameplayRefreshArt.IdleBody(receiverAtlas), age, center, order + 1,
                vertical ? width : length, vertical ? length : width, Color.white, opacity * (1f - joined), masked: masked);

            var split = GoldenHeartRocketFlight.Evaluate(GoldenHeartRocketFlight.LaunchTime, 1f, 0);
            float spread = Mathf.Lerp(.12f, split.Travel, charge) + .022f * flash;
            float crossScale = .91f + .09f * charge;
            float headAlpha = opacity * joined * (releasing ? RocketMergeHeadHandoff(age, DoubleRocketLaneDelay) : 1f);
            float fade = opacity * bodyFade;
            DrawRocketMergeLight(frames, RefreshLight, age, center, order - 3, 1.11f + .55f * charge,
                PlaybackGold, fade * (.49f * joined + .36f * ignition), masked);
            DrawRocketMergeLight(frames, RefreshRing, age, center, order - 2, .62f + .63f * joined,
                PlaybackGold, fade * .69f * flash, masked, 10f);
            DrawRocketMergeCross(frames, age, center, order, spread, split.LengthScale * crossScale,
                split.WidthScale * crossScale, headAlpha, masked);
            DrawRocketMergeLight(frames, RocketMergeCrest, age, center, order + 2, .31f + .035f * flash,
                Color.white, fade * joined, masked);
            DrawRocketMergeLight(frames, RefreshLight, age, center, order + 3, .35f + .51f * ignition,
                PlaybackWhite, fade * (.51f * flash + .91f * ignition), masked);
            DrawRocketMergeLight(frames, RefreshSpark, age, center, order + 4, .29f + .46f * ignition,
                PlaybackWhite, fade * (.73f * flash + .85f * ignition), masked, 15f);
            DrawRocketMergeSparks(frames, age, phase, center, order + 4, .44f, .45f, 6, .70f, fade, masked);
        }

        static void DrawRocketDynamiteMerge(List<DrawSprite> frames, float age, float phase, Vector2 center, float take,
            int order, float opacity, float bodyFade, bool releasing, bool masked)
        {
            float swell = EffectRamp(phase, .37f, .79f);
            float lockFlash = EffectPulse(phase, .36f, .49f, .68f);
            float release = EffectRamp(phase, .83f, 1f);
            float shine = Mathf.Max(.88f * lockFlash, release);
            float scale = 1f - .105f * EffectPulse(phase, .19f, .38f, .62f) + .29f * swell + .08f * release;
            center.y += .052f * take;
            float spread = .30f + .37f * swell + .06f * release;
            float headScale = .36f + .19f * swell;
            float headAlpha = opacity * EffectRamp(phase, .34f, .66f) *
                (releasing ? RocketMergeHeadHandoff(age, RocketDynamiteLaneDelay) : 1f);
            float fade = opacity * bodyFade;

            DrawRocketMergeLight(frames, RefreshLight, age, center, order - 3, .98f + .94f * swell,
                PlaybackGold, fade * (.29f * swell + .59f * shine), masked);
            DrawRocketMergeLight(frames, RefreshRing, age, center, order - 2, .83f + .63f * swell,
                PlaybackGold, fade * .78f * lockFlash, masked, 14f);
            DrawRocketMergeCross(frames, age, center, order, spread, headScale, headScale, headAlpha, masked);
            DrawRocketMergeLight(frames, MergeDynamite, age, center, order + 2, scale,
                Color.Lerp(Color.white, PlaybackWhite, .22f * shine), fade, masked);
            var wick = center + new Vector2(.158f, .397f) * scale;
            DrawRocketMergeLight(frames, RefreshSpark, age, wick, order + 3, .15f + .19f * shine,
                PlaybackWhite, fade * (.55f * swell + .44f * shine), masked, -25f);
            DrawRocketMergeLight(frames, RefreshLight, age, center, order + 4, .43f + .66f * release,
                PlaybackWhite, fade * .91f * release, masked);
            DrawRocketMergeSparks(frames, age, phase, center, order + 4, .39f, .60f, 7, .89f, fade, masked);
        }

        static void DrawDoubleDynamiteMerge(List<DrawSprite> frames, float age, float phase, Vector2 center, int order,
            float opacity, bool masked)
        {
            float flash = EffectPulse(phase, .29f, .46f, .68f);
            float swell = EffectRamp(phase, .34f, .76f);
            float ignition = EffectRamp(phase, .84f, 1f);
            float scale = 1f - .14f * flash + .41f * swell + .075f * ignition;
            center.y += .069f * swell;
            DrawRocketMergeLight(frames, RefreshLight, age, center, order - 3, .96f + .97f * swell,
                PlaybackAmber, opacity * (.73f * flash + .27f * swell), masked);
            DrawRocketMergeLight(frames, RefreshRing, age, center, order - 2, .79f + 1.02f * swell,
                PlaybackGold, opacity * .83f * flash, masked, -18f);
            DrawRocketMergeLight(frames, MergeDynamite, age, center, order + 2, scale,
                Color.Lerp(Color.white, PlaybackWhite, .12f * flash + .23f * ignition), opacity, masked);

            var wick = center + new Vector2(.158f, .397f) * scale;
            float flicker = .87f + .13f * Mathf.Sin(phase * 77f);
            DrawRocketMergeLight(frames, RefreshLight, age, wick, order + 3, .26f + .46f * ignition,
                PlaybackAmber, opacity * .68f * swell * flicker, masked);
            DrawRocketMergeLight(frames, RefreshSpark, age, wick, order + 4, .14f + .26f * ignition,
                PlaybackWhite, opacity * swell * flicker, masked, 37f * phase);
            DrawRocketMergeLight(frames, RefreshLight, age, center, order + 4, .49f + .63f * ignition,
                PlaybackWhite, opacity * .89f * ignition, masked);
            DrawRocketMergeSparks(frames, age, phase, center, order + 4, .385f, .50f, 8, 1.18f, opacity, masked);
        }

        static void DrawRocketMergeCross(List<DrawSprite> frames, float age, Vector2 center, int order,
            float spread, float length, float width, float opacity, bool masked)
        {
            PlaybackLight(frames, MergeHorizontalRocket, age, center + Vector2.left * spread,
                order, length, width, Color.white, opacity, 180f, masked);
            PlaybackLight(frames, MergeHorizontalRocket, age, center + Vector2.right * spread,
                order, length, width, Color.white, opacity, masked: masked);
            PlaybackLight(frames, MergeVerticalRocket, age, center + Vector2.down * spread,
                order + 1, width, length, Color.white, opacity, 180f, masked);
            PlaybackLight(frames, MergeVerticalRocket, age, center + Vector2.up * spread,
                order + 1, width, length, Color.white, opacity, masked: masked);
        }

        static void DrawRocketMergeLight(List<DrawSprite> frames, string sprite, float age, Vector2 center,
            int order, float size, Color tint, float opacity, bool masked, float angle = 0f) =>
            PlaybackLight(frames, sprite, age, center, order, size, size, tint, opacity, angle, masked);

        static void DrawRocketMergeSparks(List<DrawSprite> frames, float age, float phase, Vector2 center,
            int order, float start, float duration, int count, float radius, float opacity, bool masked)
        {
            float alpha = opacity * EffectPulse(phase, start, start + .06f, start + duration);
            if (alpha <= .006f) return;
            float progress = Mathf.Clamp01((phase - start) / duration);
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2.399963f;
                float spread = radius * (.49f + .51f * Mathf.Repeat(i * .618f, 1f)) * Ease(progress);
                var point = center + new Vector2(Mathf.Cos(angle) * spread,
                    Mathf.Sin(angle) * spread - .31f * progress * progress);
                float size = (.11f + .10f * (i % 3) / 2f) * (1f - .55f * progress);
                DrawRocketMergeLight(frames, RefreshSpark, age, point, order, size, PlaybackGold,
                    alpha, masked, 37f * i + progress * 78f);
            }
        }

        static float RocketMergeHeadHandoff(float age, float launchDelay) =>
            1f - EffectRamp(age, launchDelay - .016f, launchDelay);

        static Vector3 ApprovedRocketComboLaunchPose(ReviewPlan plan, ReviewFx effect, float age, Vector3 pose)
        {
            if ((plan.kind != 2 && plan.kind != 6) || (effect.clip != "Flight" && effect.clip != "Jet") ||
                effect.x != plan.originX || effect.y != plan.originY)
                return pose;

            var direction = new Vector2(effect.vx, effect.vy);
            float speed = direction.magnitude;
            if (speed <= .001f) return pose;
            float spread = plan.kind == 2 ? RocketDynamiteSpread : GoldenHeartRocketFlight.FirstSeparation;
            float handoff = Mathf.Clamp01(1f - speed * age);
            var offset = direction * (spread * handoff / speed);
            pose.x += offset.x;
            pose.y += offset.y;
            // Keep the assembling Bomb's raised center until its launch takes over.
            if (plan.kind == 2) pose.y += .052f * handoff;
            return pose;
        }
    }
}
