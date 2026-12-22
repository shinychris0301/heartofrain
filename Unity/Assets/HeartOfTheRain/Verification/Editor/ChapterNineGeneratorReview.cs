#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // One instance per primary route. Sample the composed playback clock, including
    // concurrent power tracks, so a transfer cannot disappear between steps.
    internal sealed class ChapterNineGeneratorReview
    {
        readonly LevelData level;
        readonly BoardPresentation board;
        int moves, frames, volts, capsules, fish, blooms, swept, placed;
        bool reduced;

        internal ChapterNineGeneratorReview(LevelData level)
        {
            this.level = level;
            board = new BoardPresentation { columns = level.columns, rows = level.rows, StrongObstacleFeedback = true };
            board.ConfigureChapterNine(level);
            Flag("ChapterEightGeneratorEffects", true);
            Flag("ChapterEightReservoirEffects", level.goals.Any(g => g.family == "riverfish"));
        }

        void Flag(string field, bool value) => typeof(BoardPresentation)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(board, value);

        internal string Summary => $"CHAPTER9_GENERATORS {level.globalLevel} frames={frames} modes=2 " +
            $"volts={volts} capsules={capsules} fish={fish} blooms={blooms} swept={swept} placed={placed}";

        void Require(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException($"L{level.globalLevel} move {moves} reduced={reduced} {detail}");
        }

        List<DrawSprite> Frame(BoardStep step, float time)
        {
            frames++;
            var frame = board.SampleLive(step, step.before, time, 0);
            Require(frame.All(d => float.IsFinite(d.x + d.y + d.sx + d.sy + d.angle + d.alpha)),
                $"Non-finite sprite at {time}");
            return frame;
        }

        void Flight(BoardStep step, ChapterEmission e)
        {
            var target = new Vector2(e.x, e.y);
            if (e.payload == ChapterPayload.ReservoirCapsule)
                target += .5f * (e.verticalTarget ? Vector2.up : Vector2.right);

            void At(float time, bool landed, bool approaching)
            {
                var frame = Frame(step, time);
                // Pressure gauges and the dissolving fish overlay share their body's ID.
                var sprites = frame.Where(d => d.pieceId == e.targetId && d.alpha > .01f &&
                    (d.order == 10 || d.order == 49)).ToArray();
                string detail = $"{e.payload} #{e.targetId} at {time}";
                Require(sprites.Length == 1 && sprites[0].order == (landed ? 10 : 49), $"Body handoff {detail}");
                var point = new Vector2(sprites[0].x, sprites[0].y);
                Require(point.x >= -.5f && point.x < level.columns && point.y >= -.5f && point.y < level.rows,
                    $"Off-board flight {detail}");
                if (landed || approaching)
                    Require(Vector2.Distance(point, target) < (landed ? .01f : .45f), $"Missed destination {detail}");
            }

            if (e.payload == ChapterPayload.ReservoirFish || e.payload == ChapterPayload.Volt)
                At(e.launch - .03f, false, false);
            At((e.launch + e.arrival) * .5f, false, false);
            At(e.arrival - .006f, false, true);
            At(e.arrival + .009f, true, false);
        }

        internal void Inspect(TurnResult turn)
        {
            moves++;
            foreach (var step in BoardPlayback.Build(turn.steps, level))
            {
                if (step.emissions?.Count > 0 || step.petalChanges?.Any(p => p.swept) == true)
                {
                    board.history.Clear();
                    board.Add(step, 0);
                    for (int mode = 0; mode < 2; mode++)
                    {
                        reduced = mode != 0;
                        Flag("ChapterFourReducedMotion", reduced);
                        if (step.emissions != null)
                            foreach (var e in step.emissions)
                            {
                                switch (e.payload)
                                {
                                    case ChapterPayload.Volt: if (!reduced) volts++; break;
                                    case ChapterPayload.ReservoirCapsule: if (!reduced) capsules++; break;
                                    case ChapterPayload.ReservoirFish: if (!reduced) fish++; break;
                                    case ChapterPayload.BloomPower: if (!reduced) blooms++; break;
                                    default: continue;
                                }
                                Flight(step, e);
                            }
                        if (step.petalChanges == null) continue;
                        foreach (var c in step.petalChanges.Where(p => p.swept))
                        {
                            if (!reduced) swept++;
                            if (!c.placed) continue;
                            if (!reduced) placed++;
                            var frame = Frame(step, c.time + .065f);
                            Require(frame.Any(d => d.pieceId == c.sourceId && d.key == "blossomPetal" &&
                                d.order == 46 && d.alpha > .2f && !d.masked &&
                                Vector2.Distance(new Vector2(d.x, d.y), new Vector2(c.x, c.y)) < .8f),
                                $"Missing deposited petal at ({c.x},{c.y})");
                        }
                    }
                }
            }
        }
    }
}
#endif
