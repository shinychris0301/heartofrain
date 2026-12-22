#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string ChapterFourTutorialOption = "HOTR_CHAPTER4_TUTORIAL_CAPTURE";

        [InitializeOnLoadMethod]
        static void ResumeChapterFourTutorialReview()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(ChapterFourTutorialOption) == "1")
                capture = ChapterFourTutorialScreens();
        }

        public static void CaptureChapterFourTutorials()
        {
            Require(Environment.GetEnvironmentVariable(ChapterFourTutorialOption) == "1", "Set the Chapter 4 tutorial capture flag");
            capture = ChapterFourTutorialScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterFourTutorialScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var assets = ChapterThreeAssets().gameplay;
            for (int level = 151; level <= 200; level++)
            {
                var authored = JsonUtility.FromJson<LevelData>(assets.boards.levels[level - 1].text);
                var model = new BoardModel(authored);
                Require(!model.OpeningAtlasPending && !model.OpeningHammerPending && !model.OpeningAxePending &&
                    !model.OpeningRamPending && !model.LaserOpeningPending442 && model.LockerLessonRocket() == null,
                    "Unexpected starting tool or legacy power tutorial on level " + level);
            }

            var stock = new BoosterInventory { hammer = 2, axe = 2, ram = 2, atlas = 2 };
            var game = new GameObject("Chapter 4 tutorial interaction review").AddComponent<GameplayScreen>();
            game.uiAssets = assets;
            game.initialLevel = 161;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.SharedToolInventory = stock;
            game.playbackSpeed = 8;
            var swap = typeof(GameplayScreen).GetMethod("PlayerSwap", BindingFlags.Instance | BindingFlags.NonPublic);
            Require(swap != null, "Player swap entry point unavailable");
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight || !game.Ready) yield return null;
            var hud = game.GetComponent<GameplayHUD>();
            foreach (int number in new[] {161,181,182,185})
            {
                captureDeadline = EditorApplication.timeSinceStartup + 100;
                game.pendingStartingPowers = number == 161 ? new[] {4,7} : number == 182 ? new[] {4} : null;
                game.Load(number - 1);
                while (!game.CanAct) yield return null;
                game.BeginMatchLesson();
                int steps = number == 161 || number == 185 ? 2 : 1;
                for (int phase = 0; phase < steps; phase++)
                {
                    yield return null;
                    yield return null;
                    var from = LessonField<Cell>(game, "lessonFrom");
                    var to = LessonField<Cell>(game, "lessonTo");
                    Require(game.EarlyMatchActive && hud.GuardianGuideVisible442 && from != null && to != null,
                        $"Level {number} is missing the guide for gesture {phase + 1}");
                    Require(hud.AllowsLaserOpeningPoint442(BoardPoint(game,from)) &&
                        hud.AllowsLaserOpeningPoint442(BoardPoint(game,to)),
                        $"Level {number} spotlight misses a valid input cell");
                    if (number == 161) CheckFrostLessonObservation(game, hud, phase);
                    if (number == 185) CheckLanternLessonObservation(game, hud, phase, to);
                    var buttons = LessonField<Button[]>(hud, "boosterButtons");
                    Require(buttons.All(button=>!button.interactable), $"Level {number} permits an owned tool during its guide");
                    var untouched = game.Model.Checkpoint();
                    game.SelectBooster((int)BoosterKind.Hammer);
                    swap.Invoke(game, new object[] {to.x,to.y,from.x,from.y});
                    Require(game.Model.Turn == untouched.board.turn && game.Model.Moves == untouched.board.moves &&
                        stock.hammer == 2, $"Level {number} charged an invalid tutorial command");
                    var plate = CapturePlate($"Level{number}-Step{phase+1}.png");
                    while (plate.MoveNext()) yield return null;
                    swap.Invoke(game, new object[] {from.x,from.y,to.x,to.y});
                    while (game.Busy) yield return null;
                    Require(game.Model.Turn == phase + 1 && game.Model.Moves == game.Model.Level.movesProposal - phase - 1,
                        $"Level {number} must accept its guided gesture and spend exactly one move");
                    Debug.Log($"CHAPTER4_TUTORIAL_STEP {number} {phase+1} {game.Model.Moves} {from.x},{from.y}->{to.x},{to.y}");
                }
                Require(!game.EarlyMatchActive && !hud.GuardianGuideVisible442,
                    $"Level {number} guide persists after its final lesson");
                if (number == 161)
                    Require(game.Model.Pieces.Values.Count(p=>p.family=="power")==2, "Deferred Rocket and Orb were not delivered");
                if (number == 182)
                {
                    Require(game.Model.Goals["petal"]==24 && game.Model.Goals["crate"]==24 &&
                        game.Model.Pieces.Values.Any(p=>p.family=="power" && p.power==5), "The reel lesson failed or lost its selected Rocket");
                    CheckHammerOnVacantPetals(game.Model);
                }
                if (number == 185)
                    Require(game.Model.Pieces.Values.Any(p=>p.family=="watchlantern" && p.hp==1) &&
                        game.Model.Pieces.Values.Any(p=>p.family=="power" && game.Model.CanActivatePower(p)), "The shown Rocket did not free the seized power");
                game.Load(number - 1, (uint)game.Model.Level.retryOpeningSeeds[0], "retry");
                while (!game.CanAct) yield return null;
                yield return null;
                Require(!game.EarlyMatchActive && !hud.GuardianGuideVisible442 &&
                    LessonField<Button[]>(hud,"boosterButtons").All(button=>button.interactable), $"Level {number} repeats its guide on retry");
            }
            Require(stock.hammer==2 && stock.axe==2 && stock.ram==2 && stock.atlas==2, "Tutorial changed owned tool counts");
            Debug.Log("PASS_CHAPTER4_TUTORIAL_CAPTURE 50 scanned levels, 6 player gestures and 4 retries");
        }

        static void CheckFrostLessonObservation(GameplayScreen game, GameplayHUD hud, int phase)
        {
            var shade = LessonField<RamSpotlight425>(hud, "guardianShade442");
            var observed = LessonField<Rect>(shade, "observation");
            if (phase == 0)
            {
                Require(observed.width == 0, "Frost spotlight shows an observation before the hit.");
                return;
            }

            var panes = game.Model.Pieces.Values.Where(p => p.family == "frosttrellis" && p.hp < 4).ToArray();
            Require(panes.Length == 3 && observed.width > 0 && observed.height > 0,
                "The second Frost lesson must keep all three cracked panes visible.");
            var painted = RamSpotlight425.PaintedRects(shade.rectTransform.rect,
                LessonField<Rect>(shade, "first"), LessonField<Rect>(shade, "second"), true, observed);
            foreach (var pane in panes)
            {
                var screen = BoardPoint(game, new Cell(pane.x, pane.y));
                Require(RectTransformUtility.ScreenPointToLocalPointInRectangle(shade.rectTransform, screen, null, out var local) &&
                    observed.Contains(local) && !painted.Any(rect => rect.Contains(local)) &&
                    shade.IsRaycastLocationValid(screen, null) && !hud.AllowsLaserOpeningPoint442(screen),
                    "A cracked pane must stay visible during the second Frost lesson while its touch input stays blocked.");
            }
            Debug.Log("CHAPTER4_TUTORIAL_FROST_OBSERVATION_OK panes=3");
        }

        static void CheckLanternLessonObservation(GameplayScreen game, GameplayHUD hud, int phase, Cell target)
        {
            var shade = LessonField<RamSpotlight425>(hud, "guardianShade442");
            var observed = LessonField<Rect>(shade, "observation");
            if (phase == 0)
            {
                Require(observed.width == 0, "The Lantern guide must show only the gesture before a power is caught.");
                return;
            }

            var board = game.Model;
            var held = board.Pieces.Values.Single(piece => piece.y == target.y && board.WatchLanternLocksPower(piece));
            var lantern = board.Pieces.Values.Single(piece => piece.family == "watchlantern" && piece.hp == 2 &&
                piece.y == held.y && Math.Abs(piece.x - held.x) == 1);
            Require(observed.width > 0 && observed.height > 0, "The second Lantern lesson must show the caught pair.");
            var painted = RamSpotlight425.PaintedRects(shade.rectTransform.rect,
                LessonField<Rect>(shade, "first"), LessonField<Rect>(shade, "second"), true, observed);
            foreach (var piece in new[] { lantern, held })
            {
                var screen = BoardPoint(game, new Cell(piece.x, piece.y));
                Require(RectTransformUtility.ScreenPointToLocalPointInRectangle(shade.rectTransform, screen, null, out var local) &&
                    observed.Contains(local) && !painted.Any(rect => rect.Contains(local)) &&
                    shade.IsRaycastLocationValid(screen, null) && !hud.AllowsLaserOpeningPoint442(screen),
                    "The Lantern and its Rocket must stay visible while the guide blocks input on both.");
            }
            var control = BoardPoint(game, new Cell(Math.Max(held.x, lantern.x) + 1, target.y));
            Require(RectTransformUtility.ScreenPointToLocalPointInRectangle(shade.rectTransform, control, null, out var dimmed) &&
                !observed.Contains(dimmed) && painted.Any(rect => rect.Contains(dimmed)) &&
                shade.IsRaycastLocationValid(control, null) && !hud.AllowsLaserOpeningPoint442(control),
                "The Lantern cutout must leave unrelated board cells dimmed and blocked.");
            Debug.Log("CHAPTER4_TUTORIAL_LANTERN_OBSERVATION_OK");
        }

        static void CheckHammerOnVacantPetals(BoardModel model)
        {
            var checkpoint = model.Checkpoint();
            var bed = checkpoint.board.petalCells.First(cell => model.At(cell.x, cell.y)?.family == "gem");
            checkpoint.board.pieces = checkpoint.board.pieces.Where(p => p.x != bed.x || p.y != bed.y).ToArray();
            var board = BoardModel.FromCheckpoint(model.Level, checkpoint);
            var stock = new BoosterInventory { hammer = 1 };
            Require(board.At(bed.x, bed.y) == null && board.Petals.Contains(board.Key(bed.x, bed.y)),
                "The tool fixture must present a petal bed without a tile above it");
            var result = board.UseBooster(BoosterKind.Hammer, bed.x, bed.y, stock);
            Require(result.accepted && stock.hammer == 0 && board.Moves == model.Moves &&
                !board.Petals.Contains(board.Key(bed.x, bed.y)), "Hammer failed to collect an exposed petal bed");
            Debug.Log("CHAPTER4_TOOL_EMPTY_PETAL_OK");
        }

        static T LessonField<T>(object source, string name) =>
            (T)source.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(source);

        static Vector2 BoardPoint(GameplayScreen game, Cell cell)
        {
            var level = game.Model.Level;
            var at = new Vector3(cell.x - (level.columns - 1) * .5f, cell.y - (level.rows - 1) * .5f);
            return LessonField<Camera>(game, "view").WorldToScreenPoint(LessonField<Transform>(game, "root").TransformPoint(at));
        }
    }
}
#endif
