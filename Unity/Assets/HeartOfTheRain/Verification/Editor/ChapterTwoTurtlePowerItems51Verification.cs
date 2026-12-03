#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using HeartOfTheRain.M46;
using HeartOfTheRain.M48;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification
{
    // STAGED outside Assets. No native pass is claimed until the new model
    // contract is frozen, this file is imported, and the actual Editor runs.
    public static class ChapterTwoTurtlePowerItems51Verification
    {
        [Serializable] public sealed class Expectation {
            public int actionIndex,actorId,row,direction,fromX,toX,itemId,itemKind,itemX,itemY,downstreamTargetId;
            public string rollSourceId,triggerSourceId;
            public float contactLocalTime,rollTrackStart,powerTrackStart,sourceLeadIn,downstreamHitLocalTime;
            public bool alreadyQueued;public int priorTriggerOriginId;public float priorTriggerTime;
            public float sourceHoldAt,sourceHoldFor;
            public string clockConvention;
        }
        [Serializable] public sealed class TurtleExpectation {public int actionIndex,row,direction,fromX,toX;public string sourceKind,sourceId;public bool requireTravel;}
        [Serializable] public sealed class ItemCase {
            public string name,definitionJson,definitionSHA256,initialCheckpointJson,initialCheckpointSHA256;public int seed;
            public string caseType="power_item";public bool component=true;
            public CampaignReplay route;public List<Expectation> itemExpectations=new List<Expectation>();public List<TurtleExpectation> expectations=new List<TurtleExpectation>();
        }
        [Serializable] sealed class Bundle {public int version=1,level=51;public string definitionSHA256;public List<ItemCase> cases;}
        [Serializable] sealed class Report {
            public string status="RUNNING",error="",scope="Level51 only. Isolated component powers are explicit fixture inputs, not natural earned powers. Native model/compiled-contact assertions; no GPU, Android, owner approval or new combo rule claim.";
            public int checks,cases;public List<ItemCase> fixtures=new List<ItemCase>();
        }
        [Serializable] sealed class Track {public BoardStep step;public float start,leadIn,holdAt,holdFor;}
        [Serializable] sealed class ClockFailure {public string name,definitionJson,initialCheckpointJson;public float expected,actual;public Expectation item;public Track roll,power;public TurnResult raw;public List<Track> tracks;}
        sealed class Fixture {public LevelData level;public int ax,ay,bx,by,actorX=4;}
        static Report report;
        static string Output=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Reference/Level51Review/Turtle51/PowerItems/ItemContacts"));
        static void Need(bool good,string detail){if(report!=null)report.checks++;if(!good)throw new InvalidOperationException(detail);}
        static string Hash(string text){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();}
        static void Record(ItemCase fixture,TurnResult turn){
            var queue=BoardPlayback.Build(turn.steps,JsonUtility.FromJson<LevelData>(fixture.definitionJson));
            foreach(var item in fixture.itemExpectations){float prefix=0;int foundRoll=0,foundPower=0;foreach(var phase in queue){var tracks=Tracks(phase).ToArray();if(tracks.Any(t=>t.step.turtleRoll?.actorId==item.actorId&&t.step.turtleRoll.sourceId==item.rollSourceId&&t.step.turtleRoll.fromX==item.fromX&&t.step.turtleRoll.toX==item.toX)){item.rollTrackStart+=prefix;foundRoll++;}if(tracks.Any(t=>t.step.kind=="power"&&t.step.powerActivationId==item.triggerSourceId)){item.powerTrackStart+=prefix;foundPower++;}prefix+=phase.duration;}Need(foundRoll==1&&foundPower==1,"Export must bind one actual compiled parent for roll and consumed source.");item.clockConvention="whole_turn";}
            foreach(var step in turn.steps.Where(s=>s.turtleRoll!=null)){var r=step.turtleRoll;fixture.expectations.Add(new TurtleExpectation{actionIndex=0,row=r.row,direction=r.direction,fromX=r.fromX,toX=r.toX,sourceKind=r.sourceKind,sourceId=r.sourceId,requireTravel=r.fromX!=r.toX});}report.fixtures.Add(fixture);report.cases++;
        }
        static void ClockDiagnostic(string name,string definition,string initial,TurnResult raw,Track roll,Track power,Expectation item,IEnumerable<Track> tracks){File.WriteAllText(Path.Combine(Output,"CrossingClockFailure.json"),JsonUtility.ToJson(new ClockFailure{name=name,definitionJson=definition,initialCheckpointJson=initial,expected=roll.start+item.contactLocalTime,actual=power.start,item=item,roll=roll,power=power,raw=raw,tracks=tracks.ToList()},true));}
        static IEnumerable<Track> Tracks(BoardStep step,float start=0,float leadIn=0,float holdAt=0,float holdFor=0){yield return new Track{step=step,start=start,leadIn=leadIn,holdAt=holdAt,holdFor=holdFor};foreach(var t in step.playbackTracks??new List<PlaybackTrack>())foreach(var child in Tracks(t.step,start+BoardPlayback.ClockTime(t.start,leadIn,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return child;}
        static Fixture Make(int row,int direction,int kind,bool endpoint=false)
        {
            // Reuse only an existing stable fixture's INPUT construction. The
            // contact/continuation/source assertions below are independent.
            var factory=typeof(Level51TurtleVerification).GetMethod("Fixture",BindingFlags.NonPublic|BindingFlags.Static);
            Need(factory!=null,"Stable middle-row match-fixture factory is missing.");
            var original=factory.Invoke(null,new object[]{row,direction,"match",false,true});var type=original.GetType();
            var level=(LevelData)type.GetField("level").GetValue(original);
            int powerX=endpoint?(direction>0?8:0):4+direction*2,crateX=4+direction*3;
            level.initialTiles=level.initialTiles.Where(t=>!(t.x==powerX&&t.y==row)&&(endpoint||t.x!=crateX||t.y!=row)).ToArray();
            // Keep the production opening policy. Seekers/Orb are an explicit
            // restored component state below, not new authored opening kinds.
            level.initialPowerUps=new[]{new OpeningPowerCell{x=powerX,y=row,kind=kind==4||kind==5||kind==21?kind:4}};
            if(!endpoint){level.obstacles=level.obstacles.Concat(new[]{new ObstacleCell{x=crateX,y=row,family="crate",hp=1}}).ToArray();level.goals.Single(g=>g.family=="crate").count++;}
            return new Fixture{level=level,ax=(int)type.GetField("ax").GetValue(original),ay=(int)type.GetField("ay").GetValue(original),bx=(int)type.GetField("bx").GetValue(original),by=(int)type.GetField("by").GetValue(original)};
        }
        static void Case(int row,int direction,int kind,bool endpoint=false)
        {
            var input=Make(row,direction,kind,endpoint);var board=new BoardModel(input.level);board.ValidateCampaignOpening();
            Need(input.level.globalLevel==51&&input.level.turtleRollVersion==1,"Fixture escaped Level51 scope.");
            if(kind==7||kind==11||kind==16){var state=board.Checkpoint();state.board.pieces.Single(p=>p.x==(endpoint?(direction>0?8:0):4+direction*2)&&p.y==row&&p.family=="power").power=kind;board=BoardModel.FromCheckpoint(input.level,state);board.ValidateCampaignOpening();}
            string initialCheckpoint=JsonUtility.ToJson(board.Checkpoint());
            var item=board.At(endpoint?(direction>0?8:0):4+direction*2,row).Copy();var crate=endpoint?null:board.At(4+direction*3,row).Copy();var actor=board.At(4,row).Copy();
            Need(item.family=="power"&&item.power==kind,"Expected component power is missing.");
            string before=CampaignReplayRules.Fingerprint(board);var turn=board.Swap(input.ax,input.ay,input.bx,input.by);
            Need(turn.accepted&&board.Moves==22,"One normal component input must cost one native move.");
            var rolls=turn.steps.Where(s=>s.turtleRoll?.actorId==actor.id&&s.turtleRoll.sourceKind=="match").ToArray();
            Need(rolls.Length>0,"Middle-row ordinary side match failed to activate the Turtle.");
            var roll=rolls[0];var meta=roll.turtleRoll;var motion=roll.motion.Single(m=>m.id==actor.id);
            Need(meta.fromX==4&&meta.row==row&&meta.direction==direction&&meta.toX==(direction>0?8:0),"The original roll stopped at a power item instead of continuing to its boundary.");
            if(crate!=null)Need(roll.damage.Count(d=>d.id==crate.id&&d.beforeHP==1&&d.afterHP==0)==1,"The original roll must reach and strike the one-hit crate beyond the item exactly once.");
            float contact=meta.rollStart+Math.Abs(item.x-meta.fromX)*motion.seconds/Math.Abs(meta.toX-meta.fromX);
            var facts=roll.turtlePowerContacts.Where(c=>c.actorId==actor.id&&c.itemId==item.id).ToArray();
            Need(facts.Length==1&&!facts[0].alreadyQueued&&facts[0].power==kind&&facts[0].x==item.x&&facts[0].y==item.y&&facts[0].rollSourceId==meta.sourceId&&Math.Abs(facts[0].time-contact)<.0001f,"Raw power-item contact identity or linear contact clock diverged.");
            var source=turn.steps.Where(s=>s.kind=="power"&&(s.powerSourceSnapshot?.id==item.id||s.removed.Any(r=>r.cause=="source"&&r.piece.id==item.id))).ToArray();
            Need(source.Length==1,"Traversed item must own exactly one real activation, with its original item ID.");
            Need(!string.IsNullOrEmpty(source[0].powerActivationId)&&source[0].powerPlan.kind==kind&&source[0].powerPlan.originX==item.x&&source[0].powerPlan.originY==item.y,"Triggered source ID, standalone kind or original source cell changed.");
            Need(source[0].powerSourceSnapshot?.id==item.id&&source[0].powerSourceSnapshot.family=="power"&&source[0].powerSourceSnapshot.power==kind&&source[0].powerSourceSnapshot.x==item.x&&source[0].powerSourceSnapshot.y==item.y&&
                source[0].turtlePowerTrigger?.itemId==item.id&&source[0].powerActivationId==facts[0].powerActivationId,"Detached activation lost its original source snapshot or exact contact linkage.");
            var removals=turn.steps.SelectMany(s=>s.removed).Where(r=>r.piece.id==item.id).ToArray();
            Need(removals.Length==1&&removals[0].cause=="turtle_power"&&roll.removed.Contains(removals[0])&&Math.Abs(removals[0].time-contact)<.0001f,"The item must retire world ownership exactly once at contact, without a duplicate source removal.");
            Need(turn.steps.Count<512&&turn.steps.Where(s=>s.kind=="power").Select(s=>s.powerActivationId).Distinct().Count()==turn.steps.Count(s=>s.kind=="power"),"Power traversal dropped into a repeated activation loop.");
            if(endpoint)Need(roll.after.pieces.Any(p=>p.id==actor.id&&p.x==item.x&&p.y==item.y)&&source[0].after.pieces.Any(p=>p.id==actor.id&&p.family=="millcart")&&source[0].after.goals.Single(g=>g.family=="millcart").count==1&&source[0].removed.All(r=>r.piece.id!=actor.id),"Detached source removal deleted/collected the Turtle occupying the former power cell.");
            Need(!board.Pieces.Values.Any(p=>p.id==item.id),"The fired item's board ownership survived the complete chain.");
            var queue=BoardPlayback.Build(turn.steps,input.level);var flat=queue.SelectMany(s=>Tracks(s)).ToArray();
            var rawRoll=flat.Single(t=>ReferenceEquals(t.step,roll));
            var activation=flat.Single(t=>t.step.kind=="power"&&t.step.powerActivationId==source[0].powerActivationId);
            Need(rawRoll.leadIn==0&&activation.leadIn>0&&Math.Abs(activation.start-(rawRoll.start+contact))<.0002f,"A newly struck power must enter its launch sequence at the moving Turtle's contact.");
            var checkpoint=board.Checkpoint();var restored=BoardModel.FromCheckpoint(input.level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));
            Need(JsonUtility.ToJson(checkpoint)==JsonUtility.ToJson(restored.Checkpoint()),"Power-item traversal checkpoint/RNG restoration diverged.");
            var movement=new ReplayMove{kind="swap",ax=input.ax,ay=input.ay,bx=input.bx,by=input.by,before=before,after=CampaignReplayRules.Fingerprint(board)};
            var fixture=new ItemCase{name="Item_"+kind+"_Row"+row+"_"+(direction>0?"Right":"Left")+(endpoint?"_Endpoint":""),definitionJson=JsonUtility.ToJson(input.level),seed=input.level.tileSeed,
                route=new CampaignReplay{level=51,seed=input.level.tileSeed,budget=23,expectedStatus=board.Status,actions=new[]{movement}}};
            fixture.definitionSHA256=Hash(fixture.definitionJson);
            fixture.initialCheckpointJson=initialCheckpoint;fixture.initialCheckpointSHA256=Hash(initialCheckpoint);
            fixture.itemExpectations.Add(new Expectation{actionIndex=0,actorId=actor.id,row=row,direction=direction,fromX=meta.fromX,toX=meta.toX,itemId=item.id,itemKind=kind,itemX=item.x,itemY=item.y,downstreamTargetId=crate?.id??0,
                rollSourceId=meta.sourceId,triggerSourceId=source[0].powerActivationId,contactLocalTime=contact,rollTrackStart=rawRoll.start,powerTrackStart=activation.start,sourceLeadIn=activation.leadIn,sourceHoldAt=activation.holdAt,sourceHoldFor=activation.holdFor,downstreamHitLocalTime=crate==null?-1:roll.damage.Single(d=>d.id==crate.id).time});
            Record(fixture,turn);
        }
        static void Extra(int direction,int[] kinds,bool queued)
        {
            const int row=4;
            var factory=typeof(Level51TurtleVerification).GetMethod("Fixture",BindingFlags.NonPublic|BindingFlags.Static);
            var original=factory.Invoke(null,new object[]{row,direction,queued?"power":"match",false,true});var type=original.GetType();
            var input=new Fixture{level=(LevelData)type.GetField("level").GetValue(original),ax=(int)type.GetField("ax").GetValue(original),ay=(int)type.GetField("ay").GetValue(original),bx=(int)type.GetField("bx").GetValue(original),by=(int)type.GetField("by").GetValue(original),actorX=(int)type.GetField("actorX").GetValue(original)};
            var positions=Enumerable.Range(0,kinds.Length).Select(index=>queued?input.actorX+direction*2:input.actorX+direction*(index+1)).ToArray();
            input.level.initialTiles=input.level.initialTiles.Where(t=>t.y!=row||!positions.Contains(t.x)).ToArray();
            input.level.initialPowerUps=input.level.initialPowerUps.Concat(kinds.Select((kind,index)=>new OpeningPowerCell{x=positions[index],y=row,kind=kind==4||kind==5||kind==21?kind:4})).ToArray();
            var board=new BoardModel(input.level);board.ValidateCampaignOpening();var state=board.Checkpoint();
            for(int index=0;index<kinds.Length;index++)state.board.pieces.Single(p=>p.x==positions[index]&&p.y==row&&p.family=="power").power=kinds[index];
            board=BoardModel.FromCheckpoint(input.level,state);board.ValidateCampaignOpening();string initial=JsonUtility.ToJson(board.Checkpoint()),before=CampaignReplayRules.Fingerprint(board);
            var actor=board.At(input.actorX,row).Copy();var items=positions.Select(x=>board.At(x,row).Copy()).ToArray();int earlierOrigin=queued?board.At(input.ax,input.ay).id:0;
            var turn=queued?board.Tap(input.ax,input.ay):board.Swap(input.ax,input.ay,input.bx,input.by);
            Need(turn.accepted&&board.Moves==22,"Queued/multiple component must cost one normal move.");
            var roll=turn.steps.First(s=>s.turtleRoll!=null);var meta=roll.turtleRoll;var motion=roll.motion.Single(m=>m.id==actor.id);
            Need(meta.actorId==actor.id&&meta.direction==direction&&meta.row==row&&meta.toX==(direction>0?8:0),"Queued or multiple power items interrupted the first roll.");
            var queue=BoardPlayback.Build(turn.steps,input.level);var tracks=queue.SelectMany(s=>Tracks(s)).ToArray();var rollTrack=tracks.Single(t=>ReferenceEquals(t.step,roll));
            var fixture=new ItemCase{name=(queued?"Queued_":"Multiple_")+string.Join("_",kinds)+"_"+(direction>0?"Right":"Left"),definitionJson=JsonUtility.ToJson(input.level),initialCheckpointJson=initial,seed=input.level.tileSeed,
                route=new CampaignReplay{level=51,seed=input.level.tileSeed,budget=23,expectedStatus=board.Status,actions=new[]{new ReplayMove{kind=queued?"tap":"swap",ax=input.ax,ay=input.ay,bx=input.bx,by=input.by,before=before,after=CampaignReplayRules.Fingerprint(board)}}}};
            fixture.definitionSHA256=Hash(fixture.definitionJson);fixture.initialCheckpointSHA256=Hash(initial);
            var sourceIds=new HashSet<string>();
            for(int index=0;index<items.Length;index++){
                var item=items[index];float time=meta.rollStart+Math.Abs(item.x-meta.fromX)*motion.seconds/Math.Abs(meta.toX-meta.fromX);
                var fact=roll.turtlePowerContacts.Single(c=>c.itemId==item.id);
                Need(fact.alreadyQueued==queued&&fact.actorId==actor.id&&fact.power==item.power&&fact.x==item.x&&fact.y==row&&Math.Abs(fact.time-time)<.0001f,"Multiple/queued contact metadata diverged.");
                var source=turn.steps.Single(s=>s.kind=="power"&&s.powerSourceSnapshot?.id==item.id);
                Need(source.powerPlan.kind==item.power&&source.powerPlan.originX==item.x&&source.powerPlan.originY==row&&sourceIds.Add(source.powerActivationId)&&source.powerActivationId==fact.powerActivationId,"Detached multiple/queued source changed identity/origin or fired twice.");
                var removal=turn.steps.SelectMany(s=>s.removed).Where(r=>r.piece.id==item.id).ToArray();
                Need(removal.Length==1&&removal[0].cause=="turtle_power"&&roll.removed.Contains(removal[0])&&Math.Abs(removal[0].time-time)<.0001f,"Multiple/queued item world ownership must retire once at crossing.");
                var compiled=tracks.Single(t=>t.step.kind=="power"&&t.step.powerActivationId==source.powerActivationId);
                var expected=new Expectation{actionIndex=0,actorId=actor.id,row=row,direction=direction,fromX=meta.fromX,toX=meta.toX,itemId=item.id,itemKind=item.power,itemX=item.x,itemY=row,rollSourceId=meta.sourceId,triggerSourceId=source.powerActivationId,contactLocalTime=time,rollTrackStart=rollTrack.start,powerTrackStart=compiled.start,sourceLeadIn=compiled.leadIn,sourceHoldAt=compiled.holdAt,sourceHoldFor=compiled.holdFor,alreadyQueued=queued,downstreamHitLocalTime=-1};
                if(queued){
                    var first=turn.steps.First(s=>s.kind=="power"&&s.removed.Any(r=>r.cause=="source"&&r.piece.id==earlierOrigin));
                    float earlierTime=first.triggerTime+first.powerPlan.TileAt(item.x,row).hit;
                    Need(source.triggerOriginId==earlierOrigin&&Math.Abs(source.triggerTime-earlierTime)<.0001f,"Traversing an already-queued item changed its earlier legitimate trigger origin/clock.");
                    Need(compiled.leadIn>0&&compiled.start<=rollTrack.start+time+.0002f,"A queued power must keep its earlier startup and visible anticipation.");
                    expected.priorTriggerOriginId=earlierOrigin;expected.priorTriggerTime=earlierTime;
                }else {if(compiled.leadIn<=0||Math.Abs(compiled.start-rollTrack.start-time)>=.0002f)ClockDiagnostic(fixture.name,fixture.definitionJson,initial,turn,rollTrack,compiled,expected,tracks);Need(compiled.leadIn>0&&Math.Abs(compiled.start-rollTrack.start-time)<.0002f,"Each newly struck power must enter its launch sequence at its own crossing.");}
                fixture.itemExpectations.Add(expected);
            }
            Need(turn.steps.Count<512&&turn.steps.Where(s=>s.kind=="power").Select(s=>s.powerActivationId).Distinct().Count()==turn.steps.Count(s=>s.kind=="power"),"Multiple/queued sources caused a repeated/indefinite activation chain.");
            var checkpoint=board.Checkpoint();var restored=BoardModel.FromCheckpoint(input.level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(checkpoint)));Need(JsonUtility.ToJson(checkpoint)==JsonUtility.ToJson(restored.Checkpoint()),"Multiple/queued checkpoint and RNG diverged.");Record(fixture,turn);
        }
        internal static ItemCase Competing(int kind,bool record=true)
        {
            var cells=Enumerable.Range(0,81).Select(k=>new Cell(k%9,k/9)).ToArray();int[] palette={1,2,4,5};
            var obstacles=new[]{new ObstacleCell{family="millcart",x=4,y=4,hp=1},new ObstacleCell{family="crate",x=3,y=3,hp=3},new ObstacleCell{family="crate",x=8,y=2,hp=2}};
            // Doc 486: Turtle levels refill between chained power-ups only for
            // Rocket-to-Rocket chains. The vertical Rocket at (1,2) is struck
            // first, so the actor and item still fall before the competing Bomb.
            var powers=new[]{new OpeningPowerCell{x=0,y=2,kind=4},new OpeningPowerCell{x=1,y=2,kind=5},new OpeningPowerCell{x=3,y=2,kind=21},new OpeningPowerCell{x=6,y=4,kind=kind==4||kind==5||kind==21?kind:4}};
            var level=new LevelData{id="C02_L051",globalLevel=51,columns=9,rows=9,tileSeed=51023,movesProposal=23,tilePaletteVersion=1,chapterTwoReferenceVersion=1,turtleRollVersion=1,millCartCrateSweep=true,millCartSweepVersion=1,anchoredCrates=true,activeColors=palette,activeCells=cells,spawnPoints=Array.Empty<Cell>(),obstacles=obstacles,initialPowerUps=powers,
                goals=new[]{new Goal{family="crate",count=2},new Goal{family="millcart",count=1}},mossRegrowth=new GrowthRule{enabled=false}};
            level.initialTiles=cells.Where(c=>!obstacles.Any(o=>o.x==c.x&&o.y==c.y)&&!powers.Any(p=>p.x==c.x&&p.y==c.y)).Select(c=>new GemCell{x=c.x,y=c.y,color=palette[(c.x+2*c.y)%4]}).ToArray();
            var board=new BoardModel(level);board.ValidateCampaignOpening();var initial=board.Checkpoint();initial.board.pieces.Single(p=>p.x==6&&p.y==4).power=kind;board=BoardModel.FromCheckpoint(level,initial);board.ValidateCampaignOpening();
            var actor=board.At(4,4).Copy();var item=board.At(6,4).Copy();int competing=board.At(3,2).id;string checkpointJson=JsonUtility.ToJson(board.Checkpoint()),before=CampaignReplayRules.Fingerprint(board);
            var turn=board.Tap(0,2);Need(turn.accepted&&board.Moves==22,"Competing/prior-fall case must use one normal power tap.");
            var roll=turn.steps.First(s=>s.turtlePowerContacts.Any(c=>c.itemId==item.id));var meta=roll.turtleRoll;var fact=roll.turtlePowerContacts.Single(c=>c.itemId==item.id);
            var bomb=turn.steps.Single(s=>s.kind=="power"&&s.removed.Any(r=>r.piece.id==competing&&r.cause=="source"));
            Need(turn.steps.IndexOf(bomb)<turn.steps.IndexOf(roll)&&turn.steps.TakeWhile(s=>s!=bomb).Any(s=>s.kind=="gravity"&&s.motion.Any(m=>m.id==actor.id&&m.fromY==4&&m.toY==3)&&s.motion.Any(m=>m.id==item.id&&m.fromY==4&&m.toY==3)),"Fixture must really fall both actor and unqueued item before the competing Bomb, not merely declare a prior-fall case.");
            Need(meta.actorId==actor.id&&meta.row==3&&meta.fromX==4&&meta.toX==8&&!fact.alreadyQueued&&fact.x==6&&fact.y==3,"The later Bomb must trigger a continuing roll through a new, previously fallen item.");
            var source=turn.steps.Single(s=>s.kind=="power"&&s.powerSourceSnapshot?.id==item.id);
            Need(source.powerSourceSnapshot.power==kind&&source.powerSourceSnapshot.x==6&&source.powerSourceSnapshot.y==3&&source.powerActivationId==fact.powerActivationId,"Competing activation changed the consumed item's identity/contact origin.");
            var world=turn.steps.SelectMany(s=>s.removed).Where(r=>r.piece.id==item.id).ToArray();Need(world.Length==1&&world[0].cause=="turtle_power"&&Math.Abs(world[0].time-fact.time)<.0001f,"Competing consumed source has duplicate or mistimed world ownership.");
            var tracks=BoardPlayback.Build(turn.steps,level).SelectMany(s=>Tracks(s)).ToArray();var rollTrack=tracks.Single(t=>ReferenceEquals(t.step,roll));var powerTrack=tracks.Single(t=>t.step.kind=="power"&&t.step.powerActivationId==source.powerActivationId);
            var motion=roll.motion.Single(m=>m.id==actor.id);float contact=meta.rollStart+Math.Abs(fact.x-meta.fromX)*motion.seconds/Math.Abs(meta.toX-meta.fromX);
            if(powerTrack.leadIn<=0||Math.Abs(powerTrack.start-rollTrack.start-contact)>=.0002f)ClockDiagnostic("Competing_PriorFall_"+kind,JsonUtility.ToJson(level),checkpointJson,turn,rollTrack,powerTrack,new Expectation{itemId=item.id,itemKind=kind,actorId=actor.id,row=meta.row,itemX=fact.x,itemY=fact.y,contactLocalTime=contact,rollSourceId=meta.sourceId,triggerSourceId=source.powerActivationId},tracks);
            Need(powerTrack.leadIn>0&&Math.Abs(powerTrack.start-rollTrack.start-contact)<.0002f,"A newly struck power must enter its launch sequence at its exact crossing while other effects resolve.");
            Need(turn.steps.Count<512,"Competing power-item chain failed to terminate.");var settled=board.Checkpoint();var restored=BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(settled)));Need(JsonUtility.ToJson(settled)==JsonUtility.ToJson(restored.Checkpoint()),"Competing power-item checkpoint/RNG diverged.");
            var fixture=new ItemCase{name="Competing_PriorFall_"+kind,definitionJson=JsonUtility.ToJson(level),initialCheckpointJson=checkpointJson,seed=level.tileSeed,route=new CampaignReplay{level=51,seed=level.tileSeed,budget=23,expectedStatus=board.Status,actions=new[]{new ReplayMove{kind="tap",ax=0,ay=2,before=before,after=CampaignReplayRules.Fingerprint(board)}}}};
            fixture.definitionSHA256=Hash(fixture.definitionJson);fixture.initialCheckpointSHA256=Hash(checkpointJson);fixture.itemExpectations.Add(new Expectation{actionIndex=0,actorId=actor.id,row=meta.row,direction=meta.direction,fromX=meta.fromX,toX=meta.toX,itemId=item.id,itemKind=kind,itemX=fact.x,itemY=fact.y,rollSourceId=meta.sourceId,triggerSourceId=source.powerActivationId,contactLocalTime=contact,rollTrackStart=rollTrack.start,powerTrackStart=powerTrack.start,sourceLeadIn=powerTrack.leadIn,sourceHoldAt=powerTrack.holdAt,sourceHoldFor=powerTrack.holdFor,downstreamHitLocalTime=-1});
            if(record)Record(fixture,turn);
            return fixture;
        }
        static void OneCell(int direction)
        {
            const int row=4;var factory=typeof(Level51TurtleVerification).GetMethod("Fixture",BindingFlags.NonPublic|BindingFlags.Static);var original=factory.Invoke(null,new object[]{row,direction,"match",false,true});var type=original.GetType();var level=(LevelData)type.GetField("level").GetValue(original);
            int itemX=4+direction,barrierX=4+direction*2;
            level.initialTiles=level.initialTiles.Where(t=>!(t.y==row&&(t.x==itemX||t.x==barrierX))&&!(t.y==row-1&&t.x==itemX)).ToArray();
            level.initialPowerUps=new[]{new OpeningPowerCell{x=itemX,y=row,kind=4}};
            level.obstacles=level.obstacles.Concat(new[]{new ObstacleCell{family="ironseal",hp=1,x=barrierX,y=row},new ObstacleCell{family="crate",hp=2,x=itemX,y=row-1}}).ToArray();level.goals.Single(g=>g.family=="crate").count++;level.goals=level.goals.Concat(new[]{new Goal{family="ironseal",count=1}}).ToArray();
            var board=new BoardModel(level);board.ValidateCampaignOpening();var actor=board.At(4,row).Copy();var item=board.At(itemX,row).Copy();var barrier=board.At(barrierX,row).Copy();string initial=JsonUtility.ToJson(board.Checkpoint()),before=CampaignReplayRules.Fingerprint(board);
            var move=new ReplayMove{kind="swap",ax=(int)type.GetField("ax").GetValue(original),ay=(int)type.GetField("ay").GetValue(original),bx=(int)type.GetField("bx").GetValue(original),by=(int)type.GetField("by").GetValue(original),before=before};var turn=board.Swap(move.ax,move.ay,move.bx,move.by);move.after=CampaignReplayRules.Fingerprint(board);
            Need(turn.accepted&&board.Moves==22,"Explicit one-cell component must use one normal side-match swap.");var roll=turn.steps.First(s=>s.turtleRoll!=null);var meta=roll.turtleRoll;
            Need(meta.actorId==actor.id&&meta.fromX==4&&meta.toX==itemX&&meta.row==row&&meta.direction==direction,"One-cell component must end on the passed item cell.");
            Need(roll.damage.All(d=>d.id!=barrier.id)&&roll.after.pieces.Any(p=>p.id==barrier.id&&p.hp==1),"Power-only obstacle must block the short roll without a strike; later power hits are separate.");
            var fact=roll.turtlePowerContacts.Single(c=>c.itemId==item.id);var source=turn.steps.Single(s=>s.kind=="power"&&s.powerSourceSnapshot?.id==item.id);
            Need(!fact.alreadyQueued&&Math.Abs(fact.time-.30f)<.0001f&&source.after.pieces.Any(p=>p.id==actor.id)&&source.after.goals.Single(g=>g.family=="millcart").count==1,"Short endpoint activation lost its original Turtle or contact identity.");
            var world=turn.steps.SelectMany(s=>s.removed).Where(r=>r.piece.id==item.id).ToArray();Need(world.Length==1&&world[0].cause=="turtle_power"&&roll.removed.Contains(world[0]),"One-cell item must have one world retirement.");
            var tracks=BoardPlayback.Build(turn.steps,level).SelectMany(s=>Tracks(s)).ToArray();var rt=tracks.Single(t=>ReferenceEquals(t.step,roll));var pt=tracks.Single(t=>t.step.kind=="power"&&t.step.powerActivationId==source.powerActivationId);Need(pt.leadIn>0&&Math.Abs(pt.start-rt.start-fact.time)<.0002f,"One-cell item activation must enter its launch sequence at the physical crossing.");
            var fixture=new ItemCase{name="OneCell_Item_Right".Replace("Right",direction>0?"Right":"Left"),caseType="one_cell",definitionJson=JsonUtility.ToJson(level),initialCheckpointJson=initial,seed=level.tileSeed,route=new CampaignReplay{level=51,seed=level.tileSeed,budget=23,expectedStatus=board.Status,actions=new[]{move}}};fixture.definitionSHA256=Hash(fixture.definitionJson);fixture.initialCheckpointSHA256=Hash(initial);
            fixture.itemExpectations.Add(new Expectation{actionIndex=0,actorId=actor.id,row=row,direction=direction,fromX=4,toX=itemX,itemId=item.id,itemKind=4,itemX=itemX,itemY=row,rollSourceId=meta.sourceId,triggerSourceId=source.powerActivationId,contactLocalTime=fact.time,rollTrackStart=rt.start,powerTrackStart=pt.start,sourceLeadIn=pt.leadIn,sourceHoldAt=pt.holdAt,sourceHoldFor=pt.holdFor,downstreamHitLocalTime=-1});
            var settled=board.Checkpoint();Need(JsonUtility.ToJson(settled)==JsonUtility.ToJson(BoardModel.FromCheckpoint(level,JsonUtility.FromJson<BoardCheckpoint>(JsonUtility.ToJson(settled))).Checkpoint()),"One-cell component checkpoint/RNG changed.");Record(fixture,turn);
        }
        public static void RunNative()
        {
            report=new Report();Directory.CreateDirectory(Output);
            try{foreach(int row in new[]{2,4,6})foreach(int direction in new[]{-1,1})foreach(int kind in new[]{4,5,21,11,16,7})Case(row,direction,kind);foreach(int direction in new[]{-1,1})foreach(int kind in new[]{4,5,21,11,16,7})Case(4,direction,kind,true);foreach(int direction in new[]{-1,1}){foreach(int kind in new[]{4,5,21,11,16,7})Extra(direction,new[]{kind},true);Extra(direction,new[]{4,5,21},false);Extra(direction,new[]{11,16,7},false);}foreach(int kind in new[]{4,5,21,11,16,7})Competing(kind);foreach(int direction in new[]{-1,1})OneCell(direction);report.status="PASS_LEVEL51_POWER_ITEM_CONTACTS";Debug.Log(report.status+" checks="+report.checks+" cases="+report.cases);}
            catch(Exception error){report.status="FAIL_LEVEL51_POWER_ITEM_CONTACTS";report.error=error.ToString();Debug.LogException(error);}
            File.WriteAllText(Path.Combine(Output,"Verification.json"),JsonUtility.ToJson(report,true));var authored=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Verification/Campaign/Chapter2Draft/C02_L051.json"));File.WriteAllText(Path.Combine(Output,"PowerItemScenarios.json"),JsonUtility.ToJson(new Bundle{definitionSHA256=Hash(File.ReadAllText(authored)),cases=report.fixtures},true));if(Application.isBatchMode)EditorApplication.Exit(report.status.StartsWith("PASS_")?0:1);
        }
    }
}
#endif
