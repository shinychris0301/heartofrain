#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string LanternCaptureOption = "HOTR_CHAPTER4_LANTERN_CAPTURE";

        [InitializeOnLoadMethod]
        static void ResumeChapterFourLanternReview()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(LanternCaptureOption) == "1")
                capture = ChapterFourLanternFrames();
        }

        public static void CaptureChapterFourLanterns()
        {
            Require(Environment.GetEnvironmentVariable(LanternCaptureOption) == "1", "Set the Chapter 4 Lantern capture flag");
            capture = ChapterFourLanternFrames();
            CaptureOpenings();
        }

        static IEnumerator ChapterFourLanternFrames()
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Lantern review needs a graphics device.");
            GameLocale.Select(0);
            ChapterFourObstacleVerification.RunWatchLantern();
            Application.runInBackground = true;
            var game = new GameObject("Watch Lantern impact and drop review").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 185;
            game.showLevelIntro = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            game.HintsEnabled = false;
            game.SharedToolInventory = new BoosterInventory { hammer = 45 };
            while (Screen.width != CaptureWidth || Screen.height != CaptureHeight || !game.Ready) yield return null;
            var report = new EffectFrameReport { renderer = nameof(GameplayScreen), width = CaptureWidth, height = CaptureHeight };
            var review = RecordWatchLantern(new ChapterFourEffectRecorder(game, report));
            while (review.MoveNext()) yield return null;
            report.status = "PASS";
            File.WriteAllText(Path.Combine(ScreenshotFolder, "WatchLanternEffects.json"), JsonUtility.ToJson(report, true));
            Debug.Log("PASS_CHAPTER4_WATCH_LANTERN_CAPTURE " + report.frames.Count);
        }
    }
}
#endif
