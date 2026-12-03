#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.LevelComplete;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static class CampaignFrontier284Verification
    {
        [Serializable] sealed class Report
        {
            public string status = "FAIL", error = "";
            public int checks, displayedLevel, replayCoins;
        }

        static void Need(bool condition, string message, Report report)
        {
            report.checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        public static void Run()
        {
            var report = new Report();
            try
            {
                Need(CampaignFrontier.DisplayLevel(49, 50, 50) == 50, "Level 50 remains playable", report);
                report.displayedLevel = CampaignFrontier.DisplayLevel(50, 50, 50);
                Need(report.displayedLevel == 51, "Completed campaign displays Level 51", report);
                Need(CampaignFrontier.IsBeyondAvailable(51, 50, 50), "Level 51 opens notice", report);
                Need(!CampaignFrontier.IsBeyondAvailable(51, 49, 50), "Locked profile cannot reach notice", report);
                const string notice = "A new version will be released soon";
                const string title = "Chapter Complete";
                Need(GameLocale.HasTranslation(title), "Chapter-complete title is localized", report);
                Need(GameLocale.HasTranslation(notice), "Frontier notice is localized", report);
                int language = GameLocale.Current;
                try
                {
                    GameLocale.Select(0);
                    Need(GameLocale.T(title) == title, "English title matches approved wording", report);
                    Need(GameLocale.T(notice) == notice, "English notice matches approved wording", report);
                    GameLocale.Select(4);
                    Need(GameLocale.T(title) == "Глава завершена", "Russian chapter title is available", report);
                    Need(GameLocale.T(notice) == "Скоро выйдет новая версия", "Russian notice is available", report);
                }
                finally { GameLocale.Select(language); }
                var sceneRoot = new GameObject("Frontier notice test");
                try
                {
                    var homePage = sceneRoot.AddComponent<HomePage>();
                    var homeAssets = AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
                    var chapterTwo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/HeartOfTheRain/App/Journey/Art/Chapter02_GoldenHeart.png");
                    Need(homeAssets && chapterTwo && homeAssets.chapterTwoBackground == chapterTwo,
                         "Home binds the Murom Chapter 2 representative image", report);
                    typeof(HomePage).GetField("assets", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(homePage, homeAssets);
                    homePage.State.completedLevelsInChapter = 49;
                    Need(homePage.ProfileBackground == homeAssets.chapterBackground,
                         "Chapter 1 Home keeps its original image before the final clear", report);
                    homePage.State.completedLevelsInChapter = 50;
                    Need(homePage.ProfileBackground == chapterTwo,
                         "Chapter 2 image becomes the Home background after completion", report);
                    homePage.State.chapterNumber = 2;
                    for (int completedInChapterTwo = 0; completedInChapterTwo < 50; completedInChapterTwo++)
                    {
                        homePage.State.completedLevelsInChapter = completedInChapterTwo;
                        Need(homePage.ProfileBackground == chapterTwo,
                             "Chapter 2 background remains after " + (50 + completedInChapterTwo) + " clears", report);
                    }
                    homePage.State.chapterNumber = 1;
                    homePage.State.completedLevelsInChapter = 50;
                    homePage.SetChapterBackground(homeAssets.chapterBackground);
                    Need(homePage.ProfileBackground == homeAssets.chapterBackground,
                         "Explicit review backgrounds still override chapter selection", report);
                    homePage.SetChapterBackground(null);
                    Need(homePage.ProfileBackground == chapterTwo,
                         "Clearing an override restores the completed chapter image", report);
                    var popup = sceneRoot.AddComponent<CampaignFrontierNotice>();
                    popup.home = homePage;
                    popup.assets = AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
                    GameLocale.Select(0);
                    popup.Show();
                    var labels = sceneRoot.GetComponentsInChildren<Text>(true);
                    Need(popup.IsVisible && labels.Any(t => t.text == title) && labels.Any(t => t.text == notice),
                         "Visible popup renders chapter title and approved notice text", report);
                    var close = sceneRoot.GetComponentInChildren<Button>(true);
                    Need(close != null, "Popup has a close button", report);
                    close.onClick.Invoke();
                    Need(!popup.IsVisible, "Close button dismisses popup", report);
                }
                finally { GameLocale.Select(language); UnityEngine.Object.DestroyImmediate(sceneRoot); }
                var home = new HomeState { currentLevel = 50, completedLevelsInChapter = 49 };
                var session = new LevelCompleteSession();
                Need(session.Arm(1, 50), "Arm final level", report);
                Need(session.TrySettle(50, "Won", false, home, 50, 50, 1), "Settle final first clear", report);
                Need(home.currentLevel == 51 && home.completedLevelsInChapter == 50 && session.View.chapterComplete && !session.View.hasNext &&
                     session.View.nextLevel == 51 && session.View.firstClear, "Final level advances display without claiming playable content", report);
                var frame = HomeLayoutEngine.Build(360, 640, home);
                var label = frame.elements.Find(e => e.id == "start-label");
                Need(label != null && label.text.Contains("51"), "Home button visibly says Level 51", report);
                Need(session.Close() && session.Arm(2, 50), "Arm replay", report);
                report.replayCoins = home.coins;
                Need(session.TrySettle(50, "Won", false, home, 50, 50, 1) &&
                     !session.View.firstClear && home.coins == report.replayCoins && home.currentLevel == 51,
                     "Replay cannot award or regress progress", report);
                var saved = PlayerProfile.New(new[] { 0, 0, 0, 0 });
                saved.completed = 49;
                saved.currentLevel = 50;
                var profile = new ProfileService(new MemoryProfileRepository(saved));
                var attemptId = Guid.NewGuid().ToString("N");
                profile.Reserve(attemptId, 50, "final-level", new[] { 0, 0, 0, 0 }, 100, 1);
                profile.CommitStart(attemptId);
                var firstWin = profile.Win(attemptId);
                var settled = profile.Read();
                Need(firstWin.firstClear && settled.completed == 50 && settled.currentLevel == 51 &&
                     CampaignFrontier.DisplayLevel(settled.completed, settled.currentLevel, 50) == 51,
                     "Saved profile reaches the frontier without invalid level 51 state", report);
                profile.Win(attemptId);
                Need(profile.Read().coins == settled.coins && profile.Read().stars == settled.stars,
                     "Final win receipt is idempotent", report);
                var next=profile.Reserve(Guid.NewGuid().ToString("N"),51,"chapter-two",new int[4],50,1);
                Need(next.level==51 && CampaignFrontier.DisplayLevel(50,50,100)==51,
                    "An existing Chapter One finisher can enter the new chapter",report);
                profile.CancelReservation(next.id);
                Need(CampaignFrontier.IsBeyondAvailable(101,100,100),"A 100-level catalog has a frontier at 101",report);
                int lastPlayable=CampaignProgression.MaxSupportedLevel;
                Need(CampaignFrontier.IsBeyondAvailable(lastPlayable+1,lastPlayable,lastPlayable),
                    "The active catalog shows the notice after its final level",report);
                var schedule = JsonUtility.FromJson<WellworksSchedule>(Resources.Load<TextAsset>("HOTR_Wellworks/Schedule").text);
                foreach (int completed in new[] { 49, 50, 51, 82, 99, 100, lastPlayable-1, lastPlayable })
                {
                    var player = PlayerProfile.New(new int[4]);
                    player.completed = completed;
                    var well = WellworksLayout.Build(360, 640, new WellworksView { player=player, schedule=schedule, enabled=true });
                    Need(well.elements.Single(e => e.id=="progress-count").text == Math.Min(completed, 50)+" / 50" &&
                        well.elements.Count(e => e.action!=null && e.action.StartsWith("claim-")) ==
                        schedule.milestones.Count(m => m.level<=completed),
                        "Wellworks shows only the first chapter and retains every eligible milestone at "+completed, report);
                    var cup = new RainCupView { snapshot=new RainCupSnapshot { state="Active", completed=completed } };
                    Need(RainCupDesignLayout.Action(cup)==(completed<lastPlayable?"play":"disabled"),
                        "An active practice cup offers the next released level at "+completed, report);
                }
                var remote = new HeartOfTheRain.App.ServerRewards.ServerCup {
                    state="Active", completed=50, rules=new RainCupRules()
                };
                Need(RainCupDesignLayout.Action(new RainCupView {
                    snapshot=HeartOfTheRain.App.ServerRewards.ServerRewardProjection.Cup(remote)
                })=="disabled", "The 50-level managed campaign keeps its own frontier", report);
                report.status = "PASS_CAMPAIGN_FRONTIER284";
            }
            catch (Exception error) { report.error = error.ToString(); }
            var output = Environment.GetEnvironmentVariable("HOTR_REVIEW284_FRONTIER_OUTPUT");
            if (string.IsNullOrEmpty(output) || !Path.GetFullPath(output).StartsWith("E:\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("E: output is required");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            EditorApplication.Exit(report.error.Length == 0 ? 0 : 1);
        }
    }
}
#endif
