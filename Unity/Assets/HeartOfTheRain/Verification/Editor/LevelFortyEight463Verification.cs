#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class LevelFortyEight463Verification {
        [Serializable] sealed class Report {
            public string status = "FAIL_LEVEL48_NATIVE463", error = "";
            public int checks, trials, movesUsed, movesLeft, firstEmeralds, firstViolets, firstFloor;
            public int firstSections, firstSleeves, sleeves, sections, emeralds, violets, floor, spawns;
            public int movesWithVacanciesBeforeRelease, maxPreReleaseVacancies, centerSideFeeds, finalVacancies;
            public ReplayMove[] path;
        }

        static Report report;

        static void Check(bool valid, string reason) {
            report.checks++;
            if(!valid) throw new InvalidOperationException(reason);
        }

        static Piece Pillar(BoardModel board) => board.Pieces.Values.SingleOrDefault(p => p.family == "emerald" && p.IsAnchor);

        static void Checkpoint(BoardModel board) {
            board.Validate();
            var saved = board.Checkpoint();
            var restored = BoardModel.FromCheckpoint(board.Level, saved).Checkpoint();
            Check(JsonUtility.ToJson(saved) == JsonUtility.ToJson(restored),
                "Checkpoint preserves the board, objectives, casing phase, coverage and RNG");
        }

        static void CheckOpening(M46Assets assets, LevelData level) {
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            Check(level.globalLevel == 48 && level.columns == 9 && level.rows == 11 &&
                board.Active.Count == 99 && board.Pieces.Count == 99, "Original full 9 by 11 opening");
            Check(board.Moves == 22 && board.Goals["emerald"] == 1 && board.Goals["violet"] == 56 &&
                board.Goals["floor"] == 89, "Opening move budget and three objectives");
            Check(level.initialTiles.Length == 32 && level.initialPowerUps.Length == 0 &&
                board.Pieces.Values.All(p => p.family != "power") && board.LegalSwaps().Count > 0,
                "Playable ordinary-tile opening without starting power-ups");
            Check(level.floorTransportVersion == 3 && !level.soilMode && !level.refillBelowFixedObstacles,
                "Timed spreading floor and top-entry refill");
            Check(ConnectedGrassBed413.EnabledFor(level), "Current Level 48 uses the approved joined grass artwork");
            var pillar = Pillar(board);
            Check(level.emeraldSleeveLayers == 1 && pillar != null && pillar.hp == 11 &&
                pillar.coverHP == 1 && pillar.reverse && !pillar.horizontal && pillar.x == 4 &&
                pillar.y == 10, "One covered pillar extends down from the fixed upper anchor");
            Check(board.CoveredFloor.SetEquals(Enumerable.Range(1, 10).Select(y => board.Key(4, y))) &&
                board.CoveredFloor.All(k => board.Pieces[k].ownerId == pillar.id),
                "All ten coverage seeds start concealed beneath the pillar");
            Checkpoint(board);

            foreach(string folder in new[] { "HOTR_LegacyLevels463", "HOTR_LegacyLevels364" }) {
                var archived = Resources.Load<TextAsset>(folder + "/C01_L048");
                Check(archived != null, "Packaged previous Level 48 definition: " + folder);
                string hash = ProfileJson.Hash(archived.text);
                var prior = VersionedLevel117.Resolve(assets, 48, hash);
                var graphics = VersionedLevel117.ResolveGraphics(assets, 48, hash);
                Check(JsonUtility.ToJson(prior) == JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(archived.text)),
                    "Exact saved definition round-trips: " + folder);
                bool exactFormerBoard = folder == "HOTR_LegacyLevels463";
                Check(exactFormerBoard ? prior.rows == 11 && prior.refillBelowFixedObstacles &&
                    prior.emeraldSleeveLayers == 0 && graphics == null : prior.rows == 9 && graphics != null,
                    "Previously saved layout and graphics still resolve: " + folder);
                Check(!ConnectedGrassBed413.EnabledFor(prior), "Archived Level 48 retains its original grass presentation: " + folder);
                Checkpoint(new BoardModel(prior));
            }
        }

        static void CheckPillarContacts(LevelData level) {
            var board = new BoardModel(level);
            int owner = Pillar(board).id;
            var hit = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(hit != null, "Board contact method is available");
            var coverStep = new BoardStep { kind = "match", duration = .28f, before = board.Snapshot() };
            foreach(var member in board.Pieces.Values.Where(p => p.ownerId == owner).ToArray())
                hit.Invoke(board, new object[] { member, coverStep, .05f, "same-contact", true, -1 });
            coverStep.after = board.Snapshot();
            var cover = coverStep.damage.Single();
            Check(cover.beforeCoverHP == 1 && cover.afterCoverHP == 0 && cover.beforeHP == 11 &&
                cover.afterHP == 11 && board.At(4, 0)?.ownerId == owner && board.Goals["emerald"] == 1,
                "The first contact removes the casing once and leaves the full core");
            Checkpoint(board);

            Check(EmeraldColumnVisual417.EnabledVertical421(level), "Revised board selects the covered pillar artwork");
            var view = new BoardPresentation {
                columns = level.columns, rows = level.rows, EmeraldVertical421 = true, EmeraldSingleSleeve = true
            };
            CheckPose(view.Sample(null, coverStep.before, 0, 0), owner, hasSleeve: true);
            CheckPose(view.Sample(null, coverStep.after, 0, 0), owner, hasSleeve: false);

            for(int row = 0; row < level.rows; row++) {
                var step = new BoardStep { kind = "match", duration = .28f, before = board.Snapshot() };
                hit.Invoke(board, new object[] { board.At(4, row), step, .05f, "section-" + row, true, -1 });
                step.after = board.Snapshot();
                Check(board.At(4, row) == null, "The section releases from the lower tip");
                if(row < level.rows - 1) {
                    var anchor = board.At(4, 10);
                    Check(anchor.id == owner && anchor.hp == 10 - row && board.Goals["emerald"] == 1,
                        "The upper anchor stays in place while the core shortens");
                    CheckPose(view.Sample(null, step.after, 0, 0), owner, hasSleeve: false);
                } else {
                    Check(Pillar(board) == null && board.Goals["emerald"] == 0,
                        "Only complete pillar removal satisfies the Emerald objective");
                }
                Checkpoint(board);
            }
        }

        static void CheckPose(IEnumerable<DrawSprite> draws, int owner, bool hasSleeve) {
            var pillar = draws.Where(d => d.pieceId == owner && EmeraldColumnVisual417.MeshKey(d.key)).ToArray();
            Check(pillar.Count(d => d.key == "emeraldBase417") == 1 &&
                pillar.Count(d => d.key == "emeraldSleeve419") == (hasSleeve ? 1 : 0) &&
                pillar.Count(d => d.key == "emeraldRod417") == 1, "Pillar pose has the expected core, cap and casing");
            if(hasSleeve)
                Check(pillar.Single(d => d.key == "emeraldSleeve419").atlas == 2, "Opening casing selects intact purple art");
            Check(pillar.All(d => d.masked && d.x - d.sx / 2 >= 3.499f && d.x + d.sx / 2 <= 4.501f &&
                d.y - d.sy / 2 >= -.501f && d.y + d.sy / 2 <= 10.501f),
                "Every static pillar component fits its masked center column");
        }

        static void CheckGrassDebris(LevelData level, TurnResult turn) {
            var firstHit = turn.steps.First(step => step.damage.Any(hit => hit.family == "violet"));
            var contact = firstHit.damage.First(hit => hit.family == "violet").time;
            var view = new BoardPresentation {
                columns = level.columns, rows = level.rows, GrassViolets413 = ConnectedGrassBed413.EnabledFor(level)
            };
            view.Add(firstHit, 0);
            var draws = view.Sample(null, firstHit.after, contact + .2f, 0);
            Check(draws.Any(draw => draw.key == "grassLeaf413" && draw.masked) &&
                draws.All(draw => draw.key != "violetPetals324"), "Destroyed beds scatter approved leaves");
        }

        static TurnResult Apply(BoardModel board, ReplayMove move) => move.kind == "tap"
            ? board.Tap(move.ax, move.ay)
            : board.Swap(move.ax, move.ay, move.bx, move.by);

        static IEnumerable<ReplayMove> Choices(BoardModel board) {
            foreach(var pair in board.LegalSwaps())
                yield return new ReplayMove { kind = "swap", ax = pair[0].x, ay = pair[0].y, bx = pair[1].x, by = pair[1].y };
            foreach(var power in board.Pieces.Values.Where(p => p.family == "power"))
                yield return new ReplayMove { kind = "tap", ax = power.x, ay = power.y };
        }

        static List<ReplayMove> FindClear(LevelData level) {
            int leastRemaining = int.MaxValue;
            for(int trial = 0; trial < 128; trial++) {
                report.trials++;
                var random = new System.Random(463048 + trial);
                var board = new BoardModel(level);
                var route = new List<ReplayMove>();
                while(board.Status == "Playing" && route.Count < 22) {
                    var saved = board.Checkpoint();
                    ReplayMove best = null;
                    double bestScore = double.NegativeInfinity;
                    foreach(var move in Choices(board)) {
                        var probe = BoardModel.FromCheckpoint(level, saved);
                        if(!Apply(probe, move).accepted ||
                            (probe.Status != "Playing" && probe.Status != "Won" && probe.Status != "Out of moves"))
                            continue;
                        var anchor = Pillar(probe);
                        double score = -(probe.Goals["violet"] * (trial % 3 == 0 ? 24 : 42)
                            + probe.Goals["floor"] * (trial % 3 == 1 ? 52 : 30)
                            + (anchor?.hp ?? 0) * (trial % 3 == 2 ? 50 : 75)
                            + (anchor?.coverHP ?? 0) * 65 + probe.Goals["emerald"] * 170)
                            + probe.Pieces.Values.Count(p => p.family == "power") * 28
                            + random.NextDouble() * (trial == 0 ? 1 : 105)
                            + (probe.Status == "Won" ? 100000 : 0);
                        if(score > bestScore) { best = move; bestScore = score; }
                    }
                    if(best == null) break;
                    Apply(board, best);
                    route.Add(best);
                }
                leastRemaining = Math.Min(leastRemaining, board.Goals.Values.Sum());
                if(board.Status == "Won") return route;
            }
            throw new InvalidOperationException("No checked route cleared the board in 22 moves. Best remaining objectives: " + leastRemaining);
        }

        static void VerifyClear(LevelData level, List<ReplayMove> route) {
            var board = new BoardModel(level);
            var coverage = new HashSet<int>(board.CoveredFloor);
            foreach(var move in route) {
                var turn = Apply(board, move);
                Check(turn.accepted, "Checked route uses accepted player inputs");
                Checkpoint(board);
                if(report.movesUsed++ == 0) {
                    CheckGrassDebris(level, turn);
                    report.firstEmeralds = board.Goals["emerald"];
                    report.firstViolets = board.Goals["violet"];
                    report.firstFloor = board.Goals["floor"];
                    report.firstSections = Pillar(board)?.hp ?? 0;
                    report.firstSleeves = Pillar(board)?.coverHP ?? 0;
                }
                Check(board.Goals["violet"] == board.Pieces.Values.Count(p => p.family == "violet") &&
                    board.Goals["emerald"] == (Pillar(board) == null ? 0 : 1),
                    "Violet and Emerald counters represent distinct remaining obstacles");
                int vacancies = board.Active.Count - board.Pieces.Count;
                if(board.Goals["emerald"] > 0 && vacancies > 0) {
                    Check(board.Active.Where(k => !board.Pieces.ContainsKey(k)).All(k => k % level.columns == 4),
                        "Covered Violet lanes settle fully; only the pillar can temporarily seal a center vacancy");
                    report.movesWithVacanciesBeforeRelease++;
                    report.maxPreReleaseVacancies = Math.Max(report.maxPreReleaseVacancies, vacancies);
                }
                var floorThisMove = new HashSet<int>();
                foreach(var step in turn.steps) {
                    report.sleeves += step.damage.Where(d => d.family == "emerald").Sum(d => d.beforeCoverHP - d.afterCoverHP);
                    report.sections += step.damage.Where(d => d.family == "emerald").Sum(d => d.beforeHP - d.afterHP);
                    report.emeralds += step.removed.Count(p => p.piece.family == "emerald");
                    report.violets += step.removed.Count(p => p.piece.family == "violet");
                    if(step.after.goals.Single(g => g.family == "emerald").count > 0)
                        Check(step.floorChanges.Count == 0, "Floor coverage is gated while the pillar remains");
                    foreach(var change in step.floorChanges) {
                        int cell = board.Key(change.x, change.y);
                        Check(board.Inside(change.x, change.y) && coverage.Add(cell),
                            "Each floor cell is covered exactly once after the gate clears");
                        floorThisMove.Add(cell);
                        report.floor++;
                    }
                    foreach(var motion in step.motion) {
                        if(motion.spawned) {
                            var entry = level.spawnPoints.Single(p => p.x == motion.fromX);
                            Check(motion.fromY > entry.y && board.Inside((int)motion.toX, (int)motion.toY),
                                "Refill is born above the authored entry");
                            report.spawns++;
                        } else if(motion.toX == 4 && motion.fromX != 4 &&
                            step.before.goals.Single(g => g.family == "emerald").count > 0) {
                            report.centerSideFeeds++;
                        }
                    }
                }
                Check(coverage.SetEquals(board.CoveredFloor), "Timed floor events reconcile to settled coverage");
                var visibleCells = BoardPlayback.Build(turn.steps, level)
                    .SelectMany(s => s.floorChanges.Select(c => board.Key(c.x, c.y))).ToArray();
                Check(visibleCells.Length == floorThisMove.Count && floorThisMove.SetEquals(visibleCells),
                    "Playback retains one event for each newly covered cell");
            }
            report.finalVacancies = board.Active.Count - board.Pieces.Count;
            Check(board.Status == "Won" && board.Goals.Values.All(n => n == 0) && report.finalVacancies == 0 &&
                report.sleeves == 1 && report.sections == 11 && report.emeralds == 1 && report.violets == 56 &&
                report.floor == 89 && report.spawns > 0, "All objectives settle once and all 99 cells refill");
            report.movesLeft = board.Moves;
            report.path = route.ToArray();
        }

        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW463_NATIVE_OUTPUT");
            if(string.IsNullOrWhiteSpace(output)) throw new InvalidOperationException("Level 48 report directory is required");
            Directory.CreateDirectory(output);
            report = new Report();
            int exit = 1;
            try {
                var assets = AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var level = JsonUtility.FromJson<LevelData>(assets.levels[47].text);
                CheckOpening(assets, level);
                CheckPillarContacts(level);
                VerifyClear(level, FindClear(level));
                report.status = "PASS_LEVEL48_NATIVE463";
                exit = 0;
            } catch(Exception exception) {
                report.error = exception.ToString();
            }
            File.WriteAllText(Path.Combine(output, "NativeChecks.json"), JsonUtility.ToJson(report, true));
            EditorApplication.Exit(exit);
        }
    }
}
#endif
