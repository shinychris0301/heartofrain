#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.App.PreLevel;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string LaunchReviewFlag = "HOTR_L301_LOAD_REVIEW";
        const string MissingReviewTexture = "HOTR_Review_Deliberately_Missing_Tile";

        [InitializeOnLoadMethod] static void RestoreLaunchProgressReview()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(LaunchReviewFlag) == "1")
                capture = CheckLaunchProgress();
        }

        public static void VerifyLaunchProgress()
        {
            Environment.SetEnvironmentVariable(LaunchReviewFlag, "1");
            capture = CheckLaunchProgress();
            CaptureOpenings();
        }

        [Serializable] sealed class LaunchProgressReport
        {
            public string unity, mode;
            public double slowSeconds, lastWorkSeconds, pausedSeconds, stalledForegroundSeconds, missingSeconds;
            public int slowFrames, productiveFrames, textures, sprites, renderers, readyLevel, retryLevel;
            public bool slowCancelled, stalledCancelled, missingCancelled;
            public List<string> errors = new List<string>();
        }

        static IEnumerator CheckLaunchProgress()
        {
            bool baseline = Environment.GetEnvironmentVariable("HOTR_L301_BASELINE_TIMEOUT") == "1";
            var report = new LaunchProgressReport { unity = Application.unityVersion, mode = baseline ? "original" : "corrected" };
            foreach (string scenario in baseline ? new[] { "slow" } : new[] { "slow", "stall", "missing" })
            {
                var test = CheckLaunchScenario(scenario, baseline, report);
                while (test.MoveNext()) yield return test.Current;
            }
            File.WriteAllText(Path.Combine(ScreenshotFolder, "LaunchProgress.json"), JsonUtility.ToJson(report, true));
            Debug.Log("CHAPTER7_L301_LAUNCH_PROGRESS_OK " + report.mode);
        }

        static IEnumerator CheckLaunchScenario(string scenario, bool baseline, LaunchProgressReport report)
        {
            string path = Path.Combine(ScreenshotFolder, "Profiles", Guid.NewGuid().ToString("N"));
            var initial = PlayerProfile.New(ChapterThreeAssets().initialStock);
            initial.completed = 301;
            initial.currentLevel = 302;
            var repo = new FileProfileRepository(path, () => initial);
            var service = new ProfileService(repo);
            for (int chapter = 1; chapter <= 6; chapter++)
            {
                service.OpenChapterChest(chapter);
                service.AcknowledgeChapterChest(chapter);
            }
            initial = repo.Read();
            var home = StartRecoveryHome(path);
            var flow = home.GetComponent<HomeLevelFlow>();
            PreLevelModal modal;
            while (!(modal = home.GetComponent<PreLevelModal>()) || flow.Preview == null) yield return null;
            FocusRecoveryHome(home);
            flow.Open(301);
            var play = RewardButton(modal.transform, "play");
            Require(play && play.IsInteractable(), "Level 301 must offer Play.");
            string[] effects = null;
            string originalEffect = null;
            if (scenario == "missing")
            {
                // This required gameplay effect is first read by the asynchronous prewarm.
                effects = (string[])typeof(M46AtlasBank).GetField("R1CommonEffects", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                originalEffect = effects[0];
                effects[0] = MissingReviewTexture;
            }
            Application.LogCallback observe = (message, stack, type) => {
                if ((type == LogType.Error || type == LogType.Exception) && !report.errors.Contains(message)) report.errors.Add(message);
            };
            Application.logMessageReceived += observe;
            play.onClick.Invoke();
            GameplayScreen game = null;
            while (!(game = UnityEngine.Object.FindFirstObjectByType<GameplayScreen>())) yield return null;
            var page = flow.Loading;
            double began = Time.realtimeSinceStartupAsDouble;
            int previousWork = -1;
            if (scenario == "stall")
            {
                while (game.Model == null) yield return null;
                game.StopAllCoroutines();
                began = Time.realtimeSinceStartupAsDouble;
                // Invoke the real background handler while a genuinely stalled reservation is waiting.
                var pause = typeof(HomeLevelFlow).GetMethod("OnApplicationPause", BindingFlags.NonPublic | BindingFlags.Instance);
                pause.Invoke(flow, new object[] { true });
                while (Time.realtimeSinceStartupAsDouble - began < 4) yield return null;
                pause.Invoke(flow, new object[] { false });
                report.pausedSeconds = Time.realtimeSinceStartupAsDouble - began;
            }
            while (page.IsVisible && !page.IsFailure)
            {
                if (scenario == "slow" && game && !game.InitializationComplete)
                {
                    int work = game.CachedTextureCount + game.CachedSpriteCount + game.RendererPoolCount;
                    if (previousWork >= 0 && work > previousWork)
                    {
                        report.productiveFrames++;
                        report.lastWorkSeconds = Time.realtimeSinceStartupAsDouble - began;
                    }
                    previousWork = work;
                    report.textures = game.CachedTextureCount;
                    report.sprites = game.CachedSpriteCount;
                    report.renderers = game.RendererPoolCount;
                    report.slowFrames++;
                    System.Threading.Thread.Sleep(730);
                }
                yield return null;
            }
            var profile = repo.Read();
            bool cancelled = page.IsFailure && profile.attempts.Last().state == "Cancelled" &&
                profile.lives == initial.lives && profile.starting.SequenceEqual(initial.starting) && profile.tools.SequenceEqual(initial.tools);
            if (scenario == "slow")
            {
                report.slowSeconds = Time.realtimeSinceStartupAsDouble - began;
                report.slowCancelled = cancelled;
                File.WriteAllText(Path.Combine(ScreenshotFolder, "SlowLaunch.json"), JsonUtility.ToJson(report, true));
                Require(report.slowSeconds >= 14 && report.productiveFrames >= 3 && report.lastWorkSeconds >= 9,
                    "The native fixture must exercise the old deadline while real board preparation is advancing. " + JsonUtility.ToJson(report));
                if (baseline) Require(cancelled, "The original deadline should cancel the productive load.");
                else
                {
                    Require(game && game.InitializationComplete && game.CurrentLevel == 301 && profile.attempts.Last().state == "Started",
                        "A slow productive level must start once.");
                    report.readyLevel = game.CurrentLevel;
                }
            }
            if (scenario == "stall")
            {
                report.stalledForegroundSeconds = Time.realtimeSinceStartupAsDouble - began - report.pausedSeconds;
                report.stalledCancelled = cancelled;
                Require(cancelled && report.stalledForegroundSeconds >= 14.8 && report.stalledForegroundSeconds < 23,
                    "A stalled board must release its reservation after 15 active seconds.");
                var retry = RewardButton(page.transform, "Retry loading");
                Require(retry && retry.IsInteractable(), "The real retry button must be available.");
                retry.onClick.Invoke();
                while (page.IsVisible && !page.IsFailure) yield return null;
                game = UnityEngine.Object.FindFirstObjectByType<GameplayScreen>();
                Require(game && game.CurrentLevel == 301 && game.InitializationComplete &&
                    repo.Read().attempts.Select(a => a.state).SequenceEqual(new[] { "Cancelled", "Started" }),
                    "Retry must hand off a fresh level 301 attempt.");
                report.retryLevel = game.CurrentLevel;
            }
            if (scenario == "missing")
            {
                effects[0] = originalEffect;
                report.missingSeconds = Time.realtimeSinceStartupAsDouble - began;
                report.missingCancelled = cancelled;
                Require(cancelled && report.missingSeconds < 15 && report.errors.Count == 1 &&
                    report.errors[0].StartsWith("Missing texture resource: ", StringComparison.Ordinal) &&
                    report.errors[0].EndsWith("/Effects/" + MissingReviewTexture, StringComparison.Ordinal),
                    "A missing required texture must enter recovery as soon as the resource error is known.");
            }
            Application.logMessageReceived -= observe;
            UnityEngine.Object.Destroy(home.gameObject);
            yield return null;
            yield return null;
        }
    }
}
#endif
