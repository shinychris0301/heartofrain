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
        const string Row455Flag = "HOTR_SHEET_455_ROW";
        [InitializeOnLoadMethod]
        static void ResumeRow455()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(Row455Flag)=="1")
                capture = Row455Screens();
        }
        public static void CaptureRow455()
        {
            Environment.SetEnvironmentVariable(Row455Flag,"1");
            capture = Row455Screens();
            CaptureOpenings();
        }

        static string[] Row455Left(BoardSnapshot state)
        {
            return Enumerable.Range(0,10).Reverse().Select(y=>string.Concat(Enumerable.Range(0,4).Select(x=>{
                var p=state.pieces.First(q=>q.x==x&&q.y==y);
                if(p.family=="power")return p.power switch {4=>'H',21=>'Q',_=>'P'};
                return p.color switch{1=>'G',2=>'R',4=>'Y',5=>'B',_=>'?'};
            }))).ToArray();
        }

        static IEnumerator Row455Screens()
        {
            GameLocale.Select(0);
            Application.runInBackground=true;
            var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(ScreenshotFolder,"Routes","Level455.json")));
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C10_L455.json")));
            var model=new BoardModel(level,455037u);
            var pins=model.Snapshot().blueprintPins;
            foreach(var command in route.actions.Take(4))
                Require(CampaignReplayRules.Apply(model,command,out var _,out string error),error);
            var state=model.Checkpoint();
            state.random=233;
            state.board.blueprintPins=pins.Where(p=>p.index==4 || p.index==10).ToArray();
            string[] rows={"YYBY","YBGB","GBGQ","GYBG","RHHB","YGRG","BYBB","BYRY","YRYR","BBYY"};
            string[] observed={"BBGY","YYBY","YBGB","GBGQ","GYBG","YGRG","BYBB","BYRY","YRYR","BBYY"};
            foreach(var p in state.board.pieces.Where(p=>p.x<4))
            {
                char symbol=rows[9-p.y][p.x];
                p.color=symbol switch{'B'=>5,'G'=>1,'Y'=>4,'R'=>2,_=>-1};
                p.power=symbol switch{'Q'=>21,'H'=>4,_=>-1};
                p.family=p.color<0?"power":"gem";
                p.ownerId=0;
                p.hp=0;
            }
            model=BoardModel.FromCheckpoint(level,state);
            var action=new ReplayMove{kind="tap",ax=1,ay=5,before=CampaignReplayRules.Fingerprint(model)};
            var test=model.Tap(action.ax,action.ay);
            Require(test.accepted && test.steps.Count(s=>s.powerPlan?.kind==4)==2,"Expected two horizontal Rockets");
            Require(Row455Left(test.steps.First(s=>s.kind=="gravity").after).SequenceEqual(observed),"Unexpected refill");
            action.after=CampaignReplayRules.Fingerprint(model);
            var game=new GameObject("L455 reconstructed tap").AddComponent<GameplayScreen>();
            game.uiAssets=ChapterThreeAssets().gameplay;
            game.initialLevel=455;
            game.showLevelIntro=false;
            game.HintsEnabled=false;
            game.ReviewInputBlocked=true;
            game.DeferTerminalPresentation=true;
            game.pendingCheckpoint=state;
            captureDeadline=EditorApplication.timeSinceStartup+240;
            yield return null;
            while (!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                yield return null;
            Require(game.CurrentSeed==455037u && CampaignReplayRules.Fingerprint(game.Model)==action.before &&
                Row455Left(game.Model.Snapshot()).SequenceEqual(rows),"Wrong opening");
            int frame=0,rate=Time.captureFramerate;
            float inputClock=game.VerificationPlaybackClock;
            var events=new List<string>{"seconds,event,index,x,y,from,to"};
            var frames=new List<string>{"frame,seconds,clock"};
            string path=Path.Combine(ScreenshotFolder,"Row5");
            Directory.CreateDirectory(path);
            void Observe(BoardStep step)
            {
                float start=game.VerificationPlaybackClock-game.VerificationPlaybackAge-inputClock;
                events.Add(FormattableString.Invariant($"{start:F6},{step.kind},,,,{step.before.blueprintPins.Length},{step.after.blueprintPins.Length}"));
                if(step.winterChanges!=null)foreach(var e in step.winterChanges)
                    events.Add(FormattableString.Invariant($"{start+e.time:F6},{e.kind},{e.index},{e.x},{e.y},,"));
            }
            void Capture()
            {
                float clock=game.VerificationPlaybackClock;
                frames.Add(FormattableString.Invariant($"{frame},{clock-inputClock:F6},{clock:F6}"));
                ScreenCapture.CaptureScreenshot(Path.Combine(path,$"{frame:D3}.png"));
                frame++;
            }
            game.StepStarted+=Observe;
            Time.captureFramerate=24;
            game.playbackSpeed=1;
            try
            {
                Capture();yield return null;
                inputClock=game.VerificationPlaybackClock;
                Require(game.ReviewReplayMove(action,out string issue),issue);
                while(game.Busy){Capture();yield return null;}
                Require(CampaignReplayRules.Fingerprint(game.Model)==action.after,"Unexpected terminal fingerprint");
                Require(Row455Left(game.Model.Snapshot()).SequenceEqual(observed),"Unexpected terminal left chamber");
                for(int j=0;j<6;j++){Capture();yield return null;}
                while(!File.Exists(Path.Combine(path,$"{frame-1:D3}.png")))yield return null;
            }
            finally
            {
                game.StepStarted-=Observe;
                Time.captureFramerate=rate;
            }
            File.WriteAllLines(Path.Combine(ScreenshotFolder,"Row5-Events.csv"),events);
            File.WriteAllLines(Path.Combine(ScreenshotFolder,"Row5-Frames.csv"),frames);
            Debug.Log($"ROW455_OK frames={frame} stream=233 before={action.before} after={action.after} pins={game.Model.Snapshot().blueprintPins.Length} left=40/40");
        }
    }
}
#endif
