#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterFourPlayability
    {
        [Serializable] sealed class RouteReport
        {
            public int level, seed, activeCells, goals, movesUsed, movesLeft, restoredCheckpoints;
            public int refills, gapCrossings, powerCombinations;
            public string status, definitionSHA256, openingFingerprint, terminalFingerprint;
        }

        public static void Run() => RunChapter(4);
        public static void RunChapterFive() => RunChapter(5);
        public static void RunChapterSix() => RunChapter(6);
        public static void RunChapterSeven() => RunChapter(7);
        public static void RunChapterEight() => RunChapter(8);
        public static void RunChapterNine() => RunChapter(9);
        public static void RunChapterTen() => RunChapter(10);
        public static void VerifyBeforeChapterTen() => VerifyRetainedRoutes(450, "HOTR_CHAPTER10_REGRESSION", "CHAPTER10_BASELINE_CLEAR", 301);

        public static void VerifyRetainedRoutes() => VerifyRetainedRoutes(250, "HOTR_CHAPTER6_REGRESSION", "CHAPTER6_BASELINE_CLEAR");
        public static void VerifyBeforeChapterSeven() => VerifyRetainedRoutes(300, "HOTR_CHAPTER7_REGRESSION", "CHAPTER7_BASELINE_CLEAR");
        public static void VerifyBeforeChapterNine() => VerifyRetainedRoutes(400, "HOTR_CHAPTER9_REGRESSION", "CHAPTER9_BASELINE_CLEAR", 301);

        static void VerifyRetainedRoutes(int last, string directoryVariable, string marker, int first = 151)
        {
            string directory = RequiredEnvironment(directoryVariable);
            string source = Path.Combine(Application.dataPath, "HeartOfTheRain/M47/Data/Levels");
            Parallel.For(first,last+1,new ParallelOptions { MaxDegreeOfParallelism = 4 },number =>
            {
                int chapter = (number - 1) / 50 + 1;
                var json = File.ReadAllText(Path.Combine(source, $"C{chapter:D2}_L{number:D3}.json"));
                var level = JsonUtility.FromJson<LevelData>(json);
                foreach (int seed in new[] {level.tileSeed}.Concat(level.retryOpeningSeeds))
                {
                    string name = seed == level.tileSeed ? $"Level{number}" : $"Level{number}-{seed}";
                    var replay = JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(directory,name+".json")));
                    var report = Replay(level,seed,replay);
                    Require(report!=null,"Archived route failed " + name);
                    Debug.Log($"{marker} {number} {seed} {report.restoredCheckpoints}");
                }
            });
        }

        static void RunChapter(int chapter)
        {
            string prefix = $"CHAPTER{chapter}";
            string setting = $"HOTR_{prefix}_";
            string directory = RequiredEnvironment(setting + "ROUTES");
            string requested = Environment.GetEnvironmentVariable(setting + "LEVELS");
            int first = (chapter - 1) * 50 + 1;
            int[] levels = string.IsNullOrWhiteSpace(requested) ? Enumerable.Range(first, 50).ToArray() :
                requested.Split(',').Select(int.Parse).ToArray();
            Require(levels.All(n => n >= first && n < first + 50) && levels.Distinct().Count() == levels.Length,
                "Choose distinct levels from the requested chapter");
            int milliseconds = int.TryParse(Environment.GetEnvironmentVariable(setting + "SEARCH_MS"), out int value) ? value : 22000;
            bool retry = Environment.GetEnvironmentVariable(setting + "RETRY_ROUTES") == "1";
            bool verifyOnly = Environment.GetEnvironmentVariable(setting + "VERIFY_ONLY") == "1";
            Directory.CreateDirectory(directory);
            string source = Path.Combine(Application.dataPath, "HeartOfTheRain/M47/Data/Levels");
            int failures = 0;
            Parallel.ForEach(levels, new ParallelOptions { MaxDegreeOfParallelism = 4 }, number =>
            {
                try
                {
                    string json = File.ReadAllText(Path.Combine(source, $"C{chapter:D2}_L{number:D3}.json"));
                    var level = JsonUtility.FromJson<LevelData>(json);
                    ValidateDefinition(level, number, chapter);
                    int[] seeds = new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).ToArray();
                    foreach (int seed in seeds)
                    {
                        var opening = new BoardModel(level, (uint)seed);
                        opening.ValidateCampaignOpening();
                        Require(opening.LegalSwaps().Any() || opening.Pieces.Values.Any(p => p.family == "power"), "No opening move");
                    }
                    var missing = new System.Collections.Generic.List<int>();
                    foreach (int seed in retry ? seeds : seeds.Take(1))
                    {
                        string name = seed == level.tileSeed ? $"Level{number}" : $"Level{number}-{seed}";
                        string destination = Path.Combine(directory, name + ".json");
                        var replay = File.Exists(destination) ? JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(destination)) : null;
                        var report = Replay(level, seed, replay);
                        if (!verifyOnly && (chapter == 5 || chapter == 9 || chapter == 10) && report == null && replay != null)
                        {
                            replay = ChapterTwoReferenceSolver.ReproduceRoute(level, seed, replay);
                            report = Replay(level, seed, replay);
                        }
                        if (!verifyOnly && report == null)
                        {
                            replay = ChapterTwoReferenceSolver.FindVerifiedRoute(level, seed, milliseconds, out string diagnostic);
                            File.WriteAllText(Path.Combine(directory, name + "-search.json"), diagnostic);
                            report = Replay(level, seed, replay);
                        }
                        if(report==null){missing.Add(seed);continue;}
                        using (var sha=System.Security.Cryptography.SHA256.Create())
                            report.definitionSHA256=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json))).Replace("-","").ToLowerInvariant();
                        File.WriteAllText(destination, JsonUtility.ToJson(replay, true));
                        File.WriteAllText(Path.Combine(directory, name + "-report.json"), JsonUtility.ToJson(report, true));
                        Debug.Log($"{prefix}_CLEAR {number} {seed} {report.movesUsed}/{level.movesProposal}");
                    }
                    Require(missing.Count==0,(verifyOnly ? "Stored inputs failed for seeds " :
                        $"No clear found in {milliseconds} ms for seeds ") + string.Join(", ",missing));
                }
                catch (Exception exception)
                {
                    System.Threading.Interlocked.Increment(ref failures);
                    Debug.Log($"{prefix}_ROUTE_FAILURE {number} {exception}");
                }
            });
            Debug.Log($"{prefix}_ROUTES {levels.Length-failures}/{levels.Length}");
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        static string RequiredEnvironment(string name) => Environment.GetEnvironmentVariable(name)
            ?? throw new InvalidOperationException(name + " is required");

        static void ValidateDefinition(LevelData level, int number, int chapter)
        {
            Require((chapter switch { 4 => level.IsChapterFour, 5 => level.IsChapterFive,
                6 => level.IsChapterSix, 7 => level.IsChapterSeven, 8 => level.IsChapterEight, 9 => level.IsChapterNine, 10 => level.IsChapterTen, _ => false }) && level.globalLevel == number &&
                level.columns >= 8 && level.columns <= 9 && level.rows >= 9 && level.rows <= 11,
                "Unexpected chapter or board bounds");
            Require(level.activeColors.SequenceEqual(new[] { 1, 2, 4, 5 }), "Unexpected regular palette");
            Require(level.activeCells.GroupBy(cell => cell.x).All(column =>
                level.spawnPoints.Count(entry => entry.x == column.Key && entry.y == column.Max(cell => cell.y)) == 1),
                "Each active column must have its top refill entrance");
        }

        static RouteReport Replay(LevelData level, int seed, CampaignReplay replay)
        {
            if (replay?.actions == null || replay.seed != seed || replay.level != level.globalLevel || replay.budget != level.movesProposal)
                return null;
            var board = new BoardModel(level, (uint)seed);
            string opening = CampaignReplayRules.Fingerprint(board);
            var generators = level.IsChapterNine && seed == level.tileSeed ? new ChapterNineGeneratorReview(level) : null;
            var entrances = level.spawnPoints.ToLookup(point => point.x, point => point.y);
            int checkpoints = 0, refills = 0, gapCrossings = 0, combinations = 0;
            foreach (var action in replay.actions)
            {
                if (action.kind == "swap" && board.At(action.ax,action.ay)?.family == "power" &&
                    board.At(action.bx,action.by)?.family == "power") combinations++;
                if (!CampaignReplayRules.Apply(board, action, out var turn, out _)) return null;
                generators?.Inspect(turn);
                foreach (var motion in turn.steps.SelectMany(step => step.motion))
                {
                    int column = (int)motion.fromX;
                    if (motion.spawned)
                    {
                        Require(motion.fromX == motion.toX && entrances[column].Any(y=>y >= motion.toY && y < motion.fromY),
                            "New gem appeared below the refill entrance");
                        refills++;
                    }
                    if (motion.fromX != motion.toX) continue;
                    for (int y = (int)motion.toY + 1; y < motion.fromY && y < entrances[column].Max(); y++)
                        if (!board.Inside(column, y))
                        {
                            gapCrossings++;
                            break;
                        }
                }
                string state = JsonUtility.ToJson(board.Checkpoint());
                board = BoardModel.FromCheckpoint(level, JsonUtility.FromJson<BoardCheckpoint>(state));
                Require(state == JsonUtility.ToJson(board.Checkpoint()), "Serializing a checkpoint changed board state");
                checkpoints++;
            }
            if (board.Status != "Won" || (level.IsRewardRound ? board.Moves!=0 || board.Goals[BoardModel.RewardCoin]<=0 : board.Goals.Any(goal => goal.Value != 0))) return null;
            if (generators != null) Debug.Log(generators.Summary);
            return new RouteReport
            {
                level = level.globalLevel, seed = seed, activeCells = level.activeCells.Length, goals = level.goals.Length,
                movesUsed = level.movesProposal - board.Moves, movesLeft = board.Moves, status = board.Status,
                openingFingerprint = opening, terminalFingerprint = CampaignReplayRules.Fingerprint(board), restoredCheckpoints = checkpoints,
                refills = refills, gapCrossings = gapCrossings, powerCombinations = combinations
            };
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
