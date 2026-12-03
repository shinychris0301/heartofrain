using System;
using UnityEngine;

namespace HeartOfTheRain.M46
{
    public sealed partial class BoardPresentation
    {
        public bool TurtleRoll51;

        void TurtlePose51(DrawSprite body, Piece piece, BoardStep step, float age)
        {
            body.key = "turtle_1";
            float hitAge;
            if (TurtleContactAge51(step,piece,age,out hitAge) && hitAge >= 0 && hitAge < .18f)
            {
                float pulse = Mathf.Sin(Mathf.Clamp01(hitAge / .18f) * Mathf.PI);
                body.sx *= 1 + .08f * pulse;
                body.sy *= 1 - .06f * pulse;
            }
            var selection = new TurtlePoseSelection51();
            selection.latest.start = float.NegativeInfinity;
            selection.next.start = float.PositiveInfinity;
            FindTurtlePose51(step, piece.id, age, 0, ref selection);
            if (!selection.hasLatest && !selection.hasNext) return;
            var selected = selection.hasLatest ? selection.latest : selection.next;
            if (selected.motion != null)
            {
                TileFall.Position(selected.motion, age - selected.offset, out body.x, out body.y);
                body.angle = 0;
                return;
            }
            age -= selected.offset;
            step = selected.step;
            var roll = step.turtleRoll;
            float start = Mathf.Max(.001f, roll.rollStart);
            float stop = Mathf.Max(start + .001f, roll.unrollStart);
            float end = Mathf.Max(stop + .001f, Mathf.Min(step.duration, stop + .18f));
            if (age >= end)
            {
                // Retain this endpoint until a later dated fall or roll takes
                // ownership, including composites with no final fall.
                body.x = roll.toX;
                body.y = roll.row;
                return;
            }
            body.y = roll.row;
            if (age < start)
            {
                float tuck = Mathf.Clamp01(age / start);
                body.x = roll.fromX;
                body.key = tuck < .22f ? "turtle_1" : tuck < .72f ? "turtle_retract" : "turtle_shell";
                float scale = Mathf.Lerp(1, .87f, Mathf.SmoothStep(0, 1, tuck));
                body.sx *= scale;
                body.sy *= scale;
                return;
            }
            if (age < stop)
            {
                float distance = Mathf.Abs(roll.toX - roll.fromX);
                Motion motion = null;
                foreach (var move in step.motion)
                    if (move.id == piece.id) { motion = move; break; }
                float travelSeconds = Mathf.Max(.001f, motion != null ? motion.seconds : distance * .12f);
                float progress = Mathf.Clamp01((age - start) / travelSeconds);
                body.key = "turtle_shell";
                body.sx *= .87f;
                body.sy *= .87f;
                // Model contacts use the same constant-speed cell crossings.
                body.x = Mathf.Lerp(roll.fromX, roll.toX, progress);
                body.angle = -roll.direction * 360 * distance * progress;
                float contact = float.PositiveInfinity;
                if (distance < .001f)
                    foreach (var hit in step.damage)
                        if (hit.id != piece.id) contact = Mathf.Min(contact, hit.time);
                if (distance < .001f && !float.IsPositiveInfinity(contact))
                {
                    // A surviving adjacent blocker can keep the logical cell
                    // occupied. Still show the shell striking and returning.
                    contact = Mathf.Clamp(contact, start + .001f, stop - .001f);
                    float strike = age <= contact ? (age - start) / (contact - start) :
                        1 - (age - contact) / (stop - contact);
                    strike = Mathf.SmoothStep(0, 1, Mathf.Clamp01(strike));
                    body.x += roll.direction * .28f * strike;
                    body.angle = -roll.direction * 70 * strike;
                }
                return;
            }
            float emerge = Mathf.Clamp01((age - stop) / (end - stop));
            body.x = roll.toX;
            body.angle = 0;
            body.key = emerge < .28f ? "turtle_shell" : emerge < .78f ? "turtle_retract" : "turtle_1";
            float size = Mathf.Lerp(.87f, 1, Mathf.SmoothStep(0, 1, emerge));
            body.sx *= size;
            body.sy *= size;
        }

