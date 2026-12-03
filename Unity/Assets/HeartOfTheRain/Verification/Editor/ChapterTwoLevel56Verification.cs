#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoLevel56Verification {
        [Serializable] sealed class Binding {public string path,sha256;public long bytes;}
        [Serializable] sealed class Opening {public int seed,active,pieces,emeraldRoots,emeraldMembers,violets,gems,floorTargets,floorSeeds;public string fingerprint,checkpointSHA256;}
        [Serializable] sealed class RouteRow {public int level,seed,commands;public string status,finalFingerprint;}
        [Serializable] sealed class Birth {public int actionIndex,rawStepIndex,id,column,highestActive;public float fromY,toY;public bool crossesMaskGap;public float[] compiledSpawnTops;}
        [Serializable] sealed class FloorEvent {public int actionIndex,rawStepIndex,liveEmeraldsBefore,liveEmeraldsAfter,beforeGoal,afterGoal,changes;public string kind;public float firstTime;}
        [Serializable] sealed class Case {public string name,definitionJson,initialCheckpointJson;public CampaignReplay route;}
        [Serializable] sealed class Cases {public List<Case> cases;}
        [Serializable] sealed class QueuedRow {public int seed,actionIndex,itemId,actorId,priorTriggerOriginId;public string rollSourceId,triggerSourceId;public float priorTriggerTime;}
        [Serializable] sealed class QueuedPacket {public List<QueuedRow> records;}
        [Serializable] sealed class BaselineReport {
            public string status="RUNNING",error="",unity,definitionSHA256,approved55SourceManifestSHA256;
            public string scope="Untouched Level56 canonical Unity compile/model/checkpoint/RNG/rejected-input and retained-clear baseline, plus all fifteen approved51-55 routes and the55 born-source/queued-item regressions. Observed floor/birth diagnostics are not source-parity or actual-renderer acceptance. No production/data changes, Android or owner approval.";
            public int checks,approvedRoutes,approvedCommands,retained56Commands,bornSourceRegressions,queuedSourceRegressions;
            public List<Opening> openings=new List<Opening>();public List<RouteRow> routes=new List<RouteRow>();public List<Birth> births=new List<Birth>();public List<FloorEvent> floorEvents=new List<FloorEvent>();public List<Binding> inputs=new List<Binding>();
        }
        static BaselineReport baseline;
        static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
        static string Review=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level56Review");
        static string Draft(int n)=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L"+n.ToString("D3")+".json");
        static string Hash(string path){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
        static string TextHash(string text){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();}
        static void Need(bool ok,string why){baseline.checks++;if(!ok)throw new InvalidOperationException(why);}
        static void Bind(string path){if(baseline.inputs.Any(x=>x.path==path.Substring(Project.Length+1).Replace('\\','/')))return;baseline.inputs.Add(new Binding{path=path.Substring(Project.Length+1).Replace('\\','/'),sha256=Hash(path),bytes=new FileInfo(path).Length});}
        static int Goal(BoardSnapshot s,string family)=>s.goals.First(g=>g.family==family).count;
        static BoardModel Restore(LevelData level,BoardModel board){string state=JsonUtility.ToJson(board.Checkpoint());var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(state));Need(JsonUtility.ToJson(restored.Checkpoint())==state,"Exact settled checkpoint/IDs/RNG changed.");return restored;}
        static IEnumerable<BoardStep> Tracks(BoardStep s){yield return s;foreach(var t in s.playbackTracks??new List<PlaybackTrack>())foreach(var child in Tracks(t.step))yield return child;}
        static string Routes(int n)=>Path.Combine(Project,n==51?"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json":"Verification/Campaign/Chapter2Reference/Level"+n+"Review/Native/CurrentReplays.json");
        static void Opening56(LevelData level,int seed){
            var board=new BoardModel(level,(uint)seed);board.ValidateCampaignOpening();
            Need(board.Active.Count==80&&board.Pieces.Count==80&&board.Moves==26&&board.Turn==0,"Untouched56 mask/occupancy/budget changed.");
            var roots=board.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).OrderBy(p=>p.x).ToArray();
            Need(roots.Length==8&&roots.Select(p=>p.hp).SequenceEqual(new[]{2,3,4,5,6,7,8,9})&&roots.All(p=>p.color==3&&p.coverHP==2&&p.y==0),"Retained56 eight purple two-casing pillar lengths changed.");
            foreach(var root in roots){var members=board.Pieces.Values.Where(p=>p.ownerId==root.id).ToArray();Need(members.Length==root.hp&&members.All(p=>p.hp==root.hp&&p.coverHP==2&&p.color==3&&p.x==root.x)&&members.Select(p=>p.y).OrderBy(y=>y).SequenceEqual(Enumerable.Range(0,root.hp)),"Emerald alias footprint/shared stage changed.");}
            Need(board.Pieces.Values.Count(p=>p.family=="violet"&&p.hp==2)==26&&board.Pieces.Values.Count(p=>p.family=="gem")==10&&!board.Pieces.Values.Any(p=>p.family=="millcart"||p.family=="power"||p.family=="safe"||p.family=="referencevault"),"Untouched56 flowers/ordinary pieces or absent actor/power families changed.");
            Need(board.Goals["emerald"]==8&&board.Goals["violet"]==26&&board.Goals["floor"]==74&&board.CoveredFloor.Count==6,"Untouched56 objective/seed-floor counts changed.");
            var seedCells=new HashSet<int>(from x in new[]{6,7,8} from y in new[]{0,1} select y*level.columns+x);Need(seedCells.SetEquals(board.CoveredFloor),"Six authored floor-seed positions changed.");
            board=Restore(level,board);string before=JsonUtility.ToJson(board.Checkpoint());
            Need(!board.Swap(0,10,1,10).accepted&&JsonUtility.ToJson(board.Checkpoint())==before,"Same-Leaf rejection changed full checkpoint/RNG/cost.");
            Need(!board.Swap(0,0,1,0).accepted&&JsonUtility.ToJson(board.Checkpoint())==before,"Void-cell rejection changed full checkpoint/RNG/cost.");
            baseline.openings.Add(new Opening{seed=seed,active=board.Active.Count,pieces=board.Pieces.Count,emeraldRoots=roots.Length,emeraldMembers=roots.Sum(p=>p.hp),violets=26,gems=10,floorTargets=74,floorSeeds=6,fingerprint=CampaignReplayRules.Fingerprint(board),checkpointSHA256=TextHash(before)});
        }
        static void Diagnostics56(LevelData level,TurnResult turn,List<BoardStep> queue,int action){
            for(int i=0;i<turn.steps.Count;i++){
                var s=turn.steps[i];if(s.floorChanges.Count>0)baseline.floorEvents.Add(new FloorEvent{actionIndex=action,rawStepIndex=i,kind=s.kind,liveEmeraldsBefore=s.before.pieces.Count(p=>p.family=="emerald"&&p.IsAnchor),liveEmeraldsAfter=s.after.pieces.Count(p=>p.family=="emerald"&&p.IsAnchor),beforeGoal=Goal(s.before,"floor"),afterGoal=Goal(s.after,"floor"),changes=s.floorChanges.Count,firstTime=s.floorChanges.Min(c=>c.time)});
                foreach(var m in s.motion.Where(m=>m.spawned)){
                    int x=(int)m.fromX,top=level.activeCells.Where(c=>c.x==x).Max(c=>c.y);bool gap=false;for(int y=(int)m.toY+1;y<=top;y++)if(!level.activeCells.Any(c=>c.x==x&&c.y==y))gap=true;
                    baseline.births.Add(new Birth{actionIndex=action,rawStepIndex=i,id=m.id,column=x,highestActive=top,fromY=m.fromY,toY=m.toY,crossesMaskGap=gap,compiledSpawnTops=queue.SelectMany(Tracks).SelectMany(t=>t.motion).Where(q=>q.id==m.id&&q.spawned).Select(q=>(float)q.spawnTop).Distinct().ToArray()});
                }
            }
        }
        static void Replay(LevelData level,CampaignReplay route,bool approved,QueuedPacket queued=null,BoardCheckpoint checkpoint=null){
            var board=checkpoint==null?new BoardModel(level,(uint)route.seed):BoardModel.FromCheckpoint(level,checkpoint);if(checkpoint==null)board.ValidateCampaignOpening();
            for(int index=0;index<route.actions.Length;index++){
                board=Restore(level,board);Need(CampaignReplayRules.Fingerprint(board)==route.actions[index].before,"Frozen route opening changed.");Need(CampaignReplayRules.Apply(board,route.actions[index],out var turn,out string error),error);Need(CampaignReplayRules.Fingerprint(board)==route.actions[index].after,"Frozen route terminal fingerprint changed.");board.Validate();string state=JsonUtility.ToJson(board.Checkpoint());
                var queue=BoardPlayback.Build(turn.steps,level);Need(queue.Count>0&&JsonUtility.ToJson(board.Checkpoint())==state,"Actual compiler changed model/checkpoint/RNG or returned no phases.");
                if(level.globalLevel==56){Need(!turn.steps.Any(s=>s.turtleRoll!=null),"No Turtle timeline is authorized for56.");File.WriteAllText(Path.Combine(Review,"Baseline","RawTurns","Retained56_A"+index+".json"),JsonUtility.ToJson(turn,true));Diagnostics56(level,turn,queue,index);baseline.retained56Commands++;}
                if(approved){baseline.approvedCommands++;if(level.globalLevel==55&&queued!=null)foreach(var e in queued.records.Where(e=>e.seed==route.seed&&e.actionIndex==index)){
                    var raw=turn.steps.Single(s=>s.powerActivationId==e.triggerSourceId&&s.powerSourceSnapshot?.id==e.itemId);Need(raw.triggerOriginId==e.priorTriggerOriginId&&Math.Abs(raw.triggerTime-e.priorTriggerTime)<.0002f&&raw.turtlePowerTrigger!=null&&raw.turtlePowerTrigger.alreadyQueued,"Approved55 queued origin/time/source ownership changed.");baseline.queuedSourceRegressions++;}
                }
                if(checkpoint!=null){var born=turn.steps.Single(s=>s.kind=="match"&&s.created.Any(p=>p.family=="millcart"&&p.id==94));Need(!born.before.pieces.Any(p=>p.id==94)&&born.created.Count(p=>p.id==94&&p.family=="millcart")==1&&turn.steps.Any(s=>s.turtleRoll?.actorId==94&&s.turtleRoll.sourceId=="turn_1_match_1"),"Approved55 same-match born-source regression changed.");baseline.bornSourceRegressions++;}
            }
            Restore(level,board);Need(board.Status==route.expectedStatus,"Frozen route terminal status changed.");if(checkpoint==null)Need(board.Status=="Won"&&board.Goals.Values.All(n=>n==0),"Approved/retained route failed to clear.");
            baseline.routes.Add(new RouteRow{level=level.globalLevel,seed=route.seed,commands=route.actions.Length,status=board.Status,finalFingerprint=CampaignReplayRules.Fingerprint(board)});if(approved)baseline.approvedRoutes++;
        }
        public static void RunBaseline(){
            string output=Path.Combine(Review,"Baseline");Directory.CreateDirectory(Path.Combine(output,"RawTurns"));baseline=new BaselineReport{unity=Application.unityVersion,definitionSHA256=Hash(Draft(56)),approved55SourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level055DeviceReview/SourceManifest.json"))};int code=1;
            try{
                Need(Application.unityVersion=="2022.3.62f3","Canonical Unity2022 required.");Need(baseline.definitionSHA256=="7ebf59be456ed020527672daf522bdb6c72b0713bb2e5f986d32c14ca49d56a2"&&Hash(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L056.json"))==baseline.definitionSHA256,"Untouched56 live/draft bytes changed before baseline.");
                Need(baseline.approved55SourceManifestSHA256=="9277c9af5b8ce31fb76b2c37ca8e2b67f97d7735723885c25cf471db486f3993","Approved55 source cohort changed before baseline.");
                Bind(Draft(56));Bind(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L056.json"));Bind(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level055DeviceReview/SourceManifest.json"));
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(56)));Need(level.globalLevel==56&&level.turtleRollVersion==0&&level.columns==9&&level.rows==11&&level.movesProposal==26&&level.emeraldSleeveLayers==2&&level.floorTransportVersion==3&&level.flowerGrassBeds,"Untouched56 scope changed.");foreach(int seed in new[]{67432,167451,267465})Opening56(level,seed);
                string retained=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/CheckedReplays.json");Bind(retained);Replay(level,JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(retained)).runs.Single(r=>r.level==56),false);
                string supplement=Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level55Review/QueuedMetadataSupplement/QueuedMetadata.json");Bind(supplement);var queued=JsonUtility.FromJson<QueuedPacket>(File.ReadAllText(supplement));
                foreach(int n in new[]{51,52,53,54,55}){Bind(Draft(n));Bind(Routes(n));var definition=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(n)));foreach(var route in JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Routes(n))).runs)Replay(definition,route,true,queued);}
                string components=Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level55Review/Native/ComponentScenarios.json");Bind(components);var born=JsonUtility.FromJson<Cases>(File.ReadAllText(components)).cases.Single(c=>c.name=="RevealSameMatchActorContact");Replay(JsonUtility.FromJson<LevelData>(born.definitionJson),born.route,false,null,JsonUtility.FromJson<BoardCheckpoint>(born.initialCheckpointJson));
                // Doc 486: re-recorded approved51-55 routes total 100 commands (was 101).
                Need(baseline.approvedRoutes==15&&baseline.approvedCommands==100&&baseline.queuedSourceRegressions==2&&baseline.bornSourceRegressions==1&&baseline.retained56Commands==20,"Complete approved51-55/born/queued/retained56 baseline counts required.");foreach(var input in baseline.inputs)Need(Hash(Path.Combine(Project,input.path))==input.sha256,"Frozen baseline input mutated.");
                baseline.status="PASS_LEVEL56_UNTOUCHED_AND_APPROVED51_55_BASELINE";code=0;
            }catch(Exception error){baseline.status="FAIL_LEVEL56_UNTOUCHED_AND_APPROVED51_55_BASELINE";baseline.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(output,"Verification.json"),JsonUtility.ToJson(baseline,true));Debug.Log(baseline.status+" checks="+baseline.checks);EditorApplication.Exit(code);
        }
    }
}
#endif
