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
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string TenOpeningFlag = "HOTR_CHAPTER10_OPENINGS";

        [InitializeOnLoadMethod]
        static void ResumeChapterTenOpenings()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(TenOpeningFlag) == "1")
                capture = ChapterTenScreens();
        }

        public static void CaptureChapterTen()
        {
            Environment.SetEnvironmentVariable(TenOpeningFlag, "1");
            capture = ChapterTenScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterTenScreens() => CampaignOpeningScreens(451, 10);

        public static void CaptureChapterTenFrontier()
        {
            Environment.SetEnvironmentVariable("HOTR_SHARED_CHEST_CASES", "ChapterTenFrontier");
            CaptureSharedRewardChest();
        }

        static BoardModel PlayRewardBoard()
        {
            var level = JsonUtility.FromJson<LevelData>(ChapterThreeAssets().gameplay.boards.levels[499].text);
            var board = new BoardModel(level,(uint)level.tileSeed);
            for (int i=0; i<level.movesProposal; i++)
            {
                var turn = PlayFirstChapterEightInput(board);
                Require(turn != null && turn.accepted, $"Reward round move {i+1}");
            }
            Require(board.Status=="Won" && board.Goals[BoardModel.RewardCoin]>0,"Reward round settlement");
            return board;
        }

        public static void VerifyChapterTen()
        {
            var blockers = RuStoreReleasePreflight.CampaignDimensionBlockers();
            Require(blockers.Count == 0, string.Join("\n", blockers));
            var assets = ChapterThreeAssets();
            var catalog = assets.gameplay.boards.levels;
            var campaign = catalog.Select(asset => JsonUtility.FromJson<LevelData>(asset.text)).ToArray();
            Require(campaign.Length == 500, "Campaign frontier");
            string snapshots = Path.Combine(ScreenshotFolder, "Snapshots");
            Directory.CreateDirectory(snapshots);
            foreach (int number in Enumerable.Range(451, 50))
            {
                var level = campaign[number - 1];
                Require(level.IsChapterTen && VersionedLevel117.MatchesNumber(level, number), $"Level {number} binding");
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
                string expected = number == 451 ? "coop" : null;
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
                Debug.Log($"CHAPTER10_MODEL_OK {number} cells={level.activeCells.Length} seeds=3");
            }
            Require(assets.gameplay.Get(GameplayHUD.GoalSprite("goldenegg")), "Golden Egg goal art");
            CheckChapterTenReward();
            CheckChapterTenSettlement(catalog.Length);
            Debug.Log("CHAPTER10_VERIFIED 50 levels, 150 openings and first turns, checkpoints, tutorials and settlement.");
        }

        static void CheckChapterTenSettlement(int available)
        {
            Require(CampaignFrontier.DisplayLevel(450, 450, available) == 451 &&
                !CampaignFrontier.IsBeyondAvailable(451, 450, available) &&
                CampaignFrontier.DisplayLevel(500, 500, available) == 501 &&
                CampaignFrontier.IsBeyondAvailable(501, 500, available), "Chapter 10 unlock and Chapter 11 frontier");
            var art = CelebrationAssets.Load().Chapter(10);
            var journey = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            Require(ChapterCelebrationPlayer.Available(10) && art.restoration == journey.Find("Chapter010") &&
                art.hook == journey.Find("Chapter011"), "Chapter 10 finale and Chapter 11 frontier artwork");

            var oldSave = PlayerProfile.New(new int[4]);
            oldSave.completed = oldSave.currentLevel = 450;
            var oldProfile = new ProfileService(new MemoryProfileRepository(oldSave));
            string opening = Guid.NewGuid().ToString("N");
            oldProfile.Reserve(opening, 451, "chapter-ten-opening", new int[4], 0, 1);
            oldProfile.CommitStart(opening);
            Require(oldProfile.Win(opening).firstClear && oldProfile.Read().currentLevel == 452,
                "A save retained at the former level cap can start and settle level 451.");

            var save = PlayerProfile.New(new int[4]);
            save.completed = 499;
            save.currentLevel = 500;
            var profile = new ProfileService(new MemoryProfileRepository(save));
            for (int chapter = 1; chapter < 10; chapter++)
            {
                profile.OpenChapterChest(chapter);
                profile.AcknowledgeChapterChest(chapter);
            }
            string final = Guid.NewGuid().ToString("N");
            profile.Reserve(final, 500, "chapter-ten-finale", new int[4], 0, 1);
            profile.CommitStart(final);
            Require(profile.WinFromBoard(final,PlayRewardBoard()).firstClear, "Level 500 first clear");
            var earned = profile.Read();
            Require(earned.completed == 500 && earned.currentLevel == 500 && earned.pendingChapterOpening == 11 &&
                ProfileService.NextChapterChest(earned) == 10, "Level 500 earned the Chapter 11 story and Chapter 10 chest.");
            profile.AcknowledgeChapterOpening(11);
            profile.OpenChapterChest(10);
            profile.OpenChapterChest(10);
            profile.AcknowledgeChapterChest(10);
            var paid = profile.Read();
            Require(paid.coins == earned.coins + 1000 && paid.starting.Zip(earned.starting, (a, b) => a - b).All(d => d == 3) &&
                paid.tools.Zip(earned.tools, (a, b) => a - b).All(d => d == 3) && ProfileService.NextChapterChest(paid) == 0,
                "Chapter 10 chest paid once.");
        }
    }
}
#endif
