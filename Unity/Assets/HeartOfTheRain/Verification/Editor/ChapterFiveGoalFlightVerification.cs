#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static class ChapterFiveGoalFlightVerification
    {
        [Serializable] sealed class Input { public string kind; public int[] grid; }
        [Serializable] sealed class Receipt { public int level; public long seed; public string status; public Input[] inputs; }
        [Serializable] sealed class Result
        {
            public string family;
            public int level, turns, arrivals, samples, mismatches, lowestCount = int.MaxValue;
            public string firstMismatch;
        }
        [Serializable] sealed class Report { public string unity; public Result[] results; public bool controlsPassed; }

        static string Option(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index < 0 || index + 1 >= args.Length ? fallback : args[index + 1];
        }

        public static void Run()
        {
            string path = Option("-hudGoalReceipts", Path.GetFullPath(Path.Combine(Application.dataPath,
                "../../Verification/Campaign/Release408/Chapter5Android")));
            var report = new Report { unity = Application.unityVersion, results = new[] {
                Replay(path, 249, "sculpture"), Replay(path, 250, "launcher") }, controlsPassed = CheckControls() };
            string json = JsonUtility.ToJson(report, true);
            string output = Option("-hudGoalOutput", null);
            if (output != null) File.WriteAllText(output, json);
            Debug.Log("CHAPTER_FIVE_HUD_FLIGHTS " + json);
            if (!report.controlsPassed || report.results.Any(r => r.mismatches != 0))
                throw new InvalidOperationException("Goal display differs from authoritative collection arrivals.");
        }

        static Result Replay(string directory, int number, string family)
        {
            var receipt = JsonUtility.FromJson<Receipt>(File.ReadAllText(Path.Combine(directory, $"L{number}.json")));
            if (receipt.level != number || receipt.status != "Won" || receipt.inputs.Length == 0)
                throw new InvalidDataException($"Missing completed Android attempt for {number}.");
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/HeartOfTheRain/M47/Data/Levels/C05_L{number}.json");
            var level = JsonUtility.FromJson<LevelData>(asset.text);
            var board = new BoardModel(level, checked((uint)receipt.seed));
            var view = new BoardPresentation { rows = level.rows, columns = level.columns };
            var result = new Result { family = family, level = number };
            foreach (var input in receipt.inputs)
            {
                result.turns++;
                int starting = board.Goals[family];
                var cell = input.grid;
                var move = input.kind == "tap" ? board.Tap(cell[0], cell[1]) : board.Swap(cell[0], cell[1], cell[2], cell[3]);
                if (!move.accepted) throw new InvalidOperationException($"Rejected level {number} turn {result.turns}.");
                var arrivals = new List<float>();
                float start = 0;
                view.ClearPlayback();
                foreach (var phase in BoardPlayback.Build(move.steps, level))
                {
                    var inPhase = phase.collections.Where(c => c.family == family).ToArray();
                    foreach (var collection in inPhase)
                    {
                        if (collection.amount != 1) throw new InvalidOperationException("Expected individually collected obstacles.");
                        arrivals.Add(start + collection.arrival);
                    }
                    view.Add(phase, start);
                    var samples = new List<float> { 0, phase.duration };
                    for (int tick = 1; tick / 120f < phase.duration; tick++) samples.Add(tick / 120f);
                    foreach (var collection in inPhase)
                        foreach (var delta in new[] { -.001f, .001f })
                            if (collection.arrival + delta >= 0 && collection.arrival + delta <= phase.duration)
                                samples.Add(collection.arrival + delta);
                    foreach (float age in samples)
                    {
                        float clock = start + age;
                        if (arrivals.Any(a => Mathf.Abs(a - clock) < .00001f)) continue;
                        int expected = starting - arrivals.Count(a => a <= clock);
                        int visible = view.DisplayGoalsLive(phase, phase.before, age, clock).Single(g => g.family == family).count;
                        result.samples++;
                        result.lowestCount = Math.Min(result.lowestCount, visible);
                        if (visible == expected) continue;
                        result.mismatches++;
                        if (result.firstMismatch == null)
                            result.firstMismatch = $"turn {result.turns}, {phase.kind}, {clock:F4} s, expected {expected}, displayed {visible}";
                    }
                    start += phase.duration;
                }
                result.arrivals += arrivals.Count;
                if (board.Goals[family] != starting - arrivals.Count)
                    throw new InvalidOperationException($"The level {number} model disagrees with its own collected amount.");
            }
            if (board.Status != "Won" || result.arrivals == 0 || board.Goals[family] != 0)
                throw new InvalidOperationException($"Level {number} did not reach its signed goal outcome.");
            return result;
        }

        static bool CheckControls()
        {
            var view = new BoardPresentation();
            var snapshot = new BoardSnapshot { goals = new[] {
                new Goal { family = "crate", count = 1 }, new Goal { family = "sculpture", count = 0 },
                new Goal { family = "launcher", count = 0 } } };
            var phase = new BoardStep { kind = "power", before = snapshot };
            foreach (var goal in snapshot.goals)
                phase.removed.Add(new Removed { piece = new Piece { family = goal.family }, cause = "obstacle", time = .1f });
            var early = view.DisplayGoals(phase, snapshot, .2f);
            var late = view.DisplayGoals(phase, snapshot, .6f);
            return early[0].count == 1 && late.All(goal => goal.count == 0);
        }
    }
}
#endif
