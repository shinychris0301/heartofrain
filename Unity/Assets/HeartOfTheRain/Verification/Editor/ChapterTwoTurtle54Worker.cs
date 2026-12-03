#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle54Verification
    {
        [Serializable] sealed class WorkerRow {public int level,actionIndex,callerThread,workerThread,phases,turtleRolls;public bool exactQueue,exactResources,preservedState,publishedPrefix;}
        [Serializable] sealed class WorkerReport {public string status="RUNNING",error="",scope="Actual native managed PlaybackPreparationJob79 background work on approved51?53 and54 first swaps and their first Turtle-bearing swaps. Complete published-prefix/tail, clock/resource and checkpoint/RNG parity. This standalone worker proof is distinct from actual GameplayScreen/Android.";public int checks;public List<WorkerRow> cases=new List<WorkerRow>();}
        public static void RunSupport()
        {
            var report=new WorkerReport();string output=Path.Combine(ReviewRoot,"Worker");Directory.CreateDirectory(output);bool pass=false;
            void Need(bool value,string why){report.checks++;if(!value)throw new InvalidOperationException(why);}
            try{
                var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");Need(ui&&ui.boards,"Live command resource metadata missing.");
                foreach(int number in new[]{51,52,53,54}){
                    var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(number)));string relative=number==51?"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json":$"Verification/Campaign/Chapter2Reference/Level{number}Review/Native/CurrentReplays.json";
                    var route=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,relative))).runs.Single(r=>r.seed==level.tileSeed);var board=new BoardModel(level);bool turtleQualified=false;
                    for(int action=0;action<route.actions.Length;action++){
                        Need(CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string failure),failure);bool hasRoll=turn.steps.Any(s=>s.turtleRoll!=null);
                        bool selected=action==0||number>=53&&!turtleQualified&&hasRoll;if(!selected)continue;
                        string state=JsonUtility.ToJson(board.Checkpoint());var raw=turn.steps.ToArray();Need(PlaybackPreparationJob79.TryCreatePureSwapPrefix(raw,out var head),"Selected actual source command lacks its pure leading swap.");var direct=BoardPlayback.Build(turn.steps,level);var geometry=PlaybackPreparationJob79.CaptureGeometry(level);
                        Need(geometry.id==level.id&&geometry.globalLevel==number&&geometry.chapterTwoReferenceVersion==1&&geometry.turtleRollVersion==1&&geometry.fallingEggs==level.fallingEggs&&geometry.activeCells.Length==level.activeCells.Length,"Live detached geometry lost reviewed scope/irregular mask/egg flags.");
                        var context=new CommandResourcePreparation(ui.boards);using(var job=new PlaybackPreparationJob79(raw,geometry,head,context,false,number*100+action)){
                            job.Start();var timer=System.Diagnostics.Stopwatch.StartNew();while(!job.IsCompleted&&timer.Elapsed.TotalSeconds<20)Thread.Sleep(1);Need(job.IsCompleted,"Actual managed background worker timeout.");Need(job.TryTake(out var completed,out var error)&&completed!=null&&error==null,"Actual worker failed: "+error);
                            var row=new WorkerRow{level=number,actionIndex=action,turtleRolls=turn.steps.Count(s=>s.turtleRoll!=null),callerThread=completed.Timing.CallerThreadId,workerThread=completed.Timing.WorkerThreadId,phases=completed.Queue.Count,exactQueue=QueueSignature(completed.Queue)==QueueSignature(direct),exactResources=completed.Resources.All.SetEquals(context.Build(direct).All),preservedState=JsonUtility.ToJson(board.Checkpoint())==state,publishedPrefix=ReferenceEquals(completed.Queue[0],head)};report.cases.Add(row);
                            Need(row.workerThread>0&&row.workerThread!=row.callerThread,"Work did not run on a distinct actual managed thread.");Need(row.exactQueue&&row.exactResources&&row.preservedState&&row.publishedPrefix,"Worker changed clocks/resources/model/RNG or replaced the published head.");
                            if(hasRoll)foreach(string path in new[]{"HOTR_Turtle51/Turtle_Idle","HOTR_Turtle51/Turtle_Retracting","HOTR_Turtle51/Turtle_Shell"})Need(completed.Resources.All.Contains(path),"Turtle-bearing command preparation lost an approved pose texture.");
                            Need(!job.TryTake(out var again,out var repeated),"Actual worker result was consumed twice.");
                        }
                        if(hasRoll)turtleQualified=true;if(number<53||turtleQualified)break;
                    }
                    Need(turtleQualified,"The actual53 route must qualify a Turtle-bearing background swap; approved51/52 first commands must also carry their real rolls.");
                }
                Need(report.cases.Count>=5,"Require all four first commands and any later first Turtle-bearing swaps.");report.status="PASS_LEVEL54_APPROVED51_53_ACTUAL_WORKER";pass=true;Debug.Log(report.status+" checks="+report.checks);
            }catch(Exception e){report.status="FAIL_LEVEL54_APPROVED51_53_ACTUAL_WORKER";report.error=e.ToString();Debug.LogException(e);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(report,true));if(pass)RunTurtleMotionScan();else EditorApplication.Exit(1);
        }
    }
}
#endif
