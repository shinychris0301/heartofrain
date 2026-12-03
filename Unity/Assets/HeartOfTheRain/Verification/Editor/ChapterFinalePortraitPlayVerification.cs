#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Celebrations;
using HeartOfTheRain.App.Home;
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
            Check(homeAssets && preLevel && preLevel.gameplay, "The actual Home, pre-level, and campaign assets are available.");
            var home = new GameObject("Isolated Level 50 finale Home").AddComponent<HomePage>();
            var serialized = new SerializedObject(home);
            serialized.FindProperty("assets").objectReferenceValue = homeAssets;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var host = home.gameObject.AddComponent<PlayerProfileHost>();
            var initial = PlayerProfile.New(preLevel.initialStock);
            initial.completed = 49;
            initial.currentLevel = 50;
            host.VerificationRepository = new MemoryProfileRepository(initial);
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
            for (int i = 0; i < route.Length; i++)
            {
                step = $"Level 50 route action {i + 1}";
                Check(game.ReviewReplayMove(route[i], out var error), step + ": " + error);
                while (game && game.gameObject.activeInHierarchy && game.Busy)
                {
                    if (game.Paused) throw new InvalidOperationException(step + " paused before the accepted move settled.");
                    yield return null;
                }
            }
            Check(game.Model.Status == "Won" && game.Model.Moves == 2 && game.Model.Goals.Values.All(value => value == 0),
                "The live no-booster route clears every goal within the authored move budget.");
            step = "first-clear finale";
            while (!ChapterCelebrationPlayer.IsPlaying(home)) yield return null;
            var finale = home.GetComponent<ChapterCelebrationPlayer>();
            var saved = host.Service.Read();
            const string chapterRewardKey = "chapter-completion/1";
            var receipt = saved.attempts.Single(a => a.level == 50);
            Check(receipt.state == "Won" && receipt.firstClear && saved.completed == 50,
                $"The {route.Length}-action checked replay reached genuine first-clear settlement.");
            Check(game.gameObject.activeInHierarchy && game.ReviewInputBlocked && !home.PresentationVisible &&
                home.State.currentLevel == 51 && home.ProfileBackground == homeAssets.chapterTwoBackground &&
                !saved.rewards.Any(r => r.key == chapterRewardKey),
                "The finale covers the settled board. The Chapter 1 chest waits for the first visible Home frame.");

            // Freeze only the fixture's clock so each requested shot captures a reproducible live mesh and UI pose.
            Pause(finale);
            CheckCompactLocales(finale);
            Advance(finale, 3.65f);
            yield return null;
            Rect compact = CheckPortrait(finale, false);
            CheckCompactLocales(finale);
            string screenshot = Capture("Portrait_320x568.png");
            while (!Captured(screenshot)) yield return null;

            SetSize(1);
            while (!AtSize(1)) yield return null;
            yield return null;
            Rect wide = CheckPortrait(finale, false);
            Check(wide.width > compact.width && wide.height > compact.height, "The larger phone gets a larger physical portrait.");
            screenshot = Capture("Portrait_393x852.png");
            while (!Captured(screenshot)) yield return null;

            step = "Chapter 2 crossfade";
            var root = RectNode(finale.transform, "Chapter celebration");
            var hook = RectNode(root, "Golden Heart courtyard").GetComponent<RawImage>();
            Advance(finale, 5.325f);
            Check(hook.color.a > .25f && hook.color.a < .75f, "Normal motion visibly crossfades to the Chapter 2 courtyard.");
            Advance(finale, CelebrationMotion.FinaleDuration);
            yield return null;
            var approvedArt = CelebrationAssets.Load().Chapter(1);
            Check(hook.texture == approvedArt.hook.texture && hook.color.a > .99f,
                "The actual Chapter 2 courtyard art is fully visible at the closing beat.");
            CheckText(root, "Story text");
            Check(CheckText(root, "Continue text").text == CelebrationText.T("Continue"), "The finished scene offers the localized Continue action.");
            screenshot = Capture("Chapter2_393x852.png");
            while (!Captured(screenshot)) yield return null;
            SetSize(0);
            while (!AtSize(0)) yield return null;
            yield return null;
            CheckCompactLocales(finale);
            Continue(finale);
            Check(!finale.IsVisible && ChapterCelebrationPlayer.ConsumedInputThisFrame,
                "Continue closes the real cinematic and consumes its input before the Home handoff.");
            step = "open chapter reward on Home";
            while (!home.GetComponent<ChapterChestView>())
            {
                EnsureHomeForeground(home);
                yield return null;
            }
            Check(!flow.Playing && home.PresentationVisible && !home.PresentationInteractable,
                "The first visible Home frame opens the chest and keeps Start disabled.");
            var chest = RectNode(home.transform, "Chapter reward");
            var chestContinue = RectNode(chest, "Continue").GetComponent<Button>();
            Check(chestContinue, "The chapter chest provides its own Continue button.");
            step = "enable chapter reward Continue";
            while (!chestContinue.IsInteractable() || !home.RewardPresentationForeground)
            {
                EnsureHomeForeground(home);
                yield return null;
            }
            var opened = host.Service.Read();
            var openedReceipt = opened.rewards.Single(r => r.key == chapterRewardKey);
            Check(!home.PresentationInteractable && !openedReceipt.chapterChestSeen && !openedReceipt.chapterChestConfirmed &&
                opened.coins == saved.coins + 1000 && opened.stars == saved.stars &&
                opened.tools.SequenceEqual(saved.tools.Select(q => q + 3)) &&
                opened.starting.SequenceEqual(saved.starting.Select(q => q + 3)),
                "The chest grants its reward once at opening and waits for player confirmation with Start disabled.");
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
                home.ProfileBackground == homeAssets.chapterTwoBackground && confirmedReceipt.chapterChestSeen &&
                confirmedReceipt.chapterChestConfirmed && rewarded.coins == opened.coins && rewarded.stars == opened.stars &&
                rewarded.tools.SequenceEqual(opened.tools) && rewarded.starting.SequenceEqual(opened.starting),
                "Chapter 2 Home offers level 51 after the chest and the chapter reward is recorded once.");
            yield return null;
            flow.Open(51);
            Check(modal.IsVisible, "Level 51 opens from the normal chapter handoff.");
            modal.Requested("close");

            step = "reduced-motion portrait";
            SetSize(1);
            while (!AtSize(1)) yield return null;
            yield return null;
            home.State.reduceMotion = true;
            int callbacks = 0;
            bool covered = false;
            Check(ChapterCelebrationPlayer.TryPlay(home, 1, () => { callbacks++; covered = finale.IsVisible; }),
                "Reduced-motion coverage reopens only the same presentation over the isolated Home.");
            Pause(finale);
            Advance(finale, 3.65f);
            yield return null;
            var still = CheckPortrait(finale, true);
            Check(Mathf.Abs(still.width - wide.width) < 1 && Mathf.Abs(still.height - wide.height) < 1 &&
                Vector2.Distance(still.center, wide.center) < 1, "Reduced motion uses the same portrait framing as the animated view.");
            screenshot = Capture("Reduced_393x852.png");
            while (!Captured(screenshot)) yield return null;
            Advance(finale, CelebrationMotion.FinaleDuration);
            Continue(finale);
            finale.Finish();
            Check(callbacks == 1 && covered && !finale.IsVisible, "The callback runs once while the scene still covers Home.");
        }

        // This route supersedes the older ten-action Review 469 replay after seeker targeting changed.
        // It is the Level 50 visible-policy clear in SeekerTargetPriority/Final/Campaign/NativePlayerDiagnostics.json.
        internal static CampaignReplay CheckedLevel50Replay(LevelData level)
        {
            const int authoredSeed = 467050;
            if (level.globalLevel != 50 || level.tileSeed != authoredSeed)
                throw new InvalidOperationException("The current Level 50 review fixture requires its authored definition and seed.");
            var board = new BoardModel(level, authoredSeed);
            var route = CurrentRoute();
            foreach (var action in route)
            {
                action.before = CampaignReplayRules.Fingerprint(board);
                var outcome = action.kind == "tap" ? board.Tap(action.ax, action.ay) : board.Swap(action.ax, action.ay, action.bx, action.by);
                if (!outcome.accepted) throw new InvalidOperationException("Current Level 50 review input rejected: " + outcome.reason);
                action.after = CampaignReplayRules.Fingerprint(board);
            }
            if (board.Status != "Won" || board.Moves != 2 || board.Goals.Values.Any(value => value != 0))
                throw new InvalidOperationException("The current Level 50 review route should win with two moves left.");
            return new CampaignReplay { level = 50, seed = authoredSeed, budget = level.movesProposal, expectedStatus = board.Status, actions = route };
        }

        static ReplayMove[] CurrentRoute() => new[] {
            Swap(1, 9, 1, 10), Tap(1, 10), Swap(2, 8, 2, 9), Tap(2, 9), Swap(2, 7, 3, 7), Tap(3, 6),
            Tap(0, 8), Swap(1, 2, 1, 3), Tap(4, 4), Swap(4, 5, 4, 6), Tap(4, 6), Swap(7, 6, 7, 7),
            Tap(3, 1), Swap(4, 2, 4, 3), Swap(2, 7, 3, 7), Swap(4, 5, 5, 5), Swap(1, 9, 2, 9),
            Swap(6, 2, 6, 3), Swap(3, 5, 3, 6), Swap(4, 6, 4, 7), Tap(1, 8), Swap(3, 1, 4, 1)
        };

        static ReplayMove Swap(int ax, int ay, int bx, int by) => new ReplayMove { kind = "swap", ax = ax, ay = ay, bx = bx, by = by };
        static ReplayMove Tap(int x, int y) => new ReplayMove { kind = "tap", ax = x, ay = y };

        static void CheckCompactLocales(ChapterCelebrationPlayer finale)
        {
            var type = typeof(ChapterCelebrationPlayer);
            var root = RectNode(finale.transform, "Chapter celebration");
            var safe = Bounds(RectNode(root, "Safe area"));
            int original = GameLocale.Current;
            for (int locale = 0; locale < GameLocale.Codes.Length; locale++)
            {
                GameLocale.Select(locale);
                type.GetMethod("Reflow", Instance).Invoke(finale, null);
                type.GetMethod("Sample", Instance).Invoke(finale, null);
                Canvas.ForceUpdateCanvases();
                foreach (string name in new[] { "Chapter title", "Chapter name", "Chapter range", "Speaker", "Story text", "Continue text" })
                    Check(Contains(safe, Bounds(CheckText(root, name).rectTransform)), $"{GameLocale.Codes[locale]} {name} stays inside the compact safe area.");
            }
            GameLocale.Select(original);
            type.GetMethod("Reflow", Instance).Invoke(finale, null);
            type.GetMethod("Sample", Instance).Invoke(finale, null);
        }

        static Rect CheckPortrait(ChapterCelebrationPlayer finale, bool reduced)
        {
            Canvas.ForceUpdateCanvases();
            var root = RectNode(finale.transform, "Chapter celebration");
            var stage = RectNode(root, "Story stage");
            var safe = RectNode(root, "Safe area");
            var viewport = new Rect(0, 0, Screen.width, Screen.height);
            var background = Bounds(stage);
            Check(stage.parent == root && !stage.IsChildOf(safe) && Contains(background, viewport) && Contains(viewport, background),
                "The story stage covers the entire physical viewport outside the safe UI hierarchy.");
            var well = RectNode(stage, "Restored well").GetComponent<RawImage>();
            Check(well.texture && Contains(Bounds(well.rectTransform), viewport), "The restoration art covers every screen edge.");
            var actor = RectNode(root, "Animated Daria");
            var frame = Bounds(actor);
            // The source square includes transparent padding outside the common mesh/still envelope.
            var portrait = Rect.MinMaxRect(frame.xMin + frame.width * .122f, frame.yMax - frame.height * .892f,
                frame.xMin + frame.width * .84f, frame.yMax - frame.height * .086f);
            var caption = Bounds(RectNode(root, "Story caption"));
            var title = Bounds(RectNode(root, "Chapter title"));
            var button = Bounds(RectNode(root, "Continue"));
            Check(Contains(Screen.safeArea, portrait) && Contains(Screen.safeArea, caption) && Contains(Screen.safeArea, title) &&
                Contains(Screen.safeArea, button), "Portrait, title, caption, and Continue remain in the safe display area.");
            Check(portrait.width >= Screen.safeArea.width * .80f && Mathf.Abs(portrait.center.x - Screen.safeArea.center.x) < 2,
                "The speaker is framed as a large centered portrait.");
            float handsBottom = frame.yMax - frame.height * .755f;
            Check(portrait.yMax <= title.yMin + 1 && handsBottom >= caption.yMax + 8 &&
                portrait.yMin < caption.yMax && portrait.yMin > caption.yMin,
                "Dariya's face and hands stay above the dialogue card while the waist is framed by its upper edge.");
            var mesh = actor.GetComponentInChildren<M68MeshGraphic>(true);
            var still = RectNode(actor, "M68 reduced motion").GetComponent<RawImage>();
            Check(mesh && still && mesh.enabled != reduced && still.enabled == reduced && (!reduced || still.color.a > .99f),
                "Daria uses the authored mesh or reduced-motion still in the matching frame.");
            foreach (string field in new[] { "Chapter title", "Chapter name", "Chapter range", "Speaker", "Story text", "Continue text" })
                CheckText(root, field);
            Check(CheckText(root, "Continue text").text == CelebrationText.T("Skip"), "The active story gives players a localized Skip action.");
            return portrait;
        }

        static Text CheckText(Transform root, string name)
        {
            var label = RectNode(root, name).GetComponent<Text>();
            Check(label && !string.IsNullOrEmpty(label.text) && label.font && label.fontSize >= 11 &&
                label.text.All(c => char.IsWhiteSpace(c) || label.font.HasCharacter(c)) &&
                label.preferredHeight <= label.rectTransform.rect.height + 2 && label.cachedTextGenerator.vertexCount > 0,
                name + " renders readable localized characters within its layout.");
            return label;
        }

        static void Continue(ChapterCelebrationPlayer finale)
        {
            var button = RectNode(RectNode(finale.transform, "Chapter celebration"), "Continue").GetComponent<Button>();
            ClickContinue(button, "The live Continue button accepts pointer input.");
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
            Check(node, "Missing finale element: " + name);
            return node;
        }

        static Rect Bounds(RectTransform node)
        {
            var corners = new Vector3[4];
            node.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        static bool Contains(Rect outer, Rect inner) => inner.xMin >= outer.xMin - 1 && inner.yMin >= outer.yMin - 1 &&
            inner.xMax <= outer.xMax + 1 && inner.yMax <= outer.yMax + 1;

        static void Pause(ChapterCelebrationPlayer finale) => typeof(ChapterCelebrationPlayer)
            .GetMethod("OnApplicationPause", Instance).Invoke(finale, new object[] { true });

        static void Advance(ChapterCelebrationPlayer finale, float time)
        {
            var type = typeof(ChapterCelebrationPlayer);
            var clock = (CelebrationPlaybackSession)type.GetField("playback", Instance).GetValue(finale);
            clock.Advance(time - clock.Elapsed, true);
            type.GetMethod("Sample", Instance).Invoke(finale, null);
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
