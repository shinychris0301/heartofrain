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

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoLevel56Verification {
        [Serializable] sealed class Worker56Row {public string fixture;public int seed,actionIndex,callerThread,workerThread,phases,detachedReferenceVersion;public bool first,emeraldDamage,floorChange,gapBirth,exactQueue,exactResources,preservedModelRng,publishedPrefix;}
        [Serializable] sealed class Worker56Report {
            public string status="RUNNING",error="",definitionSHA256,sourceManifestSHA256;
            public string scope="Actual native managed PlaybackPreparationJob79 execution for eligible normal pure-swap prefixes in all three current56 routes and focused components. Full prepared timeline/resource/state equality is separate from actual GPU, SpriteRenderer or Android proof. Tap-only sources use the existing synchronous caller and are not fabricated worker jobs.";
            public int checks;public List<Worker56Row> cases=new List<Worker56Row>();public List<string> synchronousComponents=new List<string>();
        }
        static string Queue56Signature(IEnumerable<BoardStep> queue){var text=new StringBuilder();foreach(var s in queue)foreach(var t in CurrentTracks(s)){text.Append(JsonUtility.ToJson(t.step));foreach(float f in new[]{t.start,t.lead,t.holdAt,t.holdFor})text.Append(f.ToString("R",CultureInfo.InvariantCulture));}return TextHash(text.ToString());}
        public static void RunSupport(){
            string output=Path.Combine(Review,"Worker");Directory.CreateDirectory(output);var report=new Worker56Report{definitionSHA256=Hash(Draft(56)),sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level056DeviceReview/SourceManifest.json"))};int exit=1;
            void Check(bool yes,string why){report.checks++;if(!yes)throw new InvalidOperationException(why);}
            try{
                Check(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 required.");var ui=AssetDatabase.LoadAssetAtPath<GameplayUIAssets>("Assets/HeartOfTheRain/M48/M48GameplayUIAssets.asset");Check(ui&&ui.boards,"Actual command resource metadata is required.");
                var cases=JsonUtility.FromJson<CurrentCases>(File.ReadAllText(Path.Combine(Native56,"Coverage.json"))).cases.Concat(JsonUtility.FromJson<CurrentCases>(File.ReadAllText(Path.Combine(Native56,"ComponentScenarios.json"))).cases).ToArray();
                var selected=JsonUtility.FromJson<MotionPacket56>(File.ReadAllText(Path.Combine(Native56,"MotionCoverage.json")));
                foreach(var c in cases){
                    var level=JsonUtility.FromJson<LevelData>(c.component?c.definitionJson:File.ReadAllText(Draft(56)));var board=string.IsNullOrEmpty(c.initialCheckpointJson)?new BoardModel(level,(uint)c.seed):BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson));bool first=false,emerald=false,floor=false,freeGap=false;
                    for(int action=0;action<c.route.actions.Length;action++){
                        Check(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].before,"Worker case must own its exact native opening.");Check(CampaignReplayRules.Apply(board,c.route.actions[action],out var turn,out string why),why);Check(CampaignReplayRules.Fingerprint(board)==c.route.actions[action].after,"Worker case terminal differs from native.");
                        bool hits=turn.steps.Any(s=>s.damage.Any(d=>d.family=="emerald")),paints=turn.steps.Any(s=>s.floorChanges.Count>0),gap=turn.steps.SelectMany(s=>s.motion).Any(m=>m.spawned&&Enumerable.Range((int)m.toY+1,Math.Max(0,level.activeCells.Where(p=>p.x==m.fromX).Max(p=>p.y)-(int)m.toY)).Any(y=>!board.Inside((int)m.fromX,y)));
                        if(c.route.actions[action].kind!="swap"){if(c.component)report.synchronousComponents.Add(c.name);continue;}
                        bool selectedFreeGap=selected.cases.Single(m=>m.name==c.name).birthExpectations.Any(m=>m.actionIndex==action&&m.crossesMaskGap&&m.upperEntryBeforeOwnerId==0);
                        if(first&&!c.component&&(!hits||emerald)&&(!paints||floor)&&!selectedFreeGap)continue;
                        var raw=turn.steps.ToArray();Check(PlaybackPreparationJob79.TryCreatePureSwapPrefix(raw,out var head),"A selected real swap must publish an eligible prefix.");string state=JsonUtility.ToJson(board.Checkpoint());var direct=BoardPlayback.Build(turn.steps,level);var geometry=PlaybackPreparationJob79.CaptureGeometry(level);
                        Check(geometry.globalLevel==56&&geometry.chapterTwoReferenceVersion==1&&geometry.id==null&&geometry.turtleRollVersion==0&&geometry.columns==9&&geometry.rows==11&&geometry.activeCells.Length==80,"Detached56 geometry must preserve its reference clip opt-in/mask and avoid a Turtle flag.");
                        var resources=new CommandResourcePreparation(ui.boards);using(var job=new PlaybackPreparationJob79(raw,geometry,head,resources,false,560000+c.seed+action)){
                            job.Start();var timer=System.Diagnostics.Stopwatch.StartNew();while(!job.IsCompleted&&timer.Elapsed.TotalSeconds<20)Thread.Sleep(1);Check(job.IsCompleted,"Actual56 background preparation timed out.");Check(job.TryTake(out var completed,out var error)&&completed!=null&&error==null,"Actual56 worker failed: "+error);
                            var row=new Worker56Row{fixture=c.name,seed=c.seed,actionIndex=action,callerThread=completed.Timing.CallerThreadId,workerThread=completed.Timing.WorkerThreadId,phases=completed.Queue.Count,detachedReferenceVersion=geometry.chapterTwoReferenceVersion,first=!first,emeraldDamage=hits,floorChange=paints,gapBirth=gap,exactQueue=Queue56Signature(completed.Queue)==Queue56Signature(direct),exactResources=completed.Resources.All.SetEquals(resources.Build(direct).All),preservedModelRng=JsonUtility.ToJson(board.Checkpoint())==state,publishedPrefix=ReferenceEquals(completed.Queue[0],head)};report.cases.Add(row);
                            Check(row.workerThread>0&&row.workerThread!=row.callerThread,"Preparation must use a distinct actual managed thread.");Check(row.exactQueue&&row.exactResources&&row.preservedModelRng&&row.publishedPrefix,"Worker changed the full native queue/resource/published prefix or model/RNG.");Check(!job.TryTake(out _,out _),"An actual worker result must be consumed once.");
                        }
                        first=true;emerald|=hits;floor|=paints;freeGap|=selectedFreeGap;if(!c.component&&first&&emerald&&floor&&freeGap)break;
                    }
                    if(!c.component)Check(first&&emerald&&floor&&freeGap,"Each current natural seed needs real first, Emerald, floor and selected free-upper-entry gap-birth swap preparation.");
                }
                Check(report.cases.Where(c=>c.fixture.StartsWith("Natural_")).Select(c=>c.seed).Distinct().Count()==3&&report.cases.Any(c=>c.emeraldDamage)&&report.cases.Any(c=>c.floorChange),"All three natural routes and their actual stage/floor work must be covered.");report.status="PASS_LEVEL56_ACTUAL_BACKGROUND_WORKER";exit=0;
            }catch(Exception error){report.status="FAIL_LEVEL56_ACTUAL_BACKGROUND_WORKER";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
