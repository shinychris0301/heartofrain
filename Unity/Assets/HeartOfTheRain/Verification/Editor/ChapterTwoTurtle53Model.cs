#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    public static partial class ChapterTwoTurtle53Verification
    {
        [Serializable] public sealed class Expectation {
            public int actionIndex,actorId,row,direction,fromX,toX,barrierX,barrierY,barrierHpBefore,barrierHpAfter,blockerActorId;public string barrierFamily;public bool barrierContact;public string sourceKind,sourceId,clockConvention="whole_turn";
            public bool requireTravel;public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;
        }
        [Serializable] public sealed class Case {
            public string name,definitionJson,definitionSHA256,initialCheckpointJson,initialCheckpointSHA256,caseType="multi_turtle";
            public int seed;public bool component,recordVideo;public string videoRole;public CampaignReplay route;public List<Expectation> expectations=new List<Expectation>();
            public List<ChapterTwoTurtlePowerItems51Verification.Expectation> itemExpectations=new List<ChapterTwoTurtlePowerItems51Verification.Expectation>();
        }
        [Serializable] sealed class Cases {public int version=1,level=53;public string definitionSHA256;public List<Case> cases=new List<Case>();}
        [Serializable] sealed class CommandLedger {public int index,moves,eggs,crates,turtles,liveEggs,liveCrates,liveTurtles;public int[] deliveredActorIds;public string before,after,checkpointSHA256;}
        [Serializable] sealed class RouteLedger {public int seed,commands,movesLeft,deliveries,checkpointRestorations;public string status,finalFingerprint;public List<CommandLedger> actions=new List<CommandLedger>();}
        [Serializable] sealed class ModelReport {
            public string status="RUNNING",error="",unity,definitionSHA256;public int checks,components,actorSourceChecks,approvedPreviousCommands,sharedRowBlockers,hp3StageChecks,turtleFallWitnesses,compiledActorExits,deliveryClearanceSamples;
            public string scope="Level53 only: unchanged reference layout/counts/colors/moves/seeds with approved versioned Turtle rules. Actual native model, compiler, checkpoint/RNG and worker checks. Natural search proves reachability, not human balance. Labelled component boards are separate from authored data; no Android or owner-approval claim.";
            public List<RouteLedger> routes=new List<RouteLedger>();public List<string> diagnostics=new List<string>();
        }
        sealed class Track {public BoardStep step;public float start,lead,holdAt,holdFor;}
        static ModelReport modelReport;static Cases coverage,components;
        static string NativeOutput=>Path.Combine(ReviewRoot,"Native");
        static void Check(bool value,string why){modelReport.checks++;if(!value)throw new InvalidOperationException(why);}
        static string TextHash(string text){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();}
        static IEnumerable<Track> Flatten(BoardStep s,float start=0,float lead=0,float holdAt=0,float holdFor=0){yield return new Track{step=s,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};foreach(var t in s.playbackTracks??new List<PlaybackTrack>())foreach(var child in Flatten(t.step,start+BoardPlayback.ClockTime(t.start,lead,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return child;}
        static float EventTime(Track t,float time)=>t.start+BoardPlayback.ClockTime(time,t.lead,t.holdAt,t.holdFor);
        static string QueueSignature(IEnumerable<BoardStep> phases){var text=new StringBuilder();foreach(var phase in phases)foreach(var t in Flatten(phase)){text.Append(JsonUtility.ToJson(t.step));foreach(float f in new[]{t.start,t.lead,t.holdAt,t.holdFor})text.Append(f.ToString("R",System.Globalization.CultureInfo.InvariantCulture));}return TextHash(text.ToString());}
        static void Conservation(BoardModel board){int eggs;board.Goals.TryGetValue("egg",out eggs);Check(board.Pieces.Values.Count(p=>p.family=="egg")==eggs,"Live eggs and remaining goal diverged.");Check(board.Pieces.Values.Count(p=>p.family=="millcart")==board.Goals["millcart"],"Live Turtle identities and remaining goal diverged.");int crates;board.Goals.TryGetValue("crate",out crates);Check(board.Pieces.Values.Count(p=>p.family=="crate")==crates,"Live crate count/goal changed.");board.Validate();}
        static BoardModel Restore(LevelData level,BoardModel board){var state=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(state)));Check(JsonUtility.ToJson(state)==JsonUtility.ToJson(restored.Checkpoint()),"Full settled identities/state/RNG changed after checkpoint restoration.");return restored;}
        static List<Expectation> Observe(TurnResult turn,List<BoardStep> queue,int action){
            ValidateCompiledDeliveries(turn,queue);var output=new List<Expectation>();float prefix=0;
            foreach(var phase in queue){var tracks=Flatten(phase).ToArray();foreach(var track in tracks.Where(t=>t.step.kind=="cartTravel"&&t.step.turtleRoll!=null)){
                var r=track.step.turtleRoll;var earlier=turn.steps.TakeWhile(s=>!ReferenceEquals(s,track.step)).Where(s=>s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+r.sourceId&&s.before.pieces.Any(p=>p.id==r.actorId&&p.x==c.x&&p.y==c.y))).ToArray();
                Check(earlier.Length==1,"Turtle needs one exact actor/source snapshot contact.");var rawSource=earlier.Single();var contact=rawSource.obstacleContacts.Single(c=>c.activation=="turtle_trigger/"+r.sourceId&&rawSource.before.pieces.Any(p=>p.id==r.actorId&&p.x==c.x&&p.y==c.y));
                var source=tracks.Single(t=>ReferenceEquals(t.step,rawSource));
                output.Add(new Expectation{actionIndex=action,actorId=r.actorId,row=r.row,direction=r.direction,fromX=r.fromX,toX=r.toX,sourceKind=r.sourceKind,sourceId=r.sourceId,requireTravel=r.fromX!=r.toX,rollTrackStart=prefix+track.start,sourceTrackStart=prefix+source.start,sourceContactLocalTime=contact.time,sourceContactGlobal=prefix+EventTime(source,contact.time)});
            }prefix+=phase.duration;}
            Check(output.Select(e=>e.actorId+"/"+e.sourceId).Distinct().Count()==output.Count,"A source retriggered the same actor twice.");return output;
        }
        [Serializable] sealed class RecoveredColors {public int level;public string status;public GemCell[] allKnownCells;}
        static void CheckSource(LevelData level){
            Check(Hash(Draft(51))=="68154c5a5bf09548470ad807144b0f5ed75df02aec040fc5e448a3d533565826"&&Hash(Draft(52))=="4a7eca98c3deb8a9be07e32a52c837c00103ee10fd2d43a359d5635e2d998871","Approved51/52 bytes changed.");
            var expected=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(ReviewRoot,"Baseline/Original53.json")));expected.turtleRollVersion=1;expected.initialTiles.Single(c=>c.x==0&&c.y==8).color=4;expected.initialTiles.Single(c=>c.x==2&&c.y==6).color=2;
            Check(JsonUtility.ToJson(expected)==JsonUtility.ToJson(level),"Only reviewed53 opt-in and two recovered placeholder corrections may change authored data.");
            Check(Hash(Draft(53))==Hash(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L053.json")),"Draft/live53 differ.");
            Check(level.globalLevel==53&&level.IsChapterTwo&&level.turtleRollVersion==1&&level.chapterTwoReferenceVersion==1&&level.rows==11&&level.columns==9&&level.activeCells.Length==93&&level.movesProposal==18&&level.tileSeed==53027,"Wrong53 scope or irregular geometry/budget.");
            Check(level.retryOpeningSeeds.SequenceEqual(new[]{153046,253060})&&level.retryOpeningStyle=="fixed"&&level.activeColors.SequenceEqual(new[]{1,2,4,5})&&level.fallingEggs&&level.anchoredCrates,"Retained seeds/palette/egg/crate gravity changed.");
            Check(level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==48&&level.obstacles.Count(o=>o.family=="crate"&&o.hp==3)==21&&level.obstacles.Count(o=>o.family=="millcart")==3&&level.obstacles.Length==72&&level.initialTiles.Length==21&&level.initialPowerUps.Length==0,"Opening object counts, HP3 tier or no-starter policy changed.");
            var board=new BoardModel(level);board.ValidateCampaignOpening();Conservation(board);
            for(int x=0;x<9;x++)Check(board.Inside(x,10)==(x>=6),"Exactly the six top-left cells must remain outside the mask.");
            foreach(int x in new[]{6,7,8})Check(board.At(x,10)?.family=="millcart","Source adjacent Turtle anchor changed.");
            var recovered=JsonUtility.FromJson<RecoveredColors>(File.ReadAllText(Path.Combine(ReviewRoot,"RecoveredOpeningColors.json")));Check(recovered.level==53&&recovered.status=="PASS"&&recovered.allKnownCells.Length==21,"Reviewed all21-color receipt missing.");
            foreach(var cell in recovered.allKnownCells)Check(board.At(cell.x,cell.y)?.family=="gem"&&board.At(cell.x,cell.y)?.color==cell.color,"Source-bound clean opening color changed.");
            var view=new BoardPresentation{columns=9,rows=11,TurtleRoll51=true,ReferenceChapterTwo=true};Check(view.DisplayGoalsLive(null,board.Snapshot(),0).Select(g=>g.family).SequenceEqual(new[]{"egg","crate","millcart"}),"Reviewed53 HUD must show egg/crate/Turtle order.");
            Check(!HeartOfTheRain.App.PreLevel.ObstacleIntroductionRules.Plan(level,52,false,false).Any(c=>c.Family=="millcart"),"Already-taught Turtle must not repeat its introduction at53.");
            var openingCheckpoint=JsonUtility.ToJson(board.Checkpoint());Check(!board.Swap(2,8,3,8).accepted&&JsonUtility.ToJson(board.Checkpoint())==openingCheckpoint,"Equal Heart pair must reject without RNG/state/move cost.");Check(!board.Tap(0,10).accepted&&JsonUtility.ToJson(board.Checkpoint())==openingCheckpoint,"Inactive top-left position must reject without state/RNG/cost.");
            Restore(level,board);
        }
        static LevelData ComponentDefinition(LevelData source,string name){
            var level=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(source));level.name="Level53 component "+name;level.millCartOpeningSwap=Array.Empty<Cell>();level.obstacles=Array.Empty<ObstacleCell>();level.initialPowerUps=new[]{new OpeningPowerCell{x=4,y=8,kind=5}};
            var obstacles=new List<ObstacleCell>();foreach(int y in new[]{2,4,6}){obstacles.Add(new ObstacleCell{x=4,y=y,family="millcart",hp=1});if(name!="SharedColumnDelivery")obstacles.Add(new ObstacleCell{x=4,y=y-1,family="crate",hp=2});
                if(name=="HP1Crate"||name=="EggPass")obstacles.Add(new ObstacleCell{x=3,y=y,family=name=="EggPass"?"egg":"crate",hp=1});
                if(name=="HP2Brake"||name=="PowerOnlyBlock"||name=="SharedColumnDelivery")foreach(int x in new[]{3,5})obstacles.Add(new ObstacleCell{x=x,y=y,family=name=="HP2Brake"?"crate":"case",hp=name=="HP2Brake"?2:1});
            }
            if(name=="SharedColumnDelivery")obstacles.Add(new ObstacleCell{x=4,y=1,family="egg",hp=1});
            if(name=="ThreePowerItems")level.initialPowerUps=level.initialPowerUps.Concat(new[]{2,4,6}.Select(y=>new OpeningPowerCell{x=2,y=y,kind=4})).ToArray();
            level.obstacles=obstacles.ToArray();level.goals=obstacles.GroupBy(o=>o.family).Select(g=>new Goal{family=g.Key,count=g.Count()}).ToArray();
            level.initialTiles=level.activeCells.Where(c=>!obstacles.Any(o=>o.x==c.x&&o.y==c.y)&&!level.initialPowerUps.Any(p=>p.x==c.x&&p.y==c.y)).Select(c=>new GemCell{x=c.x,y=c.y,color=new[]{1,2,4,5}[(c.x+2*c.y)%4]}).ToArray();return level;
        }
        static void Component(LevelData authored,string name){
            var level=ComponentDefinition(authored,name);var model=new BoardModel(level);model.ValidateCampaignOpening();string initial=JsonUtility.ToJson(model.Checkpoint());string before=CampaignReplayRules.Fingerprint(model);var actors=model.Pieces.Values.Where(p=>p.family=="millcart").Select(p=>p.Copy()).ToArray();
            var turn=model.Tap(4,8);Check(turn.accepted&&model.Moves==17&&turn.steps.Count<512,"Component power must be one finite normal command.");
            var source=turn.steps.First(s=>s.kind=="power");var first=turn.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.sourceId==source.powerActivationId).ToArray();Check(first.Length==3&&first.Select(s=>s.turtleRoll.actorId).Distinct().Count()==3,"One power must independently activate all3actorIDs.");
            var contacts=source.obstacleContacts.Where(c=>c.activation=="turtle_trigger/"+source.powerActivationId).ToArray();Check(contacts.Length==3&&contacts.Select(c=>c.time).Distinct().Count()==3,"Three body contacts must retain their different source times.");
            foreach(var roll in first){var r=roll.turtleRoll;Check(roll.before.pieces.Any(p=>p.id==r.actorId&&p.x==r.fromX&&p.y==r.row),"Roll identity/source position was lost.");
                if(name=="HP1Crate"||name=="EggPass")Check(r.fromX==4&&r.toX==0&&roll.removed.Count(p=>p.piece.family==(name=="EggPass"?"egg":"crate"))==1,"One-hit obstacle must clear and the same roll continue.");
                if(name=="HP2Brake")Check(r.fromX==r.toX&&roll.damage.Count(d=>d.x==3&&d.y==r.row&&d.beforeHP==2&&d.afterHP==1)==1,"Surviving crate must receive one strike and brake.");
                if(name=="PowerOnlyBlock"||name=="SharedColumnDelivery")Check(r.fromX==r.toX&&roll.damage.Count==0,"Power-only obstacles must block without a shell strike.");
                if(name=="ThreePowerItems")Check(r.fromX==4&&r.toX==0&&roll.turtlePowerContacts.Count==1,"Each original actor must consume its own item and continue.");
            }
            if(name=="ThreePowerItems")foreach(var roll in first){var item=roll.turtlePowerContacts.Single();Check(turn.steps.Count(s=>s.powerSourceSnapshot?.id==item.itemId&&s.powerActivationId==item.powerActivationId)==1&&turn.steps.SelectMany(s=>s.removed).Count(r=>r.piece.id==item.itemId&&r.cause=="turtle_power")==1,"Each consumed power requires one detached activation and one logical world removal.");}
            if(name=="SharedColumnDelivery"){var exits=turn.steps.Where(s=>s.kind=="cartExit").SelectMany(s=>s.removed).Where(r=>r.piece.family=="millcart").ToArray();Check(exits.Length==3&&exits.Select(r=>r.piece.id).Distinct().OrderBy(v=>v).SequenceEqual(actors.Select(p=>p.id).OrderBy(v=>v))&&model.Goals["millcart"]==0,"Shared-column actors must fall and deliver once each without identity loss.");}
            var queue=BoardPlayback.Build(turn.steps,level);var facts=Observe(turn,queue,0);foreach(var fact in facts.Where(e=>e.sourceId==source.powerActivationId)){Check(Math.Abs(fact.rollTrackStart-fact.sourceContactGlobal)<.0002f,"A sibling actor borrowed another actor's later contact clock.");modelReport.actorSourceChecks++;}
            Conservation(model);Restore(level,model);string checkpoint=JsonUtility.ToJson(model.Checkpoint());var geometry=PlaybackPreparationJob79.CaptureGeometry(level);Check(geometry.globalLevel==53&&geometry.id==level.id&&geometry.chapterTwoReferenceVersion==1&&geometry.turtleRollVersion==1&&geometry.fallingEggs,"Live worker projection lost53 Turtle/egg flags.");Check(QueueSignature(queue)==QueueSignature(BoardPlayback.BuildDetached(turn.steps,geometry,false)),"Detached compiler differs from live53 compilation.");Check(JsonUtility.ToJson(model.Checkpoint())==checkpoint,"Compilation changed model/RNG.");
            var replay=new CampaignReplay{level=53,seed=level.tileSeed,budget=18,expectedStatus=model.Status,actions=new[]{new ReplayMove{kind="tap",ax=4,ay=8,before=before,after=CampaignReplayRules.Fingerprint(model)}}};
            var text=JsonUtility.ToJson(level);var exported=new Case{name=name,component=true,recordVideo=name=="ThreePowerItems"||name=="SharedColumnDelivery",videoRole=name=="ThreePowerItems"?"power_item":name=="SharedColumnDelivery"?"delivery":"",seed=level.tileSeed,definitionJson=text,definitionSHA256=TextHash(text),initialCheckpointJson=initial,initialCheckpointSHA256=TextHash(initial),route=replay,expectations=facts};
            if(name=="ThreePowerItems")foreach(var original in first){var item=original.turtlePowerContacts.Single();float prefix=0;int owners=0;foreach(var phase in queue){var tracks=Flatten(phase).ToArray();var roll=tracks.SingleOrDefault(t=>ReferenceEquals(t.step,original));if(roll!=null){var power=tracks.Single(t=>t.step.powerActivationId==item.powerActivationId&&t.step.powerSourceSnapshot?.id==item.itemId);exported.itemExpectations.Add(new ChapterTwoTurtlePowerItems51Verification.Expectation{actionIndex=0,actorId=item.actorId,row=item.y,direction=original.turtleRoll.direction,fromX=original.turtleRoll.fromX,toX=original.turtleRoll.toX,itemId=item.itemId,itemKind=item.power,itemX=item.x,itemY=item.y,rollSourceId=item.rollSourceId,triggerSourceId=item.powerActivationId,alreadyQueued=item.alreadyQueued,contactLocalTime=item.time,rollTrackStart=prefix+roll.start,powerTrackStart=prefix+power.start,sourceLeadIn=power.lead,sourceHoldAt=power.holdAt,sourceHoldFor=power.holdFor,downstreamTargetId=0,downstreamHitLocalTime=-1,clockConvention="whole_turn"});Check(power.lead>0&&Math.Abs(power.start-roll.start-item.time)<.0002f,"A newly struck sibling power must enter its launch sequence at its own Turtle crossing.");owners++;}prefix+=phase.duration;}Check(owners==1,"Consumed item lost its unique compiled owner.");}
            components.cases.Add(exported);modelReport.components++;
        }
        static void Natural(LevelData level,int seed){
            Debug.Log("LEVEL53_ROUTE_SEARCH seed="+seed);string diagnostic;var route=ChapterTwoReferenceSolver.FindVerifiedRoute(level,seed,60000,out diagnostic);modelReport.diagnostics.Add(diagnostic);Check(route!=null,"No verified current53 route for seed"+seed+": "+diagnostic);var model=new BoardModel(level,(uint)seed);var row=new RouteLedger{seed=seed};var data=new Case{name="Natural_"+seed,component=false,seed=seed,route=route};var actorIds=new HashSet<int>(model.Pieces.Values.Where(p=>p.family=="millcart").Select(p=>p.id));var delivered=new HashSet<int>();
            for(int i=0;i<route.actions.Length;i++){model=Restore(level,model);row.checkpointRestorations++;Conservation(model);Check(CampaignReplayRules.Apply(model,route.actions[i],out var turn,out var error),error);var queue=BoardPlayback.Build(turn.steps,level);if(seed==level.tileSeed&&i==0)File.WriteAllText(Path.Combine(NativeOutput,"OpeningTurn.json"),JsonUtility.ToJson(turn,true));data.expectations.AddRange(Observe(turn,queue,i));foreach(var moved in turn.steps.SelectMany(s=>s.motion).Where(m=>m.spawned))Check(moved.fromY>=level.activeCells.Where(c=>c.x==(int)moved.fromX).Max(c=>c.y)+1,"A refill was created internally.");var exits=turn.steps.Where(s=>s.kind=="cartExit").SelectMany(s=>s.removed).Where(r=>r.piece.family=="millcart").Select(r=>r.piece.id).ToArray();foreach(int id in exits)Check(actorIds.Contains(id)&&delivered.Add(id),"A Turtle was delivered twice or invented.");Conservation(model);row.actions.Add(new CommandLedger{index=i,moves=model.Moves,before=route.actions[i].before,after=CampaignReplayRules.Fingerprint(model),eggs=model.Goals["egg"],crates=model.Goals["crate"],turtles=model.Goals["millcart"],liveEggs=model.Pieces.Values.Count(p=>p.family=="egg"),liveCrates=model.Pieces.Values.Count(p=>p.family=="crate"),liveTurtles=model.Pieces.Values.Count(p=>p.family=="millcart"),deliveredActorIds=exits,checkpointSHA256=TextHash(JsonUtility.ToJson(model.Checkpoint()))});}
            model=Restore(level,model);row.checkpointRestorations++;Check(model.Status=="Won"&&model.Goals.Values.All(v=>v==0)&&delivered.Count==3,"A current53 route did not clear all48eggs,21crates and3distinctTurtles.");row.commands=route.actions.Length;row.deliveries=delivered.Count;row.movesLeft=model.Moves;row.status=model.Status;row.finalFingerprint=CampaignReplayRules.Fingerprint(model);modelReport.routes.Add(row);coverage.cases.Add(data);Debug.Log("LEVEL53_ROUTE seed="+seed+" commands="+row.commands+" remaining="+row.movesLeft);
        }
        static void ApprovedPrevious(){foreach(int number in new[]{51,52}){string path=number==51?"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json":"Verification/Campaign/Chapter2Reference/Level52Review/Native/CurrentReplays.json";var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,path)));var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(number)));var opening=new BoardModel(level);var view=new BoardPresentation{columns=level.columns,rows=level.rows,TurtleRoll51=true,ReferenceChapterTwo=true};Check(view.DisplayGoalsLive(null,opening.Snapshot(),0).Select(g=>g.family).SequenceEqual(number==51?new[]{"crate","millcart"}:new[]{"egg","millcart"}),"Approved51/52 goal order changed.");foreach(var route in routes.runs){var b=new BoardModel(level,(uint)route.seed);foreach(var move in route.actions){b=Restore(level,b);Check(CampaignReplayRules.Apply(b,move,out var turn,out var error),error);Check(BoardPlayback.Build(turn.steps,level).Count>0,"Approved51/52 playback missing.");modelReport.approvedPreviousCommands++;}Check(b.Status=="Won"&&b.Goals.Values.All(v=>v==0),"Approved51/52 all-goal route changed.");}}}
        public static void RunModel(){Directory.CreateDirectory(NativeOutput);modelReport=new ModelReport{unity=Application.unityVersion,definitionSHA256=Hash(Draft(53))};coverage=new Cases{definitionSHA256=modelReport.definitionSHA256};components=new Cases{definitionSHA256=modelReport.definitionSHA256};int code=1;
            try{var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(53)));CheckSource(level);foreach(int seed in new[]{53027,153046,253060})Natural(level,seed);foreach(string name in new[]{"HP1Crate","EggPass","HP2Brake","PowerOnlyBlock","ThreePowerItems","SharedColumnDelivery"})Component(level,name);SharedRowComponent(level,false);SharedRowComponent(level,true);HP3ItemStages(level);ApprovedPrevious();Check(modelReport.routes.Count==3&&modelReport.routes.Sum(r=>r.deliveries)==9,"Nine distinct per-seed actor deliveries required.");modelReport.status="PASS_LEVEL53_TURTLE_MODEL_AND_ROUTES";code=0;Debug.Log(modelReport.status+" checks="+modelReport.checks);}
            catch(Exception error){modelReport.status="FAIL_LEVEL53_TURTLE_MODEL_AND_ROUTES";modelReport.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(NativeOutput,"Verification.json"),JsonUtility.ToJson(modelReport,true));File.WriteAllText(Path.Combine(NativeOutput,"Coverage.json"),JsonUtility.ToJson(coverage,true));File.WriteAllText(Path.Combine(NativeOutput,"ComponentScenarios.json"),JsonUtility.ToJson(components,true));File.WriteAllText(Path.Combine(NativeOutput,"CurrentReplays.json"),JsonUtility.ToJson(new CampaignReplaySet{milestone="Current reviewed Turtle53",scope="Unchanged authored53 and configured retries; three native all-goal clears, no tools/extra moves/starting powers.",runs=coverage.cases.Select(c=>c.route).ToArray()},true));EditorApplication.Exit(code);
        }
    }
}
#endif
