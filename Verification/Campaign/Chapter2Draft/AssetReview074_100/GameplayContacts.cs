#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class GameplayContacts
    {
        [Serializable] sealed class Evidence
        {
            public string unity, utc, modelAssemblySHA256, status, error;
            public int checks, cameraAndBottleChecks, turtleChecks, exposedSoilCells, knightsChecked, racksChecked, swordFlights, safePhases, safeCoins;
            public List<int> knightLevels = new List<int>(), rackLevels = new List<int>();
            public RetryEvidence level98Retry = new RetryEvidence();
        }

        [Serializable] sealed class RetryEvidence
        {
            public int oldSeed, playingStates, acceptedInputs, movesRemaining, currentSeed, currentMoves;
            public string previousDefinitionSHA256;
            public List<ReplayMove> acceptedGestures = new List<ReplayMove>();
            public ReplayMove fourthInput;
            public Goal[] remainingGoals;
        }

        static readonly MethodInfo Hit = typeof(BoardModel).GetMethod("Hit", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo Collect = typeof(BoardModel).GetMethod("CollectSafeColor", BindingFlags.Instance | BindingFlags.NonPublic);
        static Evidence report;

        static void Check(bool value, string message)
        {
            report.checks++;
            if (!value) throw new InvalidOperationException(message);
        }

        static BoardStep Touch(BoardModel board, Piece target, bool direct, string activation, BoardStep step = null)
        {
            if (step == null) step = new BoardStep { kind = direct ? "power" : "match" };
            Hit.Invoke(board, new object[] { target, step, .05f, activation, direct, 1 });
            return step;
        }

        static void CheckKnights(LevelData level)
        {
            var board = new BoardModel(level);
            var anchors = board.Pieces.Values.Where(p => p.family == "ironseal").ToArray();
            if (anchors.Length == 0) return;
            report.knightLevels.Add(level.globalLevel);
            foreach (var knight in anchors)
            {
                int before = board.Goals["ironseal"];
                Check(knight.hp == 1 && !knight.FallsIn(level), "Authored Knight must be a one-hit fixed blocker.");
                var match = Touch(board, knight, false, "adjacent/" + knight.id);
                Check(match.damage.Count == 0 && board.Goals["ironseal"] == before && board.At(knight.x, knight.y) == knight,
                    "An adjacent ordinary match damaged a Knight.");
                var power = Touch(board, knight, true, "rocket/" + knight.id);
                Check(power.damage.Count == 1 && power.removed.Count == 1 && power.removed[0].piece.id == knight.id &&
                    board.Goals["ironseal"] == before - 1 && board.At(knight.x, knight.y) == null, "Knight failed to retire once on direct power.");
                report.knightsChecked++;
            }
        }

        static void CheckRacks(LevelData level)
        {
            var board = new BoardModel(level);
            var roots = board.Pieces.Values.Where(p => p.family == "swordrack" && p.IsAnchor).ToArray();
            if (roots.Length == 0) return;
            report.rackLevels.Add(level.globalLevel);
            foreach (var root in roots)
            {
                var members = board.Pieces.Values.Where(p => p.ownerId == root.id).ToArray();
                Check(members.Length == 4 && members.All(p => p.hp == 11 && !p.FallsIn(level)), "Opening Sword Rack footprint differs.");
                for (int hp = 11; hp > 0; hp--)
                {
                    int before = board.Goals["sword"];
                    bool direct = hp % 2 == 0;
                    string activation = $"test/{root.id}/{hp}";
                    var step = Touch(board, members[0], direct, activation);
                    foreach (var member in members.Skip(1))
                    {
                        var occupant = board.At(member.x, member.y);
                        if (occupant != null) Touch(board, occupant, direct, activation, step);
                    }
                    Check(step.damage.Count == 1 && step.damage[0].beforeHP == hp && step.damage[0].afterHP == hp - 1,
                        "One activation touching several rack cells changed multiple stages.");
                    int collected = hp == 11 ? 0 : 1;
                    Check(step.collections.Count == collected && board.Goals["sword"] == before - collected, "Wrong Sword Rack credit.");
                    if (collected > 0)
                    {
                        var flight = step.collections.Single();
                        int shelf = hp - 1;
                        float sourceX = -.12f + shelf % 5 * .31f;
                        float sourceY = .17f + shelf / 5 * .61f;
                        Check(flight.family == "sword" && flight.amount == 1 && flight.arrival > flight.launch &&
                            flight.x == root.x && flight.y == root.y &&
                            Math.Abs(flight.offsetX - sourceX) < .00001f && Math.Abs(flight.offsetY - sourceY) < .00001f,
                            "Sword was launched from the wrong shelf or wrong rack.");
                        report.swordFlights++;
                    }
                    Check(members.All(m => hp == 1 ? board.At(m.x, m.y) == null : board.At(m.x, m.y)?.hp == hp - 1),
                        "Shared rack footprint does not match its stage.");
                }
                report.racksChecked++;
            }
        }

        static void CheckSafe(LevelData level)
        {
            var board = new BoardModel(level);
            var definition = level.referenceVault;
            var members = board.Pieces.Values.Where(p => p.family == "referencevault").ToArray();
            Check(members.Length == 25 && board.Goals["coin"] == 25 && board.Pieces.Values.All(p => p.family != "coin"),
                "Coins must stay inside the closed 5 by 5 Safe.");
            var seed = level.coveredFloorCells.Single();
            int seedKey = seed.x + level.columns * seed.y;
            Check(board.At(seed.x, seed.y).family == "referencevault" && board.CoveredFloor.SetEquals(new[] { seedKey }),
                "Closed Safe must retain its central authored floor seed.");
            foreach (var member in members)
                Check(Touch(board, member, true, "blast").damage.Count == 0, "A direct blast bypassed the Safe color lock.");
            for (int index = 0; index < definition.phases.Length; index++)
            {
                var phase = definition.phases[index];
                for (int hp = phase.count; hp > 0; hp--)
                {
                    var root = board.At(definition.x, definition.y);
                    Check(root.hp == hp && root.color == phase.color, "Safe phase counter changed incorrectly.");
                    var wrong = new BoardStep { kind = "match" };
                    Collect.Invoke(board, new object[] { level.activeColors.First(c => c != phase.color), wrong, .1f });
                    Check(wrong.damage.Count == 0 && root.hp == hp && root.color == phase.color, "Wrong color counted toward the Safe.");
                    var right = new BoardStep { kind = "match" };
                    Collect.Invoke(board, new object[] { phase.color, right, .1f });
                    Check(right.damage.Count == 1 && right.damage[0].beforeHP == hp, "A matching gem must debit the Safe once.");
                    bool last = hp == 1 && index == definition.phases.Length - 1;
                    Check(right.removed.Count == (last ? 1 : 0) && right.created.Count == (last ? 25 : 0),
                        "Safe retirement or coin release is out of phase.");
                    var checkpoint = board.Checkpoint();
                    board = BoardModel.FromCheckpoint(level, checkpoint);
                    Check(JsonUtility.ToJson(board.Checkpoint()) == JsonUtility.ToJson(checkpoint), "Restoring changed Safe or payload state.");
                }
                report.safePhases++;
            }
            Check(board.Goals["coin"] == 25 && board.CoveredFloor.SetEquals(new[] { seedKey }) &&
                definition.payload.All(cell => board.At(cell.x, cell.y)?.family == "coin") &&
                board.Pieces.Values.All(p => p.family != "referencevault"), "Safe opening changed goals, payload positions or floor.");
            foreach (var cell in definition.payload)
            {
                var step = Touch(board, board.At(cell.x, cell.y), true, "coin/" + cell.x + "/" + cell.y);
                Check(step.removed.Count == 1 && step.removed[0].piece.family == "coin" && board.Goals["coin"] == 24 - report.safeCoins,
                    "Safe coin removal and goal are inconsistent.");
                report.safeCoins++;
            }
        }

        static void CheckLevel98Retry(string file, LevelData level)
        {
            var evidence = report.level98Retry;
            string root = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            var baseline = JsonUtility.FromJson<RetryEvidence>(File.ReadAllText(Path.Combine(root,
                "Verification/Campaign/Chapter2Draft/AssetReview074_100/Retry98Before.json")));
            evidence.oldSeed = baseline.oldSeed;
            evidence.currentSeed = level.retryOpeningSeeds[0];
            string originalJson = File.ReadAllText(file).Replace("198278", "198276");
            using (var sha = SHA256.Create())
                evidence.previousDefinitionSHA256 = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(originalJson))).Replace("-", "").ToLowerInvariant();
            Check(evidence.currentSeed == 198278 && evidence.previousDefinitionSHA256 == baseline.previousDefinitionSHA256,
                "The original configuration and updated configuration differ outside the first retry seed.");
            var original = JsonUtility.FromJson<LevelData>(originalJson);
            var board = new BoardModel(original, (uint)evidence.oldSeed);
            bool witnessedRecovery = false;
            var visited = new HashSet<string>();
            while (!witnessedRecovery)
            {
                string before = CampaignReplayRules.Fingerprint(board);
                Check(visited.Add(before), "Forced retry path entered a cycle.");
                var edges = baseline.acceptedGestures.Where(a => a.before == before).ToArray();
                Check(edges.Length == 2, "Missing forward/reverse gesture recording.");
                var saved = board.Checkpoint();
                Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(level,saved).Checkpoint()) == JsonUtility.ToJson(saved),
                    "The revised level changed a saved in-progress attempt.");
                string resolved = null;
                foreach (var input in edges)
                {
                    var trial = BoardModel.FromCheckpoint(level, saved);
                    var result = trial.Swap(input.ax,input.ay,input.bx,input.by);
                    Check(result.accepted && trial.Moves == saved.board.moves - 1, "Recovery charged an extra move.");
                    string next = JsonUtility.ToJson(trial.Checkpoint());
                    if (resolved != null) Check(resolved == next, "Recovery must agree across both gestures and a restored checkpoint.");
                    resolved = next;
                    var recovery = result.steps.Where(s => s.label == "Reshuffle").ToList();
                    if (CampaignReplayRules.Fingerprint(trial) != input.after)
                    {
                        Check(trial.Status == "Playing" && trial.Moves == baseline.movesRemaining &&
                            trial.LegalSwaps().Count > 0 && recovery.Any(s => s.kind == "shuffle"),
                            "The historical dead end must recover a playable board on its original turn.");
                        Check(baseline.remainingGoals.All(g => trial.Goals[g.family] == g.count),
                            "The recovery granted unearned goal credit.");
                        foreach (var step in recovery)
                        {
                            Check(step.created.Count == 0 && step.removed.Count == 0 && step.collections.Count == 0 &&
                                step.damage.Count == 0 && step.floorChanges.Count == 0, "Recovery modified an obstacle, floor or goal.");
                            var after = step.after.pieces.ToDictionary(p => p.id);
                            Check(after.Count == step.before.pieces.Length && step.before.pieces.All(p => after.ContainsKey(p.id) &&
                                p.family == after[p.id].family && p.hp == after[p.id].hp), "Recovery lost actor or egg identity.");
                            foreach (var move in step.motion)
                                Check((after[move.id].family == "gem" || after[move.id].family == "egg") &&
                                    Math.Abs(move.toX-move.fromX) + Math.Abs(move.toY-move.fromY) == 1,
                                    "Recovery moved an actor through a fixed blocker.");
                        }
                        witnessedRecovery = true;
                    }
                    evidence.acceptedGestures.Add(new ReplayMove { kind = input.kind, ax = input.ax, ay = input.ay,
                        bx = input.bx, by = input.by, before = before, after = CampaignReplayRules.Fingerprint(trial) });
                    board = trial;
                }
                evidence.playingStates++;
                Check(evidence.playingStates <= 3, "Expected recovery after exactly three forced inputs.");
            }
            evidence.acceptedInputs = evidence.acceptedGestures.Count;
            evidence.movesRemaining = board.Moves;
            evidence.remainingGoals = board.Goals.OrderBy(k => k.Key).Select(k => new Goal { family=k.Key, count=k.Value }).ToArray();
            var fourth = board.LegalSwaps().First();
            var extra = new ReplayMove { kind="swap", ax=fourth[0].x, ay=fourth[0].y, bx=fourth[1].x, by=fourth[1].y,
                before=CampaignReplayRules.Fingerprint(board) };
            Check(board.Swap(extra.ax,extra.ay,extra.bx,extra.by).accepted && board.Moves==evidence.movesRemaining-1,
                "A fourth unaided input must work after recovery.");
            extra.after=CampaignReplayRules.Fingerprint(board);
            evidence.fourthInput=extra;
            var route = ChapterTwoReferenceSolver.FindVerifiedRoute(level, evidence.currentSeed, 90000, out var diagnostic);
            Check(route != null, diagnostic);
            evidence.currentMoves = route.actions.Length;
        }

        public static void Run()
        {
            report = new Evidence { status = "FAIL", utc = DateTime.UtcNow.ToString("o"), unity = Application.unityVersion };
            using (var sha = SHA256.Create())
            using (var data = File.OpenRead(typeof(BoardModel).Assembly.Location))
                report.modelAssemblySHA256 = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
            try
            {
                report.cameraAndBottleChecks = ChapterTwoReferenceSourceVerification.RunChecks();
                report.turtleChecks = LateChapterTurtleVerification.RunChecks();
                ChapterTwoReferenceObstacleVerification.CheckSwordRack();
                for (int n = 74; n <= 100; n++)
                {
                    string file = Path.Combine(Application.dataPath, $"HeartOfTheRain/M47/Data/Levels/C02_L{n:D3}.json");
                    var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(file));
                    CheckKnights(level);
                    CheckRacks(level);
                    if (n == 95) CheckSafe(level);
                    if (n == 98) CheckLevel98Retry(file, level);
                    if (n == 77 || n == 93)
                    {
                        var board = new BoardModel(level);
                        int y = n == 77 ? 0 : 2;
                        foreach (var cell in level.activeCells)
                        {
                            bool bare = cell.y == y || cell.y == y + 1;
                            Check((board.At(cell.x, cell.y) == null) == bare, "Exposed soil occupancy differs.");
                            if (bare) report.exposedSoilCells++;
                        }
                    }
                }
                Check(report.exposedSoilCells == 32 && report.safePhases == 3 && report.safeCoins == 25, "Missing focused coverage.");
                report.status = "PASS";
            }
            catch (Exception error) { report.error = error.ToString(); Debug.LogException(error); }
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            File.WriteAllText(Path.Combine(output, "GameplayContacts.json"), JsonUtility.ToJson(report, true) + "\n");
            EditorApplication.Exit(report.status == "PASS" ? 0 : 1);
        }

        [Serializable] sealed class SeedSample
        {
            public string unity, scope, modelAssemblySHA256;
            public int attempts, reachedPlayerChoice, forcedDeadEnds;
            public List<string> deadEndSeeds = new List<string>();
        }

        static IEnumerable<BoardModel> AcceptedInputs(LevelData level, BoardModel source)
        {
            var state = source.Checkpoint();
            foreach (var pair in source.LegalSwaps())
                foreach (bool reverse in new[] { false, true })
                {
                    var a = pair[reverse ? 1 : 0]; var b = pair[reverse ? 0 : 1];
                    var child = BoardModel.FromCheckpoint(level,state);
                    if (child.Swap(a.x,a.y,b.x,b.y).accepted) yield return child;
                }
            foreach (var power in source.Pieces.Values.Where(p => p.family == "power" && !p.CameraBound))
            {
                var child = BoardModel.FromCheckpoint(level,state);
                if (child.Tap(power.x,power.y).accepted) yield return child;
            }
        }

        [Serializable] sealed class BudgetEvidence
        {
            public string scope, unity;
            public int seed, moves, acceptedInputs, wins, bestRemainingGoals;
            public List<int> uniquePlayingCheckpointsAfterMove = new List<int>();
        }

        public static void RunRetiredRetry()
        {
            try
            {
                string path = Path.Combine(Application.dataPath, "HeartOfTheRain/M47/Data/Levels/C02_L098.json");
                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                level.retryOpeningSeeds[0] = 198276;
                var evidence = new BudgetEvidence { scope = "All unaided power taps and legal swaps in both directions through the move budget with the repaired finite egg supply. Only identical serialized full checkpoints at the same depth are merged.",
                    unity = Application.unityVersion, seed = level.retryOpeningSeeds[0], moves = level.movesProposal };
                var opening = new BoardModel(level,(uint)evidence.seed);
                evidence.bestRemainingGoals = opening.Goals.Values.Sum();
                var frontier = new List<BoardCheckpoint> { opening.Checkpoint() };
                for (int turn = 0; turn < level.movesProposal; turn++)
                {
                    var next = new Dictionary<string,BoardCheckpoint>();
                    foreach (var state in frontier)
                        foreach (var child in AcceptedInputs(level,BoardModel.FromCheckpoint(level,state)))
                        {
                            evidence.acceptedInputs++;
                            evidence.bestRemainingGoals = Math.Min(evidence.bestRemainingGoals,child.Goals.Values.Sum());
                            if (child.Status == "Won") evidence.wins++;
                            if (child.Status != "Playing") continue;
                            var checkpoint = child.Checkpoint();
                            next[JsonUtility.ToJson(checkpoint)] = checkpoint;
                        }
                    frontier = next.Values.ToList();
                    evidence.uniquePlayingCheckpointsAfterMove.Add(frontier.Count);
                }
                string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
                File.WriteAllText(Path.Combine(output,"Retry98Budget.json"),JsonUtility.ToJson(evidence,true) + "\n");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        public static void RunAttemptSeeds()
        {
            try
            {
                var sample = new SeedSample { unity = Application.unityVersion, attempts = 256,
                    scope = "First eight unaided moves after a fresh level 98 entry. Follow the only distinct next checkpoint until a real player choice, win or dead end. Seeds use the production attempt ID hash; no profile services are invoked." };
                using (var sha = SHA256.Create())
                using (var data = File.OpenRead(typeof(BoardModel).Assembly.Location))
                    sample.modelAssemblySHA256 = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
                string file = Path.Combine(Application.dataPath, "HeartOfTheRain/M47/Data/Levels/C02_L098.json");
                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(file));
                for (int i = 0; i < sample.attempts; i++)
                {
                    uint seed = ProfileService.AttemptSeed(i.ToString("x32"));
                    var board = new BoardModel(level, seed);
                    for (int turn = 0; turn < 8; turn++)
                    {
                        var continuations = new Dictionary<string, BoardModel>();
                        foreach (var candidate in AcceptedInputs(level,board))
                        {
                            continuations[JsonUtility.ToJson(candidate.Checkpoint())] = candidate;
                            if (continuations.Count > 1) break;
                        }
                        if (continuations.Count > 1) { sample.reachedPlayerChoice++; break; }
                        if (continuations.Count == 0) throw new InvalidOperationException("Playing state without inputs.");
                        board = continuations.Values.Single();
                        if (board.Status == "No legal moves")
                        {
                            sample.forcedDeadEnds++;
                            sample.deadEndSeeds.Add(seed + " at move " + (turn + 1));
                            break;
                        }
                        if (board.Status != "Playing") break;
                    }
                }
                string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
                File.WriteAllText(Path.Combine(output, "AttemptSeeds98.json"), JsonUtility.ToJson(sample, true) + "\n");
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
#endif
