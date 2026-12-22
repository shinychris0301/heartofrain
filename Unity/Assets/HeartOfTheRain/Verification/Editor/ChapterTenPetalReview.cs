#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
        const string PetalMotionFlag = "HOTR_CHAPTER10_PETAL_MOTION";

        [InitializeOnLoadMethod]
        static void ResumePetalMotion()
        {
            if (SessionState.GetBool(CaptureKey, false) && Environment.GetEnvironmentVariable(PetalMotionFlag) == "1")
                capture = ChapterTenPetalScreens();
        }

        public static void CaptureChapterTenPetals()
        {
            Environment.SetEnvironmentVariable(PetalMotionFlag, "1");
            capture = ChapterTenPetalScreens();
            CaptureOpenings();
        }

        static IEnumerator ChapterTenPetalScreens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var game = new GameObject("Petal timing review").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 454;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy || Screen.width != CaptureWidth || Screen.height != CaptureHeight)
                yield return null;

            float? phaseStart = null;
            float? Check(BoardStep step)
            {
                var painted = step.petalChanges?.FirstOrDefault(c => c.x==8 && c.y==3 && c.placed);
                if (painted==null) return null;
                if (step.kind!="powerFall") return painted.time;
                var removed = step.petalChanges.Single(c => c.x==8 && c.y==3 && !c.swept && !c.placed);
                var flight = step.collections.Single(c => c.x==8 && c.y==3 && c.family=="petal");
                Require(game.CurrentSeed==454173 && removed.time>=painted.time+.159f &&
                    flight.launch>=removed.time && flight.arrival>flight.launch, "Petal reached the counter before it appeared.");
                phaseStart = game.VerificationPlaybackClock - game.VerificationPlaybackAge;
                Debug.Log(FormattableString.Invariant(
                    $"CHAPTER10_PETAL_TIMING start={phaseStart:F6} paint={painted.time:F6} clear={removed.time:F6} launch={flight.launch:F6} arrival={flight.arrival:F6}"));
                // Include the interval when the old playback launched the collection early.
                return 1.65f;
            }

            var hud = game.GetComponent<GameplayHUD>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var families = typeof(GameplayHUD).GetField("goalFamilies",flags);
            var counters = typeof(GameplayHUD).GetField("goalCounters",flags);
            var samples = new List<string>{"clock,phaseTime,petalText"};
            var shot = RecordCampaignClip(game,454,"Petals454",Check,2.60f,false,10,10,useRouteSeed:true);
            while (shot.MoveNext())
            {
                if (phaseStart.HasValue)
                {
                    int slot = Array.IndexOf((string[])families.GetValue(hud),"petal");
                    var label = ((List<Text>)counters.GetValue(hud))[slot].text;
                    Require(!label.Contains("-"),"Negative live Petal text "+label);
                    float clock = game.VerificationPlaybackClock;
                    samples.Add(FormattableString.Invariant($"{clock:F6},{clock-phaseStart.Value:F6},{label}"));
                }
                yield return null;
            }
            Require(samples.Count>50,"Missing native HUD observations.");
            File.WriteAllLines(Path.Combine(ScreenshotFolder,"Petals454","HUD.csv"),samples);
            Debug.Log($"CHAPTER10_PETALS_OK samples={samples.Count-1}");
        }
    }
}
#endif
