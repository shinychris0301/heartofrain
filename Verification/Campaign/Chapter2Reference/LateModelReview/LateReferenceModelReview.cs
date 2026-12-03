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
    // Copy into a Unity Editor folder in the model-only checkout. Read the actual
    // catalog and existing route archive, writing fresh results only under Output.
    public static class LateReferenceModelReview
    {
        [Serializable] sealed class RouteResult
        {
            public int level, seed, moveBudget, movesUsed;
            public string definitionSHA256, openingFingerprint, routeSource, error;
            public bool openingPassed, checkpointsPassed, won;
        }

        [Serializable] sealed class Report
        {
            public string unity, utc, status, modelAssemblySHA256;
            public List<RouteResult> routes = new List<RouteResult>();
        }

        [Serializable] sealed class FocusedResult
        {
            public string unity, utc, status, error, modelAssemblySHA256;
            public int turtleChecks, sourceChecks, confirmedBareSoilCells;
            public bool swordRackPassed;
        }

        public static void RunObstacles()
        {
            var result = new FocusedResult { unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("o"), status = "FAIL" };
            result.modelAssemblySHA256 = Digest(File.ReadAllBytes(typeof(BoardModel).Assembly.Location));
            try
            {
                result.sourceChecks = ChapterTwoReferenceSourceVerification.RunChecks();
                result.turtleChecks = LateChapterTurtleVerification.RunChecks();
                ChapterTwoReferenceObstacleVerification.CheckSwordRack();
                result.swordRackPassed = true;
                foreach (int number in new[] { 77, 93 })
                {
                    string json = File.ReadAllText(Path.Combine(Application.dataPath,
                        $"HeartOfTheRain/M47/Data/Levels/C02_L{number:D3}.json"));
                    var level = JsonUtility.FromJson<LevelData>(json);
                    var board = new BoardModel(level);
                    int firstRow = number == 77 ? 0 : 2;
                    foreach (var cell in level.activeCells)
                    {
                        bool bare = cell.y == firstRow || cell.y == firstRow + 1;
                        if ((board.At(cell.x, cell.y) == null) != bare)
                            throw new InvalidOperationException($"Level {number} opening occupancy at ({cell.x},{cell.y})");
                        if (bare) result.confirmedBareSoilCells++;
                    }
                }
                if (result.confirmedBareSoilCells != 32) throw new InvalidOperationException("Expected sixteen bare cells on each board.");
                result.status = "PASS";
            }
            catch (Exception error) { result.error = error.ToString(); Debug.LogException(error); }
            var output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            File.WriteAllText(Path.Combine(output, "NativeObstacles.json"), JsonUtility.ToJson(result, true) + "\n");
            EditorApplication.Exit(result.status == "PASS" ? 0 : 1);
        }

        static bool Replay(LevelData level, CampaignReplay route)
        {
            if (route == null || route.actions == null || route.level != level.globalLevel ||
                route.budget != level.movesProposal || route.actions.Length > route.budget || route.expectedStatus != "Won")
                return false;
            var board = new BoardModel(level, (uint)route.seed);
            foreach (var move in route.actions)
            {
                int moves = board.Moves;
                if (!CampaignReplayRules.Apply(board, move, out _, out _) || board.Moves != moves - 1)
                    return false;
                board.Validate();
                var checkpoint = board.Checkpoint();
                board = BoardModel.FromCheckpoint(level, checkpoint);
                if (JsonUtility.ToJson(checkpoint) != JsonUtility.ToJson(board.Checkpoint()))
                    throw new InvalidOperationException("Checkpoint changed board or RNG after an accepted action.");
            }
            return board.Status == "Won" && board.Goals.Values.All(value => value == 0);
        }

        static CampaignReplay[] RoutesIn(string path) => File.Exists(path)
            ? JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(path)).runs
            : Array.Empty<CampaignReplay>();

        static string Digest(byte[] bytes)
        {
            using (var digest = SHA256.Create())
                return BitConverter.ToString(digest.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        public static void Run()
        {
            var report = new Report { unity = Application.unityVersion, utc = DateTime.UtcNow.ToString("o"), status = "RUNNING" };
            report.modelAssemblySHA256 = Digest(File.ReadAllBytes(typeof(BoardModel).Assembly.Location));
            string root = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_SOURCE");
            string output = Environment.GetEnvironmentVariable("HOTR_REFERENCE_MODEL_OUTPUT");
            try
            {
                Directory.CreateDirectory(output);
                string draft = Path.Combine(root, "Verification/Campaign/Chapter2Draft");
                string live = Path.Combine(root, "Unity/Assets/HeartOfTheRain/M47/Data/Levels");
                string outputRoutes = Path.Combine(output, "Replays.json");
                var archived = RoutesIn(Path.Combine(draft, "CheckedReplays.json"));
                var previous = RoutesIn(outputRoutes);
                var wins = new List<CampaignReplay>();

                foreach (int number in Enumerable.Range(73, 28))
                {
                    string name = $"C02_L{number:D3}.json";
                    byte[] bytes = File.ReadAllBytes(Path.Combine(live, name));
                    if (!File.ReadAllBytes(Path.Combine(draft, name)).SequenceEqual(bytes))
                        throw new InvalidOperationException($"Draft/catalog mismatch for {name}.");
                    string sha = Digest(bytes);
                    var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(live, name)));
                    var seeds = number == 73 ? new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).ToArray() : new[] { level.tileSeed };
                    foreach (var seed in seeds)
                    {
                        var row = new RouteResult { level = number, seed = seed, moveBudget = level.movesProposal, definitionSHA256 = sha };
                        report.routes.Add(row);
                        try
                        {
                            var board = new BoardModel(level, (uint)seed);
                            board.ValidateCampaignOpening();
                            row.openingFingerprint = CampaignReplayRules.Fingerprint(board);
                            var checkpoint = board.Checkpoint();
                            var restored = BoardModel.FromCheckpoint(level, checkpoint);
                            if (JsonUtility.ToJson(checkpoint) != JsonUtility.ToJson(restored.Checkpoint()))
                                throw new InvalidOperationException("Opening checkpoint changed board or RNG.");
                            row.openingPassed = true;

                            var route = archived.FirstOrDefault(r => r.level == number && r.seed == seed);
                            row.routeSource = "CheckedReplays.json";
                            if (!Replay(level, route))
                            {
                                route = previous.FirstOrDefault(r => r.level == number && r.seed == seed);
                                row.routeSource = "Current review";
                                if (!Replay(level, route))
                                {
                                    route = ChapterTwoReferenceSolver.FindVerifiedRoute(level, seed, 90000, out string diagnostic);
                                    row.routeSource = "Current solver";
                                    if (route == null) throw new InvalidOperationException(diagnostic);
                                    if (!Replay(level, route)) throw new InvalidOperationException("Fresh solver route failed independent checkpoint replay.");
                                }
                            }
                            row.checkpointsPassed = true;
                            row.won = true;
                            row.movesUsed = route.actions.Length;
                            wins.Add(route);
                        }
                        catch (Exception error) { row.error = error.ToString(); }
                        Debug.Log($"LATE_REFERENCE_MODEL level={number} seed={seed} won={row.won} moves={row.movesUsed} {row.error}");
                        File.WriteAllText(Path.Combine(output, "NativeModel.json"), JsonUtility.ToJson(report, true) + "\n");
                    }
                }
                report.status = report.routes.Count == 30 && report.routes.All(row => row.won) ? "PASS" : "FAIL";
                if (report.status == "PASS")
                    File.WriteAllText(outputRoutes, JsonUtility.ToJson(new CampaignReplaySet
                    {
                        milestone = "Reference campaign levels 73–100",
                        scope = "Unaided model routes with full checkpoint restoration after each action.",
                        runs = wins.ToArray()
                    }, true) + "\n");
                File.WriteAllText(Path.Combine(output, "NativeModel.json"), JsonUtility.ToJson(report, true) + "\n");
                EditorApplication.Exit(report.status == "PASS" ? 0 : 1);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}
#endif
