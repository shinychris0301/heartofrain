#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.RuStore.Editor;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string NineOpeningFlag = "HOTR_CHAPTER9_OPENINGS";

        [InitializeOnLoadMethod]
        static void ResumeChapterNineOpenings()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(NineOpeningFlag) == "1")
                capture = ChapterNineScreens();
        }

        public static void CaptureChapterNine()
        {
            Environment.SetEnvironmentVariable(NineOpeningFlag, "1");
            capture = ChapterNineScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterNineScreens() => CampaignOpeningScreens(401, 9);

        public static void VerifyChapterNine()
        {
            var blockers = RuStoreReleasePreflight.CampaignDimensionBlockers();
            Require(blockers.Count == 0, string.Join("\n", blockers));
            var assets = ChapterThreeAssets();
            var catalog = assets.gameplay.boards.levels;
            var campaign = catalog.Select(asset => JsonUtility.FromJson<LevelData>(asset.text)).ToArray();
            Require(campaign.Length == 450, "Campaign frontier");
            string snapshots = Path.Combine(ScreenshotFolder, "Snapshots");
            Directory.CreateDirectory(snapshots);
            foreach (int number in Enumerable.Range(401, 50))
            {
                var level = campaign[number - 1];
                Require(level.IsChapterNine && VersionedLevel117.MatchesNumber(level, number), $"Level {number} binding");
                Require(level.activeColors.SequenceEqual(new[] { 1, 2, 4, 5 }), $"Level {number} regular colors");
                var seeds = new[] { level.tileSeed }.Concat(level.retryOpeningSeeds ?? Array.Empty<int>()).ToArray();
                Require(seeds.Length == 3 && seeds.Distinct().Count() == 3, $"Level {number} retry seeds");
                foreach (int seed in seeds)
                {
                    var board = new BoardModel(level, (uint)seed);
                    board.ValidateCampaignOpening();
                    if (seed == level.tileSeed)
                        File.WriteAllText(Path.Combine(snapshots, $"Level{number}.json"), JsonUtility.ToJson(board.Snapshot()));
                    CheckChapterFourCheckpoint(board);
                    var turn = PlayFirstChapterEightInput(board);
                    Require(turn != null && turn.accepted && board.Moves == level.movesProposal - 1 &&
                        board.Status != "Engine fault" && board.Status != "Resolution limit", $"Level {number} first move, seed {seed}");
                    CheckChapterFourCheckpoint(board);
                }
                string expected = number == 401 ? "snow" : number == 405 ? "blueprint" : null;
                var planned = ObstacleIntroductionRules.Plan(level, number - 1, false, false);
                var fromCatalog = ObstacleIntroductionRules.Plan(level, campaign, number - 1, false, false);
                Require(planned.Length == (expected == null ? 0 : 1) &&
                    planned.Select(c => c.Family).SequenceEqual(fromCatalog.Select(c => c.Family)), $"Level {number} cards");
                if (expected != null)
                {
                    var card = planned.Single();
                    Require(card.Family == expected && assets.gameplay.Get(card.ArtKey), $"Level {number} tutorial art");
                    Require(Enumerable.Range(0,5).All(i => !string.IsNullOrEmpty(card.Title(i)) &&
                        !string.IsNullOrEmpty(card.Instruction(i))), "All supported tutorial languages");
                    Require(!ObstacleIntroductionRules.Plan(level, number - 1, true, false).Any() &&
                        !ObstacleIntroductionRules.Plan(level, number - 1, false, true).Any(), "No repeat on retry or resume");
                }
                Debug.Log($"CHAPTER9_MODEL_OK {number} cells={level.activeCells.Length} seeds=3");
            }
            Require(assets.gameplay.Get(GameplayHUD.GoalSprite("snow")), "Snow goal art");
            CheckChapterNineSettlement(catalog.Length);
            Debug.Log("CHAPTER9_VERIFIED 50 levels, 150 openings and first turns, checkpoints, tutorials and settlement.");
        }

        static void CheckChapterNineSettlement(int available)
        {
            Require(CampaignFrontier.DisplayLevel(400, 400, available) == 401 &&
                !CampaignFrontier.IsBeyondAvailable(401, 400, available) &&
                CampaignFrontier.DisplayLevel(450, 450, available) == 451 &&
                CampaignFrontier.IsBeyondAvailable(451, 450, available), "Chapter 9 unlock and Chapter 10 frontier");
            var art = CelebrationAssets.Load().Chapter(9);
            var journey = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            Require(ChapterCelebrationPlayer.Available(9) && art.restoration == journey.Find("Chapter009") &&
                art.hook == journey.Find("Chapter010"), "Chapter 9 finale and Chapter 10 frontier artwork");

            var oldSave = PlayerProfile.New(new int[4]);
            oldSave.completed = oldSave.currentLevel = 400;
            var oldProfile = new ProfileService(new MemoryProfileRepository(oldSave));
            string opening = Guid.NewGuid().ToString("N");
            oldProfile.Reserve(opening, 401, "chapter-nine-opening", new int[4], 0, 1);
            oldProfile.CommitStart(opening);
            Require(oldProfile.Win(opening).firstClear && oldProfile.Read().currentLevel == 402,
                "A save retained at the former level cap can start and settle level 401.");

            var save = PlayerProfile.New(new int[4]);
            save.completed = 449;
            save.currentLevel = 450;
            var profile = new ProfileService(new MemoryProfileRepository(save));
            for (int chapter = 1; chapter < 9; chapter++)
            {
                profile.OpenChapterChest(chapter);
                profile.AcknowledgeChapterChest(chapter);
            }
            string final = Guid.NewGuid().ToString("N");
            profile.Reserve(final, 450, "chapter-nine-finale", new int[4], 0, 1);
            profile.CommitStart(final);
            Require(profile.Win(final).firstClear, "Level 450 first clear");
            var earned = profile.Read();
            Require(earned.completed == 450 && earned.currentLevel == 450 && earned.pendingChapterOpening == 10 &&
                ProfileService.NextChapterChest(earned) == 9, "Level 450 earned the Chapter 10 story and Chapter 9 chest.");
            profile.AcknowledgeChapterOpening(10);
            profile.OpenChapterChest(9);
            profile.OpenChapterChest(9);
            profile.AcknowledgeChapterChest(9);
            var paid = profile.Read();
            Require(paid.coins == earned.coins + 1000 && paid.starting.Zip(earned.starting, (a, b) => a - b).All(d => d == 3) &&
                paid.tools.Zip(earned.tools, (a, b) => a - b).All(d => d == 3) && ProfileService.NextChapterChest(paid) == 0,
                "Chapter 9 chest paid once.");
        }
    }
}
#endif
