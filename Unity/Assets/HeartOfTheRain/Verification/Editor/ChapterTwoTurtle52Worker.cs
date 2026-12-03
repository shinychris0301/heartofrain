#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle52Verification
    {
        [Serializable] sealed class WorkerCase {public int level,callerThread,workerThread,phases;public bool exactQueue,exactResources,preservedState;}
        [Serializable] sealed class WorkerReport {public string status="RUNNING",error="";public string scope="Actual native managed PlaybackPreparationJob79 background thread for authored52 and approved51 first commands. Pure leading-swap prefix and complete worker output; this is not the GameplayScreen event observer or Android.";public int checks;public List<WorkerCase> cases=new List<WorkerCase>();}
        public static void RunWorker(){
            var result=new WorkerReport();string output=Path.Combine(ReviewRoot,"Worker");Directory.CreateDirectory(output);int code=1;
            void Need(bool value,string why){result.checks++;if(!value)throw new InvalidOperationException(why);}
            try{
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");Need(ui&&ui.boards,"Live resource metadata missing.");
                foreach(int level in new[]{52,51}){
                    var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(level)));var model=new BoardModel(definition);var before=model.Checkpoint();var guide=definition.millCartOpeningSwap;var turn=model.Swap(guide[0].x,guide[0].y,guide[1].x,guide[1].y);Need(turn.accepted,"Real guided model command rejected.");string state=JsonUtility.ToJson(model.Checkpoint());var direct=BoardPlayback.Build(turn.steps,definition);var raw=turn.steps.ToArray();Need(PlaybackPreparationJob79.TryCreatePureSwapPrefix(raw,out var head),"Actual command needs a pure leading-swap worker path.");
                    var geometry=PlaybackPreparationJob79.CaptureGeometry(definition);Need(geometry.globalLevel==level&&geometry.id==definition.id&&geometry.chapterTwoReferenceVersion==1&&geometry.turtleRollVersion==1&&geometry.fallingEggs==definition.fallingEggs,"Actual detached geometry lost opt-in Turtle/egg metadata.");
                    var context=new CommandResourcePreparation(ui.boards);using(var job=new PlaybackPreparationJob79(raw,geometry,head,context,false,level)){
                        job.Start();var time=System.Diagnostics.Stopwatch.StartNew();while(!job.IsCompleted&&time.Elapsed.TotalSeconds<20)Thread.Sleep(1);Need(job.IsCompleted,"Actual worker timeout.");Need(job.TryTake(out var completed,out var error)&&error==null&&completed!=null,"Actual background worker failed: "+error);
                        var row=new WorkerCase{level=level,callerThread=completed.Timing.CallerThreadId,workerThread=completed.Timing.WorkerThreadId,phases=completed.Queue.Count,exactQueue=QueueSignature(completed.Queue)==QueueSignature(direct),exactResources=completed.Resources.All.SetEquals(context.Build(direct).All),preservedState=JsonUtility.ToJson(model.Checkpoint())==state};result.cases.Add(row);
                        Need(row.workerThread!=row.callerThread&&row.workerThread>0&&row.phases>=2,"Managed work did not run independently and return its complete tail.");Need(row.exactQueue&&row.exactResources&&row.preservedState,"Worker changed source clocks/metadata/resources/model/RNG.");Need(ReferenceEquals(completed.Queue[0],head),"Worker replaced its published swap prefix.");
                        foreach(string path in new[]{"HOTR_Turtle51/Turtle_Idle","HOTR_Turtle51/Turtle_Retracting","HOTR_Turtle51/Turtle_Shell"})Need(completed.Resources.All.Contains(path),"Prepared complete command is missing an approved Turtle pose texture.");
                        Need(!job.TryTake(out var again,out var repeated),"Worker result was consumed twice.");
                    }
                    Need(JsonUtility.ToJson(before)==JsonUtility.ToJson(BoardModel.FromCheckpoint(definition,before).Checkpoint()),"Worker qualification damaged the exact opening checkpoint.");
                }
                result.status="PASS_LEVEL52_AND_APPROVED51_ACTUAL_WORKER";code=0;Debug.Log(result.status+" checks="+result.checks);
            }catch(Exception error){result.status="FAIL_LEVEL52_AND_APPROVED51_ACTUAL_WORKER";result.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(result,true));EditorApplication.Exit(code);
        }
    }
}
#endif
