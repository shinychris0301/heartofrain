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
    public static partial class ChapterTwoTurtle52Verification
    {
        [Serializable] public sealed class Expectation {
            public int actionIndex,actorId,row,direction,fromX,toX;public string sourceKind,sourceId,clockConvention="whole_turn";
            public bool requireTravel;public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal;
        }
        [Serializable] public sealed class Case {
            public string name,definitionJson,definitionSHA256,initialCheckpointJson,initialCheckpointSHA256,caseType="multi_turtle";
            public int seed;public bool component;public CampaignReplay route;public List<Expectation> expectations=new List<Expectation>();
            public List<ChapterTwoTurtlePowerItems51Verification.Expectation> itemExpectations=new List<ChapterTwoTurtlePowerItems51Verification.Expectation>();
        }
        [Serializable] sealed class Cases {public int version=1,level=52;public string definitionSHA256;public List<Case> cases=new List<Case>();}
        [Serializable] sealed class CommandLedger {public int index,eggs,turtles,liveEggs,liveTurtles;public int[] deliveredActorIds;public string before,after,checkpointSHA256;}
        [Serializable] sealed class RouteLedger {public int seed,commands,movesLeft,deliveries,checkpointRestorations;public string status,finalFingerprint;public List<CommandLedger> actions=new List<CommandLedger>();}
        [Serializable] sealed class ModelReport {
            public string status="RUNNING",error="",unity,definitionSHA256;public int checks,openingSweeps,components,actorSourceChecks,approved51Commands,simulations,initialWaveEggs,firstSettledEggs;
            public string scope="Level52 only: unchanged reference layout/counts/colors/moves/seeds with approved versioned Turtle rules. Actual native model, compiler, checkpoint/RNG and worker checks. Natural search proves reachability, not human balance. Labelled component boards are separate from authored data; no Android or owner-approval claim.";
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
        static void Conservation(BoardModel board){int eggs;board.Goals.TryGetValue("egg",out eggs);Check(board.Pieces.Values.Count(p=>p.family=="egg")==eggs,"Live eggs and remaining goal diverged.");Check(board.Pieces.Values.Count(p=>p.family=="millcart")==board.Goals["millcart"],"Live Turtle identities and remaining goal diverged.");board.Validate();}
        static BoardModel Restore(LevelData level,BoardModel board){var state=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(state)));Check(JsonUtility.ToJson(state)==JsonUtility.ToJson(restored.Checkpoint()),"Full settled identities/state/RNG changed after checkpoint restoration.");return restored;}
        static List<Expectation> Observe(TurnResult turn,List<BoardStep> queue,int action){
            var output=new List<Expectation>();float prefix=0;
            foreach(var phase in queue){var tracks=Flatten(phase).ToArray();foreach(var track in tracks.Where(t=>t.step.kind=="cartTravel"&&t.step.turtleRoll!=null)){
                var r=track.step.turtleRoll;var earlier=turn.steps.TakeWhile(s=>!ReferenceEquals(s,track.step)).Where(s=>s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+r.sourceId&&s.before.pieces.Any(p=>p.id==r.actorId&&p.x==c.x&&p.y==c.y))).ToArray();
                Check(earlier.Length==1,"Turtle needs one exact actor/source snapshot contact.");var rawSource=earlier.Single();var contact=rawSource.obstacleContacts.Single(c=>c.activation=="turtle_trigger/"+r.sourceId&&rawSource.before.pieces.Any(p=>p.id==r.actorId&&p.x==c.x&&p.y==c.y));
                var source=tracks.Single(t=>ReferenceEquals(t.step,rawSource));
                output.Add(new Expectation{actionIndex=action,actorId=r.actorId,row=r.row,direction=r.direction,fromX=r.fromX,toX=r.toX,sourceKind=r.sourceKind,sourceId=r.sourceId,requireTravel=r.fromX!=r.toX,rollTrackStart=prefix+track.start,sourceTrackStart=prefix+source.start,sourceContactLocalTime=contact.time,sourceContactGlobal=prefix+EventTime(source,contact.time)});
            }prefix+=phase.duration;}
            Check(output.Select(e=>e.actorId+"/"+e.sourceId).Distinct().Count()==output.Count,"A source retriggered the same actor twice.");return output;
        }
        static void CheckSource(LevelData level){
            Check(Hash(Draft(51))=="68154c5a5bf09548470ad807144b0f5ed75df02aec040fc5e448a3d533565826","Approved51 bytes changed.");
            var old=File.ReadAllText(Path.Combine(ReviewRoot,"Baseline/Original52.json"));var current=File.ReadAllText(Draft(52));Check(current.Replace("  \"turtleRollVersion\": 1,\r\n","")==old,"Only the reviewed52 opt-in may change its authored JSON.");
            Check(Hash(Draft(52))==Hash(Path.Combine(Application.dataPath,"HeartOfTheRain/M47/Data/Levels/C02_L052.json")),"Draft/live52 differ.");
            Check(level.globalLevel==52&&level.IsChapterTwo&&level.turtleRollVersion==1&&level.chapterTwoReferenceVersion==1&&level.rows==9&&level.columns==9&&level.activeCells.Length==81&&level.movesProposal==40&&level.tileSeed==52017,"Wrong52 scope or geometry/budget.");
            Check(level.retryOpeningSeeds.SequenceEqual(new[]{152036,252050})&&level.retryOpeningStyle=="fixed"&&level.activeColors.SequenceEqual(new[]{1,2,4,5})&&level.fallingEggs,"Retained seeds/palette/egg gravity changed.");
            Check(level.obstacles.Count(o=>o.family=="egg"&&o.hp==1)==74&&level.obstacles.Count(o=>o.family=="millcart")==3&&level.obstacles.Length==77&&level.initialTiles.Length==4&&level.initialPowerUps.Length==0,"Opening object counts or entry powers differ.");
            var board=new BoardModel(level);board.ValidateCampaignOpening();Conservation(board);
            foreach(int y in new[]{6,7,8})Check(board.At(1,y)?.family=="millcart","Source Turtle anchor changed.");
            foreach(var cell in new[]{new GemCell{x=0,y=5,color=1},new GemCell{x=0,y=6,color=5},new GemCell{x=0,y=7,color=1},new GemCell{x=0,y=8,color=1}})Check(board.At(cell.x,cell.y)?.color==cell.color,"Observed opening tile color changed.");
            var rejected=board.Swap(0,7,0,8);Check(!rejected.accepted&&board.Turn==0&&board.Moves==40,"Non-guided opening accepted.");
            var first=board.Swap(0,6,0,5);File.WriteAllText(Path.Combine(NativeOutput,"OpeningTurn.json"),JsonUtility.ToJson(first,true));Check(first.accepted&&board.Turn==1&&board.Moves==39&&board.Goals["millcart"]==3,"First source swap must retain3Turtles and charge one move.");
            var rolls=first.steps.Where(s=>s.turtleRoll!=null&&s.turtleRoll.sourceId=="turn_1_match_1").ToArray();Check(rolls.Length==3&&rolls.Select(s=>s.turtleRoll.actorId).Distinct().Count()==3,"The original guided match must activate each of the three actors exactly once.");
            modelReport.initialWaveEggs=rolls.Last().after.goals.Single(g=>g.family=="egg").count;modelReport.firstSettledEggs=board.Goals["egg"];Check(modelReport.initialWaveEggs==53&&modelReport.firstSettledEggs==47,"Initial source wave must preserve53eggs; fixed local refill then legitimately settles at47 without changing its seed or cascades.");
            foreach(var roll in rolls){var r=roll.turtleRoll;Check(r.fromX==1&&r.toX==8&&r.direction==1&&new[]{6,7,8}.Contains(r.row)&&roll.removed.Count(p=>p.piece.family=="egg")==7,"Each original Turtle must sweep its own seven source eggs.");modelReport.openingSweeps++;}
            var queue=BoardPlayback.Build(first.steps,level);var facts=Observe(first,queue,0).Where(e=>e.sourceId=="turn_1_match_1").ToArray();Check(facts.Length==3&&facts.Select(e=>e.rollTrackStart).Max()-facts.Select(e=>e.rollTrackStart).Min()<.0001f,"Three source sweeps must share a simultaneous start.");
            var all=queue.SelectMany(s=>Flatten(s)).ToArray();var firstRoll=all.First(t=>t.step.turtleRoll!=null);float rollEnd=firstRoll.start+firstRoll.step.turtleRoll.unrollStart;
            Check(all.Where(t=>t.step.kind=="gravity").SelectMany(t=>t.step.motion).Any(m=>m.spawned&&m.toX==0&&m.toY>=6&&m.delay<rollEnd),"The first column must refill locally while all three rolls remain active.");
            Conservation(board);Restore(level,board);
            var sprites=ObstacleIntroductionRulesFor(level);Check(sprites,"The existing flag-based Turtle introduction must use current artwork.");
        }
        static bool ObstacleIntroductionRulesFor(LevelData level)=>HeartOfTheRain.App.PreLevel.ObstacleIntroductionRules.Plan(level,51,false,false).Any(c=>c.Family=="millcart"&&c.ArtKey=="turtle_1"&&c.ReadSeconds==7);
        static LevelData ComponentDefinition(LevelData source,string name){
            var level=JsonUtility.FromJson<LevelData>(JsonUtility.ToJson(source));level.name="Level52 component "+name;level.millCartOpeningSwap=Array.Empty<Cell>();level.obstacles=Array.Empty<ObstacleCell>();level.initialPowerUps=new[]{new OpeningPowerCell{x=4,y=8,kind=5}};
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
            var turn=model.Tap(4,8);Check(turn.accepted&&model.Moves==39&&turn.steps.Count<512,"Component power must be one finite normal command.");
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
            Conservation(model);Restore(level,model);string checkpoint=JsonUtility.ToJson(model.Checkpoint());var geometry=PlaybackPreparationJob79.CaptureGeometry(level);Check(geometry.globalLevel==52&&geometry.id==level.id&&geometry.chapterTwoReferenceVersion==1&&geometry.turtleRollVersion==1&&geometry.fallingEggs,"Live worker projection lost52 Turtle/egg flags.");Check(QueueSignature(queue)==QueueSignature(BoardPlayback.BuildDetached(turn.steps,geometry,false)),"Detached compiler differs from live52 compilation.");Check(JsonUtility.ToJson(model.Checkpoint())==checkpoint,"Compilation changed model/RNG.");
            var replay=new CampaignReplay{level=52,seed=level.tileSeed,budget=40,expectedStatus=model.Status,actions=new[]{new ReplayMove{kind="tap",ax=4,ay=8,before=before,after=CampaignReplayRules.Fingerprint(model)}}};
            var text=JsonUtility.ToJson(level);var exported=new Case{name=name,component=true,seed=level.tileSeed,definitionJson=text,definitionSHA256=TextHash(text),initialCheckpointJson=initial,initialCheckpointSHA256=TextHash(initial),route=replay,expectations=facts};
            if(name=="ThreePowerItems")foreach(var original in first){var item=original.turtlePowerContacts.Single();float prefix=0;int owners=0;foreach(var phase in queue){var tracks=Flatten(phase).ToArray();var roll=tracks.SingleOrDefault(t=>ReferenceEquals(t.step,original));if(roll!=null){var power=tracks.Single(t=>t.step.powerActivationId==item.powerActivationId&&t.step.powerSourceSnapshot?.id==item.itemId);exported.itemExpectations.Add(new ChapterTwoTurtlePowerItems51Verification.Expectation{actionIndex=0,actorId=item.actorId,row=item.y,direction=original.turtleRoll.direction,fromX=original.turtleRoll.fromX,toX=original.turtleRoll.toX,itemId=item.itemId,itemKind=item.power,itemX=item.x,itemY=item.y,rollSourceId=item.rollSourceId,triggerSourceId=item.powerActivationId,alreadyQueued=item.alreadyQueued,contactLocalTime=item.time,rollTrackStart=prefix+roll.start,powerTrackStart=prefix+power.start,sourceLeadIn=power.lead,sourceHoldAt=power.holdAt,sourceHoldFor=power.holdFor,downstreamTargetId=0,downstreamHitLocalTime=-1,clockConvention="whole_turn"});Check(power.lead>0&&Math.Abs(power.start-roll.start-item.time)<.0002f,"A newly struck sibling power must enter its launch sequence at its own Turtle crossing.");owners++;}prefix+=phase.duration;}Check(owners==1,"Consumed item lost its unique compiled owner.");}
            components.cases.Add(exported);modelReport.components++;
        }
        static void Natural(LevelData level,int seed){
            string diagnostic;var route=ChapterTwoReferenceSolver.FindVerifiedRoute(level,seed,15000,out diagnostic);modelReport.diagnostics.Add(diagnostic);Check(route!=null,"No verified current52 route for seed"+seed+": "+diagnostic);var model=new BoardModel(level,(uint)seed);var row=new RouteLedger{seed=seed};var data=new Case{name="Natural_"+seed,component=false,seed=seed,route=route};var actorIds=new HashSet<int>(model.Pieces.Values.Where(p=>p.family=="millcart").Select(p=>p.id));var delivered=new HashSet<int>();
            for(int i=0;i<route.actions.Length;i++){model=Restore(level,model);row.checkpointRestorations++;Conservation(model);Check(CampaignReplayRules.Apply(model,route.actions[i],out var turn,out var error),error);var queue=BoardPlayback.Build(turn.steps,level);data.expectations.AddRange(Observe(turn,queue,i));foreach(var moved in turn.steps.SelectMany(s=>s.motion).Where(m=>m.spawned))Check(moved.fromY>=9,"A refill was created internally.");var exits=turn.steps.Where(s=>s.kind=="cartExit").SelectMany(s=>s.removed).Where(r=>r.piece.family=="millcart").Select(r=>r.piece.id).ToArray();foreach(int id in exits)Check(actorIds.Contains(id)&&delivered.Add(id),"A Turtle was delivered twice or invented.");Conservation(model);row.actions.Add(new CommandLedger{index=i,before=route.actions[i].before,after=CampaignReplayRules.Fingerprint(model),eggs=model.Goals["egg"],turtles=model.Goals["millcart"],liveEggs=model.Pieces.Values.Count(p=>p.family=="egg"),liveTurtles=model.Pieces.Values.Count(p=>p.family=="millcart"),deliveredActorIds=exits,checkpointSHA256=TextHash(JsonUtility.ToJson(model.Checkpoint()))});}
            model=Restore(level,model);row.checkpointRestorations++;Check(model.Status=="Won"&&model.Goals.Values.All(v=>v==0)&&delivered.Count==3,"A current52 route did not clear all74eggs and3distinctTurtles.");row.commands=route.actions.Length;row.deliveries=delivered.Count;row.movesLeft=model.Moves;row.status=model.Status;row.finalFingerprint=CampaignReplayRules.Fingerprint(model);modelReport.routes.Add(row);coverage.cases.Add(data);
        }
        static void Approved51(){var routes=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/Native/CurrentReplays.json")));var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(51)));foreach(var route in routes.runs){var b=new BoardModel(level,(uint)route.seed);foreach(var move in route.actions){b=Restore(level,b);Check(CampaignReplayRules.Apply(b,move,out var turn,out var error),error);Check(BoardPlayback.Build(turn.steps,level).Count>0,"Approved51 playback missing.");modelReport.approved51Commands++;}Check(b.Status=="Won"&&b.Goals.Values.All(v=>v==0),"Approved51 all-goal route changed.");}}
        public static void RunModel(){Directory.CreateDirectory(NativeOutput);modelReport=new ModelReport{unity=Application.unityVersion,definitionSHA256=Hash(Draft(52))};coverage=new Cases{definitionSHA256=modelReport.definitionSHA256};components=new Cases{definitionSHA256=modelReport.definitionSHA256};int code=1;
            try{var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Draft(52)));CheckSource(level);foreach(string name in new[]{"HP1Crate","EggPass","HP2Brake","PowerOnlyBlock","ThreePowerItems","SharedColumnDelivery"})Component(level,name);foreach(int seed in new[]{52017,152036,252050})Natural(level,seed);Approved51();Check(modelReport.routes.Count==3&&modelReport.routes.Sum(r=>r.deliveries)==9,"Nine distinct per-seed actor deliveries required.");modelReport.status="PASS_LEVEL52_TURTLE_MODEL_AND_ROUTES";code=0;Debug.Log(modelReport.status+" checks="+modelReport.checks);}
            catch(Exception error){modelReport.status="FAIL_LEVEL52_TURTLE_MODEL_AND_ROUTES";modelReport.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(NativeOutput,"Verification.json"),JsonUtility.ToJson(modelReport,true));File.WriteAllText(Path.Combine(NativeOutput,"Coverage.json"),JsonUtility.ToJson(coverage,true));File.WriteAllText(Path.Combine(NativeOutput,"ComponentScenarios.json"),JsonUtility.ToJson(components,true));File.WriteAllText(Path.Combine(NativeOutput,"CurrentReplays.json"),JsonUtility.ToJson(new CampaignReplaySet{milestone="Current reviewed Turtle52",scope="Unchanged authored52 and configured retries; three native all-goal clears, no tools/extra moves/starting powers.",runs=coverage.cases.Select(c=>c.route).ToArray()},true));EditorApplication.Exit(code);
        }
    }
}
#endif
