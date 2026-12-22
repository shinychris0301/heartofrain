#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HeartOfTheRain.Verification
{
    // Offline deterministic search against the real model. It may inspect
    // future refills, so its clears prove reachability, never human difficulty.
    public static class ChapterTwoReferenceSolver
    {
        [Serializable] sealed class LevelResult
        {
            public int level, seed, budget, moves, simulations, depths, policies, bestRemaining;
            public double milliseconds;
            public bool verified, retained, openingPassed, checkpointPassed;
            public string status, error, definitionSha256;
            public Goal[] bestGoals;
            public string bestStatus;
            public int bestMoves;
            public List<string> faults = new List<string>();
            public ReplayMove[] firstFaultActions;
        }
        [Serializable] sealed class Report
        {
            public string status = "RUNNING", utc;
            public string scope = "Actual Unity BoardModel search at authored seeds and move budgets; no tools, extra moves, changed layouts or rewards. Future-refill lookahead is verification only, not human or device evidence.";
            public List<LevelResult> levels = new List<LevelResult>();
        }
        sealed class Node
        {
            public BoardCheckpoint state;
            public Node parent;
            public ReplayMove move;
            public double score;
            public string key;
        }
        sealed class Evaluation
        {
            public LevelData level;
            public Dictionary<string, int> initialGoals;
            public double initialDurability;
            public int initialWorkspace;
        }
        static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Draft"));
        static string Output => Environment.GetEnvironmentVariable("HOTR_REFERENCE_SOLVER_OUTPUT") ??
            Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Reference/SolverReport.json"));

        static ReplayMove Swap(Cell[] cells) => new ReplayMove { kind = "swap", ax = cells[0].x, ay = cells[0].y, bx = cells[1].x, by = cells[1].y };
        static TurnResult Apply(BoardModel board, ReplayMove move) => move.kind == "tap" ? board.Tap(move.ax, move.ay) : board.Swap(move.ax, move.ay, move.bx, move.by);
        static string ActionKey(ReplayMove move) => move.kind + ":" + move.ax + "," + move.ay + ":" + move.bx + "," + move.by;

        static double Durability(BoardModel board) => board.Pieces.Values.Where(piece => piece.IsAnchor && piece.family != "gem" &&
            piece.family != "power" && piece.family != "ghostbox" && piece.family != "referencevault" &&
            piece.family != "coil" && piece.family != "volt" && piece.family != "locker").Sum(ObstacleWork);

        static double ObstacleWork(Piece piece)
        {
            // Count the work inside sealed capsules so each stage of the release advances the search.
            int contained = piece.family == "springreservoir" ? 12 : piece.family == "fishcapsule" ? 4 : 0;
            return (double)piece.hp + piece.coverHP + contained;
        }

        static double PowerValue(Piece piece)
        {
            if (piece == null || piece.family != "power") return 0;
            return piece.power == 7 ? 8 : piece.power == 21 ? 3 : 2;
        }

        static double Score(BoardModel board, Evaluation evaluation, int policy)
        {
            if (board.Status == "Won") return 1000000 + board.Moves * 100;
            if (board.Status != "Playing") return -1000000;
            double score = 0;
            foreach (var goal in evaluation.initialGoals)
            {
                int remaining = board.Goals[goal.Key];
                if (goal.Key == BoardModel.RewardCoin) { score += remaining; continue; }
                if (goal.Key=="petal" && goal.Value==0 && board.Level.UsesChapterFourReferenceRules)
                {
                    int tips = board.Pieces.Values.Count(p=>p.family=="blossomreel");
                    score -= tips * 3 + remaining;
                    continue;
                }
                double weight = goal.Key == "floor" ? (policy == 2 ? 140 : 85) :
                    goal.Key == "millcart" ? 95 : goal.Key == "syrupbottle" || goal.Key == "camera" ? 55 : 75;
                score += weight * (goal.Value - remaining) / Math.Max(1, goal.Value);
                if (remaining == 0) score += 16;
                if (goal.Key=="volt" && remaining>0)
                {
                    int stock=board.Pieces.Values.Count(p=>p.family=="volt");
                    int charges=board.Pieces.Values.Where(p=>p.family=="coil" && p.color!=0).Sum(p=>3-p.hp);
                    // An issued Volt still needs collecting, but it no longer
                    // needs three contacts with its source.
                    score += (policy==2?85:60) * Math.Min(remaining,stock) / (double)goal.Value;
                    score += 25.0 * Math.Min(remaining-stock,charges) / goal.Value;
                }
            }
            score += (policy == 3 ? 42 : 25) * (evaluation.initialDurability - Durability(board)) / Math.Max(1, evaluation.initialDurability);
            bool prioritizeFish = board.Level.IsChapterFiveReference && policy >= 2 && evaluation.initialGoals.ContainsKey("riverfish");
            if (prioritizeFish)
                score -= 2.0 * board.Pieces.Values.Where(p => p.IsAnchor &&
                    (p.family == "springreservoir" || p.family == "fishcapsule" || p.family == "riverfish")).Sum(ObstacleWork);
            int workspace = board.Pieces.Values.Count(piece => piece.Swappable);
            score += 10.0 * (workspace - evaluation.initialWorkspace) / Math.Max(1, board.Active.Count);
            double powers = 0, pair = 0;
            foreach (var power in board.Pieces.Values.Where(piece => piece.family == "power"))
            {
                if (!board.Level.UsesChapterFourObstacles || board.CanActivatePower(power)) powers += PowerValue(power);
                if (!board.Level.soilMode && board.Goals.TryGetValue("floor", out int floor) && floor > 0 &&
                    board.CoveredFloor.Contains(power.y * board.Level.columns + power.x)) powers += 3;
                foreach (var other in new[] { board.At(power.x + 1, power.y), board.At(power.x, power.y + 1) })
                    if (other?.family == "power") pair = Math.Max(pair, 7 + PowerValue(power) * PowerValue(other));
            }
            double powerScore = Math.Min(45, powers) * (policy == 1 ? 1.5 : .65) + Math.Min(75, pair) * (policy == 1 ? .75 : .35);
            score += prioritizeFish ? powerScore * Math.Min(1.0, board.Moves / 5.0) : powerScore;
            foreach (var anchor in evaluation.level.obstacles.Where(piece => piece.family == "referencevault"))
            {
                var phases = evaluation.level.VaultAt(anchor.x, anchor.y).phases;
                int total = phases.Sum(phase => phase.count), remaining = 0;
                var vault = board.At(anchor.x, anchor.y);
                if (vault?.family == "referencevault")
                {
                    int phase = Array.FindIndex(phases, value => value.color == vault.color);
                    remaining = vault.hp + phases.Skip(phase + 1).Sum(value => value.count);
                }
                score += 65.0 * (total - remaining) / total;
            }
            foreach (var cart in board.Pieces.Values.Where(piece => piece.family == "millcart"))
            {
                if(!evaluation.level.UsesChapterThreeObstacles){score+=5.0*(board.Level.rows-cart.y-1)/board.Level.rows;continue;}
                var below=board.Active.Where(k=>k%board.Level.columns==cart.x && k/board.Level.columns<cart.y).ToArray();
                int floors=below.Length;
                // A shell over an independently fed island needs a horizontal
                // roll before it can descend to that column's lowest cell.
                int inlets=below.Count(k=>board.Spawns.Contains(k));
                score+=65.0/(1+floors)+16.0*(board.Level.rows-floors)/board.Level.rows-20*inlets;
            }
            if (board.Level.UsesChapterFourObstacles)
            {
                foreach (var piece in board.Pieces.Values)
                {
                    if (piece.family == "frosttrellis")
                    {
                        int cracks = 4 - piece.hp;
                        score += 1.8 * cracks * cracks;
                    }
                    else if (piece.family == "watchlantern")
                    {
                        int exit = board.Level.deliveryExits.Single(cell => cell.x == piece.x).y;
                        score += 24.0 / (1 + piece.y - exit);
                        if (piece.hp == 1) score += 9;
                    }
                }
            }
            return score;
        }

        static int ColorAfter(BoardModel board, ReplayMove move, int x, int y)
        {
            var piece = x == move.ax && y == move.ay ? board.At(move.bx, move.by) :
                x == move.bx && y == move.by ? board.At(move.ax, move.ay) : board.At(x, y);
            return piece!=null && piece.IsMatchPiece ? piece.color : -1;
        }

        static double Priority(BoardModel board, ReplayMove move)
        {
            var first = board.At(move.ax, move.ay);
            var second = move.kind == "swap" ? board.At(move.bx, move.by) : null;
            if (first?.family == "power" && second?.family == "power") return 200 + PowerValue(first) * PowerValue(second);
            if (board.Level.UsesChapterThreeObstacles && (first?.power==7 && second?.family=="volt" || second?.power==7 && first?.family=="volt"))
                return 90+board.Pieces.Values.Count(p=>p.family=="volt");
            if (board.Level.UsesChapterThreeObstacles && (first?.family=="power" || second?.family=="power"))
            {
                var power=first.family=="power"?first:second;
                var target=move.kind=="tap"?power:power==first?second:first;
                if (power.power==4 || power.power==5)
                    return 50+board.Pieces.Values.Count(p=>(power.power==4?p.y==target.y:p.x==target.x) &&
                        (p.family=="coil" && p.color!=0 || p.family=="volt" || p.family=="swordrack" || p.family=="locker"))*4;
            }
            if (first?.family == "power" || second?.family == "power") return 50 + PowerValue(first) + PowerValue(second);
            if (move.kind == "tap") return 0;
            double result = 0;
            foreach (var cell in new[] { new Cell(move.ax, move.ay), new Cell(move.bx, move.by) })
            {
                int color = ColorAfter(board, move, cell.x, cell.y);
                if (color < 0) continue;
                foreach (var direction in new[] { new Cell(1, 0), new Cell(0, 1) })
                {
                    int count = 1;
                    foreach (int sign in new[] { -1, 1 })
                        for (int offset = 1; offset < Math.Max(board.Level.columns, board.Level.rows); offset++)
                        {
                            int x = cell.x + direction.x * sign * offset, y = cell.y + direction.y * sign * offset;
                            if (!board.Inside(x, y) || ColorAfter(board, move, x, y) != color) break;
                            count++;
                        }
                    if (count >= 3) result += count * count;
                }
                for (int dy = -1; dy <= 0; dy++) for (int dx = -1; dx <= 0; dx++)
                {
                    int x = cell.x + dx, y = cell.y + dy;
                    if (board.Inside(x, y) && board.Inside(x + 1, y) && board.Inside(x, y + 1) && board.Inside(x + 1, y + 1) &&
                        ColorAfter(board, move, x, y) == color && ColorAfter(board, move, x + 1, y) == color &&
                        ColorAfter(board, move, x, y + 1) == color && ColorAfter(board, move, x + 1, y + 1) == color) result += 16;
                }
                foreach (var direction in new[] { new Cell(-1, 0), new Cell(1, 0), new Cell(0, -1), new Cell(0, 1) })
                {
                    var adjacent = board.At(cell.x + direction.x, cell.y + direction.y);
                    if (adjacent != null && !adjacent.Swappable) result += 2;
                }
            }
            return result;
        }

        static List<ReplayMove> Choices(BoardModel board, int maximum)
        {
            if (board.MillCartOpeningPending)
                return new List<ReplayMove> { Swap(board.Level.millCartOpeningSwap) };
            var all = board.LegalSwaps().Select(Swap).ToList();
            if(board.Level.UsesChapterThreeObstacles)
                all.AddRange(all.Where(m=>board.At(m.ax,m.ay)?.family=="power" && board.At(m.bx,m.by)?.family=="power")
                    .Select(m=>new ReplayMove{kind="swap",ax=m.bx,ay=m.by,bx=m.ax,by=m.ay}).ToArray());
            foreach (var piece in board.Pieces.Values.Where(piece => piece.family == "power" &&
                (!board.Level.UsesChapterFourObstacles || board.CanActivatePower(piece))).OrderBy(piece => piece.y).ThenBy(piece => piece.x))
                all.Add(new ReplayMove { kind = "tap", ax = piece.x, ay = piece.y });
            if (board.LaserOpeningPending442) all = all.Where(move => move.kind == "swap" && board.IsLaserOpeningSwap442(move.ax, move.ay, move.bx, move.by)).ToList();
            var ranked = all.Select(move => new { move, score = Priority(board, move), key = ActionKey(move) })
                .OrderByDescending(item => item.score).ThenBy(item => item.key, StringComparer.Ordinal).ToArray();
            var result = ranked.Take(maximum).Select(item => item.move).ToList();
            // Preserve ordinary power-building choices when the board already
            // contains many powers. A tap-heavy prefix must not consume the beam.
            var ordinary = ranked.Where(item => item.move.kind == "swap" && board.At(item.move.ax, item.move.ay)?.family == "gem" &&
                board.At(item.move.bx, item.move.by)?.family == "gem").Take(Math.Max(3, maximum / 3)).Select(item => item.move).ToArray();
            foreach (var move in ordinary)
                if (!result.Any(other => ActionKey(other) == ActionKey(move))) result.Add(move);
            return result;
        }

        static string StateKey(BoardModel board, BoardCheckpoint state)
        {
            ulong ids = 14695981039346656037UL;
            unchecked { foreach (var piece in state.board.pieces) ids = (ids ^ (uint)(piece.id * 397 ^ piece.x * 31 ^ piece.y)) * 1099511628211UL; }
            return CampaignReplayRules.Fingerprint(board) + ":" + state.random + ":" + state.nextId + ":" + ids.ToString("x16", CultureInfo.InvariantCulture);
        }

        static List<ReplayMove> CoordinatesTo(Node node)
        {
            var path = new List<ReplayMove>();
            for (; node.parent != null; node = node.parent) path.Add(node.move);
            path.Reverse();
            return path;
        }

        internal static ReplayMove[] FindDeviceClear(BoardModel board, int milliseconds, int width, int branches)
        {
            return Search(board.Level, milliseconds, width, branches, new LevelResult(), opening: board)?.actions;
        }

        static CampaignReplay Search(LevelData level, int milliseconds, int width, int branches, LevelResult report, int seed = 0, BoardModel opening = null)
        {
            var clock = Stopwatch.StartNew();
            int routeSeed = seed > 0 ? seed : level.tileSeed;
            bool searchEndings = opening == null && level.IsChapterFiveReference && milliseconds >= 60000;
            if (opening == null)
            {
                opening = new BoardModel(level, (uint)routeSeed);
                opening.ValidateCampaignOpening();
            }
            else opening.Validate();
            var evaluation = new Evaluation { level = level, initialGoals = new Dictionary<string, int>(opening.Goals),
                initialDurability = Durability(opening), initialWorkspace = opening.Pieces.Values.Count(piece => piece.Swappable) };
            report.bestRemaining = opening.Goals.Values.Sum();
            report.bestGoals = opening.Goals.OrderBy(goal => goal.Key, StringComparer.Ordinal)
                .Select(goal => new Goal { family = goal.Key, count = goal.Value }).ToArray();
            report.bestStatus = opening.Status; report.bestMoves = opening.Moves;
            // Repeating the same four narrow policies wastes a longer budget.
            // Broaden each subsequent sweep while keeping action order stable.
            for (int attempt = 0; attempt < 88 && clock.ElapsedMilliseconds < milliseconds; attempt++)
            {
                int policy = attempt % 4, expansion = attempt / 4;
                int searchWidth = Math.Min(32, width + expansion * 2);
                int searchBranches = Math.Min(96, branches + expansion * 4);
                if (expansion > 0 && Math.Min(32, width + (expansion - 1) * 2) == searchWidth &&
                    Math.Min(96, branches + (expansion - 1) * 4) == searchBranches) break;
                report.policies++;
                var frontier = new List<Node> { new Node { state = opening.Checkpoint(), score = 0 } };
                for (int depth = 0; depth < level.movesProposal && frontier.Count > 0; depth++)
                {
                    report.depths = Math.Max(report.depths, depth + 1);
                    var children = new Dictionary<string, Node>();
                    foreach (var parent in frontier)
                    {
                        if (clock.ElapsedMilliseconds >= milliseconds) break;
                        var source = BoardModel.FromCheckpoint(level, parent.state);
                        foreach (var action in Choices(source, searchBranches))
                        {
                            if (clock.ElapsedMilliseconds >= milliseconds) break;
                            try
                            {
                                var board = BoardModel.FromCheckpoint(level, parent.state);
                                report.simulations++;
                                string before = CampaignReplayRules.Fingerprint(board);
                                var turn = Apply(board, action);
                                if (!turn.accepted) continue;
                                if (board.Moves != parent.state.board.moves - 1) throw new InvalidOperationException("Search action changed the authored move cost.");
                                board.Validate();
                                int remaining = board.Goals.Values.Sum();
                                bool improved = remaining < report.bestRemaining;
                                if (improved)
                                {
                                    report.bestRemaining = remaining;
                                    report.bestGoals = board.Goals.OrderBy(goal => goal.Key, StringComparer.Ordinal)
                                        .Select(goal => new Goal { family = goal.Key, count = goal.Value }).ToArray();
                                    report.bestStatus = board.Status; report.bestMoves = board.Moves;
                                }
                                if (board.Status != "Playing" && board.Status != "Won" && board.Status != "Out of moves" && board.Status != "No legal moves")
                                    throw new InvalidOperationException("Unexpected model terminal status: " + board.Status);
                                var move = new ReplayMove { kind = action.kind, ax = action.ax, ay = action.ay, bx = action.bx, by = action.by,
                                    before = before, after = CampaignReplayRules.Fingerprint(board) };
                                var child = new Node { parent = parent, move = move, score = Score(board, evaluation, policy) };
                                if (board.Status == "Won")
                                {
                                    return new CampaignReplay { level = level.globalLevel, seed = routeSeed, budget = level.movesProposal,
                                        expectedStatus = "Won", actions = CoordinatesTo(child).ToArray() };
                                }
                                // Near the move limit, revisit the last few turns with a wider beam.
                                // All prefix and suffix coordinates still go through the full replay verifier.
                                if (searchEndings && improved && remaining <= 5 && board.Moves <= 1 && parent.parent?.parent != null)
                                {
                                    var prefix = parent.parent.parent;
                                    var tailBudget = Math.Min(5000, milliseconds - (int)clock.ElapsedMilliseconds);
                                    if (tailBudget > 0)
                                    {
                                        var tail = Search(level, tailBudget, 32, 96, new LevelResult(), routeSeed,
                                            BoardModel.FromCheckpoint(level, prefix.state));
                                        if (tail != null)
                                        {
                                            tail.actions = CoordinatesTo(prefix).Concat(tail.actions).ToArray();
                                            return tail;
                                        }
                                    }
                                }
                                if (board.Status != "Playing") continue;
                                child.state = board.Checkpoint(); child.key = StateKey(board, child.state);
                                if(level.UsesChapterThreeObstacles && attempt>0)
                                {
                                    // Explore alternative refill chains in otherwise close candidates.
                                    uint jitter=unchecked(child.state.random*2654435761u+(uint)attempt*2246822519u);
                                    child.score+=(jitter>>20)/4096.0*(2+attempt%6);
                                }
                                if (!children.TryGetValue(child.key, out var previous) || child.score > previous.score) children[child.key] = child;
                            }
                            catch (Exception error)
                            {
                                if (report.faults.Count == 0)
                                {
                                    var path = new List<ReplayMove> { action };
                                    for (var cursor = parent; cursor.parent != null; cursor = cursor.parent) path.Add(cursor.move);
                                    path.Reverse();
                                    report.firstFaultActions = path.ToArray();
                                }
                                if (report.faults.Count < 5) report.faults.Add(error.ToString());
                            }
                        }
                    }
                    frontier = children.Values.OrderByDescending(child => child.score).ThenBy(child => child.key, StringComparer.Ordinal).Take(searchWidth).ToList();
                    if (clock.ElapsedMilliseconds >= milliseconds) break;
                }
            }
            return null;
        }

        static bool Verify(LevelData level, CampaignReplay replay, out string error, int seed = 0)
        {
            error = "";
            try
            {
                if (replay == null || replay.level != level.globalLevel || replay.seed != (seed > 0 ? seed : level.tileSeed) || replay.budget != level.movesProposal ||
                    replay.expectedStatus != "Won" || replay.actions == null || replay.actions.Length > level.movesProposal)
                    throw new InvalidOperationException("Replay identity, seed, budget or win assertion differs.");
                var board = new BoardModel(level, (uint)replay.seed);
                board.ValidateCampaignOpening();
                int actionIndex = 0;
                foreach (var move in replay.actions)
                {
                    actionIndex++;
                    int before = board.Moves;
                    if (!CampaignReplayRules.Apply(board, move, out var turn, out var failure)) throw new InvalidOperationException("Action " + actionIndex + ": " + failure);
                    if (board.Moves != before - 1) throw new InvalidOperationException("Replay used a free or extra-cost action.");
                    board.Validate();
                }
                if (board.Status != "Won" || (level.IsRewardRound ? board.Moves!=0 || board.Goals[BoardModel.RewardCoin]<=0 : board.Goals.Values.Any(count => count != 0))) throw new InvalidOperationException("Replay does not complete every objective.");
                return true;
            }
            catch (Exception failure) { error = failure.ToString(); return false; }
        }

        internal static CampaignReplay FindVerifiedRoute(LevelData level, int seed, int milliseconds, out string diagnostic)
        {
            if (level.chapterTwoReferenceVersion != 1) throw new InvalidOperationException("Search requires a versioned reference definition.");
            if (seed != level.tileSeed && !(level.retryOpeningSeeds ?? Array.Empty<int>()).Contains(seed)) throw new InvalidOperationException("Search requires an authored or configured retry seed.");
            var row = new LevelResult { level = level.globalLevel, seed = seed, budget = level.movesProposal };
            var clock = Stopwatch.StartNew();
            var replay = Search(level, milliseconds, level.UsesChapterThreeObstacles?2:4, 14, row, seed);
            row.milliseconds = clock.Elapsed.TotalMilliseconds;
            row.openingPassed = true;
            if (replay != null && !Verify(level, replay, out var error, seed)) throw new InvalidOperationException(error);
            row.moves = replay?.actions.Length ?? 0;
            row.verified = replay != null; row.status = row.verified ? "Won" : "NO_VERIFIED_CLEAR_WITHIN_SEARCH";
            diagnostic = JsonUtility.ToJson(row, true);
            return replay;
        }

        static int IntegerSetting(string name, int fallback, int minimum, int maximum) =>
            int.TryParse(Environment.GetEnvironmentVariable(name), out int value) ? Math.Max(minimum, Math.Min(maximum, value)) : fallback;

        public static void RunVerifyArchive()
        {
            var report = new Report { utc = DateTime.UtcNow.ToString("o") };
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_ARCHIVE_REPORT") ??
                Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Reference/ArchiveVerification.json"));
            try
            {
                if (!Path.GetFullPath(output).StartsWith("F:\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Archive evidence must stay on F:.");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                string archivePath = Path.Combine(Root, "CheckedReplays.json");
                string original = File.Exists(archivePath) ? File.ReadAllText(archivePath) : "";
                var archive = original.Length > 0 ? JsonUtility.FromJson<CampaignReplaySet>(original) : new CampaignReplaySet();
                var previous = (archive.runs ?? Array.Empty<CampaignReplay>()).Where(replay => replay != null).GroupBy(replay => replay.level)
                    .ToDictionary(group => group.Key, group => group.Last());
                var verified = new List<CampaignReplay>();
                foreach (int number in Enumerable.Range(51, 50))
                {
                    var row = new LevelResult { level = number }; report.levels.Add(row);
                    var clock = Stopwatch.StartNew();
                    try
                    {
                        string path = Path.Combine(Root, $"C02_L{number:D3}.json");
                        var bytes = File.ReadAllBytes(path);
                        using (var sha = SHA256.Create()) row.definitionSha256 = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                        var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                        row.seed = level.tileSeed; row.budget = level.movesProposal;
                        var board = new BoardModel(level, (uint)level.tileSeed);
                        board.ValidateCampaignOpening(); row.openingPassed = true;
                        var checkpoint = board.Checkpoint();
                        var restored = BoardModel.FromCheckpoint(level, checkpoint);
                        if (JsonUtility.ToJson(checkpoint) != JsonUtility.ToJson(restored.Checkpoint()))
                            throw new InvalidOperationException("Opening checkpoint changes model state or RNG.");
                        row.checkpointPassed = true;
                        if (previous.TryGetValue(number, out var replay))
                        {
                            if (Verify(level, replay, out string failure))
                            {
                                verified.Add(replay); row.verified = row.retained = true; row.moves = replay.actions.Length; row.status = "Won";
                            }
                            else { row.status = "STALE_ROUTE_REMOVED"; row.error = failure; }
                        }
                        else row.status = "OPENING_VALID_ROUTE_PENDING";
                    }
                    catch (Exception error) { row.status = "FAULT"; row.error = error.ToString(); }
                    row.milliseconds = clock.Elapsed.TotalMilliseconds;
                    Debug.Log($"REFERENCE_ARCHIVE L{number} opening={row.openingPassed} checkpoint={row.checkpointPassed} route={row.verified} {row.status}");
                }
                if (verified.Count != previous.Count && original.Length > 0)
                {
                    string history = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.runtime/Chapter2Reference"));
                    Directory.CreateDirectory(history);
                    File.WriteAllText(Path.Combine(history, "ArchiveBeforeRevalidation_" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff") + ".json"), original);
                }
                archive.runs = verified.OrderBy(replay => replay.level).ToArray();
                archive.scope = "Only current definitions replayed from fresh openings to all-goal wins. Stale or missing routes remain pending; offline search does not establish human or device balance.";
                File.WriteAllText(archivePath, JsonUtility.ToJson(archive, true) + "\n");
                report.status = report.levels.Any(row => !row.openingPassed || !row.checkpointPassed) ? "FAIL_REFERENCE_OPENINGS" :
                    verified.Count == 50 ? "PASS_REFERENCE_ARCHIVE_50" : "PASS_REFERENCE_OPENINGS_ARCHIVE_PARTIAL";
                File.WriteAllText(output, JsonUtility.ToJson(report, true) + "\n");
                Debug.Log(report.status + " verified=" + verified.Count + "/50");
                if (Application.isBatchMode) EditorApplication.Exit(report.levels.Any(row => !row.openingPassed || !row.checkpointPassed) ? 1 : 0);
            }
            catch (Exception error) { Debug.LogException(error); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
        }

        internal static CampaignReplay ReproduceRoute(LevelData level, int seed, CampaignReplay candidate)
        {
            if (candidate == null || candidate.seed != seed || candidate.budget != level.movesProposal) return null;
            return ReproduceCoordinates(level, candidate, new LevelResult { bestRemaining = int.MaxValue }, seed);
        }

        static CampaignReplay ReproduceCoordinates(LevelData level, CampaignReplay candidate, LevelResult row, int seed = 0)
        {
            if (candidate?.actions == null || candidate.level != level.globalLevel) return null;
            int routeSeed = seed == 0 ? level.tileSeed : seed;
            var board = new BoardModel(level, (uint)routeSeed);
            var path = new List<ReplayMove>();
            row.bestRemaining = Math.Min(row.bestRemaining, board.Goals.Values.Sum());
            foreach (var proposal in candidate.actions)
            {
                if (board.Status != "Playing" || path.Count >= level.movesProposal || proposal.kind != "tap" && proposal.kind != "swap") break;
                var move = new ReplayMove { kind = proposal.kind, ax = proposal.ax, ay = proposal.ay, bx = proposal.bx, by = proposal.by,
                    before = CampaignReplayRules.Fingerprint(board) };
                int before = board.Moves;
                var turn = Apply(board, move); row.simulations++;
                if (!turn.accepted) return null;
                if (board.Moves != before - 1) throw new InvalidOperationException("Coordinate recovery used an unauthored move charge.");
                board.Validate(); move.after = CampaignReplayRules.Fingerprint(board); path.Add(move);
                row.bestRemaining = Math.Min(row.bestRemaining, board.Goals.Values.Sum());
                if (board.Status == "Won" && board.Goals.Values.All(count => count == 0))
                    return new CampaignReplay { level = level.globalLevel, seed = routeSeed, budget = level.movesProposal,
                        expectedStatus = "Won", actions = path.ToArray() };
            }
            return null;
        }

        public static void RunRecoverArchive()
        {
            var report = new Report { utc = DateTime.UtcNow.ToString("o") };
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_RECOVERY_OUTPUT") ??
                Path.GetFullPath(Path.Combine(Application.dataPath, "../../Verification/Campaign/Chapter2Reference/ArchiveRecovery.json"));
            try
            {
                if (!Path.GetFullPath(output).StartsWith("F:\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Recovery evidence must stay on F:.");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                string archivePath = Path.Combine(Root, "CheckedReplays.json");
                string original = File.Exists(archivePath) ? File.ReadAllText(archivePath) : "";
                var archive = original.Length > 0 ? JsonUtility.FromJson<CampaignReplaySet>(original) : new CampaignReplaySet();
                var candidates = new List<CampaignReplay>(archive.runs ?? Array.Empty<CampaignReplay>());
                string history = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.runtime/Chapter2Reference"));
                if (Directory.Exists(history))
                    foreach (var file in Directory.GetFiles(history, "ArchiveBeforeRevalidation_*.json").OrderByDescending(file => file, StringComparer.Ordinal))
                    {
                        var prior = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(file));
                        if (prior?.runs != null) candidates.AddRange(prior.runs.Where(replay => replay != null));
                    }
                var recovered = new List<CampaignReplay>();
                foreach (int number in Enumerable.Range(51, 50))
                {
                    var row = new LevelResult { level = number, bestRemaining = int.MaxValue }; report.levels.Add(row);
                    var clock = Stopwatch.StartNew();
                    try
                    {
                        string file = Path.Combine(Root, $"C02_L{number:D3}.json");
                        using (var sha = SHA256.Create()) row.definitionSha256 = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file))).Replace("-", "").ToLowerInvariant();
                        var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(file));
                        row.seed = level.tileSeed; row.budget = level.movesProposal;
                        var attempted = new HashSet<string>();
                        foreach (var candidate in candidates.Where(replay => replay.level == number))
                        {
                            CampaignReplay current;
                            if (Verify(level, candidate, out _)) { current = candidate; row.retained = true; }
                            else
                            {
                                if (candidate.actions == null || !attempted.Add(string.Join(";", candidate.actions.Select(ActionKey)))) continue;
                                current = ReproduceCoordinates(level, candidate, row);
                            }
                            if (current == null || !Verify(level, current, out var failure)) continue;
                            recovered.Add(current); row.verified = true; row.moves = current.actions.Length;
                            row.status = row.retained ? "Won" : "NEW_FINGERPRINTS_VERIFIED_WIN"; row.bestRemaining = 0;
                            break;
                        }
                        if (!row.verified) row.status = "NO_REPRODUCED_ROUTE";
                    }
                    catch (Exception error) { row.status = "FAULT"; row.error = error.ToString(); }
                    row.milliseconds = clock.Elapsed.TotalMilliseconds;
                    Debug.Log($"REFERENCE_RECOVERY L{number} {row.status} moves={row.moves} proposals={row.simulations}");
                }
                Directory.CreateDirectory(history);
                if (original.Length > 0) File.WriteAllText(Path.Combine(history, "ArchiveBeforeRevalidation_Recovery_" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff") + ".json"), original);
                archive.runs = recovered.OrderBy(replay => replay.level).ToArray();
                archive.scope = "Every route freshly replays to an actual all-goal win at the current definition, authored seed and budget. Historical coordinates are proposals only; new fingerprints are generated and independently reverified.";
                File.WriteAllText(archivePath, JsonUtility.ToJson(archive, true) + "\n");
                report.status = recovered.Count == 50 ? "PASS_REFERENCE_RECOVERY_50" : "PARTIAL_REFERENCE_RECOVERY";
                File.WriteAllText(output, JsonUtility.ToJson(report, true) + "\n");
                Debug.Log(report.status + " verified=" + recovered.Count + "/50");
                if (Application.isBatchMode) EditorApplication.Exit(report.levels.Any(row => row.status == "FAULT") ? 1 : 0);
            }
            catch (Exception error) { Debug.LogException(error); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
        }

        public static void Run()
        {
            var report = new Report { utc = DateTime.UtcNow.ToString("o") };
            try
            {
                var output = Path.GetFullPath(Output);
                if (!output.StartsWith("F:\\", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Solver evidence must stay on F:.");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var selectedText = Environment.GetEnvironmentVariable("HOTR_REFERENCE_SOLVER_LEVELS");
                var selected = string.IsNullOrWhiteSpace(selectedText) ? Enumerable.Range(51, 50).ToHashSet() :
                    selectedText.Split(',').Select(value => int.Parse(value.Trim(), CultureInfo.InvariantCulture)).ToHashSet();
                int budget = IntegerSetting("HOTR_REFERENCE_SOLVER_MS", 2000, 100, 120000);
                int width = IntegerSetting("HOTR_REFERENCE_SOLVER_BEAM", 4, 1, 32);
                int branches = IntegerSetting("HOTR_REFERENCE_SOLVER_BRANCHES", 14, 4, 96);
                string archivePath = Path.Combine(Root, "CheckedReplays.json");
                var archive = File.Exists(archivePath) ? JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(archivePath)) : new CampaignReplaySet();
                var runs = (archive.runs ?? Array.Empty<CampaignReplay>()).Where(replay => replay != null).GroupBy(replay => replay.level).ToDictionary(group => group.Key, group => group.Last());
                foreach (int number in selected.OrderBy(value => value))
                {
                    var row = new LevelResult { level = number }; report.levels.Add(row);
                    var elapsed = Stopwatch.StartNew();
                    try
                    {
                        string path = Path.Combine(Root, $"C02_L{number:D3}.json");
                        var bytes = File.ReadAllBytes(path);
                        using (var sha = SHA256.Create()) row.definitionSha256 = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
                        var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                        if (level.chapterTwoReferenceVersion != 1) throw new InvalidOperationException("Solver only accepts versioned reference drafts.");
                        row.seed = level.tileSeed; row.budget = level.movesProposal;
                        CampaignReplay replay;
                        if (runs.TryGetValue(number, out replay) && Verify(level, replay, out _)) row.retained = true;
                        else { runs.Remove(number); replay = Search(level, budget, width, branches, row); }
                        string failure = "";
                        if (replay != null && Verify(level, replay, out failure))
                        {
                            runs[number] = replay; row.verified = true; row.status = "Won"; row.moves = replay.actions.Length; row.bestRemaining = 0;
                        }
                        else
                        {
                            row.status = replay != null ? "REPLAY_VERIFICATION_FAILED" : row.faults.Count > 0 ? "NO_VERIFIED_CLEAR_WITH_MODEL_FAULTS" : "NO_VERIFIED_CLEAR_WITHIN_SEARCH";
                            row.error = failure;
                        }
                    }
                    catch (Exception error) { row.status = "FAULT"; row.error = error.ToString(); }
                    row.milliseconds = elapsed.Elapsed.TotalMilliseconds;
                    archive.milestone = "Chapter 2 reference model routes";
                    archive.scope = "Only successful routes verified against fresh authored openings; offline lookahead is not human balance or Android evidence.";
                    archive.runs = runs.Values.OrderBy(replay => replay.level).ToArray();
                    File.WriteAllText(archivePath, JsonUtility.ToJson(archive, true) + "\n");
                    File.WriteAllText(output, JsonUtility.ToJson(report, true) + "\n");
                    Debug.Log($"REFERENCE_SOLVER L{number} {row.status} moves={row.moves} nodes={row.simulations} ms={row.milliseconds:F0}");
                }
                report.status = report.levels.All(row => row.verified) ? "PASS_REFERENCE_SOLVER" : "PARTIAL_REFERENCE_SOLVER";
                File.WriteAllText(output, JsonUtility.ToJson(report, true) + "\n");
                Debug.Log(report.status + " clears=" + report.levels.Count(row => row.verified) + "/" + report.levels.Count);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                report.status = "FAIL_REFERENCE_SOLVER";
                Debug.LogException(error);
                if (Application.isBatchMode) EditorApplication.Exit(1); else throw;
            }
        }
    }
}
#endif