        struct TurtlePoseEvent51
        {
            public BoardStep step;
            public Motion motion;
            public float start, offset;
        }

        struct TurtlePoseSelection51
        {
            public TurtlePoseEvent51 latest, next;
            public bool hasLatest, hasNext;
        }

        static void SelectTurtlePose51(TurtlePoseEvent51 pose, float age, ref TurtlePoseSelection51 selection)
        {
            if (pose.start <= age && pose.start >= selection.latest.start)
            { selection.latest = pose; selection.hasLatest = true; }
            else if (pose.start > age && pose.start < selection.next.start)
            { selection.next = pose; selection.hasNext = true; }
        }

        static void FindTurtlePose51(BoardStep step, int actorId, float age, float offset,
            ref TurtlePoseSelection51 selection)
        {
            if (step == null) return;
            if (step.kind == "cartTravel" && step.turtleRoll?.actorId == actorId)
                SelectTurtlePose51(new TurtlePoseEvent51 {step=step,start=offset,offset=offset}, age, ref selection);
            if (step.kind == "gravity")
                foreach (var motion in step.motion)
                    if (motion.id == actorId)
                        SelectTurtlePose51(new TurtlePoseEvent51 {step=step,motion=motion,start=offset+motion.delay,offset=offset}, age, ref selection);
            if (step.playbackTracks == null) return;
            foreach (var track in step.playbackTracks)
                FindTurtlePose51(track.step, actorId, age, offset + track.start - track.leadIn, ref selection);
        }

        static bool TurtleContactAge51(BoardStep step, Piece piece, float age, out float elapsed)
        {
            elapsed = float.PositiveInfinity;
            if (step == null) return false;
            bool found = false;
            // A later power can hit the same actor at a different horizontal
            // cell. Contacts belong to that source's snapshot, not the outer
            // composite's initial body position.
            var location = piece;
            if (step.before != null)
                foreach (var candidate in step.before.pieces)
                    if (candidate.id == piece.id) { location = candidate; break; }
            foreach (var contact in step.obstacleContacts)
                if (contact.x == location.x && contact.y == location.y && contact.activation != null &&
                    contact.activation.StartsWith("turtle_trigger/", StringComparison.Ordinal) && age >= contact.time)
                {
                    elapsed = Mathf.Min(elapsed, age - contact.time);
                    found = true;
                }
            if (step.playbackTracks != null)
                foreach (var track in step.playbackTracks)
                    if (age >= track.start && TurtleContactAge51(track.Shown, piece,
                        BoardPlayback.TrackAge(track,age), out float childAge))
                    {
                        elapsed = Mathf.Min(elapsed, childAge);
                        found = true;
                    }
            return found;
        }
    }

    // Preserve one visible sample of each short state when a late frame would
    // otherwise skip it. Ordinary frame advances retain their original speed;
    // playback debt remains owned by GameplayScreen's existing clock.
    internal static class TurtleRenderClock51
    {
        public static float LimitAdvance(BoardStep step, float advance, float age)
        {
            if (step == null || advance <= 0 || !Applies(step)) return advance;
            return Limit(step, advance, age, 0);
        }

        public static bool Applies(BoardStep step)
        {
            if (step == null) return false;
            if (!string.IsNullOrEmpty(step.powerActivationId)) return true;
            if (step.kind == "cartTravel" && step.turtleRoll != null && step.turtleRoll.actorId > 0) return true;
            if (step.playbackTracks != null)
                foreach (var track in step.playbackTracks)
                    if (Applies(track.step)) return true;
            return false;
        }

