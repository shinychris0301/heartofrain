#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.App.RuStore.Editor;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string SevenOpeningFlag = "HOTR_CHAPTER7_OPENINGS";
        const string SevenTutorialFlag = "HOTR_CHAPTER7_RAIN_KEY_TUTORIAL";

        [InitializeOnLoadMethod]
        static void ResumeChapterSevenOpenings()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(SevenOpeningFlag) == "1")
                capture = CampaignOpeningScreens(301, 7);
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(SevenTutorialFlag) == "1")
                capture = CaptureRainKeyTutorial();
        }

        public static void CaptureChapterSeven()
        {
            Environment.SetEnvironmentVariable(SevenOpeningFlag, "1");
            capture = CampaignOpeningScreens(301, 7);
            CaptureOpenings();
        }

        public static void CaptureChapterSevenTutorial()
        {
            Environment.SetEnvironmentVariable(SevenTutorialFlag, "1");
            capture = CaptureRainKeyTutorial();
            CaptureOpenings();
        }

        static IEnumerator CaptureRainKeyTutorial()
        {
            GameLocale.Select(4);
            var game = new GameObject("Rain Key tutorial verification").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 305;
            game.showLevelIntro = false;
            game.playbackSpeed = 8;
            game.SharedToolInventory = new BoosterInventory { hammer=1 };
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;

            game.BeginMatchLesson();
            var hud = game.GetComponent<GameplayHUD>();
            var swipe = typeof(GameplayScreen).GetMethod("PlayerSwap", BindingFlags.Instance | BindingFlags.NonPublic);
            var directions = new object[][] { new object[]{4,9,5,9}, new object[]{5,10,5,9} };
            for (int step=0; step<directions.Length; step++)
            {
                while (!hud.GuardianGuideVisible442) yield return null;
                var caption = hud.GetComponentsInChildren<Text>().Single(label => label.name == "Guardian instruction");
                var panel = (RectTransform)caption.transform.parent;
                var min = (Vector2)panel.TransformPoint(panel.rect.min);
                var max = (Vector2)panel.TransformPoint(panel.rect.max);
                var counter = hud.SafeLocks416;
                Require(counter.Visible && counter.Remaining == 12 && game.Model.Moves == 32-step &&
                    game.Model.Goals["floor"] == (step == 0 ? 70 : 67), "Wrong Rain Key tutorial counters");
                var dial = counter.Bounds;
                var dialMin = (Vector2)dial.TransformPoint(dial.rect.min);
                var dialMax = (Vector2)dial.TransformPoint(dial.rect.max);
                Require(!Rect.MinMaxRect(min.x,min.y,max.x,max.y).Overlaps(Rect.MinMaxRect(dialMin.x,dialMin.y,dialMax.x,dialMax.y)),
                    "The Rain Key instruction card obstructs the case dial");
                var plate = CapturePlate($"RainKey-Step{step+1}.png");
                while (plate.MoveNext()) yield return null;
                string before = JsonUtility.ToJson(game.Model.Checkpoint());
                game.SelectBooster((int)BoosterKind.Hammer);
                yield return null;
                Require(!hud.GetComponentInChildren<BoosterSelectionShade>(), "The Hammer armed during the Rain Key guide.");
                game.UseBooster(BoosterKind.Hammer, 5, 9);
                bool wrongSwipe = game.VerificationPlayerGesture(BoardPoint(game, new Cell(4,5)), BoardPoint(game, new Cell(5,5)));
                Require(!wrongSwipe && game.EarlyMatchActive && before == JsonUtility.ToJson(game.Model.Checkpoint()) &&
                    game.SharedToolInventory.hammer == 1, "An unrelated swipe or booster interrupted the Rain Key guide.");
                swipe.Invoke(game, directions[step]);
                do { yield return null; } while (game.Busy);
            }
            Require(!game.EarlyMatchActive && game.Model.Turn == 2 && game.Model.Moves == 30 &&
                hud.SafeLocks416.Remaining == 11 && game.Model.Goals["floor"] == 65, "Rain Key lesson did not settle");
            var settled = CapturePlate("RainKey-Collected.png");
            while (settled.MoveNext()) yield return null;
            Debug.Log("CHAPTER7_RAIN_KEY_TUTORIAL_OK dial=12/12/11 soil=70/67/65");
        }

        public static void VerifyChapterSeven()
        {
            ChapterSevenObstacleVerification.Run();
            var assets = ChapterThreeAssets();
            var catalog = assets.gameplay.boards.levels;
            var failures = RuStoreReleasePreflight.CampaignDimensionBlockers();
            string snapshots = Path.Combine(ScreenshotFolder, "Snapshots");
            Directory.CreateDirectory(snapshots);
            foreach (int number in Enumerable.Range(301, 50))
            {
                try
                {
                    var level = JsonUtility.FromJson<LevelData>(catalog[number - 1].text);
                    Require(VersionedLevel117.MatchesNumber(level, number) && level.IsChapterSeven, "Catalog identity");
                    Require(level.activeColors.SequenceEqual(new[] {1, 2, 4, 5}), "Regular colors");
                    foreach (var goal in level.goals)
                        Require(assets.gameplay.Get(GameplayHUD.GoalSprite(goal.family)), "Missing goal icon " + goal.family);
                    var seeds = new[] {level.tileSeed}.Concat(level.retryOpeningSeeds).ToArray();
                    Require(seeds.Length == 3 && seeds.Distinct().Count() == 3, "Retry seeds");
                    foreach (int seed in seeds)
                    {
                        var board = new BoardModel(level, (uint)seed);
                        board.ValidateCampaignOpening();
                        if (seed == level.tileSeed)
                            File.WriteAllText(Path.Combine(snapshots, $"Level{number}.json"), JsonUtility.ToJson(board.Snapshot()));
                        CheckChapterFourCheckpoint(board);
                        if (number == 305) VerifyRainKeyOpening(level, seed);
                        var power = board.Pieces.Values.FirstOrDefault(board.CanActivatePower);
                        var pair = board.LegalSwaps().FirstOrDefault();
                        var move = power != null ? board.Tap(power.x, power.y) : pair == null ? null :
                            board.Swap(pair[0].x, pair[0].y, pair[1].x, pair[1].y);
                        Require(move != null && move.accepted && board.Moves == level.movesProposal - 1, "First move");
                        CheckChapterFourCheckpoint(board);
                    }
                    Debug.Log($"CHAPTER7_MODEL_OK {number} cells={level.activeCells.Length} seeds=3");
                }
                catch (Exception error)
                {
                    failures.Add(number + " " + error.Message);
                    Debug.LogError($"CHAPTER7_MODEL_FAILURE {number} {error}");
                }
            }
            Require(failures.Count == 0, string.Join("\n", failures));
            CheckChapterSevenSettlement(catalog.Length);
            Debug.Log("CHAPTER7_VERIFIED 50 levels");
        }

        static void VerifyRainKeyOpening(LevelData level, int seed, int[] startingPowers = null)
        {
            var board = new BoardModel(level, (uint)seed);
            if (startingPowers != null)
                Require(board.TryPlaceStartingPowers(startingPowers, out string error), error);
            int Dial() => board.Pieces.Values.Single(p => p.family=="diamondcase" && p.IsAnchor).hp;
            var reveal = board.Swap(4,9,5,9);
            Require(reveal.accepted && board.Moves == 31 && board.Goals["floor"] == 67 && Dial() == 12 &&
                board.CoveredFloor.Contains(board.Key(5,9)) && !board.CoveredFloor.Contains(board.Key(4,9)),
                "First tutorial swap must expose one end of the key");
            board = BoardModel.FromCheckpoint(level, board.Checkpoint());
            var collect = board.Swap(5,10,5,9);
            Require(collect.accepted && board.Moves == 30 && board.Goals["floor"] == 65 && Dial() == 11 &&
                board.Goals["diamondcase"] == 1 && collect.steps.SelectMany(s=>s.damage).Count(d=>d.family=="diamondkey")==1,
                "Second tutorial swap must clear the other end and turn the dial once");
        }

        static void CheckChapterSevenSettlement(int available)
        {
            Require(CampaignFrontier.DisplayLevel(300,300,available) == 301 &&
                !CampaignFrontier.IsBeyondAvailable(301,300,available) &&
                CampaignFrontier.IsBeyondAvailable(351,350,350), "Level 301 unlock and the former Chapter 7 frontier");
            var art = CelebrationAssets.Load().Chapter(7);
            var journey = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            Require(ChapterCelebrationPlayer.Available(7) && art.restoration == journey.Find("Chapter007") &&
                art.hook == journey.Find("Chapter008"), "Chapter 7 finale artwork");
            var save = PlayerProfile.New(new int[4]);
            save.completed = 349;
            save.currentLevel = 350;
            var profile = new ProfileService(new MemoryProfileRepository(save));
            for (int chapter = 1; chapter < 7; chapter++)
            {
                profile.OpenChapterChest(chapter);
                profile.AcknowledgeChapterChest(chapter);
            }
            string attempt = Guid.NewGuid().ToString("N");
            profile.Reserve(attempt,350,"chapter-seven-settlement",new int[4],0,1);
            profile.CommitStart(attempt);
            Require(profile.Win(attempt).firstClear, "Level 350 first clear");
            var earned = profile.Read();
            Require(earned.completed == 350 && earned.pendingChapterOpening == 8 &&
                ProfileService.NextChapterChest(earned) == 7, "Level 350 story and reward");
            profile.AcknowledgeChapterOpening(8);
            profile.OpenChapterChest(7);
            profile.OpenChapterChest(7);
            profile.AcknowledgeChapterChest(7);
            var paid = profile.Read();
            Require(paid.coins == earned.coins + 1000 && paid.starting.Zip(earned.starting,(a,b)=>a-b).All(d=>d==3) &&
                paid.tools.Zip(earned.tools,(a,b)=>a-b).All(d=>d==3) && ProfileService.NextChapterChest(paid) == 0,
                "Once-only Chapter 7 chest");
        }
    }
}
#endif
