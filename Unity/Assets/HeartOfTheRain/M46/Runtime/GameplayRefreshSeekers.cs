using System;
using System.Collections.Generic;
using GoldenHeart.Match3;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        internal const string RefreshSeekerRigBank = "refreshSeekerRig";
        internal const string RefreshSeekerWakeBank = "refreshSeekerWake";
        internal const string RefreshSeekerImpactBank = "refreshSeekerImpact";
        static readonly Color seekerGold = new Color(1f, .73f, .22f);
        static readonly Color seekerAmber = new Color(1f, .52f, .12f);
        static readonly Color seekerWater = new Color(.34f, .79f, 1f);
        static readonly Color seekerIvory = new Color(1f, .96f, .81f);

        static float SeekerSection(float value, float start, float end) => Mathf.Clamp01((value - start) / (end - start));
        static float SeekerPulse(float time, float start, float full, float end) =>
            Ease(SeekerSection(time, start, full)) * (1f - Ease(SeekerSection(time, full, end)));

        static void SeekerLight(List<DrawSprite> frames, string key, float age, Vector2 center, float size,
            int order, Color tint, float opacity, float angle = 0f, float height = 0f)
        {
            if (opacity <= .001f) return;
            var draw = Draw(frames, "body", key, age, center.x, center.y, order, size);
            if (height > 0) draw.sy = height;
            draw.angle = angle;
            ColorEffect(draw, tint, opacity);
        }

        static ReviewFlight SeekerFlightAt(ReviewPlan plan, int index)
        {
            if (plan.flight != null) return plan.flight;
            return plan.flights != null && index >= 0 && index < plan.flights.Length ? plan.flights[index] : null;
        }

        static ReviewFlight ConvertedRainSeekerFlight(ReviewPlan plan, ReviewFx lift)
        {
            foreach (var launch in plan.seekerLaunches)
                if (launch.x == lift.x && launch.y == lift.y && Mathf.Approximately(launch.start, lift.start))
                    return SeekerFlightAt(plan, launch.flightIndex);
            return null;
        }

        static void DrawSeekerRig(List<DrawSprite> frames, int atlas, Vector2 center, RainSeekerPose pose,
            float phase, float scale, float opacity, int order, float fold = 0f)
        {
            var rig = Draw(frames, RefreshSeekerRigBank, GameplayRefreshArt.IdleBody(atlas), phase,
                center.x, center.y, order, scale, atlas);
            rig.sx *= pose.Width;
            rig.sy *= pose.Height;
            rig.angle = pose.Bank;
            rig.alpha = pose.Opacity * opacity;
            rig.visualDuration = fold; // Rig draws use this field for the wing fold.
        }

        static void DrawSeekerPayload(List<DrawSprite> frames, int atlas, Vector2 target, Vector2 center,
            RainSeekerPose pose, float phase, float opacity, int order)
        {
            const float contact = GoldenHeartRainSeekerFlight.ImpactPhase;
            float detach = Ease(SeekerSection(phase, contact - .055f, contact));
            float bank = pose.Bank * .56f * (1f - detach);
            float angle = bank * Mathf.Deg2Rad;
            float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            var sling = new Vector2(-sin, cos) * -.32f;
            var payload = Vector2.Lerp(center + sling, target, detach);
            float alpha = opacity * Mathf.Max(pose.Opacity, detach);
            float size = Mathf.Lerp(.58f, .83f, detach);
            SeekerLight(frames, RefreshLight, phase, payload - sling * .36f, .50f, order - 1,
                seekerGold, .43f * alpha * (1f - detach));
            SeekerLight(frames, GameplayRefreshArt.IdleBody(atlas), phase, payload, size, order, Color.white, alpha, bank);
            if (atlas != 6) return;
            var fuse = payload + new Vector2(.158f * cos - .397f * sin, .158f * sin + .397f * cos) * size;
            float heat = SeekerPulse(phase, .584f, .768f, contact + .006f) * alpha;
            SeekerLight(frames, RefreshLight, phase, fuse, .26f + .12f * heat, order, seekerAmber, .75f * heat);
            SeekerLight(frames, RefreshSpark, phase, fuse, .115f + .08f * heat, order + 1, seekerIvory, .93f * heat, 29f + bank);
        }

        static void DrawApprovedSeekerFlight(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            ReviewFlight flight, float age, float opacity, int atlas)
        {
            var origin = new Vector2(flight.x, flight.y);
            var target = new Vector2(flight.targetX, flight.targetY);
            var travel = target - origin;
            var path = new GoldenHeartRainSeekerFlight(travel.x, travel.y);
            float phase = Mathf.Lerp(GoldenHeartRainSeekerFlight.LaunchBurstPhase, GoldenHeartRainSeekerFlight.ImpactPhase,
                Mathf.Clamp01((effect.start + age - flight.start) / flight.travel));
            var pose = path.Evaluate(phase);
            bool split = atlas == 40 || plan.kind == 14 || plan.kind == 19;
            var handoff = Vector2.zero;
            if (split)
            {
                var first = path.Evaluate(GoldenHeartRainSeekerFlight.LaunchBurstPhase);
                handoff = new Vector2(-first.X, .49f - first.Y);
            }
            var center = origin + new Vector2(pose.X, pose.Y) + FlightHandoff(handoff, phase);
            if (effect.hasPayload)
            {
                DrawSeekerPayload(frames, effect.atlas, target, center, pose, phase, opacity, effect.order + 1);
                return;
            }

            float dive = Ease(SeekerSection(phase, GoldenHeartRainSeekerFlight.DivePhase - .036f,
                GoldenHeartRainSeekerFlight.ImpactPhase - .034f));
            float inFlight = Ease(SeekerSection(phase, .098f, .208f)) * pose.Opacity * opacity;
            if (phase >= GoldenHeartRainSeekerFlight.WakeStartPhase)
            {
                // The curved-wake renderer needs the start cell and the end cell displacement.
                var wake = Draw(frames, RefreshSeekerWakeBank, RefreshLight, phase, origin.x, origin.y, effect.order - 3);
                wake.sx = travel.x;
                wake.sy = travel.y;
                wake.alpha = opacity;
            }

            var shadow = center + new Vector2(.065f, -.49f + .32f * dive);
            SeekerLight(frames, RefreshLight, age, shadow, .80f + .16f * dive, 16,
                new Color(.07f, .14f, .23f), .66f * inFlight, height: .50f + .11f * dive);
            path.DirectionAt(phase, out float noseX, out float noseY);
            var exhaust = center - new Vector2(noseX, noseY) * (.18f * dive);
            SeekerLight(frames, RefreshLight, age, exhaust, .85f + .67f * dive, effect.order - 2,
                Color.Lerp(seekerWater, seekerGold, .34f + .66f * dive), inFlight * (.53f + .43f * dive));
            float fold = atlas == 29 && plan.kind == 15 ? 1f - Ease(SeekerSection(phase, .035f, .138f)) : 0f;
            DrawSeekerRig(frames, atlas, center, pose, phase, atlas == 40 ? .92f : .98f, opacity, effect.order, fold);
            SeekerLight(frames, RefreshSpark, age, center + new Vector2(-.105f, .22f), .27f + .13f * dive,
                effect.order + 1, seekerIvory, inFlight * (.42f + .46f * dive), 36f + pose.Bank);

            for (int i = 0; i < 23; i++)
            {
                float index = i / 22f;
                float born = .168f + .62f * index * (2f - index);
                float heat = Ease(SeekerSection(born, GoldenHeartRainSeekerFlight.WakeStartPhase, .75f));
                float lifetime = (phase - born) / (.126f + .045f * heat);
                if (lifetime <= 0f || lifetime >= 1f) continue;
                path.PositionAt(born, out float x, out float y);
                path.DirectionAt(born, out float dx, out float dy);
                float side = i % 2 == 0 ? 1f : -1f;
                float spread = side * (.07f + .19f * heat + (.16f + .36f * heat) * lifetime);
                float retreat = .08f + (.16f + .28f * heat) * lifetime;
                var point = origin + new Vector2(x - dy * spread - dx * retreat,
                    y + dx * spread - dy * retreat - .22f * lifetime * lifetime) + FlightHandoff(handoff, born);
                Color tint = i % 4 == 1 ? Color.Lerp(seekerWater, seekerIvory, .38f + .62f * heat) : seekerGold;
                SeekerLight(frames, i % 5 == 0 ? "refreshRocketStar" : RefreshSpark, age, point,
                    (.087f + .032f * (i % 3)) * (1f - .46f * lifetime), effect.order - 1,
                    Color.Lerp(tint, seekerAmber, heat * lifetime), .92f * opacity * SeekerPulse(lifetime, 0f, .19f, 1f),
                    i * 41f - 83f * lifetime);
            }

            int carriedAtlas = effect.atlas == 31 ? 9 : effect.atlas == 32 ? 10 : effect.atlas == 34 ? 6 : -1;
            if (carriedAtlas >= 0)
                DrawSeekerPayload(frames, carriedAtlas, target, center, pose, phase, opacity, effect.order + 2);
        }

        // Blend from the actual split pose to the supplied path before the wake
        // is emitted. The target and the plan's contact clock still own the end.
        static Vector2 FlightHandoff(Vector2 offset, float phase) =>
            offset * (1f - Ease(SeekerSection(phase, GoldenHeartRainSeekerFlight.LaunchBurstPhase,
                GoldenHeartRainSeekerFlight.BankPhase)));

        static void DrawApprovedSeekerImpact(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, Vector2 target, float opacity)
        {
            float phase = Mathf.Clamp01(age / effect.duration);
            ReviewFlight flight = plan.flight;
            if (flight == null && plan.flights != null)
                foreach (var candidate in plan.flights)
                    if (Mathf.Abs(candidate.start + candidate.travel - effect.start) < .001f &&
                        candidate.targetX == effect.x && candidate.targetY == effect.y)
                    {
                        flight = candidate;
                        break;
                    }
            var incoming = Vector2.down;
            if (flight != null)
            {
                var path = new GoldenHeartRainSeekerFlight(target.x - flight.x, target.y - flight.y);
                path.DirectionAt(GoldenHeartRainSeekerFlight.ImpactPhase, out float x, out float y);
                incoming = new Vector2(x, y);
                if (phase < .36f)
                {
                    var wake = Draw(frames, RefreshSeekerWakeBank, RefreshLight,
                        Mathf.Lerp(GoldenHeartRainSeekerFlight.ImpactPhase, 1f, phase), flight.x, flight.y, 47);
                    wake.sx = target.x - flight.x;
                    wake.sy = target.y - flight.y;
                    wake.alpha = opacity;
                }
            }

            var tile = plan.TileAt((int)effect.x, (int)effect.y);
            Color tint = tile == null ? seekerGold
                : tile.wood ? seekerAmber
                : tile.tile >= 0 ? RefreshGemLight(tile.tile) : seekerGold;
            // The impact renderer uses the size fields to carry the incoming direction.
            var impact = Draw(frames, RefreshSeekerImpactBank, RefreshRing, phase, target.x, target.y, 51);
            impact.sx = incoming.x;
            impact.sy = incoming.y;
            ColorEffect(impact, tint, opacity);
            for (int i = 0; i < 13; i++)
            {
                float life = SeekerSection(phase, .047f + .042f * (i % 3), .91f + .078f * (i % 2));
                float bearing = i * 2.399963f + .19f;
                float reach = .22f + (.49f + .15f * (i % 4)) * life * (2f - life);
                var point = target + new Vector2(Mathf.Cos(bearing) * reach,
                    Mathf.Sin(bearing) * reach - .43f * life * life) + incoming * (.24f * life);
                SeekerLight(frames, i % 4 == 0 ? "refreshRocketStar" : RefreshSpark, age, point,
                    (.105f + .038f * (i % 3)) * (1f - .48f * life), 52,
                    i % 3 == 1 ? Color.Lerp(tint, seekerIvory, .30f) : seekerGold,
                    .94f * opacity * SeekerPulse(life, 0f, .18f, 1f), 24f * i + 78f * life);
            }
        }

        static void DrawSeekerLaunch(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect, float age,
            Vector2 origin, float opacity)
        {
            float phase = Mathf.Lerp(.080f, .278f, Mathf.Clamp01(age / effect.duration));
            const float launch = GoldenHeartRainSeekerFlight.LaunchBurstPhase;
            float glow = SeekerPulse(phase, .029f, launch, .267f) * opacity;
            float spread = Ease(SeekerSection(phase, .068f, launch));
            float contact = SeekerPulse(phase, launch - .008f, launch + .024f, .278f) * opacity;
            Color light = effect.clip == "OS_Launch" ? seekerWater : seekerGold;
            SeekerLight(frames, RefreshLight, age, origin, .95f + .57f * glow, effect.order, light, glow);
            SeekerLight(frames, RefreshRing, age, origin, .40f + 1.01f * Ease(SeekerSection(phase, launch, .273f)),
                effect.order + 1, light, .72f * contact);
            foreach (var tile in plan.tiles)
            {
                var direction = new Vector2(tile.x - origin.x, tile.y - origin.y);
                if (Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1f || tile.hit < 0f ||
                    Mathf.Abs(tile.hit - effect.start) > .10f) continue;
                var offset = direction * spread;
                float length = offset.magnitude;
                float bearing = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                var halfway = origin + offset * .50f;
                SeekerLight(frames, RefreshLight, age, halfway, length + .59f, effect.order, seekerAmber, .92f * glow, bearing, .83f);
                SeekerLight(frames, RefreshBeam, age, halfway, length + .32f, effect.order + 1, seekerIvory, .95f * glow, bearing, .43f);
                var target = origin + direction;
                SeekerLight(frames, RefreshLight, age, target, .61f + .62f * contact, effect.order + 2, light, .91f * contact);
                SeekerLight(frames, RefreshSpark, age, target, .30f + .38f * contact, effect.order + 3, seekerIvory, .89f * contact, 28f);
            }
        }

        static bool TryRefreshedSeekerBody(List<DrawSprite> frames, DrawSprite body, float time, bool idle)
        {
            if (body.atlas != 29 && body.atlas != 40) return false;
            string clip = body.key;
            SetRefreshSprite(body, GameplayRefreshArt.IdleBody(body.atlas));
            if (clip == "RS_Create" || clip == "GS_Create")
            {
                var center = new Vector2(body.x, body.y);
                SeekerFormation(frames, center, body.atlas, body.age, body.alpha, body.order, out float scale, out float lift);
                body.sx *= scale;
                body.sy *= scale;
                body.y += lift;
            }
            else if (idle) SeekerIdle(body, time);
            return true;
        }

        static void SeekerIdle(DrawSprite body, float time)
        {
            float wave = Mathf.Sin(time * (2f * Mathf.PI / 2.4f));
            body.y += .023f + .023f * wave;
            body.angle += 3.1f * wave;
        }

        static void SeekerFormation(List<DrawSprite> frames, Vector2 center, int atlas, float age,
            float opacity, int order, out float scale, out float lift)
        {
            float reveal = Ease(SeekerSection(age, .016f, .159f));
            float flash = SeekerPulse(age, -.026f, .026f, .141f) * opacity;
            float pop = SeekerPulse(age, .031f, .118f, .255f);
            scale = .62f + .38f * reveal + .12f * pop;
            lift = .07f * pop;
            SeekerLight(frames, RefreshLight, age, center, 1.14f + .42f * pop, order + 1,
                atlas == 40 ? seekerAmber : seekerWater, .91f * flash);
            SeekerLight(frames, RefreshRing, age, center, .49f + 1.07f * reveal, order + 2,
                atlas == 40 ? seekerGold : seekerIvory, .84f * opacity * SeekerPulse(age, 0f, .071f, .229f), 15f);
            SeekerLight(frames, ApprovedPowerStar, age, center, .37f + .43f * flash, order + 3,
                seekerIvory, .94f * flash, 16f + 26f * reveal);
        }

        static void DrawSeekerPickup(List<DrawSprite> frames, Vector2 carrier, Vector2 cargo, Vector2 destination,
            int payloadAtlas, float progress, int order, float opacity, bool showCarrier)
        {
            float pull = SeekerPulse(progress, .02f, .65f, 1.06f);
            float dock = SeekerPulse(progress, .60f, .93f, 1.07f);
            var position = Vector2.Lerp(cargo, destination, Ease(progress));
            position.y += .135f * Mathf.Sin(Mathf.PI * progress);
            float cargoSize = Mathf.Lerp(1f, .58f, Ease(progress));
            float lift = .074f * pull;

            if (showCarrier)
            {
                var body = Draw(frames, "body", GameplayRefreshArt.IdleBody(29), progress,
                    carrier.x, carrier.y + lift, order, 1.4f * (1f + .06f * dock), 29);
                body.sy = 1.4f * (1f + .08f * dock);
                body.alpha = opacity;
            }

            var lifted = carrier + Vector2.up * lift;
            var offset = position - lifted;
            float distance = offset.magnitude;
            if (distance > .025f)
                SeekerLight(frames, RefreshBeam, progress, lifted + offset * .5f,
                    distance + .12f, order + 1, seekerGold, .70f * pull * opacity,
                    Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg, .21f);
            var harness = carrier + (destination - carrier) * .54f;
            SeekerLight(frames, RefreshLight, progress, harness, .76f + .46f * dock,
                order + 1, seekerAmber, .89f * dock * opacity);
            SeekerLight(frames, RefreshSpark, progress, harness, .17f + .22f * dock,
                order + 3, seekerIvory, .98f * dock * opacity, 36f);
            SeekerLight(frames, GameplayRefreshArt.IdleBody(payloadAtlas), progress, position, cargoSize,
                order + 2, Color.white, opacity);
        }

        static Vector2 RainCargoStart(ReviewPlan plan, int atlas, ReviewFx effect)
        {
            foreach (var piece in plan.powers)
                if (piece.atlas == atlas && piece.begin == 0f)
                    return new Vector2(piece.x, piece.y);
            float side = effect.clip.EndsWith("_Left", StringComparison.Ordinal) ? -1f : 1f;
            return new Vector2(effect.x + side, effect.y);
        }

        static void DrawRainMerge(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float phase, Vector2 center, float opacity)
        {
            float time = phase * GoldenHeartSeekerMerge.Duration;
            var pose = GoldenHeartSeekerMerge.Evaluate(time);
            int order = effect.order;
            int input = 0;
            Vector2 first = center + Vector2.left * .5f, second = center + Vector2.right * .5f;
            foreach (var source in plan.effects)
                if (source.atlas == 29 && source.clip == "RS_Idle" && source.start == 0f)
                {
                    if (input++ == 0) first = new Vector2(source.x, source.y);
                    else
                    {
                        second = new Vector2(source.x, source.y);
                        break;
                    }
                }
            var approach = second - first;
            var arch = new Vector2(-approach.y, approach.x);
            var incoming = Vector2.Lerp(first, center, pose.Travel) + arch * pose.Arc;
            var resident = Vector2.Lerp(second, center, pose.Travel) - approach * pose.ResidentShift;
            string rain = GameplayRefreshArt.IdleBody(29);
            SeekerLight(frames, rain, time, incoming, 1.4f * pose.IncomingScale,
                order + 1, Color.white, opacity * pose.RainOpacity, pose.Tilt);
            SeekerLight(frames, rain, time, resident, 1.4f * pose.ResidentScale,
                order, Color.white, opacity * pose.RainOpacity, -pose.Tilt * .54f);

            // The live combination still launches its three Rain Seekers.
            // Use the supplied merger's curve without replacing their result.
            SeekerLight(frames, rain, time, center + Vector2.up * (.052f * pose.Flash), 1.4f * pose.GoldScale,
                order + 1, Color.white, opacity * pose.GoldOpacity);
            var gap = incoming - center;
            if (gap.sqrMagnitude > .000625f)
                SeekerLight(frames, RefreshBeam, time, center + gap * .48f, gap.magnitude + .19f,
                    order + 1, Color.Lerp(seekerWater, seekerGold, pose.Travel), .56f * pose.Charge * opacity,
                    Mathf.Atan2(gap.y, gap.x) * Mathf.Rad2Deg, .18f + .14f * pose.Charge);
            SeekerLight(frames, RefreshLight, time, center, .79f + .68f * pose.Flash,
                order + 2, seekerGold, .98f * pose.Flash * opacity);
            SeekerLight(frames, RefreshRing, time, center, .48f + 1.11f * pose.RingProgress,
                order + 3, seekerGold, .94f * pose.RingOpacity * opacity, 12f);
            SeekerLight(frames, ApprovedPowerStar, time, center, .37f + .36f * pose.Flash,
                order + 4, seekerIvory, .90f * pose.Flash * opacity, 15f + 27f * pose.RingProgress);
        }

        static void DrawSeekerAbsorption(List<DrawSprite> frames, int atlas, Vector2 origin, Vector2 orb,
            float progress, float age, int order, float opacity, float angle)
        {
            float amount = Ease(progress);
            var position = Vector2.Lerp(origin, orb, amount) + Vector2.up * (.19f * Mathf.Sin(progress * Mathf.PI));
            SeekerLight(frames, GameplayRefreshArt.IdleBody(atlas), age, position,
                1.4f * Mathf.Lerp(1f, .14f, amount), order, Color.white, opacity, angle);
        }

        static void DrawSeekerSplit(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect, Vector2 center,
            float progress, float opacity, int atlas)
        {
            const float launch = GoldenHeartRainSeekerFlight.LaunchBurstPhase;
            int count = atlas == 40 ? 2 : 3;
            float reveal = Ease(SeekerSection(progress, .04f, .75f));
            var lift = new GoldenHeartRainSeekerFlight(0f, .7f).Evaluate(launch);
            var lifted = center + new Vector2(lift.X, lift.Y);
            var phase = launch + .089f * Mathf.Sin(Mathf.PI * progress);
            var spread = new GoldenHeartRainSeekerFlight(0f, .7f).Evaluate(phase);
            DrawSeekerRig(frames, atlas, lifted, lift, launch, .98f, opacity * (1f - reveal), effect.order);
            for (int i = 0; i < count; i++)
            {
                Vector2 target = center + new Vector2((i - (count - 1) * .5f) * (count == 2 ? 1.064f : .476f),
                    .49f + (count == 3 && i == 1 ? .42f : 0f));
                if (count == 3 && plan.flights != null && i < plan.flights.Length)
                    target = new Vector2(plan.flights[i].x, plan.flights[i].y + .49f);
                DrawSeekerRig(frames, atlas, Vector2.Lerp(lifted, target, reveal), spread, phase,
                    Mathf.Lerp(.72f, atlas == 40 ? .92f : .98f, reveal), opacity * reveal, effect.order + 1);
            }
        }

        static bool TryRefreshedSeekerEffect(List<DrawSprite> frames, ReviewPlan plan, ReviewFx effect,
            float age, Vector3 pose, float angle, float opacity, bool masked)
        {
            if (plan.kind < 11 || plan.kind > 20) return false;
            string clip = effect.clip;
            float progress = Mathf.Clamp01(age / effect.duration);
            var center = new Vector2(pose.x, pose.y);
            switch (clip)
            {
                case "RS_Trail": case "RS_WingLight": case "RX_WingLight": case "SB_WingLight":
                case "RS_Shadow": case "GS_Shadow":
                    return true; // The articulated flight emits these alongside the body.
                case "RS_Takeoff": case "RX_Takeoff": case "SB_Takeoff": case "OS_Launch":
                    DrawSeekerLaunch(frames, plan, effect, age, center, opacity);
                    return true;
                case "RS_Impact":
                    DrawApprovedSeekerImpact(frames, plan, effect, age, center, opacity);
                    return true;
                case "RX_Release": case "SB_Release":
                    if (plan.kind == 12 || plan.kind == 13)
                        DrawApprovedSeekerImpact(frames, plan, effect, age, center, opacity);
                    // The Golden carrier already emits RS_Impact alongside its delivered attack.
                    return true;
                case "GS_Duplicate": case "DS_Split":
                    DrawSeekerSplit(frames, plan, effect, center, progress, opacity, clip == "GS_Duplicate" ? 40 : 29);
                    return true;
                case "DS_Merge":
                    DrawRainMerge(frames, plan, effect, progress, center, opacity);
                    return true;
                case "OS_Merge_Left": case "OS_Merge_Right":
                    float side = clip == "OS_Merge_Left" ? -1f : 1f;
                    var origin = center + Vector2.right * side;
                    foreach (var source in plan.effects)
                        if (source.clip == "RS_Idle" && source.start == 0f)
                        {
                            origin = new Vector2(source.x, source.y);
                            break;
                        }
                    DrawSeekerAbsorption(frames, 29, origin, center, progress, age, effect.order, opacity, angle);
                    return true;
                case "OS_Form":
                    SeekerFormation(frames, center, 29, age, opacity, effect.order, out float formed, out float rise);
                    var folded = new RainSeekerPose(0f, 0f, 1f, 1f, 0f, 1f);
                    DrawSeekerRig(frames, 29, center + Vector2.up * rise, folded, 0f, formed,
                        opacity * Ease(SeekerSection(age, .016f, .159f)), effect.order, 1f);
                    return true;
                case "OS_Dissolve":
                    var foldedLift = new GoldenHeartRainSeekerFlight(0f, .48f).Evaluate(.145f + .171f * progress);
                    DrawSeekerRig(frames, 29, center + new Vector2(foldedLift.X, foldedLift.Y), foldedLift,
                        .145f + .171f * progress, 1f - .30f * progress, opacity * (1f - Ease(progress)), effect.order);
                    return true;
                case "GS_TwinFlash": case "DS_SplitLight":
                    float flash = SeekerPulse(progress, 0f, .25f, .95f) * opacity;
                    var axis = plan.kind == 19 && effect.x != plan.originX ? Vector2.up : Vector2.right;
                    float spread = Mathf.Lerp(.134f, .484f, Ease(progress));
                    SeekerLight(frames, RefreshSpark, age, center + axis * spread + Vector2.up * .19f,
                        .14f + .19f * progress, effect.order, seekerIvory, .91f * flash, 13f - 36f * progress);
                    SeekerLight(frames, RefreshSpark, age, center - axis * spread + Vector2.up * .19f,
                        .14f + .19f * progress, effect.order, seekerIvory, .91f * flash, -13f + 36f * progress);
                    return true;
                case "RX_Gather": case "SB_Gather": case "DS_Gather":
                    return true; // Their source animation draws the supplied charge and merge lights.
                case "RS_Focus":
                    float charge = SeekerPulse(progress, 0f, .54f, 1f) * opacity;
                    SeekerLight(frames, RefreshLight, age, center, .88f + .49f * charge,
                        effect.order, seekerWater, .43f * charge);
                    SeekerLight(frames, RefreshSpark, age, center + new Vector2(-.12f, .075f), .17f + .09f * charge,
                        effect.order + 1, seekerIvory, .78f * charge, 30f);
                    return true;
            }

            int cargoAtlas = effect.atlas == 31 ? 9 : effect.atlas == 32 ? 10 : effect.atlas == 34 ? 6 : -1;
            if (cargoAtlas >= 0 && clip.IndexOf("_Merge_", StringComparison.Ordinal) >= 0)
            {
                DrawSeekerPickup(frames, center, RainCargoStart(plan, cargoAtlas, effect),
                    center + Vector2.down * .32f, cargoAtlas, progress, effect.order, opacity, true);
                return true;
            }
            if (plan.kind == 20 && clip == "GS_Idle" && effect.tween)
            {
                DrawSeekerAbsorption(frames, 40, new Vector2(effect.x, effect.y),
                    new Vector2(effect.moveX, effect.moveY), progress, age, effect.order, opacity, angle);
                return true;
            }
            if ((plan.kind == 17 || plan.kind == 18) && clip == "Idle" && effect.tween &&
                effect.order == 51 && Mathf.Approximately(effect.start, .45f))
            {
                var dock = new Vector2(effect.moveX, effect.moveY);
                var host = dock + Vector2.up * .28f;
                DrawSeekerPickup(frames, host, new Vector2(effect.x, effect.y), dock, effect.atlas,
                    progress, effect.order - 2, opacity, false);
                return true;
            }
            if ((plan.kind == 17 || plan.kind == 18) && clip == "Idle" && effect.order == 51 && !effect.hasPayload)
            {
                SeekerLight(frames, GameplayRefreshArt.IdleBody(effect.atlas), age, center, .58f,
                    effect.order, Color.white, opacity, angle);
                return true;
            }

            bool seekerBody = effect.atlas == 29 || effect.atlas == 40 || cargoAtlas >= 0 || effect.atlas == 36;
            if (!seekerBody && !effect.hasPayload) return false;
            int atlas = effect.atlas == 40 ? 40 : 29;
            if (effect.flightMotion == 1)
            {
                var flight = SeekerFlightAt(plan, effect.flightIndex);
                if (flight == null) return false;
                if (effect.hasPayload && flight.golden) atlas = 40;
                DrawApprovedSeekerFlight(frames, plan, effect, flight, age, opacity, atlas);
                return true;
            }

            if (clip.EndsWith("Lift", StringComparison.Ordinal))
            {
                float phase = GoldenHeartRainSeekerFlight.LaunchBurstPhase * progress;
                var flight = clip == "RS_Lift" && plan.kind == 15
                    ? ConvertedRainSeekerFlight(plan, effect)
                    : SeekerFlightAt(plan, effect.flightIndex);
                bool split = atlas == 40 || plan.kind == 14 || plan.kind == 19;
                var target = flight == null || split ? new Vector2(0, .7f)
                    : new Vector2(flight.targetX - effect.x, flight.targetY - effect.y);
                var lift = new GoldenHeartRainSeekerFlight(target.x, target.y).Evaluate(phase);
                var position = center + new Vector2(lift.X, lift.Y);
                float fold = plan.kind == 15 ? 1f - Ease(SeekerSection(phase, .035f, .138f)) : 0f;
                DrawSeekerRig(frames, atlas, position, lift, phase, .98f, opacity, effect.order, fold);
                if (cargoAtlas >= 0)
                    DrawSeekerPayload(frames, cargoAtlas, center, position, lift, phase, opacity, effect.order + 2);
                return true;
            }
            if (clip.EndsWith("Flight", StringComparison.Ordinal))
            {
                float phase = .145f + .089f * progress;
                var hovering = new GoldenHeartRainSeekerFlight(0f, .7f).Evaluate(phase);
                DrawSeekerRig(frames, atlas, center, hovering, phase, atlas == 40 ? .92f : .98f, opacity, effect.order);
                return true;
            }

            float scale = pose.z;
            if (clip.EndsWith("Create", StringComparison.Ordinal))
            {
                SeekerFormation(frames, center, atlas, age, opacity, effect.order, out float formed, out float rise);
                scale *= formed;
                center.y += rise;
            }
            else if (clip.EndsWith("Charge", StringComparison.Ordinal))
                scale *= 1f + .075f * Ease(progress);

            if (plan.kind == 15 && atlas == 29 && effect.start > plan.activation)
            {
                var folded = new RainSeekerPose(0f, 0f, 1f, 1f, 0f, 1f);
                DrawSeekerRig(frames, atlas, center, folded, 0f, scale / 1.4f, opacity, effect.order, 1f);
                return true;
            }

            var body = Draw(frames, "body", GameplayRefreshArt.IdleBody(atlas), age, center.x, center.y, effect.order, scale);
            body.angle = angle;
            body.alpha = opacity;
            body.masked = masked;
            if (clip.EndsWith("Idle", StringComparison.Ordinal))
            {
                SeekerIdle(body, effect.start + age);
                if (atlas == 40 && (plan.kind == 17 || plan.kind == 18))
                {
                    float pickup = SeekerSection(effect.start + age, .45f, .8f);
                    float pull = SeekerPulse(pickup, .02f, .65f, 1.06f);
                    float dock = SeekerPulse(pickup, .60f, .93f, 1.07f);
                    body.y += .074f * pull;
                    body.sx *= 1f + .06f * dock;
                    body.sy *= 1f + .08f * dock;
                }
            }
            if (cargoAtlas >= 0)
            {
                var dock = new RainSeekerPose(0f, 0f, 1f, 1f, angle, 1f);
                DrawSeekerPayload(frames, cargoAtlas, center, center, dock, 0f, opacity, effect.order + 2);
            }
            return true;
        }
    }
}