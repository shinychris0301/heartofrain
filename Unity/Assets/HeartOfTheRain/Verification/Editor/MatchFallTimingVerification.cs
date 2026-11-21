#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using Motion = HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification
{
    public static class MatchFallTimingVerification
    {
        const float Tolerance = .0005f;
        const string OutputVariable = "HOTR_MATCH_FALL_TIMING_OUTPUT";

        [Serializable]
        sealed class Report
        {
            public string status, error;
            public string scope = "Unity model, detached playback planner and sampled board presentation. Android frame timing requires a device run.";
            public int checks, cascadeSeed, cascadeMatches;
            public int campaignBoards, campaignSwaps, campaignMatchPhases, campaignPowerTaps, campaignOpeningActions;
            public int campaignAuthoredTaps, campaignPowerOnlyBoards;
            public int campaignThreeTilePhases, campaignFourTilePhases, campaignLargerMatchPhases, campaignSeekerBirths;
            public float threeTileContact, threeTileFall, fourTileContact, fourTileFall;
            public float fiveTileContact, fiveTileFall;
            public float independentFall, cabinetAnchorFall, cabinetMemberFall, extendedDuration;
        }

        public static void Run()
        {
            var output = Environment.GetEnvironmentVariable(OutputVariable);
            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException("Set " + OutputVariable + " to the report directory.");

            var report = new Report();
            void Check(bool success, string description)
            {
                report.checks++;
                if (!success) throw new InvalidOperationException(description);
            }

            try
            {
                VerifyMatch(3, Check, out report.threeTileContact, out report.threeTileFall);
                VerifyMatch(4, Check, out report.fourTileContact, out report.fourTileFall);
                VerifyMatch(5, Check, out report.fiveTileContact, out report.fiveTileFall);
                VerifyCascade(report, Check);
                VerifyAuthoredDestruction(Check);
                VerifyExtendedMatch(report, Check);
                VerifyCampaign(report, Check);
                report.status = "PASS_MATCH_FALL_TIMING";
            }
            catch (Exception error)
            {
                report.status = "FAIL_MATCH_FALL_TIMING";
                report.error = error.ToString();
            }

            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output, "MatchFallTiming.json"), JsonUtility.ToJson(report, true));
            Debug.Log(report.status + " " + report.error);
            EditorApplication.Exit(report.error == null ? 0 : 1);
        }

        static LevelData MatchFixture(int length)
        {
            var colors = new[] { 1, 2, 4, 5 };
            var cells = Rectangle(9, 9);
            var tiles = cells.Select(c => new GemCell { x = c.x, y = c.y, color = colors[(c.x + c.y) % colors.Length] }).ToArray();
            GemCell At(int x, int y) => tiles[y * 9 + x];
            int sourceX = MatchSourceX(length);
            At(1, 3).color = 2;
            for (int x = 2; x < 2 + length; x++)
                if (x != sourceX) At(x, 3).color = 1;
            if (length == 3) At(5, 3).color = 5;
            At(sourceX, 4).color = 1;

            return new LevelData
            {
                id = "verification-match-fall",
                globalLevel = 1,
                tilePaletteVersion = 1,
                columns = 9,
                rows = 9,
                movesProposal = 20,
                tileSeed = 17,
                activeCells = cells,
                activeColors = colors,
                spawnPoints = cells.Where(c => c.y == 8).ToArray(),
                initialTiles = tiles.Where(t => t.x != 0 || t.y != 0).ToArray(),
                obstacles = new[] { new ObstacleCell { family = "crate", hp = 1, x = 0, y = 0 } },
                goals = new[] { new Goal { family = "crate", count = 1 } }
            };
        }

        static void VerifyMatch(int length, Action<bool, string> check, out float contact, out float fall)
        {
            var board = new BoardModel(MatchFixture(length));
            int sourceX = MatchSourceX(length);
            var turn = board.Swap(sourceX, 4, sourceX, 3);
            check(turn.accepted, length + "-tile swap is accepted");
            var match = turn.steps.First(s => s.kind == "match");
            var removed = match.removed.Where(r => r.cause == "match").ToArray();
            check(removed.Length + match.created.Count == length, "Fixture matches exactly " + length + " tiles");
            int expectedPower = length == 4 ? 5 : 7;
            check(length == 3 ? match.created.Count == 0 : match.created.Count == 1 && match.created[0].power == expectedPower,
                "Straight " + length + "-tile match creates its expected power-up");
            var scheduled = Schedule(board, turn, check).First(s => ContainsMatch(s, match));
            contact = removed[0].time;
            var falling = scheduled.motion.Where(m => !m.spawned).OrderBy(m => m.delay).First();
            fall = falling.delay;
            check(Math.Abs(fall - contact) < Tolerance, length + "-tile refill starts at match contact");
            var cues = FeedbackPlan.Build(scheduled).Where(cue => cue.id == "tile_match").ToArray();
            check(cues.Length == 1 && Math.Abs(cues[0].time - contact) < Tolerance,
                "Match sound shares the same contact as debris and refill");

            var view = new BoardPresentation { columns = board.Level.columns, rows = board.Level.rows };
            view.Add(scheduled, 0);
            var before = view.Sample(scheduled, scheduled.before, contact - .001f, 0);
            var after = view.Sample(scheduled, scheduled.before, contact + .001f, 0);
            bool HasBody(IEnumerable<DrawSprite> draws, int id) => draws.Any(d => d.bank == "body" && d.pieceId == id);
            bool HasDebris(IEnumerable<DrawSprite> draws) => draws.Any(d => d.key == "Tile_Leaf_Break" && d.alpha > 0);
            check(removed.All(r => HasBody(before, r.piece.id)), "Matched bodies remain until contact");
            check(removed.All(r => !HasBody(after, r.piece.id)), "Matched bodies retire at contact");
            check(!HasDebris(before) && HasDebris(after), "Tile debris begins at the same contact");
            var nextFrame = view.Sample(scheduled, scheduled.before, fall + 1f / 60, 0);
            var mover = nextFrame.Single(d => d.bank == "body" && d.pieceId == falling.id);
            check(mover.y < falling.fromY - Tolerance && nextFrame.Any(d => d.key == "Tile_Leaf_Break"),
                "A visible falling tile moves within one 60 Hz interval while debris still plays");
            if (match.created.Count > 0)
            {
                var created = match.created[0];
                check(nextFrame.Any(d => d.bank == "originalPower" && d.pieceId == created.id &&
                    d.key == BoardPresentation.CreationClip(BoardPresentation.PowerAtlas(created.power))),
                    "The power-up creation pose remains visible during the refill");
            }
        }

        static void VerifyCascade(Report report, Action<bool, string> check)
        {
            var definition = MatchFixture(3);
            for (uint seed = 1; seed <= 40; seed++)
            {
                var board = new BoardModel(definition, seed);
                var turn = board.Swap(3, 4, 3, 3);
                if (!turn.accepted) continue;
                var matches = turn.steps.Where(s => s.kind == "match").ToArray();
                if (matches.Length < 2) continue;
                var compiled = Schedule(board, turn, check);
                int previous = -1;
                foreach (var match in matches)
                {
                    int index = compiled.FindIndex(s => ContainsMatch(s, match) || ReferenceEquals(s.before, match.before) && s.kind == "match");
                    check(index > previous, "Cascade retains each match in model order");
                    previous = index;
                }
                report.cascadeSeed = (int)seed;
                report.cascadeMatches = matches.Length;
                break;
            }
            check(report.cascadeMatches >= 2, "At least one seed exercises a real recurring cascade");
        }

        static void VerifyAuthoredDestruction(Action<bool, string> check)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HeartOfTheRain/M47/Data/Levels/C01_L001.json");
            check(asset != null, "Authored Level 1 is available");
            var board = new BoardModel(JsonUtility.FromJson<LevelData>(asset.text));
            var turn = board.Swap(5, 6, 5, 5);
            check(turn.accepted && board.Goals["crate"] == 42, "Live Level 1 opening removes the expected three crates");
            var match = turn.steps.First(s => s.kind == "match");
            var phase = Schedule(board, turn, check).First(s => ContainsMatch(s, match));
            check(phase.removed.Count(r => r.piece.family == "crate" && r.cause == "obstacle") == 3,
                "The refill retains all three authored crate destruction cues");
        }

        static void VerifyExtendedMatch(Report report, Action<bool, string> check)
        {
            const float contact = .05f;
            const float reaction = 1.30f;
            var gem = Gem(1, 0, 0);
            var cabinet = new Piece { id = 10, ownerId = 10, x = 2, y = 0, family = "cabinet", hp = 1 };
            var member = new Piece { id = 11, ownerId = 10, x = 3, y = 0, family = "cabinet", hp = 1 };
            var top = new Piece { id = 12, ownerId = 10, x = 2, y = 1, family = "cabinet", hp = 1 };
            var topMember = new Piece { id = 13, ownerId = 10, x = 3, y = 1, family = "cabinet", hp = 1 };
            var free = Gem(2, 0, 1);
            var overAnchor = Gem(3, 2, 2);
            var overMember = Gem(4, 3, 2);
            var match = new BoardStep
            {
                kind = "match", duration = reaction,
                before = Snapshot(gem, cabinet, member, top, topMember, free, overAnchor, overMember),
                after = Snapshot(free, overAnchor, overMember)
            };
            match.removed.Add(new Removed { piece = gem, cause = "match", time = contact });
            match.removed.Add(new Removed { piece = cabinet, cause = "obstacle", time = contact });
            match.damage.Add(new Damage { id = cabinet.id, x = cabinet.x, y = cabinet.y, family = cabinet.family, beforeHP = 1, afterHP = 0, time = contact });
            var gravity = new BoardStep
            {
                kind = "gravity", before = match.after,
                after = Snapshot(Gem(2, 0, 0), Gem(3, 2, 0), Gem(4, 3, 0))
            };
            foreach (var moving in match.after.pieces)
                gravity.motion.Add(new Motion { id = moving.id, fromX = moving.x, fromY = moving.y, toX = moving.x, toY = 0 });
            var geometry = new LevelData { columns = 4, rows = 3, activeCells = Rectangle(4, 3) };

            var schedule = BoardPlayback.BuildDetached(new[] { match, gravity }, geometry, false);
            check(schedule.Count == 1 && ContainsMatch(schedule[0], match), "A long reaction shares the phase with its immediate refill");
            var combined = schedule[0];
            report.independentFall = combined.motion.Single(m => m.id == free.id).delay;
            report.cabinetAnchorFall = combined.motion.Single(m => m.id == overAnchor.id).delay;
            report.cabinetMemberFall = combined.motion.Single(m => m.id == overMember.id).delay;
            report.extendedDuration = combined.duration;
            check(Math.Abs(report.independentFall - contact) < Tolerance, "Unrelated lane falls at its match contact during a long reaction");
            check(report.cabinetAnchorFall >= contact + .8f - Tolerance && report.cabinetMemberFall >= contact + .8f - Tolerance,
                "Routes through the entire cabinet footprint wait for physical clearance");
            check(combined.duration >= reaction - Tolerance, "Extended reaction has time to complete before the next phase");

            var power = new BoardStep { kind = "power", before = match.after, after = match.after };
            var separated = BoardPlayback.BuildDetached(new[] { match, power, gravity }, geometry, false);
            check(separated.Count == 2 && separated[0].kind == "match" && separated[0].motion.Count == 0 &&
                separated[0].duration >= reaction - Tolerance && separated[1].motion.Count == 3,
                "An intervening power phase keeps its own gravity and the previous reaction keeps its duration");
        }

        static List<BoardStep> Schedule(BoardModel board, TurnResult turn, Action<bool, string> check)
        {
            string raw = JsonUtility.ToJson(turn);
            string final = JsonUtility.ToJson(board.Snapshot());
            var schedule = BoardPlayback.BuildDetached(turn.steps, board.Level, false);
            check(raw == JsonUtility.ToJson(turn), "Playback keeps raw turn unchanged");
            check(final == JsonUtility.ToJson(board.Snapshot()) && final == JsonUtility.ToJson(schedule.Last().after),
                "Playback keeps the settled model and snapshot unchanged");
            board.Validate();
            return schedule;
        }

        static void VerifyCampaign(Report report, Action<bool, string> check)
        {
            var assets = AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
            check(assets != null && assets.levels.Length == 50, "All 50 bundled campaign definitions are available");
            var powers = new[] { 4, 5, 7, 11, 16, 21 };
            foreach (var asset in assets.levels)
            {
                var board = new BoardModel(JsonUtility.FromJson<LevelData>(asset.text));
                string level = "Level " + board.Level.globalLevel + ": ";
                void Check(bool ok, string why) => check(ok, level + why);
                board.ValidateCampaignOpening();
                while (TryOpeningAction(board, out var opening))
                {
                    Check(opening.accepted, "Authored tutorial action accepted (" + opening.reason + ")");
                    InspectCampaignAction(board, opening, report, Check);
                    report.campaignOpeningActions++;
                }

                var ready = board.Checkpoint();
                var swaps = board.LegalSwaps();
                var swap = swaps.FirstOrDefault(s => s.All(c => board.At(c.x, c.y).family == "gem")) ?? swaps.FirstOrDefault();
                TurnResult result;
                if (swap != null)
                {
                    result = board.Swap(swap[0].x, swap[0].y, swap[1].x, swap[1].y);
                    report.campaignSwaps++;
                }
                else
                {
                    var starter = board.Pieces.Values.FirstOrDefault(p => p.family == "power");
                    Check(starter != null, "An authored power is available when the player has no swap");
                    result = board.Tap(starter.x, starter.y);
                    report.campaignAuthoredTaps++;
                }
                Check(result.accepted, "Player action accepted (" + result.reason + ")");
                InspectCampaignAction(board, result, report, Check);

                if (!ready.board.pieces.Any(p => p.family == "gem"))
                {
                    report.campaignPowerOnlyBoards++;
                    ready = board.Checkpoint();
                }
                if (ready.board.status == "Playing" && ready.board.pieces.Any(p => p.family == "gem"))
                {
                    foreach (int power in powers)
                    {
                        var sample = BoardModel.FromCheckpoint(board.Level, ready);
                        var gem = sample.Pieces.Values.First(p => p.family == "gem");
                        Check(sample.InjectReviewPower(gem.x, gem.y, power), "Install verification power " + power);
                        var tap = sample.Tap(gem.x, gem.y);
                        Check(tap.accepted, "Power " + power + " activates (" + tap.reason + ")");
                        InspectCampaignAction(sample, tap, report, Check);
                        report.campaignPowerTaps++;
                    }
                }
                report.campaignBoards++;
            }
        }

        static bool TryOpeningAction(BoardModel board, out TurnResult action)
        {
            var definition = board.Level;
            if (board.OpeningHammerPending) action = board.Tap(definition.freeOpeningHammerX, definition.freeOpeningHammerY);
            else if (board.OpeningRamPending) action = board.UseFreeOpeningRam();
            else if (board.OpeningAxePending) action = board.UseFreeOpeningAxe();
            else if (board.OpeningAtlasPending) action = board.UseFreeOpeningAtlas();
            else if (board.LaserOpeningPending442)
            {
                var swap = board.LegalSwaps().First(s => board.IsLaserOpeningSwap442(s[0].x, s[0].y, s[1].x, s[1].y));
                action = board.Swap(swap[0].x, swap[0].y, swap[1].x, swap[1].y);
            }
            else action = null;
            return action != null;
        }

        static void InspectCampaignAction(BoardModel board, TurnResult turn, Report report, Action<bool, string> check)
        {
            var queue = Schedule(board, turn, check);
            foreach (var phase in queue)
            {
                check(phase.duration > 0 && !float.IsNaN(phase.duration) && !float.IsInfinity(phase.duration),
                    "Positive finite playback duration for " + phase.kind);
            }
            for (int i = 0; i + 1 < turn.steps.Count; i++)
            {
                var match = turn.steps[i];
                if (match.kind != "match" || turn.steps[i + 1].kind != "gravity") continue;
                check(queue.Count(phase => ContainsMatch(phase, match)) == 1,
                    "Match and following gravity keep their visual contact in one playback phase");
                report.campaignMatchPhases++;
                int count = match.removed.Count(r => r.cause == "match") + match.created.Count;
                if (count == 3) report.campaignThreeTilePhases++;
                else if (count == 4) report.campaignFourTilePhases++;
                else if (count > 4) report.campaignLargerMatchPhases++;
                report.campaignSeekerBirths += match.created.Count(p => p.power == 11 || p.power == 16);
            }
        }

        static bool ContainsMatch(BoardStep phase, BoardStep match) => phase.playbackTracks != null &&
            phase.playbackTracks.Any(track => ReferenceEquals(track.step, match));

        static int MatchSourceX(int length) => length == 5 ? 4 : 3;

        static Cell[] Rectangle(int width, int height) => Enumerable.Range(0, width * height)
            .Select(i => new Cell(i % width, i / width)).ToArray();

        static Piece Gem(int id, int x, int y) => new Piece { id = id, x = x, y = y, family = "gem", color = 1 };

        static BoardSnapshot Snapshot(params Piece[] pieces) => new BoardSnapshot
        {
            pieces = pieces,
            goals = Array.Empty<Goal>(),
            coveredFloorCells = Array.Empty<Cell>(),
            status = "Playing"
        };
    }
}
#endif
