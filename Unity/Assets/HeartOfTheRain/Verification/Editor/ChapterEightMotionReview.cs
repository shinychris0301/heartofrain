#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string MotionFlag = "HOTR_CHAPTER8_RECORD_MOTION";
        const int MotionFps = 24;

        [Serializable] sealed class MotionReceipt
        {
            public string effect, phase, moveFingerprint;
            public int level, move, seed, fps, frames;
            public bool reduced;
            public float contactClock, firstClock, lastClock;
        }

        [InitializeOnLoadMethod]
        static void ResumeChapterEightMotion()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(MotionFlag) == "1")
                capture = ChapterEightMotionScreens();
        }

        public static void CaptureChapterEightMotion()
        {
            Environment.SetEnvironmentVariable(MotionFlag, "1");
            capture = ChapterEightMotionScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterEightMotionScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Chapter 8 campaign motion capture").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 351;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;

            var clips = new (int level, string name, Func<BoardStep, float?> when, float seconds)[]
            {
                (351, "Bell", s => s.emissions?.Find(e => e.payload == ChapterPayload.StormBellStrike)?.contact, 1.65f),
                (352, "Pumpkin", s => s.damage.Find(d => d.family == "pumpkin" && d.afterHP == 0)?.time, 1.00f),
                (356, "Reservoir", s => s.emissions?.Find(e => e.payload == ChapterPayload.ReservoirCapsule)?.contact, 1.65f),
                (356, "Capsule", s => s.emissions?.Find(e => e.payload == ChapterPayload.ReservoirFish)?.contact, 1.65f),
                (364, "Reel", s => s.petalChanges?.Find(p => p.placed && p.swept)?.time, 1.65f),
                (387, "Coil", s => s.emissions?.Find(e => e.payload == ChapterPayload.Volt)?.contact, 1.65f)
            };
            foreach (var clip in clips)
            foreach (bool reduced in new[] {false, true})
            {
                var sequence = RecordCampaignClip(game, clip.level, clip.name, clip.when, clip.seconds, reduced);
                while (sequence.MoveNext()) yield return null;
            }
            Debug.Log("CHAPTER8_CAMPAIGN_MOTION_OK");
        }

        static IEnumerator RecordCampaignClip(GameplayScreen game, int level, string name, Func<BoardStep, float?> when,
            float seconds, bool reduced, int chapter = 8, int targetMove = 0, int leadFrames = 0, bool comparison = false,
            bool useRouteSeed = false)
        {
            captureDeadline = EditorApplication.timeSinceStartup + 180;
            string routes = Environment.GetEnvironmentVariable($"HOTR_CHAPTER{chapter}_ROUTES");
            var route = JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(routes, $"Level{level}.json")));
            game.OpeningRamReducedMotion425 = () => reduced;
            game.playbackSpeed = 8;
            game.Load(level - 1, useRouteSeed ? (uint)route.seed : 0u);
            while (!game.InitializationComplete || game.Busy) yield return null;
            Require(game.Model.Level.globalLevel == level && game.CurrentSeed == (uint)route.seed, "Wrong campaign board or seed.");
            var probe = new BoardModel(game.Model.Level, (uint)route.seed);
            var receipt = new MotionReceipt { level = level, effect = name, fps = MotionFps, reduced = reduced, seed = route.seed };
            string folder = Path.Combine(ScreenshotFolder, comparison ? "After" : "", name + (reduced ? "-Reduced" : ""));
            Directory.CreateDirectory(folder);
            int count = leadFrames == 0 ? Mathf.CeilToInt((seconds + .16f) * MotionFps) :
                leadFrames + Mathf.CeilToInt(seconds * MotionFps);
            for (int i = 0; i < count; i++) File.Delete(Path.Combine(folder, $"{i:D3}.png"));
            string receiptPath = Path.Combine(folder, "Capture.json");
            File.Delete(receiptPath);

            foreach (var move in route.actions)
            {
                receipt.move++;
                Require(CampaignReplayRules.Apply(probe, move, out var turn, out var issue), issue);
                if ((targetMove != 0 && targetMove != receipt.move) || !turn.steps.Any(step => when(step).HasValue))
                {
                    Require(game.ReviewReplayMove(move, out issue), issue);
                    while (game.Busy) yield return null;
                    continue;
                }

                bool selected = false;
                float phaseDuration = 0;
                void OnStep(BoardStep step)
                {
                    phaseDuration = step.duration;
                    var contact = when(step);
                    if (selected || !contact.HasValue) return;
                    selected = true;
                    receipt.phase = step.kind;
                    receipt.contactClock = game.VerificationPlaybackClock - game.VerificationPlaybackAge + contact.Value;
                }
                int originalRate = Time.captureFramerate;
                game.StepStarted += OnStep;
                try
                {
                    // Simulation advances at one normal-speed game frame per image, including
                    // phase changes and refill. PNG encoding time does not advance the game clock.
                    Time.captureFramerate = MotionFps;
                    game.playbackSpeed = 1;
                    // A growth phase can start at age zero. Retain the last
                    // few frames of the preceding phase so the untouched
                    // piece, contact and new occupant are all visible.
                    string Lead(int slot) => Path.Combine(folder, $"lead-{slot}.png");
                    float[] leadClocks = new float[leadFrames];
                    int next = 0, last = -1;
                    void SaveLead()
                    {
                        if (last != Time.frameCount - 1) next = 0;
                        int slot = next++ % leadFrames;
                        leadClocks[slot] = game.VerificationPlaybackClock;
                        ScreenCapture.CaptureScreenshot(Lead(slot));
                        last = Time.frameCount;
                    }
                    for (int i = 0; i < leadFrames; i++)
                    {
                        SaveLead();
                        yield return null;
                    }
                    Require(game.ReviewReplayMove(move, out issue), issue);
                    while (game.Busy && !selected)
                    {
                        if (leadFrames > 0 && phaseDuration - game.VerificationPlaybackAge < (leadFrames + 3f) / MotionFps)
                            SaveLead();
                        yield return null;
                    }
                    Require(selected, "Expected live " + name + " contact.");
                    if (leadFrames == 0)
                        while (game.VerificationPlaybackClock < receipt.contactClock - .16f) yield return null;
                    else
                    {
                        while (game.VerificationPlaybackClock < receipt.contactClock - 1f / MotionFps)
                        {
                            SaveLead();
                            yield return null;
                        }
                        Require(next >= leadFrames && last == Time.frameCount - 1, "Missing pre-contact frames for " + name);
                    }
                    receipt.moveFingerprint = move.before;
                    receipt.firstClock = leadFrames == 0 ? game.VerificationPlaybackClock : leadClocks[next % leadFrames];
                    int lastFrame = Time.frameCount - 1;
                    for (int i = leadFrames; i < count; i++)
                    {
                        Require(Time.frameCount == lastFrame + 1, "The Unity capture skipped a game frame in " + name);
                        lastFrame = Time.frameCount;
                        receipt.lastClock = game.VerificationPlaybackClock;
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{i:D3}.png"));
                        yield return null;
                    }
                    while (!File.Exists(Path.Combine(folder, $"{count - 1:D3}.png"))) yield return null;
                    for (int i = 0; i < leadFrames; i++)
                        File.Copy(Lead((next + i) % leadFrames), Path.Combine(folder, $"{i:D3}.png"), true);
                    for (int i = 0; i < count; i++)
                        Require(new FileInfo(Path.Combine(folder, $"{i:D3}.png")).Length > 0, "Missing native motion frame.");
                    receipt.frames = count;
                    Debug.Log($"CHAPTER{chapter}_CLIP {name} reduced={reduced} level={level} move={receipt.move} frames={count}");
                }
                finally
                {
                    game.StepStarted -= OnStep;
                    Time.captureFramerate = originalRate;
                    game.playbackSpeed = 8;
                }
                while (game.Busy) yield return null;
                Require(CampaignReplayRules.Fingerprint(game.Model) == move.after, "Live result differs from the verified route.");
                File.WriteAllText(receiptPath, JsonUtility.ToJson(receipt, true));
                yield break;
            }
            throw new InvalidOperationException($"Level {level} route never produced {name}.");
        }
    }
}
#endif
