#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Home;
using HeartOfTheRain.App.Journey;
using HeartOfTheRain.App.LevelComplete;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static class ChapterFinalePortraitPlayVerification
    {
        const string Key = "HOTR.ChapterFinalePortraitPlay";
        const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly Vector2Int[] Sizes = { new Vector2Int(320, 568), new Vector2Int(393, 852) };
        static string Output => Path.GetFullPath(Environment.GetEnvironmentVariable("HOTR_CHAPTER_FINALE_PLAY_OUT")
            ?? "../.runtime/ChapterFinalePortrait/Play");
        static IEnumerator verification;
        static int checks, frame = -1;
        static HomePage chapterHandoff;
        static int storyEntries, chestEntries;
        static bool wasReading, wasShowingChest;
        static double deadline;
        static string step = "start";

        static ChapterFinalePortraitPlayVerification()
        {
            if (!SessionState.GetBool(Key, false)) return;
            deadline = EditorApplication.timeSinceStartup + 150;
            EditorApplication.update += Tick;
        }

        public static void Run()
        {
            Directory.CreateDirectory(Output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var group = ResolutionGroup();
            var editor = typeof(Editor).Assembly;
            var sizeType = editor.GetType("UnityEditor.GameViewSize");
            var fixedSize = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            SessionState.SetInt(Key + ".first", (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null));
            SessionState.SetInt(Key + ".previous", (int)SelectedSize.GetValue(View));
            SessionState.SetInt(Key + ".locale", GameLocale.Current);
            foreach (var size in Sizes)
            {
                var item = Activator.CreateInstance(sizeType, Instance, null,
                    new object[] { fixedSize, size.x, size.y, "Chapter finale portrait" }, null);
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { item });
            }
            SetSize(0);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        static object ResolutionGroup()
        {
            var editor = typeof(Editor).Assembly;
            var groupTypes = editor.GetType("UnityEditor.GameViewSizeGroupType");
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            string family = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupTypes, family) });
        }

        static EditorWindow View => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo SelectedSize => View.GetType().GetProperty("selectedSizeIndex", Instance);

        static void SetSize(int index)
        {
            SelectedSize.SetValue(View, SessionState.GetInt(Key + ".first", 0) + index);
            View.Repaint();
        }

        static bool AtSize(int index) => Screen.width == Sizes[index].x && Screen.height == Sizes[index].y;

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException($"Chapter finale stalled at {step}, {Screen.width}x{Screen.height}.");
                if (!EditorApplication.isPlaying || Time.frameCount == frame) return;
                frame = Time.frameCount;
                if (chapterHandoff)
                {
                    if (ChapterCelebrationPlayer.IsPlaying(chapterHandoff) || VictoryCelebrationPlayer.IsPlaying(chapterHandoff))
                        throw new InvalidOperationException("A legacy celebration interrupted the chapter reward.");
                    var result = chapterHandoff.GetComponentInChildren<LevelCompleteModal>();
                    if (result && result.IsVisible)
                        throw new InvalidOperationException("A result card interrupted the chapter reward.");
                    var journey = chapterHandoff.GetComponent<JourneyPage>();
                    bool reading = journey.IsVisible && journey.Reading;
                    bool chest = chapterHandoff.GetComponent<ChapterChestView>();
                    if (journey.IsVisible && !reading || reading && chest || chapterHandoff.PresentationInteractable ||
                        chapterHandoff.PresentationVisible && !reading && !chest)
                        throw new InvalidOperationException("An unexpected Home, archive or overlapping reward interrupted the chapter handoff.");
                    if (reading && !wasReading) storyEntries++;
                    if (chest && !wasShowingChest) chestEntries++;
                    wasReading = reading;
                    wasShowingChest = chest;
                }
                verification ??= Verify();
                if (!verification.MoveNext()) Finish(null);
            }
            catch (Exception error) { Finish(error); }
        }

        static IEnumerator Verify()
        {
            Application.runInBackground = true;
            GameLocale.Select(GameLocale.DefaultIndex);
            while (!AtSize(0)) yield return null;
            var homeAssets = AssetDatabase.LoadAssetAtPath<HomePageAssets>("Assets/HeartOfTheRain/App/Home/HomePageAssets.asset");
            var preLevel = AssetDatabase.LoadAssetAtPath<PreLevelAssets>("Assets/HeartOfTheRain/App/PreLevel/PreLevelAssets.asset");
            var journeyAssets = AssetDatabase.LoadAssetAtPath<JourneyAssets>("Assets/HeartOfTheRain/App/Journey/JourneyAssets.asset");
            Check(homeAssets && preLevel && preLevel.gameplay && journeyAssets && journeyAssets.catalog,
                "The actual Home, pre-level, Journey and campaign assets are available.");
            var home = new GameObject("Isolated Level 50 finale Home").AddComponent<HomePage>();
            var serialized = new SerializedObject(home);
            serialized.FindProperty("assets").objectReferenceValue = homeAssets;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var host = home.gameObject.AddComponent<PlayerProfileHost>();
            var initial = PlayerProfile.New(preLevel.initialStock);
            initial.completed = 49;
            initial.currentLevel = 50;
            host.VerificationRepository = new MemoryProfileRepository(initial);
            var journey = home.gameObject.AddComponent<JourneyPage>();
            journey.home = home;
            journey.assets = journeyAssets;
            var flow = home.gameObject.AddComponent<HomeLevelFlow>();
            flow.home = home;
            flow.assets = preLevel;
            step = "Level 50 start";
            while (!host.Ready || !flow.CanOpenAppSettings || !home.PresentationInteractable) yield return null;
            Check(home.State.currentLevel == 50 && home.ProfileBackground == homeAssets.chapterBackground, "The isolated profile begins in Chapter 1 at Level 50.");
            home.State.reduceMotion = false;
            flow.Open(50);
            var modal = home.GetComponent<PreLevelModal>();
            Check(modal && modal.IsVisible, "The normal Level 50 start modal opened.");
            modal.Requested("play");

            GameplayScreen game;
            while (true)
            {
                game = UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();
                var hud = game ? game.GetComponent<GameplayHUD>() : null;
                if (hud && hud.ObstacleIntroductionVisible) hud.VerificationObstacleForeground = true;
                if (flow.Playing && game && game.InitializationComplete && !game.Busy && !game.ReviewInputBlocked) break;
                if (flow.Loading && flow.Loading.IsFailure) throw new InvalidOperationException("Level 50 failed to load.");
                yield return null;
            }
            var replay = CheckedLevel50Replay(JsonUtility.FromJson<LevelData>(preLevel.gameplay.boards.levels[49].text));
            // The fixture owns the input queue while using the checked handler. Editor focus changes
            // should not open a player pause menu in the middle of accelerated playback.
            game.ReviewInputBlocked = true;
            game.playbackSpeed = 10;
            game.Load(49, (uint)replay.seed, "chapter-finale-portrait-review");
            while (!game.InitializationComplete || game.Busy) yield return null;
            var route = replay.actions;
            var before = host.Service.Read();
            const string chapterRewardKey = "chapter-completion/1";
            Check(before.completed == 49 && before.pendingChapterOpening == 0 && !before.rewards.Any(r => r.key == chapterRewardKey),
                "The isolated profile has not earned its first chapter chest.");
            for (int i = 0; i < route.Length; i++)
            {
                step = $"Level 50 route action {i + 1}";
                if (i == route.Length - 1) chapterHandoff = home;
                Check(game.ReviewReplayMove(route[i], out var error), step + ": " + error);
                while (game && game.gameObject.activeInHierarchy && game.Busy)
                {
                    if (game.Paused) throw new InvalidOperationException(step + " paused before the accepted move settled.");
                    yield return null;
                }
            }
            Check(game.Model.Status == "Won" && game.Model.Moves == 2 && game.Model.Goals.Values.All(value => value == 0),
                "The live no-booster route clears every goal within the authored move budget.");
            step = "open Chapter 2 story";
            while (!journey.IsVisible || !journey.Reading)
            {
                if (home.GetComponent<ChapterChestView>()) throw new InvalidOperationException("The chapter chest opened before the story.");
                EnsureHomeForeground(home);
                yield return null;
            }
            var chapter = JsonUtility.FromJson<JourneyCatalog>(journeyAssets.catalog.text).chapters.Single(c => c.number == 2);
            var settled = host.Service.Read();
            Check(settled.completed == 50 && settled.currentLevel == 51 && settled.pendingChapterOpening == 2 &&
                settled.attempts.Single(a => a.level == 50).firstClear &&
                !settled.rewards.Any(r => r.key == chapterRewardKey),
                "The Level 50 win is settled and the chest is unpaid when the Chapter 2 reader opens.");
            flow.Open(51);
            journey.Request("shop");
            journey.Show();
            Check(!modal.IsVisible && !flow.CanOpenAppSettings && journey.IsVisible && journey.Reading &&
                !home.PresentationInteractable && !home.GetComponent<ChapterChestView>(),
                "The reader owns input and cannot be replaced by the archive, Shop, level 51 or its chapter chest.");
            SetSize(1);
            while (!AtSize(1)) yield return null;
            yield return null;
            for (int visit = 0; visit < 4; visit++)
            {
                int beat = visit % 2;
                bool back = visit == 1;
                step = "Chapter 2 story " + (beat == 0 ? "opening" : "ending");
                var button = StoryNode(journey, back ? "reader-prev" : "reader-next").GetComponent<Button>();
                while (!button.IsInteractable()) yield return null;
                Check(journey.ReviewState.readingChapter == 2 && journey.ReviewState.beat == beat &&
                    MatchesStory(StoryNode(journey, "reader-heading"), StoryLocale.Title(chapter)) &&
                    MatchesStory(StoryNode(journey, "reader-copy"), beat == 0 ? StoryLocale.Opening(chapter) : StoryLocale.Ending(chapter)) &&
                    StoryNode(journey, "Story artwork").GetComponent<RawImage>().texture == journeyAssets.Find(chapter.art).texture,
                    "The visible reader displays the Chapter 2 illustration, title and the complete text for this page.");
                if (visit < 2)
                {
                    var storyFrame = Capture(beat == 0 ? "Chapter2_Opening_393x852.png" : "Chapter2_Ending_393x852.png");
                    while (!Captured(storyFrame)) yield return null;
                }
                if (visit == 3)
                {
                    var readingProfile = host.Service.Read();
                    Check(readingProfile.pendingChapterOpening == 2 && !readingProfile.rewards.Any(r => r.key == chapterRewardKey) &&
                        button.GetComponent<HomeControlLabel>().action == "reader-close",
                        "Page turns preserve the unpaid chapter reward. The ending offers Done.");
                    SetSize(0);
                    while (!AtSize(0)) yield return null;
                    yield return null;
                    button = StoryNode(journey, "reader-next").GetComponent<Button>();
                    while (!button.IsInteractable()) yield return null;
                }
                ClickContinue(button, "The Journey reader accepts the pointer on its page control.");
                yield return null;
            }
            journey.Request("reader-close");
            Check(!journey.IsVisible && !journey.Reading, "Done and a repeated dismissal leave the reader closed.");
            step = "open chapter reward on Home";
            while (!home.GetComponent<ChapterChestView>())
            {
                EnsureHomeForeground(home);
                yield return null;
            }
            Check(!flow.Playing && home.PresentationVisible && !home.PresentationInteractable,
                "The first visible Home frame after the reader opens the chest and keeps Start disabled.");
            var chest = RectNode(home.transform, "Chapter reward");
            var chestContinue = RectNode(chest, "Continue").GetComponent<Button>();
            Check(chestContinue, "The chapter chest provides its own Continue button.");
            var shared = RectNode(chest, "Reward chest reveal");
            var chestSprite = RectNode(shared, "Gift chest").GetComponent<Image>();
            string opening = null;
            step = "enable chapter reward Continue";
            while (!chestContinue.IsInteractable() || !home.RewardPresentationForeground)
            {
                EnsureHomeForeground(home);
                if (opening == null && chestSprite.gameObject.activeInHierarchy && chestSprite.color.a > .75f)
                {
                    Check(chestSprite.sprite == DailyGiftDesignAssets.Load().chest && !chestContinue.gameObject.activeSelf,
                        "The Prize Wheel's open chest appears directly above Home before Continue.");
                    opening = Capture("ChapterChest_320x568.png");
                }
                yield return null;
            }
            Check(opening != null, "Observed the chest opening on the live Level 50 win.");
            while (!Captured(opening)) yield return null;
            var opened = host.Service.Read();
            var receipt = opened.attempts.Single(a => a.level == 50);
            Check(receipt.state == "Won" && receipt.firstClear && receipt.completedBefore == 49 && receipt.completedAfter == 50 &&
                opened.completed == 50 && opened.currentLevel == 51,
                $"The {route.Length}-action Level 50 win was settled before the chapter reward.");
            var openedReceipt = opened.rewards.Single(r => r.key == chapterRewardKey);
            Check(!home.PresentationInteractable && opened.pendingChapterOpening == 0 && !openedReceipt.chapterChestSeen && !openedReceipt.chapterChestConfirmed &&
                opened.coins == before.coins + receipt.awardedCoins + 1000 && opened.stars == before.stars + receipt.awardedStars &&
                opened.tools.SequenceEqual(before.tools.Select(q => q + 3)) &&
                opened.starting.SequenceEqual(before.starting.Select(q => q + 3)),
                "The chest grants its reward once at opening and waits for player confirmation with Start disabled.");
            var labels = shared.GetComponentsInChildren<Text>().Where(label => label.name == "Gift quantity").ToArray();
            var icons = shared.GetComponentsInChildren<Image>().Where(icon => icon.name == "Gift prize").ToArray();
            Check(!chestSprite.gameObject.activeSelf &&
                labels.Length == 9 && labels.Count(label => label.text == "1000") == 1 && labels.Count(label => label.text == "3") == 8 &&
                icons.Length == 9 && icons.All(icon => icon.sprite && icon.color.a > .99f),
                "The chest fades as its nine prize images and all granted quantities settle.");
            flow.Open(51);
            Check(!modal.IsVisible && !flow.CanOpenAppSettings, "The chest owns Home input until Continue.");
            for (int i = 0; i < Sizes.Length; i++)
            {
                SetSize(i);
                while (!AtSize(i)) yield return null;
                yield return null;
                var screenshot = Capture($"ChapterReward_{Sizes[i].x}x{Sizes[i].y}.png");
                while (!Captured(screenshot)) yield return null;
            }
            Check(storyEntries == 1 && chestEntries == 1 &&
                !home.GetComponent<ChapterCelebrationPlayer>() && !home.GetComponent<VictoryCelebrationPlayer>(),
                "The first chapter clear shows the next story once and its chest once without either legacy celebration.");
            chapterHandoff = null;
            EnsureHomeForeground(home);
            yield return null;
            ClickContinue(chestContinue, "The chapter reward Continue button accepts pointer input.");
            step = "confirm chapter reward and release Home";
            while (!home.PresentationInteractable)
            {
                EnsureHomeForeground(home);
                yield return null;
            }
            var rewarded = host.Service.Read();
            var confirmedReceipt = rewarded.rewards.Single(r => r.key == chapterRewardKey);
            var notice = home.GetComponent<CampaignFrontierNotice>();
            Check((!chest || !chest.gameObject.activeSelf) && !notice.IsVisible && home.State.currentLevel == 51 &&
                home.ProfileBackground == homeAssets.chapterTwoBackground && rewarded.pendingChapterOpening == 0 && confirmedReceipt.chapterChestSeen &&
                confirmedReceipt.chapterChestConfirmed && rewarded.coins == opened.coins && rewarded.stars == opened.stars &&
                rewarded.tools.SequenceEqual(opened.tools) && rewarded.starting.SequenceEqual(opened.starting),
                "Chapter 2 Home offers level 51 after the chest and the chapter reward is recorded once.");
            yield return null;
            flow.Open(51);
            Check(modal.IsVisible, "Level 51 opens from the normal chapter handoff.");
            modal.Requested("close");
            yield return null;
            journey.Show();
            journey.Request("view:2");
            Check(journey.Reading && journey.ReviewState.readingChapter == 2 && journey.ReviewState.beat == 0,
                "The player can reread the same story from the Journey archive.");
            journey.Request("reader-close");
            Check(journey.IsVisible && !journey.Reading, "Manually closing an archived story returns to the archive.");
            journey.Hide();
            yield return null;
            var reread = host.Service.Read();
            Check(!home.GetComponent<ChapterChestView>() && home.PresentationInteractable && reread.pendingChapterOpening == 0 &&
                reread.rewards.Count(r => r.key == chapterRewardKey) == 1 && reread.coins == rewarded.coins &&
                reread.tools.SequenceEqual(rewarded.tools) && reread.starting.SequenceEqual(rewarded.starting),
                "Revisiting the story after Continue leaves the cleared chapter and its single grant settled.");
        }

        internal static CampaignReplay CheckedLevel50Replay(LevelData level) =>
            PlayerRegressionSuite.CheckedLevel50Replay(level);

        static RectTransform StoryNode(JourneyPage journey, string name) =>
            journey.GetComponentsInChildren<RectTransform>().Single(node => node.name == name);

        static bool MatchesStory(RectTransform node, string source)
        {
            string rendered = string.Concat(node.GetComponentsInChildren<Text>().Select(line => line.text));
            return rendered.Length > 0 && rendered.Where(c => !char.IsWhiteSpace(c)).SequenceEqual(source.Where(c => !char.IsWhiteSpace(c)));
        }

        static void ClickContinue(Button button, string check)
        {
            Check(button && button.IsInteractable() && EventSystem.current, check);
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);
        }

        static void EnsureHomeForeground(HomePage home)
        {
            if (home.RewardPresentationForeground) return;
            home.SendMessage("OnApplicationPause", false);
            home.SendMessage("OnApplicationFocus", true);
        }

        static RectTransform RectNode(Transform root, string name)
        {
            var node = root.GetComponentsInChildren<RectTransform>(true).SingleOrDefault(item => item.name == name);
            Check(node, "Missing chapter reward element: " + name);
            return node;
        }

        static string Capture(string filename)
        {
            var path = Path.Combine(Output, filename);
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            return path;
        }

        static bool Captured(string path) => File.Exists(path) && new FileInfo(path).Length > 0;

        static void Check(bool condition, string message)
        {
            checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(Key);
            GameLocale.Select(SessionState.GetInt(Key + ".locale", GameLocale.DefaultIndex));
            var result = error == null ? $"PASS: {checks} live Unity checks" : $"{step}: {error}";
            File.WriteAllText(Path.Combine(Output, "PlayMode.txt"), result);
            if (error == null) Debug.Log(result);
            else Debug.LogException(error);
            SelectedSize.SetValue(View, SessionState.GetInt(Key + ".previous", 0));
            var group = ResolutionGroup();
            int first = SessionState.GetInt(Key + ".first", 0);
            for (int i = Sizes.Length - 1; i >= 0; i--)
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { first + i });
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
