#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.App.Profile;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static class TurtlePowerItemClockIntegration51Verification {
        [Serializable] sealed class Case {public string name,definitionJson,initialCheckpointJson;public CampaignReplay route;}
        [Serializable] sealed class Bundle {public Case[] cases;}
        [Serializable] sealed class Report {public string status="RUNNING",error="",scope="Native Unity managed clock/history/feedback/goal and real background-worker integration. Source sprite samples are not GPU frames.";public int checks,heldSources;public bool workerParity,resourceParity;}
        static Report report;
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Output=>Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ClockIntegration");
        static void Need(bool good,string why){report.checks++;if(!good)throw new InvalidOperationException(why);}
        static string Signature(IEnumerable<BoardStep> queue){
            var text=new System.Text.StringBuilder();
            void Add(BoardStep step){text.Append(JsonUtility.ToJson(step));if(step.playbackTracks!=null)foreach(var track in step.playbackTracks){foreach(float number in new[]{track.start,track.leadIn,track.holdAt,track.holdFor})text.Append(number.ToString("R",System.Globalization.CultureInfo.InvariantCulture));Add(track.step);}}
            foreach(var step in queue)Add(step);return ProfileJson.Hash(text.ToString());
        }
        static void HeldCase(){
            var bundle=JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts/PowerItemScenarios.json")));
            var fixture=bundle.cases.Single(c=>c.name=="Multiple_4_5_21_Left");var level=JsonUtility.FromJson<LevelData>(fixture.definitionJson);
            var board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson));
            Need(CampaignReplayRules.Apply(board,fixture.route.actions[0],out var turn,out string error),error);
            string before=JsonUtility.ToJson(board.Checkpoint());var queue=BoardPlayback.Build(turn.steps,level);
            foreach(var phase in queue)foreach(var track in phase.playbackTracks??new List<PlaybackTrack>())if(track.holdFor>0){
                var view=new BoardPresentation{columns=9,rows=9,ReferenceChapterTwo=true,TurtleRoll51=true};view.Add(phase,0);
                report.heldSources++;Need(track.step.kind=="power"&&track.step.powerSourceSnapshot?.id>0&&track.leadIn==0,"Only detached solo power leaves may hold.");
                float middle=track.start+track.holdAt+track.holdFor*.5f;
                Need(Math.Abs(BoardPlayback.TrackAge(track,middle)-track.holdAt)<.00001f,"Plan age must retain the charged pose during its causal wait.");
                var history=view.history.Single(h=>ReferenceEquals(h.step,track.step));
                Need(Math.Abs(history.LocalAge(middle)-track.holdAt)<.00001f,"History sampling must use the same held plan age.");
                Need(Math.Abs(history.expires-(history.start+BoardPlayback.ClockTime(view.HistoryLifetime(history.step),history.leadIn,history.holdAt,history.holdFor)))<.0001f,"History expired before its delayed effects complete.");
                var source=track.step.powerSourceSnapshot;
                var draws=view.Sample(phase,phase.before,middle,0);
                Need(draws.Any(d=>d.bank=="originalPower"&&Math.Abs(d.x-source.x)<.01f&&Math.Abs(d.y-source.y)<.01f&&d.alpha>.1f),"Held source charge must have a visible sampled body at the original item cell.");
                var cues=FeedbackPlan.Build(phase);
                foreach(var raw in FeedbackPlan.Build(track.step))Need(cues.Any(c=>c.id==raw.id&&c.haptic==raw.haptic&&Math.Abs(c.time-BoardPlayback.TrackTime(track,raw.time))<.0001f),"Feedback/haptic cue ignored the held clock.");
            }
            Need(report.heldSources>0,"The real multi-item command must exercise a causality hold.");
            var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");var context=new CommandResourcePreparation(ui.boards);
            var rawSteps=turn.steps.ToArray();Need(PlaybackPreparationJob79.TryCreatePureSwapPrefix(rawSteps,out var head),"The command must exercise the real swap worker.");
            using(var job=new PlaybackPreparationJob79(rawSteps,PlaybackPreparationJob79.CaptureGeometry(level),head,context,false,51)){
                job.Start();var timer=System.Diagnostics.Stopwatch.StartNew();while(!job.IsCompleted&&timer.Elapsed.TotalSeconds<20)System.Threading.Thread.Sleep(1);
                Need(job.IsCompleted,"Held-clock background preparation timed out.");
                bool taken=job.TryTake(out var answer,out var failure);
                Need(taken&&answer!=null&&failure==null,"Held-clock background preparation failed.");
                report.workerParity=Signature(answer.Queue)==Signature(queue)&&answer.Timing.WorkerThreadId!=answer.Timing.CallerThreadId;
                report.resourceParity=answer.Resources.All.SetEquals(context.Build(queue).All);
                Need(report.workerParity&&report.resourceParity,"Real worker lost hold metadata, clocks or required source resources.");
            }
            Need(JsonUtility.ToJson(board.Checkpoint())==before,"Clock/history/worker inspection changed model/RNG.");
        }
        static void Controls(){
            foreach(float lead in new[]{0f,.72f})foreach(float value in new[]{0f,.1f,.85f,1.4f,3f}){
                Need(Math.Abs(BoardPlayback.ClockAge(value,lead,0,0)-(value+lead))<.00001f,"Zero-hold local age changed legacy playback.");
                Need(Math.Abs(BoardPlayback.ClockTime(value,lead,0,0)-Math.Max(0,value-lead))<.00001f,"Zero-hold event time changed legacy playback.");
            }
            var unheld=new TimedStep{start=2,leadIn=.72f};Need(Math.Abs(unheld.EventTime(.1f)-1.38f)<.0001f,"Legacy history must preserve its negative elapsed stamp.");
            var snapshot=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=new[]{new Goal{family="crate",count=0}},coveredFloorCells=Array.Empty<Cell>(),status="Playing"};
            var leaf=new BoardStep{kind="power",before=snapshot,after=snapshot,duration=2,collections=new List<GoalCollection>{new GoalCollection{family="crate",arrival=1.4f,launch=1}}};
            var track=new PlaybackTrack{step=leaf,start=2,holdAt=.85f,holdFor=.75f};
            var phase=new BoardStep{kind="powerFall",before=snapshot,after=snapshot,duration=5,playbackTracks=new List<PlaybackTrack>{track}};
            var view=new BoardPresentation();view.Add(phase,0);float arrival=BoardPlayback.TrackTime(track,1.4f);
            Need(view.GoalFlightsPending(arrival-.001f)&&!view.GoalFlightsPending(arrival+.001f),"Goal-flight readiness ignored the held collection arrival.");
            Need(FeedbackPlan.Build(phase).Any(c=>c.id=="jar_collect"&&Math.Abs(c.time-arrival)<.0001f),"Collection feedback ignored the held arrival.");
        }
        public static void Run(){
            Directory.CreateDirectory(Output);report=new Report();int code=1;
            try{Controls();HeldCase();report.status="PASS_LEVEL51_HELD_CLOCK_INTEGRATION";code=0;Debug.Log(report.status);}
            catch(Exception error){report.status="FAIL_LEVEL51_HELD_CLOCK_INTEGRATION";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(code);
        }
    }
}
#endif
