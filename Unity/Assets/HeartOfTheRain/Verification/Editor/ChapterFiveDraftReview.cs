#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const int ChapterFiveDraftLevel = 201;
        const string ChapterFiveDraftAsset = "Assets/HeartOfTheRain/Verification/Editor/SpringReservoirPrototype.json";
        const string ChapterFiveCaptureOption = "HOTR_CHAPTER5_CAPTURE";
        const string ChapterFiveMotionOption = "HOTR_CHAPTER5_CAPTURE_MOTION";

        [InitializeOnLoadMethod]
        static void ResumeChapterFiveDraftCapture()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(ChapterFiveCaptureOption) == "1")
                capture = CaptureChapterFiveScreen();
        }

        [MenuItem("Golden Heart/Play Spring Reservoir Prototype")]
        public static void PlayLevel201Draft()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before starting the Level 201 draft.");
                return;
            }
            var level = ReadChapterFiveDraft();
            new BoardModel(level).ValidateCampaignOpening();
            BeginDraftPlaytest(ChapterFiveDraftLevel);
        }

        public static void CaptureChapterFiveDraft()
        {
            Require(Environment.GetEnvironmentVariable(ChapterFiveCaptureOption) == "1", $"Set {ChapterFiveCaptureOption}=1");
            capture = CaptureChapterFiveScreen();
            CaptureOpenings();
        }

        public static void VerifyChapterFiveDraft()
        {
            ChapterFiveReviewDirectory();
            Directory.CreateDirectory(ScreenshotFolder);
            var level = ReadChapterFiveDraft();
            var seeds = new[] { level.tileSeed }.Concat(level.retryOpeningSeeds).ToArray();
            Require(seeds.Length == 3 && seeds.All(seed => seed > 0) && seeds.Distinct().Count() == 3,
                "Level 201 needs three distinct positive seeds.");
            var report = new ChapterFiveDraftReport { level = level.globalLevel, budget = level.movesProposal };
            foreach (int seed in seeds)
                report.routes.Add(VerifyChapterFiveRoute(level, seed));
            File.WriteAllText(Path.Combine(ScreenshotFolder, "Level201-Routes.json"), JsonUtility.ToJson(report, true));
            Debug.Log("CHAPTER5_DRAFT_VERIFIED level=201 routes=3");
        }

        static void ChapterFiveReviewDirectory()
        {
            Require(!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HOTR_CHAPTER_TWO_CAPTURE_OUTPUT")) &&
                Path.GetPathRoot(ScreenshotFolder).Equals(@"F:\", StringComparison.OrdinalIgnoreCase),
                "Set HOTR_CHAPTER_TWO_CAPTURE_OUTPUT to the Level 201 evidence folder on F:.");
        }

        static LevelData ReadChapterFiveDraft()
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(ChapterFiveDraftAsset);
            Require(source, "Could not load the original Level 201 draft.");
            var level = JsonUtility.FromJson<LevelData>(source.text);
            Require(level != null && level.globalLevel == ChapterFiveDraftLevel && level.IsChapterFive,
                "Unexpected Level 201 draft identity.");
            return level;
        }

        static GameplayScreen CreateChapterFiveDraftScreen()
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(ChapterFiveDraftAsset);
            var live = ChapterThreeAssets().gameplay;
            Require(source && live.boards.levels.Length >= ChapterFiveDraftLevel - 1,
                "Level 201 draft review requires the existing 200 campaign boards.");
            var ui = UnityEngine.Object.Instantiate(live);
            ui.boards = UnityEngine.Object.Instantiate(live.boards);
            ui.boards.levels = live.boards.levels.Take(ChapterFiveDraftLevel - 1).Concat(new[] { source }).ToArray();

            var game = new GameObject("Golden Heart Level 201 draft").AddComponent<GameplayScreen>();
            game.uiAssets = ui;
            game.initialLevel = ChapterFiveDraftLevel;
            game.showLevelIntro = false;
            return game;
        }

        static ObstacleIntroductionCard ChapterFiveDraftIntroduction(LevelData level) =>
            ObstacleIntroductionRules.Plan(level, level.globalLevel - 1, false, false)
                .Single(card => card.Family == "springreservoir");

        static ChapterFiveRouteReport VerifyChapterFiveRoute(LevelData level, int seed)
        {
            var board = new BoardModel(level, (uint)seed);
            board.ValidateCampaignOpening();
            CheckRiverFishConservation(board);
            var summary = new ChapterFiveRouteReport
            {
                seed = seed, activeCells = board.Active.Count, openingLegalSwaps = board.LegalSwaps().Count,
                openingFingerprint = CampaignReplayRules.Fingerprint(board)
            };
            // Prove the easy-to-read left shoulder swap before handing the board to the route search.
            var first = new ReplayMove
            {
                kind = "swap", ax = 0, ay = 7, bx = 1, by = 7, before = summary.openingFingerprint
            };
            var firstTurn = board.Swap(first.ax, first.ay, first.bx, first.by);
            Require(firstTurn.accepted && firstTurn.steps.SelectMany(step => step.damage).Any(hit =>
                hit.family == "springreservoir" && hit.beforeHP == 4 && hit.afterHP == 3) && board.Goals["riverfish"] == 8,
                $"Level 201 seed {seed} should teach one reservoir hit without collecting fish.");
            first.after = CampaignReplayRules.Fingerprint(board);
            const int searchMilliseconds = 22000;
            var suffix = ChapterTwoReferenceSolver.FindDeviceClear(board, searchMilliseconds, width: 6, branches: 18);
            Require(suffix != null, $"Level 201 seed {seed} had no verified clear within the search window.");
            var route = new CampaignReplay
            {
                level = level.globalLevel, seed = seed, budget = level.movesProposal, expectedStatus = "Won",
                actions = new[] { first }.Concat(suffix).ToArray()
            };
            CampaignValidation.ValidateReplayContract(route, level);
            board = new BoardModel(level, (uint)seed);
            foreach (var action in route.actions)
            {
                int previousMoves = board.Moves;
                int previousFish = board.Goals["riverfish"];
                Require(CampaignReplayRules.Apply(board, action, out var turn, out var failure), failure);
                Require(board.Moves == previousMoves - 1, "A replay command must cost one move.");
                var releases = turn.steps.SelectMany(step => step.removed).Where(removal => removal.piece.IsAnchor).ToArray();
                summary.reservoirsOpened += releases.Count(removal => removal.piece.family == "springreservoir");
                summary.capsulesOpened += releases.Count(removal => removal.piece.family == "fishcapsule");
                int collected = turn.steps.SelectMany(step => step.collections).Where(goal => goal.family == "riverfish").Sum(goal => goal.amount);
                Require(previousFish - board.Goals["riverfish"] == collected, "Fish counter and collection events differ.");
                summary.fishCollected += collected;
                CheckRiverFishConservation(board);
                string checkpoint = JsonUtility.ToJson(board.Checkpoint());
                board = BoardModel.FromCheckpoint(level, JsonUtility.FromJson<BoardCheckpoint>(checkpoint));
                Require(checkpoint == JsonUtility.ToJson(board.Checkpoint()), "Level 201 checkpoint did not round-trip exactly.");
                summary.restoredCheckpoints++;
            }
            Require(board.Status == route.expectedStatus && summary.reservoirsOpened == 2 && summary.capsulesOpened == 4 &&
                summary.fishCollected == 8 && board.Goals["riverfish"] == 0, "The Level 201 release chain or replay did not finish.");
            summary.movesUsed = route.actions.Length;
            summary.movesLeft = board.Moves;
            summary.terminalFingerprint = CampaignReplayRules.Fingerprint(board);
            string filename = seed == level.tileSeed ? "Level201.json" : $"Level201-{seed}.json";
            File.WriteAllText(Path.Combine(ScreenshotFolder, filename), JsonUtility.ToJson(route, true));
            Debug.Log($"CHAPTER5_DRAFT_ROUTE seed={seed} used={summary.movesUsed}/{route.budget} checkpoints={summary.restoredCheckpoints}");
            return summary;
        }

        static void CheckRiverFishConservation(BoardModel board)
        {
            var pieces = board.Pieces.Values.Where(piece => piece.IsAnchor).ToArray();
            int contained = 4 * pieces.Count(piece => piece.family == "springreservoir") +
                2 * pieces.Count(piece => piece.family == "fishcapsule") + pieces.Count(piece => piece.family == "riverfish");
            Require(contained == board.Goals["riverfish"], "Each outstanding fish must exist on the board or in its container.");
        }

        static IEnumerator CaptureChapterFiveScreen()
        {
            ChapterFiveReviewDirectory();
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Capture requires a live graphics device.");
            Application.runInBackground = true;
            GameLocale.Select(0);
            var level = ReadChapterFiveDraft();
            var game = CreateChapterFiveDraftScreen();
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            game.HintsEnabled = false;
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight || !game.Ready || game.Busy) yield return null;
            Require(game.Model.Level.id == level.id && game.Model.Moves == level.movesProposal && game.Model.Turn == 0 &&
                game.Model.Active.Count == level.activeCells.Length, "The live GameplayScreen did not open the authored draft.");
            Require(game.uiAssets.Get("riverfish"), "The River Fish goal needs its painted icon.");
            const BindingFlags liveFields = BindingFlags.Instance | BindingFlags.NonPublic;
            var clock = typeof(GameplayScreen).GetField("clock", liveFields);
            var presentationField = typeof(GameplayScreen).GetField("presentation", liveFields);
            Require(clock != null && presentationField != null, "The live GameplayScreen playback is unavailable.");
            var presentation = (BoardPresentation)presentationField.GetValue(game);
            var openingDraws = presentation.Sample(null, game.Model.Snapshot(), game.VerificationPlaybackClock,
                game.VerificationPlaybackClock);
            Require(openingDraws.Count(draw => draw.key == "springreservoir" && draw.order == 10) == 2 &&
                openingDraws.Count(draw => draw.key == "springReservoirPressure" && draw.atlas == 4) == 2,
                "Both opening reservoirs must show intact bodies and full pressure gauges.");
            var opening = CapturePlate("Level201-Opening.png");
            while (opening.MoveNext()) yield return null;
            var card = CaptureObstacleLesson(game, ChapterFiveDraftIntroduction(level), "Level201-Introduction.png");
            while (card.MoveNext()) yield return null;
            string routePath = Path.Combine(ScreenshotFolder, "Level201.json");
            if (!File.Exists(routePath))
            {
                Debug.Log("CHAPTER5_DRAFT_OPENING_CAPTURED level=201");
                yield break;
            }
            var route = JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(routePath));
            CampaignValidation.ValidateReplayContract(route, level);
            game.playbackSpeed = 8;
            var recorded = new HashSet<string>();
            var samples = new List<(string name, float time, float impact)>();
            BoardStep sampledPhase = null;
            float startTime = 0, duration = 0;
            game.StepStarted += phase =>
            {
                void Observe(string name, float? time, float offset)
                {
                    if (time.HasValue && recorded.Add(name))
                        samples.Add((name, Mathf.Clamp(time.Value + offset, 0, phase.duration - .001f), time.Value));
                }
                Observe("ReservoirImpact", phase.damage.Find(hit => hit.family == "springreservoir" && hit.afterHP > 0)?.time, .13f);
                Observe("ReservoirBreak", phase.removed.Find(item => item.piece.family == "springreservoir" && item.piece.IsAnchor)?.time, .23f);
                Observe("CapsuleRelease", phase.removed.Find(item => item.piece.family == "fishcapsule" && item.piece.IsAnchor)?.time, .21f);
                Observe("FishCollection", phase.removed.Find(item => item.piece.family == "riverfish")?.time, .16f);
                if (samples.Count == 0) return;
                sampledPhase = phase;
                startTime = game.VerificationPlaybackClock - game.VerificationPlaybackAge;
                duration = phase.duration;
                game.playbackSpeed = 0;
            };
            foreach (var action in route.actions)
            {
                captureDeadline = EditorApplication.timeSinceStartup + 100;
                Require(game.ReviewReplayMove(action, out var error), $"Level 201 screen replay at turn {game.Model.Turn}: {error}");
                do
                {
                    yield return null;
                    if (samples.Count == 0) continue;
                    foreach (var sample in samples.OrderBy(sample => sample.time))
                    {
                        clock.SetValue(game, startTime + sample.time);
                        CheckChapterFiveDraws(sample.name,
                            presentation.Sample(sampledPhase, sampledPhase.before, startTime + sample.time, startTime));
                        var frame = CapturePlate($"Level201-{sample.name}.png");
                        while (frame.MoveNext()) yield return null;
                        if (Environment.GetEnvironmentVariable(ChapterFiveMotionOption) == "1" &&
                            (sample.name == "ReservoirBreak" || sample.name == "CapsuleRelease"))
                        {
                            var motion = CaptureChapterFiveMotion(game, clock, startTime, duration, sample.impact, sample.name);
                            while (motion.MoveNext()) yield return null;
                        }
                    }
                    samples.Clear();
                    game.playbackSpeed = 8;
                }
                while (game.Busy);
            }
            Require(recorded.Count == 4 && game.Model.Status == "Won" && game.Model.Goals["riverfish"] == 0,
                "The screen replay did not render all four interaction witnesses and clear the board.");
            var clear = CapturePlate("Level201-Cleared.png");
            while (clear.MoveNext()) yield return null;
            Debug.Log($"CHAPTER5_DRAFT_SCREEN_WIN level=201 used={route.actions.Length}/{route.budget} effects={recorded.Count}");
        }

        static void CheckChapterFiveDraws(string sample, List<DrawSprite> draws)
        {
            bool Has(string key, int order) => draws.Any(draw => draw.key == key && draw.order == order && draw.alpha > 0);
            bool Fragment(string key) => Has(key, 46) || Has(key, 47);
            bool visible = sample switch
            {
                "ReservoirImpact" => draws.Any(draw => draw.key == "springReservoirPressure" && draw.atlas == 3),
                "ReservoirBreak" => Has("fishcapsule_sealed", 49) && Fragment("reservoir_ceramic") && Fragment("reservoir_glass") && Fragment("reservoir_brass"),
                "CapsuleRelease" => Has("riverfish", 49) && Fragment("reservoir_glass"),
                "FishCollection" => Has("riverfish_free", 70) && draws.Any(draw => draw.key == "riverfish_free" && draw.uiOverlay),
                _ => false
            };
            Require(visible, $"The live renderer did not draw the expected Level 201 {sample} witness.");
            Debug.Log($"CHAPTER5_DRAFT_EFFECT {sample} draws={draws.Count}");
        }

        static IEnumerator CaptureChapterFiveMotion(GameplayScreen game, FieldInfo clock, float startTime, float duration,
            float impact, string sample)
        {
            string path = Path.Combine("Motion", sample);
            Directory.CreateDirectory(Path.Combine(ScreenshotFolder, path));
            float start = Mathf.Max(0, impact - .07f);
            float end = Mathf.Min(duration - .001f, impact + .70f);
            const int fps = 30;
            int count = Mathf.FloorToInt((end - start) * fps) + 1;
            for (int index = 0; index < count; index++)
            {
                clock.SetValue(game, startTime + start + index / (float)fps);
                var frame = CapturePlate(Path.Combine(path, $"Frame{index:D2}.png"));
                while (frame.MoveNext()) yield return null;
            }
            Debug.Log($"CHAPTER5_DRAFT_MOTION phase={sample} frames={count} fps={fps}");
        }

        [Serializable] sealed class ChapterFiveDraftReport
        {
            public int level, budget;
            public List<ChapterFiveRouteReport> routes = new List<ChapterFiveRouteReport>();
        }

        [Serializable] sealed class ChapterFiveRouteReport
        {
            public int seed, activeCells, openingLegalSwaps, movesUsed, movesLeft, restoredCheckpoints;
            public int reservoirsOpened, capsulesOpened, fishCollected;
            public string openingFingerprint, terminalFingerprint;
        }
    }
}
#endif
