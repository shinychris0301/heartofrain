#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
        const string Sheet455Flag = "HOTR_SHEET_455";
        [InitializeOnLoadMethod]
        static void ResumeSheet455()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(Sheet455Flag)=="1")
                capture = Sheet455Screens();
        }
        public static void CaptureSheet455()
        {
            Environment.SetEnvironmentVariable(Sheet455Flag,"1");
            capture = Sheet455Screens();
            CaptureOpenings();
        }

        static IEnumerator Sheet455Screens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(ScreenshotFolder,"Routes","Level455.json")));
            var game = new GameObject("L455 Blueprint contacts").AddComponent<GameplayScreen>();
            game.uiAssets = ChapterThreeAssets().gameplay;
            game.initialLevel = 455;
            game.showLevelIntro = false;
            game.HintsEnabled = false;
            game.ReviewInputBlocked = true;
            game.DeferTerminalPresentation = true;
            while (!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                yield return null;
            Require(game.CurrentSeed==(uint)route.seed && route.seed==455037,"Wrong campaign opening.");
            var events=new List<string>{"turn,seconds,event,index,x,y,from,to"};
            var frames=new List<string>{"turn,frame,seconds,clock"};
            int recorded=0,unrolls=0,pins=0;
            float inputClock=0;
            int turn=0;
            void Observe(BoardStep step)
            {
                float start=game.VerificationPlaybackClock-game.VerificationPlaybackAge-inputClock;
                events.Add(FormattableString.Invariant($"{turn},{start:F6},{step.kind},,,,{step.before.blueprintPins?.Length??0},{step.after.blueprintPins?.Length??0}"));
                if(step.winterChanges!=null)foreach(var e in step.winterChanges)
                {
                    if(e.kind=="pin")pins++;
                    if(e.kind=="unroll")unrolls++;
                    events.Add(FormattableString.Invariant($"{turn},{start+e.time:F6},{e.kind},{e.index},{e.x},{e.y},,"));
                }
                foreach(var d in step.damage.Where(d=>d.family=="emerald"||d.family=="camera"||d.family=="syrupbottle"))
                    events.Add(FormattableString.Invariant($"{turn},{start+d.time:F6},{d.family},{d.id},{d.x},{d.y},{d.beforeHP},{d.afterHP}"));
            }
            int rate=Time.captureFramerate;
            game.StepStarted+=Observe;
            try
            {
                for(turn=1;turn<=5;turn++)
                {
                    captureDeadline=EditorApplication.timeSinceStartup+180;
                    int frame=0;
                    string path=Path.Combine(ScreenshotFolder,$"Move{turn}");
                    if(turn>=3)Directory.CreateDirectory(path);
                    Time.captureFramerate=turn>=3?24:rate;
                    game.playbackSpeed=turn>=3?1:12;
                    inputClock=game.VerificationPlaybackClock;
                    void Capture()
                    {
                        float clock=game.VerificationPlaybackClock;
                        frames.Add(FormattableString.Invariant($"{turn},{frame},{clock-inputClock:F6},{clock:F6}"));
                        ScreenCapture.CaptureScreenshot(Path.Combine(path,$"{frame:D3}.png"));
                        frame++;
                    }
                    if(turn>=3){Capture();yield return null;inputClock=game.VerificationPlaybackClock;}
                    var action=route.actions[turn-1];
                    Require(game.ReviewReplayMove(action,out string issue),issue);
                    while(game.Busy)
                    {
                        if(turn>=3&&(turn>3||game.VerificationPlaybackClock-inputClock<1.6f))Capture();
                        yield return null;
                    }
                    Require(CampaignReplayRules.Fingerprint(game.Model)==action.after,"Unexpected terminal fingerprint on turn "+turn);
                    if(turn>=3)
                    {
                        if(turn>3)for(int j=0;j<6;j++){Capture();yield return null;}
                        while(!File.Exists(Path.Combine(path,$"{frame-1:D3}.png")))yield return null;
                        recorded+=frame;
                    }
                    Debug.Log($"SHEET455_MOVE {turn} frames={frame} pins={game.Model.Snapshot().blueprintPins.Length}");
                }
            }
            finally
            {
                Time.captureFramerate=rate;
                game.StepStarted-=Observe;
            }
            Require(pins==12 && unrolls==1,"Unexpected pin count or sheet release");
            File.WriteAllLines(Path.Combine(ScreenshotFolder,"Events.csv"),events);
            File.WriteAllLines(Path.Combine(ScreenshotFolder,"Frames.csv"),frames);
            Debug.Log($"SHEET455_OK frames={recorded} pins={pins} reveals={unrolls}");
        }
    }
}
#endif
