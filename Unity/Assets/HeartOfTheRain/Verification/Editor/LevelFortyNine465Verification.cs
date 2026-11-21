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
    public static class LevelFortyNine465Verification {
        [Serializable] sealed class Report {
            public string status, error = "";
            public int checks, trials, movesUsed, movesLeft, firstCrates, firstEggs, firstFloor;
            public int crateHits, crates, eggs, eggMotions, floor, spawns, maxSealedVacancies, finalVacancies;
            public ReplayMove[] path;
        }

        static Report report;
        static readonly MethodInfo Hit = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly string[] GoalOrder = { "crate", "floor", "egg" };

        static void Check(bool valid, string reason) {
            report.checks++;
            if(!valid) throw new InvalidOperationException(reason);
        }

        static void Checkpoint(BoardModel board) {
            board.Validate();
            var saved = board.Checkpoint();
            Check(JsonUtility.ToJson(saved) == JsonUtility.ToJson(BoardModel.FromCheckpoint(board.Level, saved).Checkpoint()),
                "Checkpoint preserves crates, moving eggs, floor coverage, objectives and RNG");
        }

        static BoardPresentation View(LevelData level) => new BoardPresentation {
            columns = level.columns, rows = level.rows, EggScatter453 = true,
            left = -.5f, right = level.columns - .5f, bottom = -.5f
        };

        static void CheckOpening(M46Assets assets, LevelData level, bool archived465) {
            var board = new BoardModel(level);
            board.ValidateCampaignOpening();
            Check(level.globalLevel == 49 && level.columns == 9 && level.rows == 10 &&
                board.Active.Count == 89 && board.Pieces.Count == 87,
                "Ten-row Wellhead Chambers opening has 89 active cells and two empty floor seeds");
            Check(board.Moves == 31 && board.Goals["crate"] == 34 && board.Goals["egg"] == 37 &&
                board.Goals["floor"] == 87 && level.initialTiles.Length == 16 && level.initialPowerUps.Length == 0 &&
                board.Pieces.Values.Count(p => p.family == "crate" && p.hp == 2 && !p.FallsIn(level)) == 34 &&
                board.Pieces.Values.Count(p => p.family == "egg" && p.hp == 1 && p.FallsIn(level) && !p.Swappable) == 37 &&
                board.Pieces.Values.All(p => p.family != "power"),
                "31 moves, 34 anchored reinforced crates, 37 falling eggs and 87 floor targets");
            Check(level.floorTransportVersion == 3 && !level.soilMode && !level.refillBelowFixedObstacles,
                "Contact-timed spreading floor and top-entry refill");
            var seeds = new[] { board.Key(0, 0), board.Key(8, 0) };
            Check(board.CoveredFloor.SetEquals(seeds) && board.Inside(0, 0) && board.Inside(8, 0) &&
                board.At(0, 0) == null && board.At(8, 0) == null,
                "Both bottom corners are open floor seeds without pieces");
            var authoredRows = archived465 ? new[] {
                "TTTETTTET", "TTTETTTTT", "EEEETEEEE", "EEEEEEEEC", "CEEEEEECE",
                "CCEEEECEC", "CCCEEEECC", "CCCECECCC", "CCCCCCCCC", "SCCC-CCCS"
            } : new[] {
                "TTTETETTT", "TTTTETTTT", "EEEETEEEE", "CEEEEEEEC", "CEEEEEEEC",
                "CCEEEEECC", "CCEEEEECC", "CCCCECCCC", "CCCCECCCC", "SCCC-CCCS"
            };
            for(int y = 0; y < level.rows; y++) {
                var row = new string(Enumerable.Range(0, level.columns).Select(x => {
                    if(!board.Inside(x, y)) return '-';
                    var piece = board.At(x, y);
                    if(piece == null) return board.CoveredFloor.Contains(board.Key(x, y)) ? 'S' : '.';
                    return piece.family == "crate" ? 'C' : piece.family == "egg" ? 'E' :
                        piece.family == "gem" && RegularTiles402.Contains(piece.color) ? 'T' : '?';
                }).ToArray());
                Check(row == authoredRows[level.rows - 1 - y], "Original obstacle placement on row " + y);
                if(!archived465) Check(row.SequenceEqual(row.Reverse()), "Mirrored obstacle layout on row " + y);
            }
            if(!archived465) {
                Check(Enumerable.Range(1, 6).All(y => board.At(4, y)?.family == "egg"),
                    "Six contiguous eggs keep the lower center lane free of crates");
                var swaps = board.LegalSwaps();
                Check(swaps.Any(s => s.All(c => c.x < 4 && c.y >= 8)) &&
                    swaps.Any(s => s.All(c => c.x > 4 && c.y >= 8)),
                    "An ordinary opening swap is available in each upper wing");
            }
            var before = JsonUtility.ToJson(board.Checkpoint());
            Check(!board.Inside(4, 0) && !board.Tap(4, 0).accepted &&
                !board.Swap(4, 1, 4, 0).accepted && before == JsonUtility.ToJson(board.Checkpoint()),
                "Taps and swipes into the bottom-center cutout preserve the opening and move budget");
            Check(View(level).DisplayGoalsLive(null, board.Snapshot(), 0).Select(g => g.family).SequenceEqual(GoalOrder),
                "HUD presents crates, floor and eggs in that order");
            Checkpoint(board);

            var folders = archived465
                ? new[] { "HOTR_LegacyLevels465", "HOTR_LegacyLevels464", "HOTR_LegacyLevels365" }
                : new[] { "HOTR_LegacyLevels466", "HOTR_LegacyLevels465", "HOTR_LegacyLevels464", "HOTR_LegacyLevels365" };
            foreach(string folder in folders) {
                var archived = Resources.Load<TextAsset>(folder + "/C01_L049");
                Check(archived != null, "Packaged previous Level 49 definition: " + folder);
                string hash = ProfileJson.Hash(archived.text);
                var prior = VersionedLevel117.Resolve(assets, 49, hash);
                var graphics = VersionedLevel117.ResolveGraphics(assets, 49, hash);
                Check(JsonUtility.ToJson(prior) == JsonUtility.ToJson(JsonUtility.FromJson<LevelData>(archived.text)),
                    "Saved definition restores by exact hash: " + folder);
                if(folder == "HOTR_LegacyLevels466") {
                    var oldBoard = new BoardModel(prior);
                    Check(prior.rows == 10 && oldBoard.Active.Count == 89 && oldBoard.Pieces.Count == 87 &&
                        prior.fallingEggs && !prior.refillBelowFixedObstacles && prior.floorTransportVersion == 3 &&
                        oldBoard.CoveredFloor.Count == 2 && oldBoard.At(4, 1)?.family == "crate" && graphics == null,
                        "Review 465 retains the former crate placement on its exact ten-row board");
                } else if(folder == "HOTR_LegacyLevels465") {
                    var oldBoard = new BoardModel(prior);
                    Check(prior.rows == 11 && oldBoard.Active.Count == 96 && oldBoard.Pieces.Count == 96 &&
                        prior.initialTiles.Length == 25 && prior.fallingEggs && !prior.refillBelowFixedObstacles &&
                        prior.floorTransportVersion == 3 && oldBoard.CoveredFloor.Count == 9 && graphics == null,
                        "Review 464 retains its three cutouts, 25 tiles and nine floor seeds");
                } else if(folder == "HOTR_LegacyLevels464") {
                    Check(prior.rows == 11 && prior.refillBelowFixedObstacles && !prior.fallingEggs &&
                        prior.floorTransportVersion == 0 && graphics == null,
                        "Review 365 retains its static eggs and original floor/refill behavior");
                } else {
                    Check(prior.rows == 9 && graphics != null, "Older draft retains its authored mask and graphics");
                }
                Checkpoint(new BoardModel(prior));
            }
        }

        static void CheckRenderedMask(LevelData level) {
            var board = new BoardModel(level);
            using(var floor = new CoveredFloorVisual255(level)) {
                var mask = floor.Mask.texture;
                Check(mask.width == 606 && mask.height == 670, "Production floor mask uses ten-row geometry");
                var target = RenderTexture.GetTemporary(mask.width, mask.height, 0, RenderTextureFormat.ARGB32);
                var pixels = new Texture2D(mask.width, mask.height, TextureFormat.RGBA32, false);
                var previous = RenderTexture.active;
                try {
                    Graphics.Blit(mask, target);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, mask.width, mask.height), 0, 0);
                    for(int x = 0; x < level.columns; x++)
                    for(int y = 0; y < level.rows; y++)
                        Check((pixels.GetPixel(47 + x * 64, 47 + y * 64).a > .5f) == board.Inside(x, y),
                            "Rendered mask matches the model at " + x + "," + y);
                } finally {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                    UnityEngine.Object.DestroyImmediate(pixels);
                }
            }
        }

        static void CheckObstacleStages(LevelData level) {
            var board = new BoardModel(level);
            var crate = board.At(8, 6);
            Check(Hit != null && crate != null && crate.family == "crate", "Anchored crate contact fixture");
            var step = new BoardStep { kind = "match", duration = 1.25f, before = board.Snapshot() };
            Hit.Invoke(board, new object[] { crate, step, .05f, "first-contact", false, 5 });
            Hit.Invoke(board, new object[] { crate, step, .05f, "first-contact", false, 5 });
            step.after = board.Snapshot();
            Check(crate.hp == 1 && board.At(8, 6) == crate && board.Goals["crate"] == 34 &&
                step.damage.Count == 1 && step.removed.Count == 0,
                "One hit strips reinforcement in place and duplicate contact does not count");
            var view = View(level);
            Check(view.Sample(null, step.before, 0, 0).Any(d => d.pieceId == crate.id && d.key == "crate_2") &&
                view.Sample(null, step.after, 0, 0).Any(d => d.pieceId == crate.id && d.key == "crate_1"),
                "The reinforced and plain crate stages have distinct poses");
            step = new BoardStep { kind = "match", duration = 1.25f, before = board.Snapshot() };
            Hit.Invoke(board, new object[] { crate, step, .05f, "second-contact", true, -1 });
            Check(board.At(8, 6) == null && board.Goals["crate"] == 33 &&
                step.removed.Count(r => r.piece.id == crate.id) == 1, "Second hit clears one crate objective");
            Checkpoint(board);

            var egg = board.At(4, 3);
            Check(egg != null && egg.family == "egg" && egg.FallsIn(level) && !egg.Swappable,
                "Egg can fall but cannot be swapped");
            step = new BoardStep { kind = "match", duration = 1.25f, before = board.Snapshot() };
            Hit.Invoke(board, new object[] { egg, step, .05f, "egg-contact", false, 5 });
            step.after = board.Snapshot();
            Check(board.At(4, 3) == null && board.Goals["egg"] == 36 &&
                step.removed.Count(r => r.piece.id == egg.id) == 1, "One adjacent hit clears and counts one egg");
            view = View(level);
            view.Add(step, 0);
            var early = view.Sample(step, step.before, .17f, 0).Where(IsShell).ToArray();
            var late = view.Sample(step, step.before, .91f, 0).Where(IsShell).ToArray();
            Check(early.Length == 6 && late.Length == 6 && late.All(d => d.masked && d.alpha > 0 && d.alpha < 1) &&
                early.Average(d => d.y) - late.Average(d => d.y) > 2 &&
                early.All(d => Math.Abs(d.angle - late.Single(p => p.key == d.key).angle) > 90),
                "Six independent shell fragments fall, rotate and fade within the board mask");
            Checkpoint(board);
        }

        static bool IsShell(DrawSprite draw) => draw.key.StartsWith("eggShell401_", StringComparison.Ordinal);

        static IEnumerable<ReplayMove> Choices(BoardModel board) {
            foreach(var pair in board.LegalSwaps())
                yield return new ReplayMove { kind = "swap", ax = pair[0].x, ay = pair[0].y, bx = pair[1].x, by = pair[1].y };
            foreach(var power in board.Pieces.Values.Where(p => p.family == "power"))
                yield return new ReplayMove { kind = "tap", ax = power.x, ay = power.y };
        }

        static TurnResult Apply(BoardModel board, ReplayMove move) => move.kind == "tap"
            ? board.Tap(move.ax, move.ay)
            : board.Swap(move.ax, move.ay, move.bx, move.by);

        static bool HasFallingEgg(TurnResult turn) => turn.steps.Any(step =>
            step.motion.Any(m => !m.spawned && m.fromY > m.toY &&
                step.before.pieces.Any(p => p.id == m.id && p.family == "egg")));

        static List<ReplayMove> FindClear(LevelData level, int review) {
            int leastRemaining = int.MaxValue;
            for(int trial = 0; trial < 96; trial++) {
                report.trials++;
                var random = new System.Random(review * 1000 + 49 + trial * 71);
                var board = new BoardModel(level);
                var route = new List<ReplayMove>();
                bool sawFallingEgg = false;
                while(board.Status == "Playing" && route.Count < level.movesProposal) {
                    var saved = board.Checkpoint();
                    ReplayMove best = null;
                    double bestScore = double.NegativeInfinity;
                    foreach(var move in Choices(board)) {
                        var probe = BoardModel.FromCheckpoint(level, saved);
                        var turn = Apply(probe, move);
                        if(!turn.accepted ||
                            (probe.Status != "Playing" && probe.Status != "Won" && probe.Status != "Out of moves"))
                            continue;
                        double score = -(probe.Pieces.Values.Where(p => p.family == "crate").Sum(p => p.hp) * 55
                            + probe.Goals["egg"] * (trial % 3 == 0 ? 50 : 34)
                            + probe.Goals["floor"] * (trial % 3 == 1 ? 62 : 28))
                            + probe.Pieces.Values.Count(p => p.family == "power") * 28
                            + random.NextDouble() * (trial == 0 ? .5 : 100)
                            + (!sawFallingEgg && HasFallingEgg(turn) ? 500 : 0)
                            + (probe.Status == "Won" ? 100000 : 0);
                        if(score > bestScore) { best = move; bestScore = score; }
                    }
                    if(best == null) break;
                    sawFallingEgg |= HasFallingEgg(Apply(board, best));
                    route.Add(best);
                }
                leastRemaining = Math.Min(leastRemaining, board.Goals.Values.Sum());
                if(board.Status == "Won" && board.Pieces.Count == board.Active.Count && sawFallingEgg) return route;
            }
            throw new InvalidOperationException("No full clear with a falling egg within 31 moves. Best remaining objectives: " + leastRemaining);
        }

        static void CheckSettledVacancies(BoardModel board) {
            var vacancies = board.Active.Where(k => !board.Pieces.ContainsKey(k)).ToArray();
            report.maxSealedVacancies = Math.Max(report.maxSealedVacancies, vacancies.Length);
            if(vacancies.Length == 0) return;
            var reached = new HashSet<int>();
            var queue = new Queue<Cell>();
            bool Open(int x, int y) => board.Inside(x, y) && (board.At(x, y)?.FallsIn(board.Level) ?? true);
            void Visit(int x, int y) {
                if(Open(x, y) && reached.Add(board.Key(x, y))) queue.Enqueue(new Cell(x, y));
            }
            foreach(var spawn in board.Level.spawnPoints) Visit(spawn.x, spawn.y);
            while(queue.Count > 0) {
                var p = queue.Dequeue();
                int y = p.y - 1;
                if(!Open(p.x, y)) continue;
                Visit(p.x, y);
                Visit(p.x - 1, y);
                Visit(p.x + 1, y);
            }
            Check(vacancies.All(k => !reached.Contains(k)), "Only pockets sealed from top entry can remain vacant");
        }

        static void CheckPlayback(LevelData level, TurnResult turn, HashSet<int> floorThisMove) {
            var playback = BoardPlayback.Build(turn.steps, level);
            var events = playback.SelectMany(s => s.floorChanges.Select(c => c.y * level.columns + c.x)).ToArray();
            Check(events.Length == floorThisMove.Count && floorThisMove.SetEquals(events),
                "Playback retains every new floor contact exactly once");
            var view = View(level);
            foreach(var step in playback) {
                int opening = step.before.goals.Single(g => g.family == "floor").count;
                var goals = view.DisplayGoalsLive(step, step.before, -.001f);
                Check(goals.Select(g => g.family).SequenceEqual(GoalOrder) && goals[1].count == opening,
                    "Floor HUD stays unchanged before its timed contacts");
                if(step.floorChanges.Count > 0) {
                    float last = step.floorChanges.Max(c => c.time);
                    Check(view.DisplayGoalsLive(step, step.before, last + .001f)[1].count == opening - step.floorChanges.Count,
                        "Floor HUD reflects all distinct contacts at their visible times");
                }
            }
        }

        static CampaignReplay VerifyClear(LevelData level, List<ReplayMove> route) {
            var board = new BoardModel(level);
            var coverage = new HashSet<int>(board.CoveredFloor);
            foreach(var move in route) {
                int priorMoves = board.Moves;
                move.before = CampaignReplayRules.Fingerprint(board);
                var turn = Apply(board, move);
                move.after = CampaignReplayRules.Fingerprint(board);
                Check(turn.accepted && board.Moves == priorMoves - 1, "Checked action accepts once and spends one move");
                Checkpoint(board);
                CheckSettledVacancies(board);
                if(report.movesUsed++ == 0) {
                    report.firstCrates = board.Goals["crate"];
                    report.firstEggs = board.Goals["egg"];
                    report.firstFloor = board.Goals["floor"];
                }
                var floorThisMove = new HashSet<int>();
                foreach(var step in turn.steps) {
                    report.crateHits += step.damage.Where(d => d.family == "crate").Sum(d => d.beforeHP - d.afterHP);
                    report.crates += step.removed.Count(p => p.piece.family == "crate");
                    report.eggs += step.removed.Count(p => p.piece.family == "egg");
                    foreach(var change in step.floorChanges) {
                        int cell = board.Key(change.x, change.y);
                        Check(board.Inside(change.x, change.y) && coverage.Add(cell),
                            "Each floor cell is covered once, inside the original mask");
                        floorThisMove.Add(cell);
                        report.floor++;
                    }
                    var previousPieces = step.before.pieces.ToDictionary(p => p.id);
                    foreach(var motion in step.motion) {
                        if(motion.spawned) {
                            var entry = level.spawnPoints.Single(p => p.x == motion.fromX);
                            Check(motion.fromY > entry.y && board.Inside((int)motion.toX, (int)motion.toY),
                                "New tiles originate above the authored top entry");
                            report.spawns++;
                        } else if(previousPieces.TryGetValue(motion.id, out var piece) && piece.family == "egg") {
                            Check(step.kind == "gravity" && motion.toY < motion.fromY, "Eggs descend only during gravity");
                            report.eggMotions++;
                        } else {
                            Check(piece == null || piece.family != "crate", "Anchored crates never move");
                        }
                    }
                }
                Check(coverage.SetEquals(board.CoveredFloor), "Timed floor events reconcile to settled coverage");
                CheckPlayback(level, turn, floorThisMove);
            }
            report.finalVacancies = board.Active.Count - board.Pieces.Count;
            Check(board.Status == "Won" && board.Goals.Values.All(n => n == 0) && report.finalVacancies == 0 &&
                report.crates == 34 && report.crateHits == 68 && report.eggs == 37 && report.eggMotions > 0 &&
                report.floor == 87 && report.spawns > 0, "All objectives settle once and the completed board is full");
            report.movesLeft = board.Moves;
            report.path = route.ToArray();
            var replay = new CampaignReplay {
                level = level.globalLevel, seed = level.tileSeed, budget = level.movesProposal,
                expectedStatus = "Won", actions = report.path
            };
            CampaignValidation.ValidateReplayContract(replay, level);
            return replay;
        }

        public static void Run() {
            string output = Environment.GetEnvironmentVariable("HOTR_REVIEW466_NATIVE_OUTPUT");
            bool archived465 = string.IsNullOrWhiteSpace(output);
            if(archived465) output = Environment.GetEnvironmentVariable("HOTR_REVIEW465_NATIVE_OUTPUT");
            if(string.IsNullOrWhiteSpace(output)) throw new InvalidOperationException("Level 49 report directory is required");
            Directory.CreateDirectory(output);
            int review = archived465 ? 465 : 466;
            report = new Report { status = "FAIL_LEVEL49_NATIVE" + review };
            int exit = 1;
            try {
                var assets = AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");
                var definition = archived465 ? Resources.Load<TextAsset>("HOTR_LegacyLevels466/C01_L049") : assets.levels[48];
                Check(definition != null, "Level 49 definition for review " + review);
                var level = JsonUtility.FromJson<LevelData>(definition.text);
                CheckOpening(assets, level, archived465);
                CheckRenderedMask(level);
                CheckObstacleStages(level);
                var replay = VerifyClear(level, FindClear(level, review));
                File.WriteAllText(Path.Combine(output, "CheckedReplay.json"), JsonUtility.ToJson(replay, true));
                report.status = "PASS_LEVEL49_NATIVE" + review;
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
