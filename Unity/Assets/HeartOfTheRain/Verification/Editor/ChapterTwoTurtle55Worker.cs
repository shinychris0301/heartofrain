#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle55Verification
    {
        [Serializable] sealed class WorkerRow {
            public string fixture;
            public int level,seed,actionIndex,callerThread,workerThread,phases,turtleRolls;
            public bool reveal,createdActorSource,exactQueue,exactResources,preservedState,publishedPrefix;
        }
        [Serializable] sealed class WorkerReport {
            public string status="RUNNING",error="",sourceManifestSHA256,definitionSHA256;
            public string scope="Actual native managed PlaybackPreparationJob79 background work. Approved51-54 first/Turtle-bearing swaps, all three55 first/reveal/Turtle-bearing swaps and the same-match created-source component. Published-prefix/tail clocks/resources and complete model/RNG preservation; distinct from actual GameplayScreen/Android.";
            public int checks;public List<WorkerRow> cases=new List<WorkerRow>();
        }
        static string WorkerQueueSignature(IEnumerable<BoardStep> queue){
            var text=new StringBuilder();foreach(var step in queue)foreach(var t in Flatten(step)){
                text.Append(JsonUtility.ToJson(t.step));foreach(float f in new[]{t.start,t.lead,t.holdAt,t.holdFor})text.Append(f.ToString("R",CultureInfo.InvariantCulture));
            }return TextHash(text.ToString());
        }
        public static void RunSupport(){
            var report=new WorkerReport{sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level055DeviceReview/SourceManifest.json")),definitionSHA256=Hash(Draft(55))};
            string output=Path.Combine(ReviewRoot,"Worker");Directory.CreateDirectory(output);int code=1;
            void Need(bool value,string why){report.checks++;if(!value)throw new InvalidOperationException(why);}
            try{
                Need(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 required.");var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");Need(ui&&ui.boards,"Live command resource metadata missing.");
                foreach(int number in new[]{51,52,53,54,55}){
                    var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(number)));string relative=number==55?"Verification/Campaign/Chapter2Reference/Level55Review/Native/CurrentReplays.json":ApprovedRoutes(number);
                    var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,relative))).runs.Where(r=>number==55||r.seed==level.tileSeed).ToArray();
                    foreach(var route in routes){var board=new BoardModel(level,(uint)route.seed);bool firstQualified=false,rollQualified=false,revealQualified=false;
                        for(int action=0;action<route.actions.Length;action++){
                            Need(CampaignReplayRules.Apply(board,route.actions[action],out var turn,out string failure),failure);
                            bool hasRoll=turn.steps.Any(s=>s.turtleRoll!=null),hasReveal=turn.steps.Any(s=>s.removed.Any(r=>r.cause=="safe_open"));
                            if(route.actions[action].kind!="swap")continue;
                            bool selected=!firstQualified||!rollQualified&&hasRoll||number==55&&!revealQualified&&hasReveal;if(!selected)continue;
                            var raw=turn.steps.ToArray();Need(PlaybackPreparationJob79.TryCreatePureSwapPrefix(raw,out var head),"Selected actual swap has no eligible published prefix.");
                            string state=JsonUtility.ToJson(board.Checkpoint());var direct=BoardPlayback.Build(turn.steps,level);var geometry=PlaybackPreparationJob79.CaptureGeometry(level);
                            Need(geometry.id==level.id&&geometry.globalLevel==number&&geometry.turtleRollVersion==1&&geometry.chapterTwoReferenceVersion==1&&geometry.fallingEggs==level.fallingEggs&&geometry.activeCells.Length==level.activeCells.Length,"Detached geometry lost the reviewed level/flags/mask.");
                            var resources=new CommandResourcePreparation(ui.boards);using(var job=new PlaybackPreparationJob79(raw,geometry,head,resources,false,number*10000+route.seed+action)){
                                job.Start();var timer=System.Diagnostics.Stopwatch.StartNew();while(!job.IsCompleted&&timer.Elapsed.TotalSeconds<20)Thread.Sleep(1);
                                Need(job.IsCompleted,"Actual managed background worker timed out.");Need(job.TryTake(out var completed,out var error)&&completed!=null&&error==null,"Actual worker failed: "+error);
                                var row=new WorkerRow{fixture="Natural_"+route.seed,level=number,seed=route.seed,actionIndex=action,reveal=hasReveal,turtleRolls=turn.steps.Count(s=>s.turtleRoll!=null),callerThread=completed.Timing.CallerThreadId,workerThread=completed.Timing.WorkerThreadId,phases=completed.Queue.Count,
                                    exactQueue=WorkerQueueSignature(completed.Queue)==WorkerQueueSignature(direct),exactResources=completed.Resources.All.SetEquals(resources.Build(direct).All),preservedState=JsonUtility.ToJson(board.Checkpoint())==state,publishedPrefix=ReferenceEquals(completed.Queue[0],head)};report.cases.Add(row);
                                Need(row.workerThread>0&&row.workerThread!=row.callerThread,"Presentation work did not execute on a distinct managed thread.");Need(row.exactQueue&&row.exactResources&&row.preservedState&&row.publishedPrefix,"Worker changed clocks/resources/model/RNG or replaced the published prefix.");
                                if(hasRoll)foreach(string path in new[]{"HOTR_Turtle51/Turtle_Idle","HOTR_Turtle51/Turtle_Retracting","HOTR_Turtle51/Turtle_Shell"})Need(completed.Resources.All.Contains(path),"Turtle-bearing preparation lost an approved pose resource.");
                                Need(!job.TryTake(out var repeated,out var repeatedError),"The same actual worker result was consumed twice.");
                            }
                            firstQualified=true;rollQualified|=hasRoll;revealQualified|=hasReveal;if(firstQualified&&rollQualified&&(number!=55||revealQualified))break;
                        }
                        Need(firstQualified&&rollQualified&&(number!=55||revealQualified),"Each selected route needs its actual first/Turtle-bearing swap and55 fresh reveal swap.");
                    }
                }
                var born=JsonUtility.FromJson<Cases>(File.ReadAllText(Path.Combine(NativeOutput,"ComponentScenarios.json"))).cases.Single(c=>c.name=="RevealSameMatchActorContact");
                var bornLevel=JsonUtility.FromJson<LevelData>(born.definitionJson);var bornBoard=BoardModel.FromCheckpoint(bornLevel,JsonUtility.FromJson<BoardCheckpoint>(born.initialCheckpointJson));
                Need(CampaignReplayRules.Apply(bornBoard,born.route.actions.Single(),out var bornTurn,out string bornFailure),bornFailure);string bornState=JsonUtility.ToJson(bornBoard.Checkpoint());
                Need(PlaybackPreparationJob79.TryCreatePureSwapPrefix(bornTurn.steps.ToArray(),out var bornHead),"Born-source command needs its actual published swap prefix.");
                var bornGeometry=PlaybackPreparationJob79.CaptureGeometry(bornLevel);Need(bornGeometry.referenceVault==null&&bornGeometry.globalLevel==55&&bornGeometry.turtleRollVersion==1,"Created-source worker must succeed without a mutable referenceVault geometry definition.");
                var bornDirect=BoardPlayback.Build(bornTurn.steps,bornLevel);var bornResources=new CommandResourcePreparation(ui.boards);
                using(var job=new PlaybackPreparationJob79(bornTurn.steps.ToArray(),bornGeometry,bornHead,bornResources,false,555555)){
                    job.Start();var timer=System.Diagnostics.Stopwatch.StartNew();while(!job.IsCompleted&&timer.Elapsed.TotalSeconds<20)Thread.Sleep(1);Need(job.IsCompleted,"Born-source actual worker timed out.");
                    Need(job.TryTake(out var completed,out var error)&&completed!=null&&error==null,"Born-source actual worker failed: "+error);
                    var row=new WorkerRow{fixture=born.name,level=55,seed=born.seed,actionIndex=0,reveal=true,createdActorSource=true,turtleRolls=bornTurn.steps.Count(s=>s.turtleRoll!=null),callerThread=completed.Timing.CallerThreadId,workerThread=completed.Timing.WorkerThreadId,phases=completed.Queue.Count,
                        exactQueue=WorkerQueueSignature(completed.Queue)==WorkerQueueSignature(bornDirect),exactResources=completed.Resources.All.SetEquals(bornResources.Build(bornDirect).All),preservedState=JsonUtility.ToJson(bornBoard.Checkpoint())==bornState,publishedPrefix=ReferenceEquals(completed.Queue[0],bornHead)};report.cases.Add(row);
                    Need(row.workerThread>0&&row.workerThread!=row.callerThread&&row.exactQueue&&row.exactResources&&row.preservedState&&row.publishedPrefix,"Created-source worker changed its actual queue/resource/prefix/model/RNG contract.");
                    foreach(string path in new[]{"HOTR_Turtle51/Turtle_Idle","HOTR_Turtle51/Turtle_Retracting","HOTR_Turtle51/Turtle_Shell"})Need(completed.Resources.All.Contains(path),"Created-source worker omitted an approved Turtle pose resource.");
                    Need(!job.TryTake(out var repeated,out var repeatedError),"Created-source worker result was taken twice.");
                }
                Need(report.cases.Any(c=>c.createdActorSource)&&report.cases.Any(c=>c.level==55&&c.reveal)&&report.cases.Where(c=>c.level==55).Select(c=>c.seed).Distinct().Count()==3,"All three current55 seeds and the exact created-source command need actual worker coverage.");
                report.status="PASS_LEVEL55_AND_APPROVED51_54_ACTUAL_BACKGROUND_WORKER";code=0;Debug.Log(report.status+" checks="+report.checks);
            }catch(Exception error){report.status="FAIL_LEVEL55_AND_APPROVED51_54_ACTUAL_BACKGROUND_WORKER";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(code);
        }
    }
}
#endif
