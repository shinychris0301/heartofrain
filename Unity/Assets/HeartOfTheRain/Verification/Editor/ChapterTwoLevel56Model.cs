#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
    public static partial class ChapterTwoLevel56Verification {
        [Serializable] public sealed class CurrentCase {
            public string name,caseType="natural",definitionJson,definitionSHA256,initialCheckpointJson,initialCheckpointSHA256,videoRole="natural_stages";
            public bool component,recordVideo=true;public int seed;public CampaignReplay route;
        }
        [Serializable] public sealed class CurrentCases {public int version=1,level=56;public string definitionSHA256;public List<CurrentCase> cases=new List<CurrentCase>();}
        [Serializable] public sealed class StageSource {
            public string fixture,kind,planSHA256,beforeSHA256,afterSHA256,eventSHA256,clockConvention="whole_turn";
            public int seed,actionIndex,rawStepIndex,sourceOriginId,powerKind=-1,triggerOriginId,phaseIndex;
            public float triggerTime,phasePrefix,trackStart,lead,holdAt,holdFor;
        }
        [Serializable] public sealed class StageDamage {
            public string family,activation;public int sourceIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP;public float localTime,contactGlobal;
        }
        [Serializable] public sealed class StageFloor {
            public int sourceIndex,rawStepIndex,rawFloorIndex,x,y;public float localTime,contactGlobal;public bool earliestForCell;
        }
        [Serializable] public sealed class StagePacket {
            public int version=1,level=56;public string definitionSHA256,sourceManifestSHA256;
            public string scope="Complete ordered emerald/violet and floor-change raw facts, exact immutable source signatures and actual compiled whole-turn owners. No per-credit actual-renderer visibility or Android acceptance claim.";
            public string[] declaredCases;public List<StageSource> sources=new List<StageSource>();public List<StageDamage> damageFacts=new List<StageDamage>();public List<StageFloor> floorFacts=new List<StageFloor>();
        }
        [Serializable] sealed class EventSignature {public List<Damage> damage;public List<Removed> removed;public List<FloorCover> floorChanges;public List<Piece> created;public List<GoalCollection> collections;}
        [Serializable] sealed class CurrentAction {public int index,moves,emeralds,violets,floor;public string before,after,checkpointSHA256;}
        [Serializable] sealed class CurrentRoute {public int seed,commands,movesLeft;public string status;public List<CurrentAction> actions=new List<CurrentAction>();}
        [Serializable] sealed class FirstAction56 {
            public string status="PASS_MODEL_FIRST_ACTION_METADATA",scope="Actual current native model first action; OS/pixel/renderer/RNG observations remain separate.",definitionSHA256,sourceManifestSHA256,kind,before,after,currentReplaysSHA256,rawTurnSHA256,nativeReportSHA256;
            public string currentReplaysPath="Verification/Campaign/Chapter2Reference/Level56Review/Native/CurrentReplays.json",rawTurnPath="Verification/Campaign/Chapter2Reference/Level56Review/Native/RawTurns/Natural_67432_A0.json",nativeReportPath="Verification/Campaign/Chapter2Reference/Level56Review/Native/Verification.json";
            public int level=56,seed=67432,ax,ay,bx,by,turn,moves,emeralds,violets,floor,coveredFloor,worldEmeraldRoots,emeraldMemberCells,sleevedEmeraldRoots,sleeveLayersRemaining,flowerCells,grassCells,regulars,powers;
        }
        [Serializable] sealed class CurrentReport {
            public string status="RUNNING",error="",unity,definitionSHA256,sourceManifestSHA256;
            public string scope="Actual canonical Unity56 unaided natural replays, source-stage contracts and exact checkpoint/RNG proof after the evidence-backed Heart2 correction. Search uses refill lookahead and is not human-balance evidence. No new runtime/art change, actual renderer, Android or owner approval claim.";
            public int checks,emeraldDamageFacts,violetDamageFacts,floorFacts;public List<CurrentRoute> routes=new List<CurrentRoute>();public List<string> diagnostics=new List<string>();
        }
        sealed class CurrentTrack {public BoardStep step;public float start,lead,holdAt,holdFor;}
        sealed class CurrentOwner {public CurrentTrack track;public int phase;public float prefix;}
        static CurrentReport currentReport;static CurrentCases currentCases;static StagePacket stage;static FirstAction56 firstAction56;
        static string Native56=>Path.Combine(Review,"Native");
        static void Require(bool ok,string why){currentReport.checks++;if(!ok)throw new InvalidOperationException(why);}
        static IEnumerable<CurrentTrack> CurrentTracks(BoardStep s,float at=0,float lead=0,float holdAt=0,float holdFor=0){
            yield return new CurrentTrack{step=s,start=at,lead=lead,holdAt=holdAt,holdFor=holdFor};
            foreach(var t in s.playbackTracks??new List<PlaybackTrack>())foreach(var child in CurrentTracks(t.step,at+BoardPlayback.ClockTime(t.start,lead,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return child;
        }
        static CurrentOwner CurrentSourceOwner(IList<BoardStep> queue,BoardStep raw){
            var owners=new List<CurrentOwner>();float prefix=0;
            for(int i=0;i<queue.Count;i++){foreach(var t in CurrentTracks(queue[i]).Where(t=>ReferenceEquals(t.step,raw)))owners.Add(new CurrentOwner{track=t,phase=i,prefix=prefix});prefix+=queue[i].duration;}
            if(owners.Count==0){prefix=0;for(int i=0;i<queue.Count;i++){foreach(var t in CurrentTracks(queue[i]).Where(t=>t.step.kind==raw.kind&&ReferenceEquals(t.step.before,raw.before)&&ReferenceEquals(t.step.after,raw.after)&&ReferenceEquals(t.step.damage,raw.damage)))owners.Add(new CurrentOwner{track=t,phase=i,prefix=prefix});prefix+=queue[i].duration;}}
            Require(owners.Count==1,"Every raw stage source needs one unique exact prepared owner: "+raw.kind);return owners.Single();
        }
        static string Signature(BoardStep s)=>TextHash(JsonUtility.ToJson(new EventSignature{damage=s.damage,removed=s.removed,floorChanges=s.floorChanges,created=s.created,collections=s.collections}));
        static void ValidateStageChain(BoardStep raw){
            var hits=raw.damage.Where(d=>d.family=="emerald"||d.family=="violet").ToArray();Require(hits.Select(d=>d.id+"/"+d.activation).Distinct().Count()==hits.Length,"Exact activation/root aliases must dedupe once.");
            foreach(var group in hits.GroupBy(d=>d.id)){
                var before=raw.before.pieces.Single(p=>p.id==group.Key&&p.IsAnchor);int hp=before.hp,cover=before.coverHP;string family=before.family;
                foreach(var d in group){Require(d.family==family&&d.beforeHP==hp&&d.beforeCoverHP==cover,"Ordered root height/casing chain differs.");if(family=="emerald"&&cover>0)Require(d.afterHP==hp&&d.afterCoverHP==cover-1,"A casing contact must remove one sleeve without shortening.");else Require(d.afterHP==hp-1&&d.afterCoverHP==0,"A bare root/flower contact must remove one height/HP unit.");hp=d.afterHP;cover=d.afterCoverHP;}
                var after=raw.after.pieces.SingleOrDefault(p=>p.id==group.Key);Require(hp==0?after==null:after!=null&&after.hp==hp&&after.coverHP==cover,"Only final same-step root state may be compared with the final snapshot.");
                if(family=="emerald"){
                    var members=raw.after.pieces.Where(p=>p.ownerId==group.Key).ToArray();Require(members.Length==hp&&members.All(p=>p.family==family&&p.hp==hp&&p.coverHP==cover&&p.color==3&&p.x==before.x)&&members.Select(p=>p.y).OrderBy(y=>y).SequenceEqual(Enumerable.Range(before.y,hp)),"Final Emerald footprint/shared stage must shorten at its upper end or retire completely.");
                }
            }
        }
        static void RecordStages(CurrentCase c,TurnResult turn,IList<BoardStep> queue,int action){
            for(int i=0;i<turn.steps.Count;i++){
                var raw=turn.steps[i];ValidateStageChain(raw);if(!raw.damage.Any(d=>d.family=="emerald"||d.family=="violet")&&raw.floorChanges.Count==0)continue;
                var owner=CurrentSourceOwner(queue,raw);int index=stage.sources.Count;var plan=raw.powerPlan;var origin=plan==null?null:raw.before.pieces.SingleOrDefault(p=>p.x==plan.originX&&p.y==plan.originY&&p.family=="power");
                var source=new StageSource{fixture=c.name,seed=c.seed,actionIndex=action,rawStepIndex=i,kind=raw.kind,sourceOriginId=origin?.id??0,powerKind=plan?.kind??-1,triggerOriginId=raw.triggerOriginId,triggerTime=raw.triggerTime,beforeSHA256=TextHash(JsonUtility.ToJson(raw.before)),afterSHA256=TextHash(JsonUtility.ToJson(raw.after)),planSHA256=plan==null?"":TextHash(JsonUtility.ToJson(plan)),eventSHA256=Signature(raw),phaseIndex=owner.phase,phasePrefix=owner.prefix,trackStart=owner.prefix+owner.track.start,lead=owner.track.lead,holdAt=owner.track.holdAt,holdFor=owner.track.holdFor};
                Require(Signature(owner.track.step)==source.eventSHA256,"Compiled stage owner changed ordered immutable event tables.");stage.sources.Add(source);
                for(int d=0;d<raw.damage.Count;d++){var hit=raw.damage[d];if(hit.family!="emerald"&&hit.family!="violet")continue;stage.damageFacts.Add(new StageDamage{sourceIndex=index,rawStepIndex=i,rawDamageIndex=d,rootId=hit.id,x=hit.x,y=hit.y,family=hit.family,activation=hit.activation,beforeHP=hit.beforeHP,afterHP=hit.afterHP,beforeCoverHP=hit.beforeCoverHP,afterCoverHP=hit.afterCoverHP,localTime=hit.time,contactGlobal=source.trackStart+BoardPlayback.ClockTime(hit.time,source.lead,source.holdAt,source.holdFor)});}
                for(int f=0;f<raw.floorChanges.Count;f++){var cell=raw.floorChanges[f];stage.floorFacts.Add(new StageFloor{sourceIndex=index,rawStepIndex=i,rawFloorIndex=f,x=cell.x,y=cell.y,localTime=cell.time,contactGlobal=source.trackStart+BoardPlayback.ClockTime(cell.time,source.lead,source.holdAt,source.holdFor)});}
            }
            foreach(var cells in stage.floorFacts.Where(f=>stage.sources[f.sourceIndex].fixture==c.name&&stage.sources[f.sourceIndex].actionIndex==action).GroupBy(f=>f.x+","+f.y))cells.OrderBy(f=>f.contactGlobal).First().earliestForCell=true;
        }
        static void CurrentNatural(LevelData level,int seed){
            Debug.Log("LEVEL56_ROUTE_SEARCH "+seed);var route=ChapterTwoReferenceSolver.FindVerifiedRoute(level,seed,60000,out string diagnostic);currentReport.diagnostics.Add(diagnostic);File.WriteAllText(Path.Combine(Native56,"Search_"+seed+".json"),diagnostic);Require(route!=null,"No qualified current56 route: "+diagnostic);
            var c=new CurrentCase{name="Natural_"+seed,seed=seed,route=route};var board=new BoardModel(level,(uint)seed);var ledger=new CurrentRoute{seed=seed};int startDamage=stage.damageFacts.Count,startFloor=stage.floorFacts.Count;
            board.ValidateCampaignOpening();
            for(int i=0;i<route.actions.Length;i++){
                string opening=JsonUtility.ToJson(board.Checkpoint());board=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(opening));Require(JsonUtility.ToJson(board.Checkpoint())==opening,"Current exact checkpoint/IDs/RNG restore changed.");Require(CampaignReplayRules.Fingerprint(board)==route.actions[i].before,"Current replay opening differs.");
                Require(CampaignReplayRules.Apply(board,route.actions[i],out var turn,out string error),error);board.Validate();Require(CampaignReplayRules.Fingerprint(board)==route.actions[i].after,"Current action terminal fingerprint differs.");string raw=JsonUtility.ToJson(turn,true),state=JsonUtility.ToJson(board.Checkpoint());File.WriteAllText(Path.Combine(Native56,"RawTurns",c.name+"_A"+i+".json"),raw);
                var queue=BoardPlayback.Build(turn.steps,level);Require(queue.Count>0&&JsonUtility.ToJson(board.Checkpoint())==state,"Compiled current queue changed settled state/RNG.");Require(!turn.steps.Any(s=>s.turtleRoll!=null||!string.IsNullOrEmpty(s.powerActivationId)),"Level56 must not acquire Turtle-only power annotations.");RecordStages(c,turn,queue,i);
                Require(board.Goals["emerald"]==board.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor)&&board.Goals["violet"]==board.Pieces.Values.Count(p=>p.family=="violet")&&board.Goals["floor"]==board.Active.Count-board.CoveredFloor.Count,"Current world/root/floor objective conservation failed.");
                ledger.actions.Add(new CurrentAction{index=i,moves=board.Moves,emeralds=board.Goals["emerald"],violets=board.Goals["violet"],floor=board.Goals["floor"],before=route.actions[i].before,after=CampaignReplayRules.Fingerprint(board),checkpointSHA256=TextHash(state)});
                if(seed==67432&&i==0){var move=route.actions[i];var roots=board.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).ToArray();firstAction56=new FirstAction56{definitionSHA256=currentReport.definitionSHA256,sourceManifestSHA256=currentReport.sourceManifestSHA256,kind=move.kind,ax=move.ax,ay=move.ay,bx=move.bx,by=move.by,before=move.before,after=move.after,turn=board.Turn,moves=board.Moves,emeralds=board.Goals["emerald"],violets=board.Goals["violet"],floor=board.Goals["floor"],coveredFloor=board.CoveredFloor.Count,worldEmeraldRoots=roots.Length,emeraldMemberCells=board.Pieces.Values.Count(p=>p.family=="emerald"),sleevedEmeraldRoots=roots.Count(p=>p.coverHP>0),sleeveLayersRemaining=roots.Sum(p=>p.coverHP),flowerCells=board.Pieces.Values.Count(p=>p.family=="violet"&&p.hp==2),grassCells=board.Pieces.Values.Count(p=>p.family=="violet"&&p.hp==1),regulars=board.Pieces.Values.Count(p=>p.family=="gem"),powers=board.Pieces.Values.Count(p=>p.family=="power")};}
            }
            Require(board.Status=="Won"&&board.Goals.Values.All(x=>x==0),"Current route must clear all three goals within26 moves.");var damage=stage.damageFacts.Skip(startDamage).ToArray();var floor=stage.floorFacts.Skip(startFloor).ToArray();Require(damage.Count(d=>d.family=="emerald")==60&&damage.Count(d=>d.family=="violet")==52,"All eight2-casing/44-height pillars and26two-stage flowers must be resolved exactly.");Require(floor.Length==74&&floor.Select(f=>f.x+","+f.y).Distinct().Count()==74,"Exactly74 new source-bound floor cells must complete the retained6-cell seed region.");
            ledger.commands=route.actions.Length;ledger.movesLeft=board.Moves;ledger.status=board.Status;currentReport.routes.Add(ledger);currentCases.cases.Add(c);Debug.Log("LEVEL56_ROUTE seed="+seed+" commands="+route.actions.Length);
        }
        public static void RunModel(){
            Directory.CreateDirectory(Path.Combine(Native56,"RawTurns"));currentReport=new CurrentReport{unity=Application.unityVersion,definitionSHA256=Hash(Draft(56)),sourceManifestSHA256=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level056DeviceReview/SourceManifest.json"))};currentCases=new CurrentCases{definitionSHA256=currentReport.definitionSHA256};stage=new StagePacket{definitionSHA256=currentReport.definitionSHA256,sourceManifestSHA256=currentReport.sourceManifestSHA256};int exit=1;
            try{
                Require(Application.unityVersion=="2022.3.62f3"&&currentReport.sourceManifestSHA256=="bbc2896aa80c4347479a7c8008294f7540231a453acd81e3125e150bef2e8760","Current source146/canonical engine epoch changed.");Require(currentReport.definitionSHA256=="e9b506fe5e24bb7ca5ca6f92848a3801a6fa882ee4d12a98f2a488a9b024a474"&&Hash(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L056.json"))==currentReport.definitionSHA256,"Corrected live/draft56 differs from source-recovered definition.");
                var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(56)));Require(level.globalLevel==56&&level.turtleRollVersion==0&&level.initialTiles.Single(t=>t.x==0&&t.y==8).color==2,"No broad Turtle flag or inferred opening color is authorized.");foreach(int seed in new[]{67432,167451,267465})CurrentNatural(level,seed);
                currentReport.status="PASS_LEVEL56_CURRENT_NATURAL_MODEL_AND_STAGE_SOURCES";exit=0;
            }catch(Exception error){currentReport.status="FAIL_LEVEL56_CURRENT_NATURAL_MODEL_AND_STAGE_SOURCES";currentReport.error=error.ToString();Debug.LogException(error);}
            stage.declaredCases=currentCases.cases.Select(c=>c.name).ToArray();currentReport.emeraldDamageFacts=stage.damageFacts.Count(d=>d.family=="emerald");currentReport.violetDamageFacts=stage.damageFacts.Count(d=>d.family=="violet");currentReport.floorFacts=stage.floorFacts.Count;
            foreach(var row in new[]{("Verification.json",JsonUtility.ToJson(currentReport,true)),("Coverage.json",JsonUtility.ToJson(currentCases,true)),("StageCoverage.json",JsonUtility.ToJson(stage,true)),("CurrentReplays.json",JsonUtility.ToJson(new CampaignReplaySet{milestone="Current source-corrected Level56",scope="Authored56 and both configured retries, retained26move budget/mask/obstacles/seeds, no tools/starters/events or extra moves.",runs=currentCases.cases.Select(c=>c.route).ToArray()},true))})File.WriteAllText(Path.Combine(Native56,row.Item1),row.Item2);
            if(exit==0&&firstAction56!=null){firstAction56.currentReplaysSHA256=Hash(Path.Combine(Project,firstAction56.currentReplaysPath));firstAction56.rawTurnSHA256=Hash(Path.Combine(Project,firstAction56.rawTurnPath));firstAction56.nativeReportSHA256=Hash(Path.Combine(Project,firstAction56.nativeReportPath));File.WriteAllText(Path.Combine(Native56,"FirstActionAudit.json"),JsonUtility.ToJson(firstAction56,true));}
            Debug.Log(currentReport.status+" checks="+currentReport.checks);EditorApplication.Exit(exit);
        }
    }
}
#endif
