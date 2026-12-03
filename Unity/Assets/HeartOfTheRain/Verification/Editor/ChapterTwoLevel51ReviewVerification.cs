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
    // Owner review is restricted to Level 51. This entry never loads another level.
    public static class ChapterTwoLevel51ReviewVerification
    {
        [Serializable] sealed class Source { public string path, sha256; }
        [Serializable] sealed class Ledger { public int level, columns, rows, moves; public string[] gridTopDown; public Source[] sources; }
        [Serializable] sealed class SeedResult
        {
            public int seed, movesUsed, movesLeft, checkpointChecks, sweptCrates, deliveries;
            public string status, openingFingerprint, finalFingerprint;
            public CampaignReplay route;
        }
        [Serializable] sealed class Report
        {
            public string status = "RUNNING", error, definitionSha256, ledgerSha256;
            public string scope = "Level 51 only. Actual Unity BoardModel, current source parity, authored and two configured retry seeds, full row sweep, settled checkpoint/RNG restoration and all-goal clears. Offline lookahead proves reachability; it does not prove human balance, OS input or Android rendering.";
            public int checks, activeCells, crates, plainCrates, reinforcedCrates;
            public List<SeedResult> seeds = new List<SeedResult>();
        }
        static Report report;
        static string Project => Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        static string Folder => Path.Combine(Project, "Verification/Campaign/Chapter2Reference/Level51Review/Native");
        static void Need(bool condition, string message) { report.checks++; if (!condition) throw new InvalidOperationException(message); }
        static string Hash(string path) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(); }
        static string Fingerprint(BoardModel board) => CampaignReplayRules.Fingerprint(board);
        static BoardModel Restore(LevelData level, BoardModel board, SeedResult row)
        {
            var checkpoint = board.Checkpoint();
            var restored = BoardModel.FromCheckpoint(level, checkpoint);
            Need(JsonUtility.ToJson(checkpoint) == JsonUtility.ToJson(restored.Checkpoint()), "Settled restoration changed state, identities or refill RNG.");
            row.checkpointChecks++;
            return restored;
        }
        static void CheckSource(LevelData level, Ledger ledger)
        {
            Need(level.globalLevel == 51 && level.id == "C02_L051" && ledger.level == 51, "This fixture only accepts Level 51.");
            Need(level.columns == 9 && level.rows == 9 && ledger.columns == 9 && ledger.rows == 9 && level.movesProposal == 23 && ledger.moves == 23, "The source mask or move budget differs.");
            report.activeCells = level.activeCells.Length;
            report.crates = level.obstacles.Count(cell => cell.family == "crate");
            report.plainCrates = level.obstacles.Count(cell => cell.family == "crate" && cell.hp == 1);
            report.reinforcedCrates = level.obstacles.Count(cell => cell.family == "crate" && cell.hp == 2);
            Need(report.activeCells == 81 && level.activeCells.Select(cell => cell.y * 9 + cell.x).Distinct().Count() == 81 && level.activeCells.All(cell => cell.x >= 0 && cell.x < 9 && cell.y >= 0 && cell.y < 9), "The full 81-cell source mask differs.");
            Need(report.crates == 44 && report.plainCrates == 8 && report.reinforcedCrates == 36, "The source crate stages or counts differ.");
            Need(level.initialTiles.Length == 36 && level.initialPowerUps.Length == 0 && level.obstacles.Length == 45, "The source opening contains invented or missing pieces.");
            Need(level.activeColors.SequenceEqual(new[] { 1, 2, 4, 5 }) && level.anchoredCrates && level.millCartCrateSweep && level.millCartSweepVersion == 1, "Approved palette or scoped cart rules differ.");
            Need(level.goals.Length == 2 && level.goals.Single(goal => goal.family == "crate").count == 44 && level.goals.Single(goal => goal.family == "millcart").count == 1, "The source goals differ.");
            Need(level.millCartOpeningSwap.Length == 2 && level.millCartOpeningSwap[0].x == 7 && level.millCartOpeningSwap[0].y == 7 && level.millCartOpeningSwap[1].x == 8 && level.millCartOpeningSwap[1].y == 7, "The highlighted source swap differs.");
            Need(ledger.gridTopDown.Length == 9 && ledger.gridTopDown.All(row => row.Length == 9), "Invalid retained source grid.");
            for (int row = 0; row < 9; row++) for (int x = 0; x < 9; x++)
            {
                int y = 8 - row; char symbol = ledger.gridTopDown[row][x];
                var obstacle = level.obstacles.SingleOrDefault(cell => cell.x == x && cell.y == y);
                if (symbol == 'c' || symbol == 'C' || symbol == 'A')
                    Need(obstacle != null && obstacle.family == (symbol == 'A' ? "millcart" : "crate") && obstacle.hp == (symbol == 'C' ? 2 : 1), "Source obstacle differs at " + x + "," + row);
                else
                {
                    int color = symbol == 'g' ? 1 : symbol == 'r' ? 2 : symbol == 'y' ? 4 : symbol == 'b' ? 5 : -1;
                    var tile = level.initialTiles.SingleOrDefault(cell => cell.x == x && cell.y == y);
                    Need(obstacle == null && color >= 0 && tile != null && tile.color == color, "Source opening color differs at " + x + "," + row);
                }
            }
            foreach (var source in ledger.sources) Need(Hash(Path.Combine(Project, source.path)) == source.sha256, "Retained source evidence changed: " + source.path);
        }
        static void Play(LevelData level, CampaignReplay route, SeedResult row)
        {
            var board = new BoardModel(level, (uint)row.seed);
            board.ValidateCampaignOpening(); row.openingFingerprint = Fingerprint(board);
            board = Restore(level, board, row);
            string beforeReject = JsonUtility.ToJson(board.Checkpoint());
            Need(!board.Swap(0, 4, 1, 4).accepted && !board.Tap(7, 7).accepted && beforeReject == JsonUtility.ToJson(board.Checkpoint()), "The guided gate must reject unrelated input without move, goal or RNG mutation.");
            int index = 0;
            foreach (var action in route.actions)
            {
                index++; int moves = board.Moves;
                Need(CampaignReplayRules.Apply(board, action, out var turn, out var error), "Action " + index + ": " + error);
                Need(board.Moves == moves - 1, "Every accepted command must cost exactly one authored move.");
                board.Validate();
                if (index == 1)
                {
                    var sweep = turn.steps.Single(step => step.kind == "cartTravel");
                    var motion = sweep.motion.Single();
                    Need(motion.fromX == 8 && motion.toX == 0 && motion.fromY == 8 && motion.toY == 8, "The cart must traverse all eight top cells leftward before gravity.");
                    Need(sweep.damage.Count == 8 && sweep.damage.Select(hit => hit.x).SequenceEqual(Enumerable.Range(0, 8).Reverse()) && sweep.damage.All(hit => hit.family == "crate" && hit.beforeHP == 1 && hit.afterHP == 0), "The eight source crates must break once in travel order.");
                    Need(sweep.damage.Zip(sweep.damage.Skip(1), (a, b) => a.time < b.time).All(value => value), "Sweep contact times must be strictly ordered.");
                    Need(sweep.after.goals.Single(goal => goal.family == "crate").count == 36 && sweep.after.goals.Single(goal => goal.family == "millcart").count == 1 && sweep.after.pieces.Count(piece => piece.family == "crate" && piece.hp == 2) == 36, "The opening sweep must retain the lower 36 reinforced crates and undelivered cart objective.");
                    row.sweptCrates = 8;
                    Need(board.Moves == 22 && !board.MillCartOpeningPending, "The guided opening must charge once and retire its gate.");
                }
                foreach (var step in turn.steps.Where(step => step.kind == "cartExit"))
                {
                    row.deliveries += step.removed.Count(piece => piece.piece.family == "millcart");
                    Need(step.before.goals.Single(goal => goal.family == "millcart").count == 1 && step.after.goals.Single(goal => goal.family == "millcart").count == 0, "Bottom delivery must collect the single cart once.");
                }
                board = Restore(level, board, row);
            }
            row.movesUsed = route.actions.Length; row.movesLeft = board.Moves; row.finalFingerprint = Fingerprint(board); row.status = board.Status;
            Need(row.deliveries == 1 && board.Status == "Won" && board.Goals.Values.All(count => count == 0) && row.movesUsed <= 23, "The source board must clear every goal without extra moves or tools.");
            string won = JsonUtility.ToJson(board.Checkpoint());
            Need(!board.Tap(0, 0).accepted && won == JsonUtility.ToJson(board.Checkpoint()), "A settled win must not debit or collect again.");
        }
        public static void Run()
        {
            report = new Report(); Directory.CreateDirectory(Folder);
            try
            {
                string path = Path.Combine(Project, "Verification/Campaign/Chapter2Draft/C02_L051.json");
                string raw = File.ReadAllText(path), ledgerPath = Path.Combine(Project, "Verification/Campaign/Chapter2Reference/Layouts/Level051.json");
                report.definitionSha256 = Hash(path); report.ledgerSha256 = Hash(ledgerPath);
                Need(Hash(Path.Combine(Application.dataPath, "HeartOfTheRain/M47/Data/Levels/C02_L051.json")) == report.definitionSha256, "Live Level 51 differs from its reviewed draft.");
                var original = JsonUtility.FromJson<LevelData>(raw);
                CheckSource(original, JsonUtility.FromJson<Ledger>(File.ReadAllText(ledgerPath)));
                Need(original.tileSeed == 51023 && original.retryOpeningStyle == "fixed" && original.retryOpeningSeeds.SequenceEqual(new[] { 151042, 251056 }), "Configured Level 51 seeds changed.");
                var archive = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project, "Verification/Campaign/Chapter2Draft/CheckedReplays.json")));
                foreach (int seed in new[] { original.tileSeed }.Concat(original.retryOpeningSeeds))
                {
                    var level = JsonUtility.FromJson<LevelData>(raw);
                    var row = new SeedResult { seed = seed }; report.seeds.Add(row);
                    string diagnostic = "";
                    row.route = seed == original.tileSeed ? archive.runs.Single(route => route.level == 51) : ChapterTwoReferenceSolver.FindVerifiedRoute(level, seed, 15000, out diagnostic);
                    if (diagnostic.Length > 0) File.WriteAllText(Path.Combine(Folder, "Search_" + seed + ".json"), diagnostic + "\n");
                    Need(row.route != null && row.route.seed == seed && row.route.level == 51 && row.route.budget == 23, "No verified native-budget route was found for seed " + seed);
                    Play(level, row.route, row);
                    Debug.Log("PASS_LEVEL51_REVIEW_SEED seed=" + seed + " moves=" + row.movesUsed + " left=" + row.movesLeft + " checkpoints=" + row.checkpointChecks);
                }
                Need(Hash(path) == report.definitionSha256, "Verification must not mutate the authored definition.");
                var routes = new CampaignReplaySet { milestone = "Level 51 owner-review seeds", scope = "Only Level51, authored51023 and configured retries151042/251056. Every route clears the unchanged81-cell44-crate23-move board after every settled command is checkpoint-restored.", runs = report.seeds.Select(row => row.route).ToArray() };
                File.WriteAllText(Path.Combine(Folder, "Level51RetryReplays.json"), JsonUtility.ToJson(routes, true) + "\n");
                report.status = "PASS_LEVEL51_CURRENT_SOURCE_AND_RETRIES";
                Debug.Log(report.status + " checks=" + report.checks);
            }
            catch (Exception error) { report.status = "FAIL_LEVEL51_REVIEW"; report.error = error.ToString(); Debug.LogException(error); }
            File.WriteAllText(Path.Combine(Folder, "Verification.json"), JsonUtility.ToJson(report, true) + "\n");
            if (Application.isBatchMode) EditorApplication.Exit(report.status.StartsWith("PASS_", StringComparison.Ordinal) ? 0 : 1);
        }
    }
}
#endif
