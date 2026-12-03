#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ApprovedModelReview
    {
        [Serializable] sealed class Inputs { public Input[] levels; }
        [Serializable] sealed class Input
        {
            public int level;
            public string build, approval, approvalSHA256, receipt, receiptSHA256, definitionSHA256;
            public string definitionWitness, definitionWitnessSHA256, replays, replaysSHA256, routeWitness, routeWitnessSHA256;
        }
        [Serializable] sealed class Row
        {
            public int level, seed, budget, moves, restoredCheckpoints, matchedArchivedCheckpoints;
            public string approvedBuild, definitionSHA256, openingFingerprint, error;
            public Goal[] openingGoals;
            public bool won;
        }
        [Serializable] sealed class Report
        {
            public string status, unity, utc, modelAssemblySHA256, approvedInputsSHA256, error;
            public List<Row> routes = new List<Row>();
        }
        [Serializable] sealed class SavedActions { public SeedActions[] routes; }
        [Serializable] sealed class SeedActions { public int seed; public ActionHash[] actions; }
        [Serializable] sealed class ActionHash { public int index; public string checkpointSHA256; }

        static string SHA(string file)
        {
            using (var sha = SHA256.Create())
            using (var input = File.OpenRead(file))
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
        }

        static void Require(bool condition, string error)
        {
            if (!condition) throw new InvalidOperationException(error);
        }

        static string BoundFile(string root, string relative, string sha)
        {
            var file = Path.Combine(root, relative);
            Require(SHA(file) == sha, "Changed approval input: " + relative);
            return file;
        }

        static BoardModel Restore(LevelData level, BoardModel board)
        {
            var checkpoint = board.Checkpoint();
            var restored = BoardModel.FromCheckpoint(level, checkpoint);
            Require(JsonUtility.ToJson(restored.Checkpoint()) == JsonUtility.ToJson(checkpoint), "Checkpoint or refill RNG changed on restore.");
            return restored;
        }

        static void CheckLevel(string root, Input item, Report report)
        {
            var approval = BoundFile(root, item.approval, item.approvalSHA256);
            BoundFile(root, item.receipt, item.receiptSHA256);
            Require(File.ReadAllText(approval).Contains(item.receiptSHA256), "Receipt hash missing from owner approval.");
            var definitionWitness = BoundFile(root, item.definitionWitness, item.definitionWitnessSHA256);
            var routeWitness = BoundFile(root, item.routeWitness, item.routeWitnessSHA256);
            Require(File.ReadAllText(definitionWitness).IndexOf(item.definitionSHA256, StringComparison.OrdinalIgnoreCase) >= 0 &&
                File.ReadAllText(routeWitness).IndexOf(item.replaysSHA256, StringComparison.OrdinalIgnoreCase) >= 0,
                "The review artifacts must bind the exact definition and retained route hashes.");
            var routesFile = BoundFile(root, item.replays, item.replaysSHA256);
            string name = $"C02_L{item.level:D3}.json";
            BoundFile(root, "Verification/Campaign/Chapter2Draft/" + name, item.definitionSHA256);
            var live = BoundFile(root, "Unity/Assets/HeartOfTheRain/M47/Data/Levels/" + name, item.definitionSHA256);
            var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(live));
            var runs = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(routesFile)).runs;
            Require(runs != null && runs.Length == 3 && level.globalLevel == item.level &&
                runs.Select(run => run.seed).OrderBy(seed => seed).SequenceEqual(new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).OrderBy(seed => seed)),
                "Expected all three approved authored/retry seeds for Level " + item.level);
            string checkpoints = Path.Combine(Path.GetDirectoryName(routesFile), "Checkpoints");
            var storedHashes = item.level >= 52 && item.level <= 56 ? JsonUtility.FromJson<SavedActions>(
                File.ReadAllText(Path.Combine(Path.GetDirectoryName(routesFile), "Verification.json"))).routes : null;
            foreach (var route in runs)
            {
                var row = new Row { level = item.level, approvedBuild = item.build, seed = route.seed, budget = level.movesProposal, definitionSHA256 = item.definitionSHA256 };
                report.routes.Add(row);
                try
                {
                    Require(route.level == item.level && route.budget == row.budget && route.expectedStatus == "Won" &&
                        route.actions.Length <= row.budget, "Approved route identity/budget mismatch.");
                    var board = new BoardModel(level, (uint)route.seed);
                    board.ValidateCampaignOpening();
                    row.openingGoals = board.Goals.OrderBy(g => g.Key).Select(g => new Goal { family = g.Key, count = g.Value }).ToArray();
                    row.openingFingerprint = CampaignReplayRules.Fingerprint(board);
                    board = Restore(level, board);
                    row.restoredCheckpoints++;
                    var hashes = storedHashes?.Single(seed => seed.seed == route.seed).actions;
                    for (int i = 0; i < route.actions.Length; i++)
                    {
                        int before = board.Moves;
                        Require(CampaignReplayRules.Apply(board, route.actions[i], out _, out string message), $"Action {i + 1}: {message}");
                        Require(board.Moves == before - 1, "Move cost changed.");
                        row.moves++;
                        board.Validate();
                        board = Restore(level, board);
                        row.restoredCheckpoints++;
                        if (hashes != null)
                        {
                            string hash;
                            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(
                                Encoding.UTF8.GetBytes(JsonUtility.ToJson(board.Checkpoint())))).Replace("-", "").ToLowerInvariant();
                            Require(hashes.Length == route.actions.Length && hashes[i].index == i && hashes[i].checkpointSHA256 == hash,
                                $"Archived checkpoint digest differs after action {i + 1}.");
                            row.matchedArchivedCheckpoints++;
                        }
                        if (Directory.Exists(checkpoints))
                        {
                            string archived = Path.Combine(checkpoints, $"Natural_{route.seed}_A{i}.json");
                            var old = JsonUtility.FromJson<BoardCheckpoint>(File.ReadAllText(archived));
                            Require(JsonUtility.ToJson(old) == JsonUtility.ToJson(board.Checkpoint()), $"Archived checkpoint differs after action {i + 1}.");
                            row.matchedArchivedCheckpoints++;
                        }
                    }
                    Require(board.Status == "Won" && board.Goals.Values.All(count => count == 0), "At least one objective is incomplete.");
                    row.won = true;
                }
                catch (Exception error) { row.error = error.ToString(); }
            }
        }

        public static void Run()
        {
            var report = new Report { status = "FAIL", unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("o"),
                modelAssemblySHA256 = SHA(typeof(BoardModel).Assembly.Location) };
            string root = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            try
            {
                string inputs = Path.Combine(root, "Verification/Campaign/Chapter2Draft/Review051_072/ApprovedReplayInputs.json");
                report.approvedInputsSHA256 = SHA(inputs);
                var levels = JsonUtility.FromJson<Inputs>(File.ReadAllText(inputs)).levels;
                Require(levels.Select(level => level.level).SequenceEqual(Enumerable.Range(51, 22)), "Expected levels 51–72 exactly once.");
                foreach (var item in levels) CheckLevel(root, item, report);
                if (report.routes.Count == 66 && report.routes.All(r => r.won)) report.status = "PASS";
            }
            catch (Exception error) { report.error = error.ToString(); }
            File.WriteAllText(Path.Combine(output, "ApprovedNativeModel.json"), JsonUtility.ToJson(report, true) + "\n");
            EditorApplication.Exit(report.status == "PASS" ? 0 : 1);
        }
    }
}
#endif
