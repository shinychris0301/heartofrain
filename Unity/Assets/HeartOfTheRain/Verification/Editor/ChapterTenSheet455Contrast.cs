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
        const string Contrast455Flag = "HOTR_SHEET_455_CONTRAST";
        [InitializeOnLoadMethod]
        static void ResumeContrast455()
        {
            if (SessionState.GetBool(CaptureKey,false) && Environment.GetEnvironmentVariable(Contrast455Flag)=="1")
                capture = Contrast455Screens();
        }
        public static void CaptureContrast455()
        {
            Environment.SetEnvironmentVariable(Contrast455Flag,"1");
            capture = Contrast455Screens();
            CaptureOpenings();
        }

        // A2 is Payload.cs Before(). A1 follows the visible chamber in SheetProbe.cs.
        // Leave targeting and all random refills to the production board.
        static BoardCheckpoint Contrast455Setup(LevelData level, CampaignReplay route, int move)
        {
            var starting = new BoardModel(level,455037u);
            bool second = move==10;
            var rows = second
                ? new[]{"BYGY","BGYG","YBGY","YSGG","GVYB","YBsY","GGBG","BRGT","YGRG","GRYY"}
                : new[]{"BYYB","YGGR","RQYR","BYYG","GBGH","YBYQ","YYGG","BGGB","BYRB","YRRY"};
            var pins = starting.Snapshot().blueprintPins;
            if (!second)
                foreach(var command in route.actions.Take(4))
                    Require(CampaignReplayRules.Apply(starting,command,out var _,out string error),error);
            var save = starting.Checkpoint();
            save.board.moves = 24-move;
            save.board.turn = move-1;
            save.board.goals.Single(g=>g.family=="goldenegg").count = 0;
            save.board.blueprintPins = pins.Where(p=>second ? p.index!=6 && p.index!=9 : p.index==10).ToArray();
            foreach(var p in save.board.pieces.Where(p=>p.x<4))
            {
                char symbol = rows[9-p.y][p.x];
                p.color = symbol switch{'B'=>5,'G'=>1,'Y'=>4,'R'=>2,_=>-1};
                p.power = symbol switch{'S'=>16,'V'=>5,'s'=>11,'T'=>21,'Q'=>21,'H'=>4,_=>-1};
                p.family = p.color<0?"power":"gem";
                p.ownerId = 0;
                p.hp = 0;
                p.coverHP = 0;
            }
            return save;
        }

        static IEnumerator Contrast455Screens()
        {
            GameLocale.Select(0);
            Application.runInBackground = true;
            var route=JsonUtility.FromJson<CampaignReplay>(File.ReadAllText(Path.Combine(ScreenshotFolder,"Routes","Level455.json")));
            var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C10_L455.json")));
            var events=new List<string>{"move,seconds,event,index,x,y,from,to"};
            var frames=new List<string>{"move,frame,seconds,clock"};
            int rate=Time.captureFramerate;
            GameplayScreen game=null;
            foreach(int move in new[]{10,7})
            {
                captureDeadline=EditorApplication.timeSinceStartup+240;
                bool second=move==10;
                var state=Contrast455Setup(level,route,move);
                var model=BoardModel.FromCheckpoint(level,state);
                var action=new ReplayMove{kind="swap",ax=second?1:3,bx=second?1:3,ay=second?6:5,by=second?5:4};
                action.before=CampaignReplayRules.Fingerprint(model);
                var test=model.Swap(action.ax,action.ay,action.bx,action.by);
                var wave=test.steps.First(s=>s.powerPlan!=null);
                Require(test.accepted && wave.before.blueprintPins.Length==(second?10:1) && wave.after.blueprintPins.Length==(second?8:0),"Unexpected pin count");
                action.after=CampaignReplayRules.Fingerprint(model);
                if (game==null)
                {
                    game=new GameObject("L455 reconstructed inputs").AddComponent<GameplayScreen>();
                    game.uiAssets=ChapterThreeAssets().gameplay;
                    game.initialLevel=455;
                    game.showLevelIntro=false;
                    game.HintsEnabled=false;
                    game.ReviewInputBlocked=true;
                    game.DeferTerminalPresentation=true;
                    game.pendingCheckpoint=state;
                }
                else
                {
                    game.pendingCheckpoint=state;
                    game.Load(454,455037u);
                }
                yield return null;
                while (!game.InitializationComplete || game.Busy || Screen.width!=CaptureWidth || Screen.height!=CaptureHeight)
                    yield return null;
                Require(game.CurrentSeed==455037u && CampaignReplayRules.Fingerprint(game.Model)==action.before,"Wrong board");
                int frame=0,first=-1;
                float inputClock=game.VerificationPlaybackClock;
                void Observe(BoardStep step)
                {
                    float start=game.VerificationPlaybackClock-game.VerificationPlaybackAge-inputClock;
                    events.Add(FormattableString.Invariant($"{move},{start:F6},{step.kind},,,,{step.before.blueprintPins.Length},{step.after.blueprintPins.Length}"));
                    var power=step.playbackTracks?.FirstOrDefault(t=>t.step?.powerPlan!=null);
                    if(power!=null && first<0)
                    {
                        first=power.step.after.blueprintPins.Length;
                        Require(first==(second?8:0),"Unexpected gameplay pin count");
                        if(power.step.powerPlan.flights!=null)foreach(var f in power.step.powerPlan.flights)
                            events.Add(FormattableString.Invariant($"{move},{start+BoardPlayback.TrackTime(power,f.start+f.travel):F6},target,,{f.targetX},{f.targetY},,"));
                    }
                    if(step.winterChanges!=null)foreach(var e in step.winterChanges)
                        events.Add(FormattableString.Invariant($"{move},{start+e.time:F6},{e.kind},{e.index},{e.x},{e.y},,"));
                    foreach(var d in step.damage.Where(d=>d.family=="emerald"||d.family=="camera"||d.family=="syrupbottle"))
                        events.Add(FormattableString.Invariant($"{move},{start+d.time:F6},{d.family},{d.id},{d.x},{d.y},{d.beforeCoverHP},{d.afterCoverHP}"));
                }
                string path=Path.Combine(ScreenshotFolder,$"Move{move}");
                Directory.CreateDirectory(path);
                void Capture()
                {
                    float clock=game.VerificationPlaybackClock;
                    frames.Add(FormattableString.Invariant($"{move},{frame},{clock-inputClock:F6},{clock:F6}"));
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
                    Require(first>=0,"Missing recorded power wave");
                    Require(CampaignReplayRules.Fingerprint(game.Model)==action.after,"Unexpected terminal fingerprint");
                    for(int j=0;j<6;j++){Capture();yield return null;}
                    while(!File.Exists(Path.Combine(path,$"{frame-1:D3}.png")))yield return null;
                }
                finally
                {
                    game.StepStarted-=Observe;
                    Time.captureFramerate=rate;
                }
                Debug.Log($"TRANSCRIBED455_SWAP {move} frames={frame} first={first} end={game.Model.Snapshot().blueprintPins.Length} before={action.before} after={action.after}");
                File.WriteAllLines(Path.Combine(ScreenshotFolder,"TranscribedEvents.csv"),events);
                File.WriteAllLines(Path.Combine(ScreenshotFolder,"TranscribedFrames.csv"),frames);
            }
            Debug.Log("TRANSCRIBED455_OK");
        }
    }
}
#endif
