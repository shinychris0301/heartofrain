#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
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
        const string AtlasShuffleCaptureFlag = "HOTR_CAPTURE_ATLAS_SHUFFLE";

        [InitializeOnLoadMethod]
        static void ResumeAtlasShuffleCapture()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(AtlasShuffleCaptureFlag) == "1")
                capture = AtlasShuffleScreens();
        }

        public static void CaptureAtlasShuffle()
        {
            Environment.SetEnvironmentVariable(AtlasShuffleCaptureFlag, "1");
            capture = AtlasShuffleScreens();
            CaptureOpenings();
        }

        static IEnumerator AtlasShuffleScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Atlas shuffle verification").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 354;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.SharedToolInventory = new BoosterInventory { atlas = 1 };
            var clock = typeof(GameplayScreen).GetField("clock", BindingFlags.Instance | BindingFlags.NonPublic);
            float? phaseStart = null;
            game.StepStarted += phase =>
            {
                if (phase.booster?.kind != BoosterKind.Atlas) return;
                phaseStart = game.VerificationPlaybackClock - game.VerificationPlaybackAge;
                game.playbackSpeed = 0;
            };

            foreach (int level in new[] { 354, 29 })
            {
                bool freeGuide = level == 29;
                if (freeGuide)
                {
                    game.SharedToolInventory.atlas = 1;
                    game.Load(level - 1);
                }
                while (!game.InitializationComplete || !game.CanAct || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                    yield return null;

                var board = game.Model;
                Require(board.Level.globalLevel == level && board.OpeningAtlasPending == freeGuide, "Load the expected Atlas fixture.");
                int moves = board.Moves, turn = board.Turn;
                var original = board.Pieces.Values.ToDictionary(p => p.id, p => p.Copy());
                var hud = game.GetComponent<GameplayHUD>();
                phaseStart = null;
                if (freeGuide)
                {
                    while (!hud.OpeningAtlasVisible441) yield return null;
                    hud.GetComponentsInChildren<Button>().Single(b => b.name == "Free Atlas badge").onClick.Invoke();
                    yield return null;
                    hud.GetComponentsInChildren<Button>().Single(b => b.name == "Confirm free shuffle").onClick.Invoke();
                }
                else
                {
                    LessonField<Button[]>(hud, "boosterButtons")[(int)BoosterKind.Atlas].onClick.Invoke();
                }

                while (!phaseStart.HasValue && game.Busy) yield return null;
                Require(phaseStart.HasValue, $"Level {level} did not start a shuffle.");
                clock.SetValue(game, phaseStart.Value + .29f);
                var plate = CapturePlate($"Level{level}-Arrival.png");
                while (plate.MoveNext()) yield return null;
                Require(hud.GetComponentInChildren<BoosterSelectionShade>() && !hud.OpeningAtlasVisible441,
                    $"Level {level} must show the selection shade while the Atlas arrives.");

                if (!freeGuide)
                {
                    game.ReviewInputBlocked = true;
                    plate = CapturePlate($"Level{level}-ArrivalNoShade.png");
                    while (plate.MoveNext()) yield return null;
                    game.ReviewInputBlocked = false;
                    CheckAtlasGapPixels(game, level);
                }

                clock.SetValue(game, phaseStart.Value + .87f);
                plate = CapturePlate($"Level{level}-Lift.png");
                while (plate.MoveNext()) yield return null;
                Require(!hud.GetComponentInChildren<BoosterSelectionShade>(), $"Level {level} must clear the shade on lift.");
                game.playbackSpeed = 4;
                while (game.Busy) yield return null;
                Require(game.CanAct && board.Moves == moves && board.Turn == turn && !board.OpeningAtlasPending &&
                    game.SharedToolInventory.atlas == (freeGuide ? 1 : 0), $"Level {level} must settle with the expected moves and stock.");
                Require(board.Pieces.Count == original.Count &&
                    board.Pieces.Values.All(p => original.TryGetValue(p.id, out var before) &&
                        (before.Swappable || (p.x == before.x && p.y == before.y))) &&
                    board.Pieces.Values.Any(p => original[p.id].x != p.x || original[p.id].y != p.y) &&
                    board.LegalSwaps().Count > 0, $"Level {level} must shuffle movable tiles and preserve fixed pieces.");
                Debug.Log($"ATLAS_SHUFFLE_PASS level={level} moves={moves} atlas={game.SharedToolInventory.atlas}");
            }
        }

        static void CheckAtlasGapPixels(GameplayScreen game, int level)
        {
            Require(!game.Model.Inside(4, 5), "Level 354 must have a gap under the arriving book.");
            var gap = Vector2Int.RoundToInt(BoardPoint(game, new Cell(4, 5)));
            var shadow = new Vector2Int(16, gap.y);
            var shaded = new Texture2D(2, 2);
            var control = new Texture2D(2, 2);
            try
            {
                Require(shaded.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder, $"Level{level}-Arrival.png"))) &&
                    control.LoadImage(File.ReadAllBytes(Path.Combine(ScreenshotFolder, $"Level{level}-ArrivalNoShade.png"))),
                    "Load the rendered Atlas and its shade control.");
                float gapRatio = AtlasPatchRed(shaded, gap) / AtlasPatchRed(control, gap);
                float shadeRatio = AtlasPatchRed(shaded, shadow) / AtlasPatchRed(control, shadow);
                Debug.Log($"ATLAS_SHUFFLE_PIXELS gap={gap} atlasRatio={gapRatio:F3} gardenRatio={shadeRatio:F3}");
                Require(shadeRatio < .4f && AtlasPatchRed(control, gap) > .6f && gapRatio > .94f,
                    $"Atlas artwork over the board gap must stay bright while the garden dims. Ratios {gapRatio:F3}/{shadeRatio:F3}.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(shaded);
                UnityEngine.Object.DestroyImmediate(control);
            }
        }

        static float AtlasPatchRed(Texture2D frame, Vector2Int center) =>
            frame.GetPixels(center.x - 4, center.y - 4, 9, 9).Average(pixel => pixel.r);
    }
}
#endif
