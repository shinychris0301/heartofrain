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
        // A2 move 10, reconstructed in Chapter10/PlayerReview/Level455/Payload.
        // The visible chamber and pins are known. Refill uses our campaign seed.
        internal static BoardCheckpoint Seeker455State(LevelData level)
        {
            var save=new BoardModel(level,455037u).Checkpoint();
            save.board.moves=14;
            save.board.turn=9;
            save.board.goals.Single(g=>g.family=="goldenegg").count=0;
            save.board.blueprintPins=save.board.blueprintPins.Where(p=>p.index!=6 && p.index!=9).ToArray();
            string[] rows={"BYGY","BGYG","YBGY","YSGG","GVYB","YBsY","GGBG","BRGT","YGRG","GRYY"};
            foreach(var p in save.board.pieces.Where(p=>p.x<4))
            {
                char symbol=rows[9-p.y][p.x];
                p.color=symbol switch{'B'=>5,'G'=>1,'Y'=>4,'R'=>2,_=>-1};
                p.power=symbol switch{'S'=>16,'V'=>5,'s'=>11,'T'=>21,_=>-1};
                p.family=p.color<0?"power":"gem";
                p.ownerId=p.hp=p.coverHP=0;
            }
            return save;
        }

        const string Seeker455Flag="HOTR_SEEKER_455_CAPTURE";
        [InitializeOnLoadMethod]
        static void ResumeSeeker455()
        {
            if(SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(Seeker455Flag)=="1")
                capture=Seeker455Screens();
        }

        public static void CaptureSeeker455()
        {
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/SeekerReview/Frames"));
            Environment.SetEnvironmentVariable("HOTR_CHAPTER_TWO_CAPTURE_OUTPUT",folder);
            Environment.SetEnvironmentVariable(Seeker455Flag,"1");
            capture=Seeker455Screens();
            CaptureOpenings();
        }

        static IEnumerator Seeker455Screens()
        {
            GameLocale.Select(0);
            Application.runInBackground=true;
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C10_L455.json")));
            var state=Seeker455State(level);
            var model=BoardModel.FromCheckpoint(level,state);
            var action=new ReplayMove{kind="swap",ax=1,ay=6,bx=1,by=5,before=CampaignReplayRules.Fingerprint(model)};
            var trial=model.Swap(action.ax,action.ay,action.bx,action.by);
            Require(trial.accepted,trial.reason);
            action.after=CampaignReplayRules.Fingerprint(model);
            var impact=trial.steps.First(s=>s.powerPlan!=null);
            var plan=impact.powerPlan;
            Require(plan.kind==17 && plan.rocketVertical && plan.flights.Length==2 &&
                plan.flights.All(f=>impact.before.blueprintPins.Any(p=>p.x==f.targetX && p.y==f.targetY)) &&
                impact.before.blueprintPins.Length==10 && impact.after.blueprintPins.Length==0 &&
                !impact.damage.Any(d=>d.family=="camera" || d.family=="syrupbottle" || d.family=="emerald"),
                "Expected both deliveries in the pin column and no damage through the sheet.");

            var game=new GameObject("L455 A2 Golden Seeker and vertical Rocket").AddComponent<GameplayScreen>();
            game.uiAssets=ChapterThreeAssets().gameplay;
            game.initialLevel=455;
            game.showLevelIntro=false;
            game.HintsEnabled=false;
            game.ReviewInputBlocked=true;
            game.DeferTerminalPresentation=true;
            game.pendingCheckpoint=state;
            yield return null;
            while(!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                yield return null;
            Require(CampaignReplayRules.Fingerprint(game.Model)==action.before,"Wrong reconstructed opening.");

            string output=ScreenshotFolder;
            if(File.Exists(Path.Combine(output,"01-Before.png")))
                output=Directory.CreateDirectory(Path.Combine(output,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"))).FullName;
            var events=new List<string>{"seconds,event,x,y,index"};
            var frames=new List<string>{"file,seconds"};
            var times=new Queue<(string label,float at)>();
            float start=game.VerificationPlaybackClock;
            void Observe(BoardStep step)
            {
                var track=step.playbackTracks?.FirstOrDefault(t=>t.Shown.powerPlan?.kind==17);
                if(track==null) return;
                float origin=game.VerificationPlaybackClock-game.VerificationPlaybackAge-start;
                var flights=track.Shown.powerPlan.flights;
                float Arrival(ReviewFlight f)=>origin+BoardPlayback.TrackTime(track,f.start+f.travel);
                foreach(var f in flights)
                    events.Add(FormattableString.Invariant($"{Arrival(f):F6},arrival,{f.targetX},{f.targetY},"));
                foreach(var e in step.winterChanges)
                    events.Add(FormattableString.Invariant($"{origin+e.time:F6},{e.kind},{e.x},{e.y},{e.index}"));
                float arrival=flights.Min(Arrival);
                float roll=origin+step.winterChanges.Single(e=>e.kind=="unroll").time;
                times.Enqueue(("02-Flight",arrival-.19f));
                times.Enqueue(("03-Approach",arrival-.04f));
                times.Enqueue(("04-Contact",arrival+.02f));
                times.Enqueue(("05-Pins",roll-.07f));
                times.Enqueue(("06-Winding",roll+.09f));
                times.Enqueue(("07-Reveal",roll+.28f));
                times.Enqueue(("08-Open",roll+.46f));
            }
            void Capture(string label)
            {
                string file=label+".png";
                frames.Add(FormattableString.Invariant($"{file},{game.VerificationPlaybackClock-start:F6}"));
                ScreenCapture.CaptureScreenshot(Path.Combine(output,file));
            }
            int rate=Time.captureFramerate;
            Time.captureFramerate=60;
            game.playbackSpeed=1;
            game.StepStarted+=Observe;
            try
            {
                Capture("01-Before");
                yield return null;
                start=game.VerificationPlaybackClock;
                Require(game.ReviewReplayMove(action,out string issue),issue);
                while(game.Busy)
                {
                    if(times.Count>0 && game.VerificationPlaybackClock-start>=times.Peek().at)
                        Capture(times.Dequeue().label);
                    yield return null;
                }
                Require(CampaignReplayRules.Fingerprint(game.Model)==action.after,"Unexpected settled board.");
                Capture("09-Settled");
                yield return null;
                while(!File.Exists(Path.Combine(output,"09-Settled.png"))) yield return null;
                Require(frames.Count==10 && times.Count==0,"Incomplete Golden Seeker playback.");
            }
            finally
            {
                game.StepStarted-=Observe;
                Time.captureFramerate=rate;
            }
            File.WriteAllLines(Path.Combine(output,"Events.csv"),events);
            File.WriteAllLines(Path.Combine(output,"Frames.csv"),frames);
            Debug.Log($"SEEKER455_OK frames={frames.Count-1} before={action.before} after={action.after} output={output}");
        }
    }
}
#endif
