#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        [Serializable] sealed class ReferenceResults
        {
            public string status = "REFERENCE_REVIEW_IN_PROGRESS";
            public string scope = "Actual Unity board model; openings, unaided diagnostic routes and saved checkpoints. Human play and Android are separate.";
            public List<ReferenceResult> levels = new List<ReferenceResult>();
        }
        [Serializable] sealed class ReferenceResult
        {
            public int level, cells, movesUsed, movesLeft, legalSwaps;
            public bool openingPassed, checkpointPassed, cleared;
            public string error = "";
        }
        public static void IntegrateReferenceCampaign()
        {
            var levels = ReadDrafts();
            Require(levels.Length == 50 && levels.All(level => level.chapterTwoReferenceVersion == 1),
                "Release integration requires all fifty reviewed reference definitions.");
            foreach(var level in levels)Opening(level);
            var preLevel = AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            Require(preLevel && preLevel.gameplay && preLevel.gameplay.boards.levels.Length >= 50,
                "The approved Chapter 1 catalog is missing.");
            var bank = preLevel.gameplay.boards;
            var approved = bank.levels.Take(50).ToArray();
            var originals = approved.Select(asset => asset.text).ToArray();
            var chapter = new List<TextAsset>();
            const string directory = "Assets/HeartOfTheRain/M47/Data/Levels";
            foreach(var level in levels)
            {
                string target = directory + "/" + level.id + ".json";
                File.WriteAllText(target, File.ReadAllText(Path.Combine(Root, level.id + ".json")));
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(target);
                Require(asset && asset.text == File.ReadAllText(Path.Combine(Root, level.id + ".json")),
                    "The imported Chapter 2 definition changed: " + level.id);
                chapter.Add(asset);
            }
            bank.levels = approved.Concat(chapter).ToArray();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Require(bank.levels.Length == 100 && approved.Select((asset,index) =>
                bank.levels[index] == asset && asset.text == originals[index]).All(value => value),
                "Chapter 1 content changed during integration.");
            Debug.Log("PASS_REFERENCE_CAMPAIGN_INTEGRATION_100_CHAPTER_ONE_PRESERVED");
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
        public static void RecordReference()
        {
            string selection = Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_REFERENCE_LEVELS");
            var selected = string.IsNullOrEmpty(selection) ? null : selection.Split(',').Select(int.Parse).ToHashSet();
            var levels = ReadDrafts().Where(level => level.chapterTwoReferenceVersion == 1 &&
                (selected == null || selected.Contains(level.globalLevel))).ToArray();
            var report = new ReferenceResults();
            var archivePath = Path.Combine(Root, "CheckedReplays.json");
            var archive = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(archivePath));
            var runs = archive.runs.ToDictionary(run => run.level);
            foreach (var level in levels)
            {
                var result = new ReferenceResult { level = level.globalLevel };
                report.levels.Add(result);
                try
                {
                    var board = Opening(level);
                    result.cells = board.Active.Count;
                    result.legalSwaps = board.LegalSwaps().Count;
                    result.openingPassed = true;
                    var checkpoint = board.Checkpoint();
                    var restored = BoardModel.FromCheckpoint(level, checkpoint);
                    Require(CampaignReplayRules.Fingerprint(restored) == CampaignReplayRules.Fingerprint(board),
                        "Reference opening did not recover from checkpoint");
                    result.checkpointPassed = true;
                    var replay = CampaignPlayerReview400.RecordDraftReplay(level);
                    foreach (var action in replay.actions)
                    {
                        Require(CampaignReplayRules.Apply(board, action, out var turn, out var error), error);
                        board.Validate();
                    }
                    Require(board.Status == "Won" && board.Goals.Values.All(count => count == 0), "Reference route did not clear");
                    result.cleared = true;
                    result.movesUsed = replay.actions.Length;
                    result.movesLeft = board.Moves;
                    runs[level.globalLevel] = replay;
                }
                catch (Exception error) { result.error = error.ToString(); runs.Remove(level.globalLevel); }
            }
            string directory = Path.Combine(Root, "ReferenceParity");
            Directory.CreateDirectory(directory);
            string output = Path.Combine(directory, "ModelResults.json");
            File.WriteAllText(output, JsonUtility.ToJson(report, true) + "\n");
            archive.runs = runs.Values.OrderBy(run => run.level).ToArray();
            archive.milestone = "Chapter 2 reference-matched candidates";
            archive.scope = "Only the current definitions with a reproduced unaided Unity model clear are included. See ReferenceParity/ModelResults.json for all other candidates.";
            File.WriteAllText(archivePath, JsonUtility.ToJson(archive, true) + "\n");
            foreach (var result in report.levels)
                Debug.Log($"REFERENCE_LEVEL {result.level} opening={result.openingPassed} checkpoint={result.checkpointPassed} clear={result.cleared} moves={result.movesUsed}/{result.movesUsed+result.movesLeft} {result.error}");
            if (Application.isBatchMode) EditorApplication.Exit(report.levels.Any(result => result.error.Length > 0) ? 1 : 0);
        }
    }
}
#endif
