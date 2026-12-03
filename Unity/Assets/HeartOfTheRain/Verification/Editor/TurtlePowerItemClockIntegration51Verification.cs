#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
        [Serializable] sealed class Report {public string status="RUNNING",error="",scope="Native Unity managed clock, history, feedback, goal arrival and background-worker integration.";public int checks,retimedSources,delayedRemovals;public bool workerParity,resourceParity;}
        static Report report;
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Output=>Environment.GetEnvironmentVariable("HOTR_TURTLE51_CLOCK_OUTPUT")??
            Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ClockIntegration");
        static void Need(bool good,string why){report.checks++;if(!good)throw new InvalidOperationException(why);}
        static string Signature(IEnumerable<BoardStep> queue){
            var text=new System.Text.StringBuilder();
            void Add(BoardStep step){text.Append(JsonUtility.ToJson(step));if(step.playbackTracks!=null)foreach(var track in step.playbackTracks){foreach(float number in new[]{track.start,track.leadIn,track.holdAt,track.holdFor})text.Append(number.ToString("R",System.Globalization.CultureInfo.InvariantCulture));Add(track.Shown);}}
            foreach(var step in queue)Add(step);return ProfileJson.Hash(text.ToString());
        }
        static void HeldCase(){
            var bundle=JsonUtility.FromJson<Bundle>(File.ReadAllText(Path.Combine(Root,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts/PowerItemScenarios.json")));
            var fixture=bundle.cases.Single(c=>c.name=="Multiple_4_5_21_Left");var level=JsonUtility.FromJson<LevelData>(fixture.definitionJson);
            var board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(fixture.initialCheckpointJson));
            Need(CampaignReplayRules.Apply(board,fixture.route.actions[0],out var turn,out string error),error);
            string before=JsonUtility.ToJson(board.Checkpoint());var queue=BoardPlayback.Build(turn.steps,level);
            foreach(var phase in queue)foreach(var track in phase.playbackTracks??new List<PlaybackTrack>()){
                if(track.step.turtlePowerTrigger==null||ReferenceEquals(track.step,track.Shown))continue;
                var view=new BoardPresentation{columns=9,rows=9,ReferenceChapterTwo=true,TurtleRoll51=true};view.Add(phase,0);
                report.retimedSources++;
                Need(track.step.kind=="power"&&track.step.powerSourceSnapshot?.id>0&&track.holdFor==0,
                    "A freshly struck source must keep running while its individual contacts wait.");
                bool alreadyQueued=track.step.turtlePowerTrigger.alreadyQueued;
                foreach(var removal in track.Shown.removed){
                    var original=track.step.removed.Single(r=>r.piece.id==removal.piece.id&&r.cause==removal.cause);
                    if(removal.time<=original.time+.0001f)continue;
                    report.delayedRemovals++;
                    float time=BoardPlayback.TrackTime(track,removal.time);
                    Need(phase.removed.Any(r=>r.piece.id==removal.piece.id&&r.cause==removal.cause&&Math.Abs(r.time-time)<.0001f),
                        "A delayed removal must use the same local contact in the merged board and its history.");
                }
                var history=view.history.Single(h=>ReferenceEquals(h.step,track.Shown));
                float latest=track.Shown.removed.Select(r=>r.time).DefaultIfEmpty(0).Max();
                Need(history.expires>=BoardPlayback.TrackTime(track,latest),"History expired before its delayed effects complete.");
                var cues=FeedbackPlan.Build(phase);
                foreach(var raw in FeedbackPlan.Build(track.Shown)){
                    float mapped=BoardPlayback.TrackTime(track,raw.time);
                    bool found=cues.Any(c=>c.id==raw.id&&c.haptic==raw.haptic&&Math.Abs(c.time-mapped)<.0001f);
                    bool skippedCharge=!alreadyQueued&&(raw.id=="bomb_charge"||raw.id=="orb_spin");
                    Need(found!=skippedCharge,"Feedback must follow the actual modeled contact without delaying the source launch.");
                }
            }
            Need(report.retimedSources>0&&report.delayedRemovals>0,"The real multi-item command must exercise a local contact delay.");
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
        static void DelayedPod(){
            // Level 138 combines Launchers and Turtles. This isolated receipt
            // puts the Pod outside the source Bomb's own footprint.
            const float contact=1.025f,arrival=1.7f,delay=1.2f;
            const string podActivation="test_power/pod/12/0";
            var plan=ReviewPlan.Build(9,9,21,new Vector2Int(3,3),false);
            var snapshot=new BoardSnapshot{pieces=Array.Empty<Piece>(),goals=Array.Empty<Goal>(),coveredFloorCells=Array.Empty<Cell>()};
            var source=new BoardStep{kind="power",before=snapshot,after=snapshot,powerPlan=plan,duration=2.5f,
                emissions=new List<ChapterEmission>{new ChapterEmission{payload=ChapterPayload.Pod,sourceId=12,
                    sourceX=4,sourceY=3,x=7,y=7,contact=contact,launch=contact+.09f,arrival=arrival}}};
            source.damage.Add(new Damage{id=12,x=4,y=3,time=contact,family="launcher",activation="test_power",beforeHP=1,afterHP=0});
            source.damage.Add(new Damage{id=42,x=6,y=7,time=arrival,family="crate",activation=podActivation,beforeHP=2,afterHP=1});
            source.damage.Add(new Damage{id=42,x=6,y=7,time=arrival+.02f,family="crate",activation="later_hit",beforeHP=1,afterHP=0});
            source.removed.Add(new Removed{piece=new Piece{id=31,x=8,y=7,family="gem"},time=arrival,cause="power"});
            source.removed.Add(new Removed{piece=new Piece{id=32,x=5,y=7,family="gem"},time=arrival,cause="power"});
            source.collections.Add(new GoalCollection{x=6,y=7,launch=arrival+.065f,arrival=arrival+.5f,family="crate"});
            source.floorChanges.Add(new FloorCover{x=8,y=7,time=arrival});
            source.obstacleContacts.Add(new Contact{x=7,y=8,activation="turtle_trigger/"+podActivation,time=arrival});
            string original=JsonUtility.ToJson(source);

            var type=typeof(BoardPlayback).Assembly.GetType("HeartOfTheRain.M46.TurtlePayloadTiming");
            const BindingFlags internalInstance=BindingFlags.Instance|BindingFlags.NonPublic;
            var mapper=Activator.CreateInstance(type,internalInstance,null,new object[]{plan},null);
            type.GetMethod("WaitFor",internalInstance).Invoke(mapper,new object[]{4,3,contact,contact,contact+1});
            var shown=(BoardStep)type.GetMethod("Retimed",internalInstance).Invoke(mapper,
                new object[]{source,new Func<Damage,float>(hit=>hit.time+delay)});
            bool Close(float a,float b)=>Math.Abs(a-b)<.0001f;
            Need(Close(shown.emissions[0].contact,contact+delay)&&Close(shown.emissions[0].launch,contact+.09f+delay)&&
                Close(shown.emissions[0].arrival,arrival+delay),"The Pod's whole flight must move with the Launcher impact.");
            Need(Close(shown.damage[1].time,arrival+delay)&&shown.damage[2].time>shown.damage[1].time&&
                shown.collections[0].launch>shown.damage[2].time,"Affected damage and the goal must retain their model order.");
            Need(Close(shown.removed[0].time,arrival+delay)&&Close(shown.removed[1].time,arrival)&&
                Close(shown.floorChanges[0].time,arrival+delay)&&Close(shown.obstacleContacts[0].time,arrival+delay),
                "Only the Pod's affected removals, floor contacts and Turtle trigger may move.");
            float ChildAt(int x,int y,float time)=>(float)type.GetMethod("ContactTime",internalInstance)
                .Invoke(mapper,new object[]{x,y,time});
            Need(Close(ChildAt(8,8,arrival),arrival+delay)&&Close(ChildAt(8,8,arrival+.02f),arrival+.02f),
                "A power hit by the Pod must follow its delayed arrival at that exact event.");
            Need(JsonUtility.ToJson(source)==original,"The Pod clock must keep model receipts immutable.");
        }
        public static void Run(){
            Directory.CreateDirectory(Output);report=new Report();int code=1;
            try{Controls();DelayedPod();HeldCase();report.status="PASS_LEVEL51_HELD_CLOCK_INTEGRATION";code=0;Debug.Log(report.status);}
            catch(Exception error){report.status="FAIL_LEVEL51_HELD_CLOCK_INTEGRATION";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(code);
        }
    }
}
#endif
