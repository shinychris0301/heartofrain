#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    [InitializeOnLoad]
    public static partial class ChapterTwoDraftVerification
    {
        const string CaptureKey = "HOTR.ChapterTwoDraftCapture";
        const string PlaytestKey = "HOTR.ChapterTwoDraftPlaytest";
        const string PlaytestScenesKey = PlaytestKey + ".scenes";
        const int CaptureWidth = 720;
        const int CaptureHeight = 1600;
        static IEnumerator capture;
        static int lastCaptureFrame = -1;
        static double captureDeadline;
        static GameplayScreen playtest;

        [Serializable] sealed class SavedScenes
        {
            public string[] paths;
            public bool[] loaded;
            public int active;
        }

        static ChapterTwoDraftVerification()
        {
            EditorApplication.playModeStateChanged += RestoreDraftScenes;
            if (SessionState.GetInt(PlaytestKey, 0) > 0) EditorApplication.update += StartDraftPlaytest;
            if (!SessionState.GetBool(CaptureKey, false)) return;
            captureDeadline = EditorApplication.timeSinceStartup + 150;
            EditorApplication.update += CaptureTick;
        }

        static string ScreenshotFolder => Path.GetFullPath(
            Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_CAPTURE_OUTPUT") ?? Path.Combine(Root, "Screenshots"));

        public static void CaptureOpenings()
        {
            Require(Application.isBatchMode, "Use an isolated Unity batch editor with graphics enabled.");
            Require(Path.GetPathRoot(ScreenshotFolder).Equals(@"F:\", StringComparison.OrdinalIgnoreCase),
                "Draft screenshots must be saved on F:.");
            Directory.CreateDirectory(ScreenshotFolder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var group = CaptureResolutionGroup();
            var editor = typeof(Editor).Assembly;
            var fixedResolution = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null,
                new object[] { fixedResolution, CaptureWidth, CaptureHeight, "Golden Heart draft capture" }, null);
            int first = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            SessionState.SetInt(CaptureKey + ".first", first);
            SessionState.SetInt(CaptureKey + ".previous", (int)CaptureSize.GetValue(CaptureView));
            SessionState.SetInt(CaptureKey + ".locale", GameLocale.Current);
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
            CaptureSize.SetValue(CaptureView, first);
            CaptureView.Repaint();
            SessionState.SetBool(CaptureKey, true);
            captureDeadline = EditorApplication.timeSinceStartup + 150;
            EditorApplication.update += CaptureTick;
            EditorApplication.isPlaying = true;
        }

        static object CaptureResolutionGroup()
        {
            var editor = typeof(Editor).Assembly;
            var sizesType = editor.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            string target = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Android" : "Standalone";
            return sizesType.GetMethod("GetGroup").Invoke(sizes,
                new[] { Enum.Parse(editor.GetType("UnityEditor.GameViewSizeGroupType"), target) });
        }

        static EditorWindow CaptureView => EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        static PropertyInfo CaptureSize => CaptureView.GetType().GetProperty("selectedSizeIndex",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        [MenuItem("Golden Heart/Play Chapter 2 Draft...")]
        public static void PlayDraft()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before choosing another draft.");
                return;
            }
            string file = EditorUtility.OpenFilePanel("Choose a Chapter 2 draft", Path.GetFullPath(Root), "json");
            if (string.IsNullOrEmpty(file)) return;
            var level = ReadDrafts().FirstOrDefault(candidate => string.Equals(
                Path.GetFullPath(Path.Combine(Root, candidate.id + ".json")), Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase));
            Require(level != null, "Choose one of the authored Chapter 2 draft definitions.");
            Opening(level);
            BeginDraftPlaytest(level.globalLevel);
        }

        static void BeginDraftPlaytest(int levelNumber)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scenes = EditorSceneManager.GetSceneManagerSetup().Where(scene => !string.IsNullOrEmpty(scene.path)).ToArray();
            var setup = new SavedScenes
            {
                paths = scenes.Select(scene => scene.path).ToArray(),
                loaded = scenes.Select(scene => scene.isLoaded).ToArray(),
                active = Array.FindIndex(scenes, scene => scene.isActive)
            };
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            playtest = null;
            SessionState.SetString(PlaytestScenesKey, JsonUtility.ToJson(setup));
            SessionState.SetInt(PlaytestKey, levelNumber);
            EditorApplication.update -= StartDraftPlaytest;
            EditorApplication.update += StartDraftPlaytest;
            EditorApplication.isPlaying = true;
        }

        static void RestoreDraftScenes(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode) return;
            string saved = SessionState.GetString(PlaytestScenesKey, "");
            if (string.IsNullOrEmpty(saved)) return;
            SessionState.EraseString(PlaytestScenesKey);
            SessionState.EraseInt(PlaytestKey);
            EditorApplication.update -= StartDraftPlaytest;
            var setup = JsonUtility.FromJson<SavedScenes>(saved);
            if (setup.paths.Length == 0) return;
            int active = setup.active;
            if (active < 0) active = Math.Max(0, Array.IndexOf(setup.loaded, true));
            EditorSceneManager.RestoreSceneManagerSetup(setup.paths.Select((path, index) => new SceneSetup
            {
                path = path, isLoaded = setup.loaded[index] || index == active, isActive = index == active
            }).ToArray());
        }

        static void StartDraftPlaytest()
        {
            if (!EditorApplication.isPlaying) return;
            try
            {
                int number = SessionState.GetInt(PlaytestKey, 0);
                if (!playtest) playtest = number == ChapterFiveDraftLevel ? CreateChapterFiveDraftScreen() : CreateDraftScreen(ReadDrafts(), number);
                if (!playtest.Ready) return;
                var hud = playtest.GetComponent<GameplayHUD>();
                hud.ContinuePressed = () => AdvanceDraft(playtest, true);
                hud.RetryPressed = () => RestartDraft(playtest);
                playtest.StartCoroutine(ShowDraftIntroduction(playtest, playtest.CurrentLevel));
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.isPlaying = false;
            }
            finally
            {
                if (!playtest || playtest.Ready)
                {
                    SessionState.EraseInt(PlaytestKey);
                    EditorApplication.update -= StartDraftPlaytest;
                }
            }
        }

        static void CaptureTick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > captureDeadline)
                    throw new TimeoutException($"The draft capture stalled at {Screen.width}×{Screen.height}.");
                if (!EditorApplication.isPlaying || Time.frameCount == lastCaptureFrame) return;
                lastCaptureFrame = Time.frameCount;
                capture ??= CaptureDrafts();
                if (!capture.MoveNext()) FinishCapture(null);
            }
            catch (Exception error) { FinishCapture(error); }
        }

        static GameplayScreen CreateDraftScreen(LevelData[] levels, int number)
        {
            var preLevel = AssetDatabase.LoadAssetAtPath<PreLevelAssets>(PreLevelAsset);
            Require(preLevel && preLevel.gameplay && preLevel.gameplay.boards.levels.Length >= 50,
                "Expected the live GameplayScreen assets with the approved Chapter 1 boards.");
            var ui = UnityEngine.Object.Instantiate(preLevel.gameplay);
            ui.boards = UnityEngine.Object.Instantiate(ui.boards);
            ui.boards.levels = ui.boards.levels.Take(50).Concat(levels.Select(level => new TextAsset(
                File.ReadAllText(Path.Combine(Root, level.id + ".json"))))).ToArray();

            var game = new GameObject("Golden Heart Chapter 2 preview").AddComponent<GameplayScreen>();
            game.uiAssets = ui;
            game.initialLevel = number;
            game.showLevelIntro = false;
            return game;
        }

        static void RestartDraft(GameplayScreen game)
        {
            var level = game.Model.Level;
            var seeds = level.retryOpeningSeeds;
            Require(seeds?.Length == 2, $"Level {level.globalLevel} has no approved retry seeds.");
            int previous = Array.IndexOf(seeds, (int)game.CurrentSeed);
            int seed = seeds[(previous + 1) % seeds.Length];
            game.Load(level.globalLevel - 1, (uint)seed, "retry");
        }

        static ObstacleIntroductionCard DraftIntroduction(LevelData level)
        {
            return ObstacleIntroductionRules.Plan(level, level.globalLevel - 1, false, false)
                .FirstOrDefault(card => new[]{"cistern","millcart","ironseal","pumpkin","camera","syrupbottle","swordrack"}.Contains(card.Family));
        }

        static IEnumerator ShowDraftIntroduction(GameplayScreen game, int level)
        {
            while (game && (!game.InitializationComplete || game.Busy || game.CurrentLevel != level)) yield return null;
            if (!game) yield break;
            var card = level == ChapterFiveDraftLevel ? ChapterFiveDraftIntroduction(game.Model.Level) : DraftIntroduction(game.Model.Level);
            if (card != null)
                game.GetComponent<GameplayHUD>().ShowObstacleIntroduction(card, () => game.SetPause(false),
                    game.ObstacleIntroductionSprite(card.ArtKey));
        }

        static void AdvanceDraft(GameplayScreen game, bool showIntroduction)
        {
            int number = game.CurrentLevel + 1;
            if (number > game.uiAssets.boards.levels.Length)
            {
                EditorApplication.isPlaying = false;
                return;
            }
            game.Load(number - 1, 0, "continue");
            if (showIntroduction) game.StartCoroutine(ShowDraftIntroduction(game, number));
        }

        static IEnumerator CaptureDrafts()
        {
            Application.runInBackground = true;
            GameLocale.Select(0);
            var levels = ReadDrafts();
            string requested = Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_CAPTURE_LEVEL");
            var selected = levels.Where(level => string.IsNullOrEmpty(requested) ||
                level.globalLevel.ToString() == requested).ToArray();
            Require(selected.Length > 0, $"No draft matches capture request {requested}.");

            var game = CreateDraftScreen(levels, selected[0].globalLevel);
            var ui = game.uiAssets;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight || !game.Ready) yield return null;

            foreach (var level in selected)
            {
                captureDeadline = EditorApplication.timeSinceStartup + 60;
                if (game.CurrentLevel + 1 == level.globalLevel) AdvanceDraft(game, false);
                else if (game.CurrentLevel != level.globalLevel) game.Load(level.globalLevel - 1);
                do
                {
                    Require(string.IsNullOrEmpty(game.StartingPowerError), $"Level {level.globalLevel}: {game.StartingPowerError}");
                    yield return null;
                } while (!game.InitializationComplete || game.Busy);
                Require(!game.GetComponent<GameplayHUD>().IsBlocking, $"An overlay blocks Level {level.globalLevel}.");
                var board = game.Model;
                Require(board.Level.id == level.id && board.Level.globalLevel == level.globalLevel && board.Turn == 0 &&
                    CampaignReplayRules.Fingerprint(board) == CampaignReplayRules.Fingerprint(Opening(level)),
                    $"The visible opening differs from the authored Level {level.globalLevel}.");
                VerifyUpdatedChapterTwoArtwork(game, level);
                var images = game.GetComponentsInChildren<Image>();
                if (board.Goals.ContainsKey("floor") && !level.soilMode)
                {
                    Require(game.GetComponentsInChildren<MeshFilter>().Any(mesh => mesh.name == "Connected floor region" &&
                        mesh.sharedMesh && mesh.sharedMesh.vertexCount == board.CoveredFloor.Count * 4),
                        $"Level {level.globalLevel} is missing its connected rainwater floor.");
                    Require(images.Any(image => image.sprite && image.sprite.name == "Rainwater floor"),
                        $"Level {level.globalLevel} is missing the rainwater objective icon.");
                }
                if (board.Goals.ContainsKey("egg"))
                {
                    Require(images.Any(image => image.sprite && image.sprite == ui.Get("egg_1")),
                        $"Level {level.globalLevel} is missing the approved egg objective icon.");
                }
                if (board.Goals.ContainsKey("cistern"))
                    Require(images.Any(image => image.sprite && image.sprite == ui.Get("cistern_2")),
                        $"Level {level.globalLevel} is missing its Rainwater Cistern goal icon.");
                if (board.Goals.ContainsKey("rainlight"))
                    Require(images.Any(image => image.sprite && image.sprite == ui.Get("rainlight")),
                        $"Level {level.globalLevel} is missing its Rainlight goal icon.");
                foreach (string family in new[] { "millcart", "ironseal", "pumpkin", "camera", "syrupbottle", "sword" })
                    if (board.Goals.ContainsKey(family))
                        Require(images.Any(image => image.sprite && image.sprite == ui.Get(level.turtleRollVersion==1&&family=="millcart"?"turtle_1":level.chapterTwoReferenceVersion==1&&family=="millcart"?"armadillo_1":level.chapterTwoReferenceVersion==1&&family=="ironseal"?"knight_1":GameplayHUD.GoalSprite(family))),
                            $"Level {level.globalLevel} is missing the {family} goal icon.");
                if (level.flowerGrassBeds)
                {
                    string iconName = level.obstacles.Any(piece => piece.family == "violet" && piece.hp == 1)
                        ? "Grass-green bed objective" : "Flowers then grass objective";
                    Require(images.Any(image =>
                        image.sprite && image.sprite.name == iconName),
                        $"Level {level.globalLevel} is missing the updated garden objective icon.");
                }
                var opening = CapturePlate($"Level{level.globalLevel}.png");
                while (opening.MoveNext()) yield return null;
                VerifyUpdatedArtworkReadback(level);
                Debug.Log($"Captured {level.id} at {Screen.width}×{Screen.height}.");
                var introduction = DraftIntroduction(level);
                if (introduction != null)
                {
                    var stages = level.millCartOpeningSwap?.Length==2 ? CaptureMillCartLesson(game, introduction) :
                        introduction.Family == "cistern" ? CaptureCistern(game, introduction) : CaptureObstacleLesson(game, introduction,$"Level{level.globalLevel}Introduction.png");
                    while (stages.MoveNext()) yield return null;
                }
                if (level.chapterTwoReferenceVersion == 1 && level.globalLevel == 62)
                {
                    var pumpkins = CapturePumpkinGravity(game);
                    while (pumpkins.MoveNext()) yield return null;
                }
                if (level.chapterTwoReferenceVersion == 1 && level.obstacles.Any(piece => piece.family == "referencevault"))
                {
                    var vault = CaptureReferenceSafeOpening(game);
                    while (vault.MoveNext()) yield return null;
                }
                if (level.globalLevel == 52 || level.globalLevel == 60 || level.globalLevel == 75 || level.globalLevel == 100)
                {
                    var retries = CaptureRetry(game, level);
                    while (retries.MoveNext()) yield return null;
                }
            }
        }

        static IEnumerator CaptureReferenceSafeOpening(GameplayScreen game)
        {
            var level = game.Model.Level;
            var archive = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Root, "CheckedReplays.json")));
            var route = archive.runs.Single(run => run.level == level.globalLevel);
            var safe = ArtField<SafeVisual416>(game, "safeVisual");
            Require(safe != null, "The reference vault must display the updated wooden Safe.");
            bool photographed = false;
            game.DeferTerminalPresentation = true;
            RecordSafeTextureDiagnostic(game, "before_route");
            try
            {
                foreach (var action in route.actions)
                {
                    captureDeadline = EditorApplication.timeSinceStartup + 60;
                    Require(game.ReviewReplayMove(action, out string error), error);
                    do
                    {
                        yield return null;
                        if (!photographed && safe.Opening && safe.OpeningAge >= .12f && safe.OpeningAge < .44f)
                        {
                            RecordSafeTextureDiagnostic(game, "before_pause");
                            game.SetPause(true);
                            RecordSafeTextureDiagnostic(game, "after_pause");
                            try
                            {
                                var opening = CapturePlate($"Level{level.globalLevel}SafeOpening.png");
                                while (opening.MoveNext()) yield return null;
                                RecordSafeTextureDiagnostic(game, "after_screenshot_readback");
                            }
                            finally { game.SetPause(false); }
                            photographed = true;
                        }
                    } while (game.Busy);
                    RecordSafeTextureDiagnostic(game, "after_action_idle");
                    if (!photographed) continue;
                    Require(!game.Model.Pieces.Values.Any(piece => piece.family == "referencevault"),
                        "The photographed doors must reveal the actual model payload.");
                    var payload = CapturePlate($"Level{level.globalLevel}SafePayload.png");
                    while (payload.MoveNext()) yield return null;
                    break;
                }
                Require(photographed, $"Level {level.globalLevel} must visibly fold open its updated Safe doors.");
                Debug.Log($"PASS_LEVEL{level.globalLevel}_PLAY_MODE_UPDATED_SAFE_OPENING");
            }
            finally { game.DeferTerminalPresentation = false; }
        }

        static IEnumerator CapturePumpkinGravity(GameplayScreen game)
        {
            var board = game.Model;
            var level = board.Level;
            var trial = BoardModel.FromCheckpoint(level, board.Checkpoint());
            var move = new ReplayMove { kind = "swap", ax = 3, ay = level.rows - 6,
                bx = 3, by = level.rows - 7, before = CampaignReplayRules.Fingerprint(board) };
            var turn = trial.Swap(move.ax, move.ay, move.bx, move.by);
            Require(turn.accepted && trial.Goals["pumpkin"] == 32,
                "The recorded Level 62 opening must leave all 32 Pumpkin goals active.");
            move.after = CampaignReplayRules.Fingerprint(trial);
            var pumpkinIds = board.Pieces.Values.Where(piece => piece.family == "pumpkin").Select(piece => piece.id).ToHashSet();
            bool falling = false, photographed = false;
            float photographAt = 0;
            void Observe(BoardStep step)
            {
                var motions = step.motion.Where(motion => pumpkinIds.Contains(motion.id)).ToArray();
                falling = (step.kind == "gravity" || step.kind == "powerFall") && motions.Length > 0;
                if (falling) photographAt = motions.Min(motion => motion.delay + Mathf.Min(.12f, motion.seconds * .5f));
            }
            game.StepStarted += Observe;
            try
            {
                Require(game.ReviewReplayMove(move, out string error), error);
                do
                {
                    yield return null;
                    if (!photographed && falling && (game.VerificationPlaybackKind == "gravity" ||
                        game.VerificationPlaybackKind == "powerFall") && game.VerificationPlaybackAge >= photographAt)
                    {
                        game.SetPause(true);
                        try
                        {
                            var motion = CapturePlate("Level62PumpkinFall.png");
                            while (motion.MoveNext()) yield return null;
                        }
                        finally { game.SetPause(false); }
                        photographed = true;
                    }
                } while (game.Busy);
                Require(photographed && board.Turn == 1 && board.Goals["pumpkin"] == 32 &&
                    CampaignReplayRules.Fingerprint(board) == move.after,
                    $"The real GameplayScreen must animate the recorded Pumpkin fall and settle at the verified model state (photographed={photographed}, turn={board.Turn}, goals={board.Goals["pumpkin"]}, fingerprint={CampaignReplayRules.Fingerprint(board) == move.after}).");
                var settled = CapturePlate("Level62AfterFirstSwap.png");
                while (settled.MoveNext()) yield return null;
                Debug.Log("PASS_LEVEL62_PLAY_MODE_PUMPKIN_GRAVITY");
            }
            finally { game.StepStarted -= Observe; }
        }

        static IEnumerator CaptureObstacleLesson(GameplayScreen game, ObstacleIntroductionCard introduction, string filename = null)
        {
            var hud = game.GetComponent<GameplayHUD>();
            var art = game.ObstacleIntroductionSprite(introduction.ArtKey);
            Require(art, $"The {introduction.Family} lesson is missing its artwork.");
            hud.ShowObstacleIntroduction(introduction, () => game.SetPause(false), art, reducedMotion: true);
            var display = CapturePlate(filename ?? (introduction.Family == "millcart" ? "MillCartIntroduction.png" : "IronSealIntroduction.png"));
            while (display.MoveNext()) yield return null;
            hud.Close(true);
        }

        static IEnumerator CaptureMillCartLesson(GameplayScreen game, ObstacleIntroductionCard introduction)
        {
            int number = game.CurrentLevel;
            string prefix = $"Level{number}";
            var lesson = CaptureObstacleLesson(game, introduction, prefix + "Introduction.png");
            while (lesson.MoveNext()) yield return null;

            var board = game.Model;
            var pair = board.Level.millCartOpeningSwap;
            game.ReviewInputBlocked = false;
            yield return null;
            yield return null;
            Require(game.GetComponentsInChildren<SpriteRenderer>().Count(renderer => renderer.enabled &&
                renderer.gameObject.name == "Idle hint") == 2, $"{prefix} does not highlight its two guided tiles.");
            var guide = CapturePlate(prefix + "Guide.png");
            while (guide.MoveNext()) yield return null;

            game.ReviewInputBlocked = true;
            var trial = new BoardModel(board.Level, game.CurrentSeed);
            var move = new ReplayMove
            {
                kind = "swap", ax = pair[0].x, ay = pair[0].y, bx = pair[1].x, by = pair[1].y,
                before = CampaignReplayRules.Fingerprint(trial)
            };
            var openingSweeps = CheckMillCartLesson(board.Level, trial.Swap(move.ax, move.ay, move.bx, move.by));
            int carts = board.Goals["millcart"];
            move.after = CampaignReplayRules.Fingerprint(trial);
            int playedSweeps = 0, deliveredCarts = 0;
            void ObserveStep(BoardStep step)
            {
                if (step.kind == "cartTravel") playedSweeps++;
                if (step.kind == "cartExit") deliveredCarts += step.removed.Count;
            }
            game.StepStarted += ObserveStep;
            game.DeferTerminalPresentation = true;
            try
            {
                Require(game.ReviewReplayMove(move, out string error), error);
                for (int index = 1; index <= openingSweeps.Length; index++)
                {
                    while (game.Busy && playedSweeps < index) yield return null;
                    Require(playedSweeps == index && game.VerificationPlaybackKind == "cartTravel",
                        $"{prefix} skipped guided cart animation {index}.");
                    while (game.VerificationPlaybackKind == "cartTravel" && game.VerificationPlaybackAge < .23f) yield return null;
                    var sweep = CapturePlate(prefix + "CartSweep" + (index == 1 ? "" : index.ToString()) + ".png");
                    while (sweep.MoveNext()) yield return null;
                }
                while (game.Busy) yield return null;
                Require(board.Moves == board.Level.movesProposal - 1 && board.Goals["millcart"] == carts &&
                    !board.MillCartOpeningPending, "The guided move must spend once and leave every cart active.");
                var settled = CapturePlate(prefix + "AfterGuidedMove.png");
                while (settled.MoveNext()) yield return null;

                var archive = JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Root, "CheckedReplays.json")));
                var replay = archive.runs.Single(route => route.level == number);
                int photographedDeliveries = 0;
                foreach (var action in replay.actions.Skip(1))
                {
                    captureDeadline = EditorApplication.timeSinceStartup + 60;
                    Require(game.ReviewReplayMove(action, out error), error);
                    do
                    {
                        yield return null;
                        if (photographedDeliveries >= deliveredCarts || game.VerificationPlaybackKind != "cartExit") continue;
                        photographedDeliveries = deliveredCarts;
                        var delivered = CapturePlate(prefix + (photographedDeliveries == 1 ? "CartExit.png" : "CartExit2.png"));
                        while (delivered.MoveNext()) yield return null;
                    } while (game.Busy);
                }
                Require(deliveredCarts == carts && board.Status == "Won" && board.Goals.Values.All(count => count == 0),
                    $"{prefix} playback must show every cart delivery and clear all objectives.");
                if (number == 52)
                {
                    var cleared = CapturePlate(prefix + "Cleared.png");
                    while (cleared.MoveNext()) yield return null;
                }
                Debug.Log($"PASS_LEVEL{number}_PLAY_MODE_CART_CLEAR");
            }
            finally
            {
                game.StepStarted -= ObserveStep;
                game.DeferTerminalPresentation = false;
            }
        }

        static IEnumerator CaptureRetry(GameplayScreen game, LevelData level)
        {
            var hud = game.GetComponent<GameplayHUD>();
            hud.RetryPressed = () => RestartDraft(game);
            foreach (int seed in level.retryOpeningSeeds)
            {
                hud.RetryPressed();
                do { yield return null; } while (!game.InitializationComplete || game.Busy);
                Require(game.CurrentSeed == (uint)seed &&
                    CampaignReplayRules.Fingerprint(game.Model) == CampaignReplayRules.Fingerprint(new BoardModel(level, (uint)seed)),
                    $"The visible retry differs from the verified seed on Level {level.globalLevel}.");
                if (seed == level.retryOpeningSeeds[0])
                {
                    var plate = CapturePlate($"Level{level.globalLevel}Retry.png");
                    while (plate.MoveNext()) yield return null;
                }
            }
            Debug.Log($"Captured and checked both retries for {level.id}.");
        }

        static IEnumerator CapturePlate(string name)
        {
            Canvas.ForceUpdateCanvases();
            yield return null;
            string filename = Path.Combine(ScreenshotFolder, name);
            var previous = File.GetLastWriteTimeUtc(filename);
            ScreenCapture.CaptureScreenshot(filename);
            do { yield return null; } while (!File.Exists(filename) || File.GetLastWriteTimeUtc(filename) <= previous);
            Require(new FileInfo(filename).Length > 0, $"Unity did not save {filename}.");
        }

        static IEnumerator CaptureCistern(GameplayScreen game, ObstacleIntroductionCard introduction)
        {
            var hud = game.GetComponent<GameplayHUD>();
            var art = game.ObstacleIntroductionSprite(introduction.ArtKey);
            Require(art, "The Rainwater Cistern introduction is missing its artwork.");
            hud.ShowObstacleIntroduction(introduction, () => game.SetPause(false), art, reducedMotion: true);
            var display = CapturePlate("CisternIntroduction.png");
            while (display.MoveNext()) yield return null;
            hud.Close(true);

            var board = game.Model;
            game.ReviewInputBlocked = false;
            Require(game.ReviewObstacleHit("cistern"), "The intro Cistern must accept a direct hit.");
            do { yield return null; } while (game.Busy);
            Require(board.Pieces.Values.Single(piece => piece.family == "cistern").hp == 1, "The first hit must show one charge.");
            // The hammer and contact accent can outlast the model's settled flag.
            double chargedAt = EditorApplication.timeSinceStartup + .85;
            while (EditorApplication.timeSinceStartup < chargedAt) yield return null;
            var charged = CapturePlate("CisternCharged.png");
            while (charged.MoveNext()) yield return null;

            int dry = board.Goals["floor"];
            Require(game.ReviewObstacleHit("cistern"), "The charged Cistern must accept a finishing hit.");
            do { yield return null; } while (game.Busy);
            Require(board.Goals["cistern"] == 0 && board.Goals["floor"] < dry, "The charged Cistern must release water and settle its goal.");
            var released = CapturePlate("CisternReleased.png");
            while (released.MoveNext()) yield return null;
            game.ReviewInputBlocked = true;
        }

        static void FinishCapture(Exception error)
        {
            EditorApplication.update -= CaptureTick;
            SessionState.EraseBool(CaptureKey);
            GameLocale.Select(SessionState.GetInt(CaptureKey + ".locale", GameLocale.DefaultIndex));
            CaptureSize.SetValue(CaptureView, SessionState.GetInt(CaptureKey + ".previous", 0));
            var group = CaptureResolutionGroup();
            group.GetType().GetMethod("RemoveCustomSize").Invoke(group, new object[] { SessionState.GetInt(CaptureKey + ".first", 0) });
            if (error != null) Debug.LogException(error);
            EditorApplication.Exit(error == null ? 0 : 1);
        }
    }
}
#endif
