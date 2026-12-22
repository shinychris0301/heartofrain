#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class AttemptSeedPlayerReview
    {
        [Serializable] sealed class Outcome
        {
            public string attemptId, status, terminalFingerprint, error;
            public bool pendingPetalSource;
            public int sample, style, decisionSeed, turns, movesLeft;
            public uint refillSeed;
            public Goal[] remaining;
        }

        [Serializable] sealed class BoardResults
        {
            public int level, budget;
            public Outcome[] attempts;
        }

        // Repeatable UUIDs feed the same public seed function as a local Home launch.
        // A separate part of the digest randomizes choices without reading the refill seed.
        static string AttemptId(string cohort, int level, int sample, out int decisionSeed)
        {
            byte[] digest;
            using (var hash = SHA256.Create())
                digest = hash.ComputeHash(Encoding.ASCII.GetBytes($"HOTR/Chapter6/attempt-study/{cohort}/{level}/{sample}"));
            decisionSeed = BitConverter.ToInt32(digest, 16) & int.MaxValue;
            digest[6] = (byte)((digest[6] & 15) | 64);
            digest[8] = (byte)((digest[8] & 63) | 128);
            return BitConverter.ToString(digest, 0, 16).Replace("-", "").ToLowerInvariant();
        }

        public static void Run() => RunFrom(251);

        public static void RunChaptersFourToSix() => RunFrom(151);

        public static void RunChaptersSevenAndEight() => RunFrom(301, 400);

        static void RunFrom(int firstLevel, int lastLevel = 300)
        {
            string output = Environment.GetEnvironmentVariable("HOTR_ATTEMPT_REVIEW_OUTPUT");
            if (string.IsNullOrEmpty(output)) throw new InvalidOperationException("Set HOTR_ATTEMPT_REVIEW_OUTPUT.");
            string replays = Path.Combine(output, "Replays");
            Directory.CreateDirectory(replays);
            string definitions = Path.Combine(Application.dataPath, "HeartOfTheRain/M47/Data/Levels");
            bool followup = Environment.GetEnvironmentVariable("HOTR_ATTEMPT_FOLLOWUP") == "1";
            bool goalAware = Environment.GetEnvironmentVariable("HOTR_FORWARD_GOAL_AWARE") == "1";
            string requested = Environment.GetEnvironmentVariable("HOTR_FORWARD_LEVELS");
            string cohort = followup ? "followup" : goalAware ? "v2" : "v1";
            if (firstLevel == 151) cohort = "151-300/" + cohort;
            if (firstLevel == 301) cohort = "301-400/" + cohort;
            int samples = followup ? 120 : 30;
            if (followup && (!goalAware || string.IsNullOrEmpty(requested)))
                throw new InvalidOperationException("The follow-up requires the goal-aware policy and explicit level numbers.");
            var levels = string.IsNullOrEmpty(requested) ? Enumerable.Range(firstLevel,lastLevel-firstLevel+1).ToArray() :
                requested.Split(',').Select(int.Parse).ToArray();
            if (levels.Distinct().Count() != levels.Length || levels.Any(n => n < firstLevel || n > lastLevel))
                throw new InvalidOperationException($"Choose distinct levels from {firstLevel} through {lastLevel}.");
            int faults = 0;
            Parallel.ForEach(levels, new ParallelOptions { MaxDegreeOfParallelism = 4 }, number =>
            {
                int chapter = (number-1)/50+1;
                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(definitions, $"C{chapter:D2}_L{number}.json")));
                var result = new BoardResults { level = number, budget = level.movesProposal, attempts = new Outcome[samples] };
                bool keptWin = false;
                for (int sample = 0; sample < samples; sample++)
                {
                    string attempt = AttemptId(cohort, number, sample, out int decisionSeed);
                    uint seed = ProfileService.AttemptSeed(attempt);
                    int style = sample % 3;
                    var trial = ChapterSixForwardPlayer.Play(level, unchecked((int)seed), style, decisionSeed);
                    result.attempts[sample] = new Outcome {
                        attemptId = attempt, refillSeed = seed, sample = sample, style = style,
                        decisionSeed = decisionSeed, status = trial.status, turns = trial.turns, movesLeft = trial.movesLeft,
                        remaining = trial.remaining, pendingPetalSource = trial.pendingPetalSource,
                        terminalFingerprint = trial.terminalFingerprint, error = trial.error
                    };
                    if (trial.status == "Won" && !keptWin)
                    {
                        var replay = ChapterSixForwardPlayer.Replay(level, trial);
                        File.WriteAllText(Path.Combine(replays, $"Level{number}.json"), JsonUtility.ToJson(replay));
                        File.WriteAllText(Path.Combine(replays, $"Level{number}-attempt.txt"), attempt);
                        keptWin = true;
                    }
                    if (trial.status == "Fault") Interlocked.Increment(ref faults);
                }
                File.WriteAllText(Path.Combine(output, $"Level{number}.json"), JsonUtility.ToJson(result));
                Debug.Log($"ATTEMPT_PLAYER {number} wins={result.attempts.Count(a => a.status == "Won")}/{samples}");
            });
            Debug.Log($"ATTEMPT_PLAYER_COMPLETE trials={samples * levels.Length} faults={faults}");
            EditorApplication.Exit(faults == 0 ? 0 : 1);
        }
    }
}
#endif
