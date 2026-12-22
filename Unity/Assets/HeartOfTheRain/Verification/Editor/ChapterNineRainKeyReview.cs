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
        const string RainKeyMotionFlag = "HOTR_CHAPTER9_RAIN_KEY_MOTION";

        [InitializeOnLoadMethod]
        static void ResumeRainKeyMotion()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(RainKeyMotionFlag) == "1")
                capture = ChapterNineRainKeyScreens();
        }

        public static void CaptureChapterNineRainKeys()
        {
            Environment.SetEnvironmentVariable(RainKeyMotionFlag, "1");
            capture = ChapterNineRainKeyScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterNineRainKeyScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Rain Key contact review").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 435;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;

            // One ordinary match and one power chain. The same timing assertion
            // covers both the raw resolution and the live composed playback.
            foreach (var clip in new[] {
                (level:435, move:2, head:new Cell(5,7), tail:new Cell(5,6)),
                (level:450, move:13, head:new Cell(7,6), tail:new Cell(6,6))
            })
            {
                float? Lift(BoardStep step)
                {
                    var key = step.damage.Find(d => d.family=="diamondkey" && d.x==clip.head.x && d.y==clip.head.y);
                    if (key == null) return null;
                    var contact = step.winterChanges.Single(c => c.kind=="snow" && c.x==clip.tail.x && c.y==clip.tail.y);
                    var dial = step.damage.Single(d => d.family=="diamondcase" && d.id==key.id && d.activation==key.activation);
                    Require(key.time >= contact.time && Math.Abs(dial.time-key.time-BoardModel.DiamondKeyFlightSeconds)<.0001f,
                        $"L{clip.level} Rain Key released before the final Snow contact or lost its flight.");
                    Debug.Log(FormattableString.Invariant(
                        $"CHAPTER9_RAIN_KEY {clip.level} {step.kind} snow={contact.time:F4} lift={key.time:F4} unlock={dial.time:F4}"));
                    return key.time;
                }
                var shot = RecordCampaignClip(game, clip.level, $"RainKey{clip.level}", Lift,
                    1.125f, false, 9, clip.move, leadFrames:5);
                while (shot.MoveNext()) yield return null;
            }
            Debug.Log("CHAPTER9_RAIN_KEYS_OK");
        }
    }
}
#endif
