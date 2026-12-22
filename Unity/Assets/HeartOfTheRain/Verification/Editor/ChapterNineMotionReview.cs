#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using HeartOfTheRain.App.Localization;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string NineMotionFlag = "HOTR_CHAPTER9_RECORD_MOTION";

        [InitializeOnLoadMethod]
        static void ResumeChapterNineMotion()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(NineMotionFlag) == "1")
                capture = ChapterNineMotionScreens();
        }

        public static void CaptureChapterNineMotion()
        {
            Environment.SetEnvironmentVariable(NineMotionFlag, "1");
            capture = ChapterNineMotionScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterNineMotionScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Chapter 9 campaign motion capture").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 401;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;

            // Centered match contacts chosen from the real, unmodified primary-seed
            // routes. Each clip starts five frames before impact, even when a new
            // Snowman appears on the first frame of a phase.
            Func<BoardStep, float?> Winter(string kind) =>
                s => s.winterChanges?.Find(c => c.kind == kind)?.time;
            Func<BoardStep, float?> Release(ChapterPayload payload) =>
                s => s.emissions?.Find(e => e.payload == payload)?.contact;
            float? Reel(BoardStep step) => step.petalChanges?.Any(p => p.placed && p.swept) == true
                ? step.damage.Find(d => d.family == "blossomreel" && d.afterHP == 0)?.time : null;
            var clips = new (int level, int move, string name, Func<BoardStep, float?> when, float seconds)[]
            {
                (423, 1, "Snowman", Winter("snowman"), 1.10f),
                (426, 3, "Snow", Winter("snow"), 1.10f),
                (431, 1, "Regrowth", Winter("grow"), 1.05f),
                // Include the second hit and upper roll after the laser pause.
                (430, 1, "Pin", Winter("pin"), 1.85f),
                (445, 2, "Reveal", Winter("unroll"), 1.30f),
                (414, 3, "Reservoir", Release(ChapterPayload.ReservoirCapsule), 1.55f),
                (414, 4, "Capsule", Release(ChapterPayload.ReservoirFish), 1.55f),
                (447, 4, "Coil", Release(ChapterPayload.Volt), 1.55f),
                (444, 4, "Reel", Reel, 1.55f),
                (427, 7, "Bloom", Release(ChapterPayload.BloomPower), 1.10f)
            };
            foreach (var clip in clips)
            foreach (bool reduced in new[] {false,true})
            {
                var recording = RecordCampaignClip(game, clip.level, clip.name, clip.when,
                    clip.seconds, reduced, 9, clip.move, leadFrames:5);
                while (recording.MoveNext()) yield return null;
            }

            // Reproduce the original five shots with their exact input and
            // original contact window for a side-by-side comparison.
            var comparisons = new (int level, int move, string name, string kind, float seconds)[]
            {
                (401, 2, "Snowman", "snowman", .90f),
                (401, 4, "Snow", "snow", 1.05f),
                (401, 1, "Regrowth", "grow", .75f),
                (405, 2, "Pin", "pin", .80f),
                (405, 7, "Reveal", "unroll", 1.15f)
            };
            foreach (var clip in comparisons)
            {
                var recording = RecordCampaignClip(game, clip.level, clip.name, Winter(clip.kind),
                    clip.seconds, false, 9, clip.move, comparison:true);
                while (recording.MoveNext()) yield return null;
            }
            Debug.Log("CHAPTER9_CAMPAIGN_MOTION_OK");
        }
    }
}
#endif
