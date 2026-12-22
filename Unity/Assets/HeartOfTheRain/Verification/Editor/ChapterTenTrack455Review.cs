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
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoDraftVerification
    {
        const string Track455Flag = "HOTR_SHEET_455_TRACK";
        [InitializeOnLoadMethod]
        static void ResumeTrack455()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(Track455Flag)=="1")
                capture = Track455Screens();
        }
        public static void CaptureTrack455()
        {
            Environment.SetEnvironmentVariable(Track455Flag,"1");
            capture = Track455Screens();
            CaptureOpenings();
        }

        static IEnumerator Track455Screens()
        {
            GameLocale.Select(0);
            Application.runInBackground=true;
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C10_L455.json")));
            var events=new List<string>{"trial,seconds,event,id,x,y,from,to,coverBefore,coverAfter"};
            var frames=new List<string>{"trial,frame,seconds,clock,rollAge"};
            var draws=new List<string>{"trial,frame,bank,key,order,id,x,y,sx,sy,alpha,age"};
            var rules=new List<string>{"trial,step,kind,id,x,y,hpBefore,hpAfter,coverBefore,coverAfter,pinsBefore,pinsAfter"};
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            int rate=Time.captureFramerate;
            GameplayScreen game=null;
            foreach(int trial in new[]{78,33})
            {
                captureDeadline=EditorApplication.timeSinceStartup+240;
                bool first=trial==78;
                uint seed=first?978527099u:3114823287u;
                string[] swaps=first?new[]{"3424","2212","0405"}:new[]{"2425","1222","2021","3323","1617"};
                var model=new BoardModel(level,seed);
                foreach(var s in swaps.Take(swaps.Length-1))
                    Require(model.Swap(s[0]-'0',s[1]-'0',s[2]-'0',s[3]-'0').accepted,"Rejected setup move");
                string last=swaps.Last();
                var action=new ReplayMove{kind="swap",ax=last[0]-'0',ay=last[1]-'0',bx=last[2]-'0',by=last[3]-'0',
                    before=CampaignReplayRules.Fingerprint(model)};
                var state=model.Checkpoint();
                var move=model.Swap(action.ax,action.ay,action.bx,action.by);
                Require(move.accepted,"Rejected last move");
                action.after=CampaignReplayRules.Fingerprint(model);
                int stepIndex=0;
                foreach(var s in move.steps)
                {
                    if(s.winterChanges?.Any(e=>e.kind=="unroll")==true)
                    {
                        Require(!s.damage.Any(d=>d.family=="emerald"||d.family=="camera"),"Unpinning wave penetrated");
                        rules.Add($"{trial},{stepIndex},unroll,,,,,,,,{s.before.blueprintPins.Length},{s.after.blueprintPins.Length}");
                    }
                    foreach(var d in s.damage.Where(d=>d.family=="emerald"||d.family=="camera"))
                        rules.Add($"{trial},{stepIndex},{d.family},{d.id},{d.x},{d.y},{d.beforeHP},{d.afterHP},{d.beforeCoverHP},{d.afterCoverHP},{s.before.blueprintPins.Length},{s.after.blueprintPins.Length}");
                    stepIndex++;
                }
                if(game==null)
                {
                    game=new GameObject("L455 early child timing").AddComponent<GameplayScreen>();
                    game.uiAssets=ChapterThreeAssets().gameplay;
                    game.initialLevel=455;
                    game.initialSeed=seed;
                    game.showLevelIntro=false;
                    game.HintsEnabled=false;
                    game.ReviewInputBlocked=true;
                    game.DeferTerminalPresentation=true;
                    game.pendingCheckpoint=state;
                }
                else
                {
                    game.pendingCheckpoint=state;
                    game.Load(454,seed);
                }
                yield return null;
                while(!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                    yield return null;
                Require(game.CurrentSeed==seed && CampaignReplayRules.Fingerprint(game.Model)==action.before,"Wrong board");
                var presentation=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",flags).GetValue(game);
                var buffer=(List<DrawSprite>)typeof(BoardPresentation).GetField("drawBuffer",flags).GetValue(presentation);
                int frame=0;
                float inputClock=game.VerificationPlaybackClock;
                float roll=float.PositiveInfinity;
                void Observe(BoardStep step)
                {
                    float start=game.VerificationPlaybackClock-game.VerificationPlaybackAge-inputClock;
                    events.Add(FormattableString.Invariant($"{trial},{start:F6},{step.kind},,,,{step.before.blueprintPins.Length},{step.after.blueprintPins.Length},,"));
                    if(step.winterChanges!=null)foreach(var e in step.winterChanges)
                    {
                        events.Add(FormattableString.Invariant($"{trial},{start+e.time:F6},{e.kind},{e.index},{e.x},{e.y},,,,"));
                        if(e.kind=="unroll")roll=start+e.time;
                    }
                    foreach(var d in step.damage.Where(d=>d.family=="emerald"||d.family=="camera"))
                        events.Add(FormattableString.Invariant($"{trial},{start+d.time:F6},{d.family},{d.id},{d.x},{d.y},{d.beforeHP},{d.afterHP},{d.beforeCoverHP},{d.afterCoverHP}"));
                }
                string path=Path.Combine(ScreenshotFolder,$"Trial{trial}");
                Directory.CreateDirectory(path);
                void Capture()
                {
                    float clock=game.VerificationPlaybackClock;
                    frames.Add(FormattableString.Invariant($"{trial},{frame},{clock-inputClock:F6},{clock:F6},{clock-inputClock-roll:F6}"));
                    ScreenCapture.CaptureScreenshot(Path.Combine(path,$"{frame:D3}.png"));
                    foreach(var d in buffer)
                        if(d.x>=2.8f && d.alpha>0)
                            draws.Add(FormattableString.Invariant($"{trial},{frame},{d.bank},{d.key},{d.order},{d.pieceId},{d.x:F4},{d.y:F4},{d.sx:F4},{d.sy:F4},{d.alpha:F4},{d.age:F4}"));
                    frame++;
                }
                game.StepStarted+=Observe;
                Time.captureFramerate=120;
                game.playbackSpeed=1;
                try
                {
                    inputClock=game.VerificationPlaybackClock;
                    Require(game.ReviewReplayMove(action,out string issue),issue);
                    while(game.Busy)
                    {
                        float age=game.VerificationPlaybackClock-inputClock-roll;
                        if(age>=-.105f && age<=.354f)Capture();
                        yield return null;
                    }
                    Require(frame>=45 && CampaignReplayRules.Fingerprint(game.Model)==action.after,"Insufficient frames or wrong terminal state");
                    while(!File.Exists(Path.Combine(path,$"{frame-1:D3}.png")))yield return null;
                }
                finally
                {
                    game.StepStarted-=Observe;
                    Time.captureFramerate=rate;
                }
                Debug.Log($"TRACK455_TRIAL {trial} frames={frame} seed={seed} before={action.before} after={action.after}");
                File.WriteAllLines(Path.Combine(ScreenshotFolder,"Clock.csv"),events);
                File.WriteAllLines(Path.Combine(ScreenshotFolder,"Samples.csv"),frames);
                File.WriteAllLines(Path.Combine(ScreenshotFolder,"Model.csv"),rules);
                File.WriteAllLines(Path.Combine(ScreenshotFolder,"Draws.csv"),draws);
            }
            Debug.Log("TRACK455_OK");
        }
    }
}
#endif
