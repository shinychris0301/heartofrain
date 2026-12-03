#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class SuccessiveRocketPlaybackVerification
    {
        const int RightChildX = 6;
        const int ContactX = 8;
        const int Lane = 4;
        const int SurvivorY = 10;
        const float Tolerance = .002f;

        public static void Run()
        {
            Verify(false);
            VerifyNewRocket138();
        }

        public static void RunBaseline() => Verify(true);

        static void VerifyNewRocket138()
        {
            // These before/after fingerprints were captured on the original refill layout.
            var definition = Resources.Load<TextAsset>("HOTR_LegacyLevels400/C03_L138");
            Need(definition, "The recorded Level 138 refill layout is missing.");
            var level = JsonUtility.FromJson<LevelData>(definition.text);
            var checkpoint = JsonUtility.FromJson<BoardCheckpoint>(File.ReadAllText(Path.Combine(Application.dataPath,
                "../../Verification/Campaign/TurtlePowerStrike/SuccessiveRockets138/Level138-BoardBeforeRocketBirth.json")));
            foreach (bool throughBomb in new[] { false, true })
            {
                var board = BoardModel.FromCheckpoint(level, checkpoint);
                var setup = board.Swap(5, 5, 6, 5);
                var birth = setup.steps.SelectMany(step => step.created).Single(piece => piece.id == 479);
                Need(setup.accepted && birth.family == "power" && birth.power == 5 && board.At(4, 5)?.id == birth.id,
                    "The Level 138 setup swap must make the Rocket the next chain will strike.");

                var turn = throughBomb ? board.Tap(3, 5) : board.Tap(4, 3);
                string final = throughBomb ? "975a3c024f415c51" : "6ef865b9a9399f34";
                Need(turn.accepted && CampaignReplayRules.Fingerprint(board) == final,
                    "Level 138 must settle the same board after each Rocket chain.");
                var queue = BoardPlayback.Build(turn.steps, board.Level);
                var phase = queue.Single(step => step.playbackTracks?.Count(track => track.step.powerPlan?.kind == 5) == 3);
                var tracks = phase.playbackTracks.Where(track => track.step.powerPlan != null)
                    .ToDictionary(track => SourceId(track.step));
                var newborn = tracks[birth.id];
                var other = tracks[throughBomb ? 302 : 382];
                Need(newborn.holdFor == 0 && other.holdFor == 0 &&
                    board.Pieces.Values.All(piece => !tracks.ContainsKey(piece.id)),
                    "The chain must retire all sources without holding whole Rocket tracks.");

                if (throughBomb)
                    Need(Near(Ignition(newborn), Ignition(other)),
                        "A Bomb contact shared by two Rockets must launch them together.");
                else
                {
                    var first = tracks[302];
                    float newbornContact = BoardPlayback.TrackTime(first, newborn.step.triggerTime - first.step.triggerTime);
                    float nextContact = BoardPlayback.TrackTime(newborn, other.step.triggerTime - newborn.step.triggerTime);
                    Need(Near(newborn.start, newbornContact) && Near(other.start, nextContact),
                        "A Rocket's activation must start at the incoming sweep contact.");
                }

                Need(queue.Last().kind == "settled" && board.Status == "Playing" &&
                    (board.LegalSwaps().Any() || board.Pieces.Values.Any(piece => piece.family == "power")),
                    "The Level 138 chain must return to a playable board.");
            }
            Debug.Log("PASS_LEVEL138_NEW_ROCKET_CHAIN sequential=1 simultaneous=1");
        }

        static LevelData Definition()
        {
            const int columns = 9;
            const int rows = 11;
            var cells = Enumerable.Range(0, columns * rows).Select(k => new Cell(k % columns, k / columns)).ToArray();
            var obstacles = new[]
            {
                new ObstacleCell { x = 0, y = 7, family = "millcart", hp = 1 },
                new ObstacleCell { x = 0, y = 6, family = "crate", hp = 2 },
                new ObstacleCell { x = ContactX, y = Lane - 1, family = "crate", hp = 2 }
            };
            var powers = new[]
            {
                new OpeningPowerCell { x = 4, y = Lane, kind = 4 },
                new OpeningPowerCell { x = 2, y = Lane, kind = 5 },
                new OpeningPowerCell { x = RightChildX, y = Lane, kind = 4 }
            };
            int[] colors = { 1, 2, 4, 5 };
            return new LevelData
            {
                id = "C02_L051", globalLevel = 51, columns = columns, rows = rows,
                tileSeed = 51023, movesProposal = 23, tilePaletteVersion = 1,
                chapterTwoReferenceVersion = 1, turtleRollVersion = 1, millCartCrateSweep = true,
                millCartSweepVersion = 1, anchoredCrates = true, activeColors = colors,
                activeCells = cells, spawnPoints = Array.Empty<Cell>(), initialPowerUps = powers,
                obstacles = obstacles, mossRegrowth = new GrowthRule { enabled = false },
                goals = new[] { new Goal { family = "millcart", count = 1 }, new Goal { family = "crate", count = 2 } },
                // A deeper column forces a visible wait in the right child's lane.
                // The rest of the board still uses the normal reference gravity.
                initialTiles = cells.Where(cell => !obstacles.Any(o => SameCell(o, cell)) &&
                    !powers.Any(power => SameCell(power, cell)) &&
                    !(cell.x == ContactX && cell.y > Lane && cell.y < SurvivorY))
                    .Select(cell => new GemCell { x = cell.x, y = cell.y, color = colors[(cell.x + 2 * cell.y) % colors.Length] })
                    .ToArray()
            };
        }

        static bool SameCell(Cell left, Cell right) => left.x == right.x && left.y == right.y;

        static void Verify(bool baseline)
        {
            var board = new BoardModel(Definition());
            int survivorId = board.At(ContactX, SurvivorY).id;
            int parentId = board.At(4, Lane).id;
            int leftId = board.At(2, Lane).id;
            int rightId = board.At(RightChildX, Lane).id;
            var turn = board.Tap(4, Lane);
            Need(turn.accepted && board.Turn == 1 && board.Moves == board.Level.movesProposal - 1,
                "The Rocket chain should be an accepted single player move.");
            var rawPowers = turn.steps.Where(step => step.kind == "power").ToArray();
            Need(rawPowers.Select(SourceId).SequenceEqual(new[] { parentId, leftId, rightId }),
                "The three authored Rockets should activate once and in the parent and sibling order.");
            Need(rawPowers.Skip(1).All(step => step.triggerOriginId == parentId) &&
                Near(rawPowers[1].triggerTime, rawPowers[2].triggerTime),
                "The two Rockets should share the same contact from the first Rocket.");
            int parentIndex = turn.steps.IndexOf(rawPowers[0]);
            int childIndex = turn.steps.IndexOf(rawPowers[1]);
            Need(turn.steps.Skip(parentIndex + 1).Take(childIndex - parentIndex - 1)
                .Any(step => step.kind == "gravity" && step.motion.Any(move => move.id == survivorId)),
                "The survivor should actually move between the parent and continuing Rockets.");
            Need(rawPowers[2].removed.Any(removal => removal.piece.id == survivorId && removal.cause == "power"),
                "The right Rocket should hit the survivor that refilled its lane.");
            Need(board.Status == "Playing" && !board.Pieces.Values.Any(p => p.id == parentId || p.id == leftId || p.id == rightId),
                "The board should settle and retire all three activated sources.");
            string rawTurn = JsonUtility.ToJson(turn);
            string settled = CampaignReplayRules.Fingerprint(board);

            var queue = BoardPlayback.Build(turn.steps, board.Level);
            var phase = queue.Single(step => step.playbackTracks?.Count(track => track.step.powerPlan != null) == 3);
            var parent = phase.playbackTracks.Single(track => SourceId(track.step) == parentId);
            var left = phase.playbackTracks.Single(track => SourceId(track.step) == leftId);
            var right = phase.playbackTracks.Single(track => SourceId(track.step) == rightId);
            // Read the displayed removal clock, which can differ from the model clock.
            var hit = right.Shown.removed.Single(removal => removal.piece.id == survivorId);
            float contact = BoardPlayback.TrackTime(right, hit.time);
            var route = phase.motion.Single(move => move.id == survivorId);
            float landed = route.delay + route.seconds;
            TileFall.Position(route, contact, out float x, out float y);
            Need(landed <= contact + Tolerance && Near(x, ContactX) && Near(y, Lane),
                "The right Rocket's hit must occur after the actual survivor reaches its lane.");
            float ignition = Ignition(right);
            float naturalHit = ignition + right.step.powerPlan.TileAt(ContactX, Lane).hit - right.step.powerPlan.primary;
            float payloadWait = contact - naturalHit;
            Need(payloadWait > .035f, "The fixture must exercise a meaningful delayed payload.");

            var view = new BoardPresentation { columns = board.Level.columns, rows = board.Level.rows, TurtleRoll51 = true };
            view.Add(phase, 0);
            float toward, away;
            if (baseline)
            {
                var first = RocketHeads(view, phase, naturalHit + payloadWait * .25f);
                var second = RocketHeads(view, phase, naturalHit + payloadWait * .75f);
                toward = second[1] - first[1];
                away = first[0] - second[0];
                Need(right.holdFor > .035f && first[1] < ContactX &&
                    Near(toward, 0) && Near(away, 0),
                    $"The build 398 phase-wide hold should freeze both Rocket heads. hold={right.holdFor:F4}, toward={toward:F4}, away={away:F4}");
            }
            else
            {
                float sharedContact = BoardPlayback.TrackTime(parent, right.step.triggerTime - parent.step.triggerTime);
                Need(Near(ignition, Ignition(left)) && ignition >= sharedContact - Tolerance,
                    "Simultaneous sibling launches must survive the independent lane delay.");
                Need(right.holdFor < Tolerance, "Waiting for one lane must leave the Rocket's activation clock running.");
                var dependent = new BoardPresentation { columns = board.Level.columns, rows = board.Level.rows, TurtleRoll51 = true };
                dependent.history.Add(view.history.Single(entry => ReferenceEquals(entry.step, right.Shown)));
                var flight = right.step.powerPlan.effects.Single(effect => effect.clip == "Flight" && effect.vx > 0);
                float approach = .5f / flight.vx;
                float gap = naturalHit - approach;
                float AwayPosition(float sample)
                {
                    var draws = dependent.Sample(phase, phase.before, sample, 0);
                    var body = draws.Where(d => d.key == "Flight" && d.alpha > .1f).ToArray();
                    var exhaust = draws.Where(d => d.key == "Jet" && d.alpha > .1f).ToArray();
                    Need(body.Length == 1 && exhaust.Length == 1 && body[0].x < RightChildX &&
                        Near(body[0].x, exhaust[0].x), "Only the clear lane's Rocket head and exhaust may remain visible during clearance.");
                    return body[0].x;
                }
                away = AwayPosition(gap + payloadWait * .25f) - AwayPosition(gap + payloadWait * .75f);
                Need(Near(away, flight.vx * payloadWait * .5f), "The clear lane must travel at its authored speed.");

                float TowardPosition(float sample)
                {
                    var draws = dependent.Sample(phase, phase.before, sample, 0);
                    var body = draws.Single(d => d.key == "Flight" && d.x > RightChildX && d.alpha > .1f);
                    var exhaust = draws.Single(d => d.key == "Jet" && d.x > RightChildX && d.alpha > .1f);
                    Need(Near(body.x, exhaust.x), "The resumed Rocket head and exhaust must travel together.");
                    return body.x;
                }
                toward = TowardPosition(contact - approach * .25f) - TowardPosition(contact - approach * .75f);
                Need(Near(toward, .25f), $"The resumed Rocket must travel at its authored speed. moved={toward:F4}");

                float impactSample = contact + .0005f;
                Need(Math.Abs(TowardPosition(impactSample) - ContactX) < .02f &&
                    dependent.Sample(phase, phase.before, impactSample, 0).Any(d => d.key == "Contact" &&
                        Near(d.x, ContactX) && Near(d.y, Lane) && d.alpha > .1f),
                    "The resumed head and the impact effect must reach the reserved tile together.");
            }

            Need(queue.All(step => step.duration >= 0 && !float.IsInfinity(step.duration)) &&
                queue.Last().kind == "settled" && phase.duration >= contact - Tolerance,
                "The chain should own its visible hits and finish its playback queue.");
            float settledAt = queue.SkipWhile(step => !ReferenceEquals(step, phase)).Sum(step => step.duration);
            view.PruneHistory(settledAt);
            var idle = view.Sample(null, queue.Last().after, settledAt, 0);
            Need(!idle.Any(draw => draw.key == "Flight" || draw.key == "Charge" || draw.key == "Ignition"),
                "The consumed Rockets must leave no active playback draws after settlement.");
            var detached = BoardPlayback.BuildDetached(turn.steps, PlaybackPreparationJob79.CaptureGeometry(board.Level), false);
            var detachedRight = detached.SelectMany(step => step.playbackTracks ?? new List<PlaybackTrack>())
                .Single(track => SourceId(track.step) == rightId);
            Need(Near(ignition, Ignition(detachedRight)) && Near(contact,
                    BoardPlayback.TrackTime(detachedRight, detachedRight.Shown.removed.Single(removal => removal.piece.id == survivorId).time)),
                "Detached preparation should preserve the same source and payload timing.");
            Need(rawTurn == JsonUtility.ToJson(turn) && settled == CampaignReplayRules.Fingerprint(board),
                "Playback should leave the model receipt and settled checkpoint untouched.");
            Debug.Log($"PASS_SUCCESSIVE_ROCKET_PLAYBACK baseline={baseline} launch={ignition:F4} " +
                $"land={landed:F4} hit={contact:F4} payloadWait={payloadWait:F4} toward={toward:F4} away={away:F4}");
        }

        static int SourceId(BoardStep step) => step.powerSourceSnapshot?.id ??
            step.removed.FirstOrDefault(removal => removal.cause == "source")?.piece.id ?? 0;
        static float Ignition(PlaybackTrack track) => BoardPlayback.TrackTime(track,
            track.step.powerPlan.effects.First(effect => effect.clip == "Ignition").start);

        static float[] RocketHeads(BoardPresentation view, BoardStep phase, float age)
        {
            var heads = view.Sample(phase, phase.before, age, 0)
                .Where(draw => draw.key == "Flight" && draw.atlas == 9 && draw.alpha > 0)
                .Select(draw => draw.x).OrderBy(position => position).ToArray();
            Need(heads.Length == 2, $"Expected both horizontal heads from the dependent Rocket at {age:F4}, found {heads.Length}.");
            return heads;
        }

        static bool Near(float left, float right) => Math.Abs(left - right) < Tolerance;
        static void Need(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