        static float Limit(BoardStep step, float advance, float age, float offset)
        {
            if (step.kind == "gravity" && advance > BoardPlayback.LateFrameThreshold)
                foreach (var motion in step.motion)
                {
                    if (motion.path != null && motion.path.Count > 0)
                        for (int i = 0; i < motion.path.Count; i++)
                        {
                            var leg = motion.path[i];
                            advance = KeepFall(advance, age, offset + leg.delay, leg.seconds);
                        }
                    else advance = KeepFall(advance, age, offset + motion.delay, motion.seconds);
                }
            var roll = step.turtleRoll;
            if (step.kind == "cartTravel" && roll != null && roll.actorId > 0)
            {
                float start = Math.Max(.001f, roll.rollStart);
                float stop = Math.Max(start + .001f, roll.unrollStart);
                float end = Math.Max(stop + .001f, Math.Min(step.duration, stop + .18f));
                advance = KeepWindow(advance, age, offset + .22f * start,
                    offset + .72f * start);
                float distance = Math.Abs(roll.toX - roll.fromX);
                if (distance > 0)
                {
                    float seconds = distance * .12f;
                    foreach (var motion in step.motion)
                        if (motion.id == roll.actorId) { seconds = motion.seconds; break; }
                    // One quarter of a cell gives a non-zero shell angle even
                    // when a complete one-cell revolution aliases to upright.
                    float sample = offset + start + Math.Max(.001f, seconds) / (4 * distance);
                    if (age < offset + start + Math.Max(.001f, seconds) / (36 * distance) && age + advance > sample)
                        advance = Math.Min(advance, sample - age);
                }
                // A late frame must also show the physical item crossing. The
                // initial quarter-turn can already have rendered before a stall
                // skips the entire endpoint shell pose into emergence.
                float shellEnd = stop + .28f * (end - stop);
                if (step.turtlePowerContacts != null)
                    foreach (var contact in step.turtlePowerContacts)
                    {
                        if (contact == null || contact.actorId != roll.actorId || contact.y != roll.row ||
                            !string.Equals(contact.rollSourceId, roll.sourceId, StringComparison.Ordinal) ||
                            contact.x < Math.Min(roll.fromX, roll.toX) || contact.x > Math.Max(roll.fromX, roll.toX) ||
                            float.IsNaN(contact.time) || float.IsInfinity(contact.time) || contact.time < start) continue;
                        float contactEnd = Math.Min(contact.time + .04f, shellEnd - .001f);
                        if (contactEnd > contact.time)
                            advance = KeepWindow(advance, age, offset + contact.time, offset + contactEnd);
                    }
                advance = KeepWindow(advance, age, offset + stop + .28f * (end - stop),
                    offset + stop + .78f * (end - stop));
            }
            if (step.playbackTracks != null)
                foreach (var track in step.playbackTracks)
                {
                    if (advance > BoardPlayback.LateFrameThreshold && track.turtleChain)
                    {
                        var launch = BoardPlayback.PowerLaunchEffect(track.step.powerPlan);
                        if (launch != null)
                        {
                            float release = offset + BoardPlayback.TrackTime(track,launch.start);
                            advance = KeepWindow(advance,age,release,release + Math.Min(.07f,launch.duration));
                        }
                    }
                    advance = Limit(track.step, advance, age, offset + track.start - track.leadIn);
                }
            return advance;
        }

        static float KeepWindow(float advance, float age, float entry, float exit)
        {
            if (age < entry && age + advance >= exit)
                return Math.Min(advance, (entry + exit) * .5f - age);
            return advance;
        }

        static float KeepFall(float advance, float age, float start, float seconds)
        {
            // Guard against jumping over a whole fall. Once a frame has
            // shown it in motion, let the clock advance and repay its debt.
            if (seconds > 0 && age <= start && age + advance >= start + seconds)
                return start + Math.Min(1f / 30, seconds * .5f) - age;
            return advance;
        }
    }
}
