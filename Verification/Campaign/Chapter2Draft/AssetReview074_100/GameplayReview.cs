#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class GameplayReview
    {
        [Serializable] sealed class RunEvidence
        {
            public int level, seed, budget, moves, checkpointRestores, floorChanges, turtleRolls, eggBirths, swordsCollected;
            public string definitionSHA256, openingFingerprint, error;
            public string[] damagedFamilies, removedFamilies;
            public Goal[] openingGoals;
            public bool won;
        }

        [Serializable] sealed class Summary
        {
            public string status, unity, modelAssemblySHA256, utc;
            public List<RunEvidence> routes = new List<RunEvidence>();
        }

        static string Digest(string file)
        {
            using (var sha = SHA256.Create())
            using (var input = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
        }

        static void Require(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException(message);
        }

        static BoardModel Restore(LevelData level, BoardModel board, RunEvidence row)
        {
            board.Validate();
            var checkpoint = board.Checkpoint();
            var restored = BoardModel.FromCheckpoint(level, checkpoint);
            Require(JsonUtility.ToJson(checkpoint) == JsonUtility.ToJson(restored.Checkpoint()),
                "Checkpoint changed board or RNG.");
            row.checkpointRestores++;
            return restored;
        }

        static void Replay(LevelData level, CampaignReplay route, RunEvidence row)
        {
            var board = new BoardModel(level, (uint)row.seed);
            board.ValidateCampaignOpening();
            row.openingFingerprint = CampaignReplayRules.Fingerprint(board);
            row.openingGoals = board.Goals.OrderBy(g => g.Key).Select(g => new Goal { family = g.Key, count = g.Value }).ToArray();
            board = Restore(level, board, row);
            var damaged = new HashSet<string>();
            var removed = new HashSet<string>();
            Require(route.level == level.globalLevel && route.seed == row.seed && route.budget == row.budget &&
                route.expectedStatus == "Won" && route.actions.Length <= row.budget, "Invalid route identity or budget.");
            foreach (var action in route.actions)
            {
                int beforeMoves = board.Moves, beforeReserve = board.RemainingEggReserve;
                int beforeEggs = board.Goals.TryGetValue("egg", out int eggs) ? eggs : 0;
                int beforeSwords = board.Goals.TryGetValue("sword", out int swords) ? swords : 0;
                Require(CampaignReplayRules.Apply(board, action, out var turn, out var error), error);
                Require(board.Moves == beforeMoves - 1, "Unaided move did not consume one move.");
                int released = 0, eggRemovals = 0, eggBirths = 0;
                foreach (var step in turn.steps)
                {
                    foreach (var hit in step.damage) damaged.Add(hit.family);
                    foreach (var removal in step.removed)
                    {
                        removed.Add(removal.piece.family);
                        if (removal.piece.family == "egg") eggRemovals++;
                    }
                    released += step.collections.Where(c => c.family == "sword").Sum(c => c.amount);
                    row.floorChanges += step.floorChanges.Count;
                    if (step.turtleRoll != null) row.turtleRolls++;
                    if (level.referenceEggReserve > 0)
                        eggBirths += step.motion.Count(m => m.spawned && step.after.pieces.Any(p => p.id == m.id && p.family == "egg"));
                }
                if (level.referenceEggReserve > 0)
                    Require(beforeReserve - board.RemainingEggReserve == eggBirths &&
                        beforeEggs - board.Goals["egg"] == eggRemovals, "Finite egg supply or goal debited incorrectly.");
                if (board.Goals.ContainsKey("sword"))
                    Require(beforeSwords - board.Goals["sword"] == released, "Sword flight and goal credit disagree.");
                row.eggBirths += eggBirths;
                row.swordsCollected += released;
                row.moves++;
                board = Restore(level, board, row);
            }
            row.damagedFamilies = damaged.OrderBy(k => k).ToArray();
            row.removedFamilies = removed.OrderBy(k => k).ToArray();
            Require(board.Status == "Won" && board.Goals.Values.All(value => value == 0) &&
                board.RemainingEggReserve == 0, "Unaided replay did not settle all goals.");
            var end = JsonUtility.ToJson(board.Checkpoint());
            Require(!board.Tap(0, 0).accepted && end == JsonUtility.ToJson(board.Checkpoint()), "A terminal input changed the completed checkpoint.");
            row.won = true;
        }

        static CampaignReplay[] LoadRoutes(string path)
        {
            return File.Exists(path) ? JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(path)).runs : Array.Empty<CampaignReplay>();
        }

        public static void Run()
        {
            string root = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            string draft = Path.Combine(root, "Verification/Campaign/Chapter2Draft");
            string replayPath = Path.Combine(output, "GameplayReplays.json");
            var archive = LoadRoutes(replayPath).Concat(LoadRoutes(Path.Combine(draft, "AssetReview074_100/GameplayReplays.json")))
                .Concat(LoadRoutes(Path.Combine(draft, "CheckedReplays.json")))
                .GroupBy(r => (r.level, r.seed)).ToDictionary(k => k.Key, k => k.First());
            var wins = new List<CampaignReplay>();
            var summary = new Summary { status = "RUNNING", unity = Application.unityVersion,
                modelAssemblySHA256 = Digest(typeof(BoardModel).Assembly.Location), utc = DateTime.UtcNow.ToString("o") };
            try
            {
                foreach (int number in Enumerable.Range(74, 27))
                {
                    string file = $"C02_L{number:D3}.json";
                    string path = Path.Combine(root, "Unity/Assets/HeartOfTheRain/M47/Data/Levels", file);
                    string sha = Digest(path);
                    Require(sha == Digest(Path.Combine(draft, file)), "Catalog and draft differ for " + file);
                    var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
                    var seeds = new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).ToArray();
                    Require(seeds.Length == 3 && seeds.Distinct().Count() == 3, "Expected three distinct seeds for " + file);
                    foreach (int seed in seeds)
                    {
                        var row = new RunEvidence { level = number, seed = seed, budget = level.movesProposal, definitionSHA256 = sha };
                        summary.routes.Add(row);
                        try
                        {
                            if (!archive.TryGetValue((number, seed), out var route))
                            {
                                route = ChapterTwoReferenceSolver.FindVerifiedRoute(level, seed, 90000, out var diagnostic);
                                Require(route != null, diagnostic);
                            }
                            Replay(level, route, row);
                            wins.Add(route);
                        }
                        catch (Exception error) { row.error = error.ToString(); }
                        Debug.Log($"ASSET_REVIEW_ROUTE level={number} seed={seed} won={row.won} moves={row.moves} {row.error}");
                    }
                    File.WriteAllText(replayPath, JsonUtility.ToJson(new CampaignReplaySet {
                        scope = "Verified unaided openings and retries for levels 74 through 100.", runs = wins.ToArray() }, true) + "\n");
                    File.WriteAllText(Path.Combine(output, "GameplayResults.json"), JsonUtility.ToJson(summary, true) + "\n");
                }
                summary.status = summary.routes.Count == 81 && summary.routes.All(r => r.won) ? "PASS" : "FAIL";
                File.WriteAllText(Path.Combine(output, "GameplayResults.json"), JsonUtility.ToJson(summary, true) + "\n");
                EditorApplication.Exit(summary.status == "PASS" ? 0 : 1);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
#endif
