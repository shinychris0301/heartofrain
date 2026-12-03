#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.M48;
using HeartOfTheRain.App.Profile;
using UnityEditor;
using UnityEngine;

namespace HeartOfTheRain.Verification {
 public static class Level59RenderFixVerification {
  public const string DefinitionSHA="b27ca0ee60548e93d3111174e78efc6dcfcf2b036e39c2d7ff0e4659bdc261e2";
  public static string Project=>Directory.GetParent(Application.dataPath).Parent.FullName;
  public static string Review=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level059DeviceReview/RenderFixReview");
  public static string Native=>Path.Combine(Review,"Native");
  public static string DefinitionPath=>Path.Combine(Project,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L059.json");
  public static string HashFile(string path)=>ProfileJson.Hash(File.ReadAllText(path));
  public static LevelData ReadLevel()=>JsonUtility.FromJson<LevelData>(File.ReadAllText(DefinitionPath));
  [Serializable] public class Case {public string name,caseType="natural";public int seed;public bool component;public CampaignReplay route;public List<Expectation> expectations=new List<Expectation>();public List<ItemExpectation> itemExpectations=new List<ItemExpectation>();}
  [Serializable] public class Cases {public int version=1,level=59;public string definitionSHA256;public List<Case> cases=new List<Case>();}
  [Serializable] public class ActionRow {public int seed,actionIndex,turn,moves,ghosts,violets,millcarts;public string before,after,checkpointSHA256,rawSHA256;}
  [Serializable] public class OpeningRow {public int seed,legalSwaps;public string scope="Measured opening legal swaps; no alternate-route simulations.";}
  [Serializable] public class Fact {public string fixture,kind,family,activation;public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP,beforeColor,afterColor,phaseIndex;public float localTime,contactGlobal,phasePrefix,trackStart,lead,holdAt,holdFor;}
  [Serializable] public class CartLeg {public string fixture,kind;public int seed,actionIndex,rawStepIndex,id;public float fromX,fromY,toX,toY;}
  [Serializable] public class Delivery {public string fixture,cause;public int seed,actionIndex,rawStepIndex,id,x,y;public float time;}
  [Serializable] public class MechanicFacts {public int version=1,level=59;public string definitionSHA256,scope="Full Turtle59 natural source-owned grass/Spirit Box damage, actor-source clocks, consumed power items and raw Turtle motions/deliveries. Physical proof is separate.";public List<Fact> damage=new List<Fact>();public List<CartLeg> cartMotions=new List<CartLeg>();public List<Delivery> deliveries=new List<Delivery>();public int powerSteps;}
  [Serializable] public class Report {
   public string status="RUNNING_LEVEL59_RENDER_FIX_NATIVE",error="",unity,definitionSHA256,sourceManifestSHA256,scope="Canonical Unity2022 exact prior full-Turtle59 routes and full raw/checkpoint/RNG identity after the grass visibility fix. Source clocks and model mechanics requalified; actual Screen and Android are separate.";
   public int checks,workerJobs,priorIdentityRows,actorSourceChecks,powerItemContacts,grassPasses,spiritStops,finalSpiritStops,siblingStops,turtleFalls,multiActorSources;public List<ActionRow> actions=new List<ActionRow>();public List<OpeningRow> openings=new List<OpeningRow>();public List<string> diagnostics=new List<string>();
  }
  [Serializable] public class FirstAction {
   public int level=59,seed,ax,ay,bx,by,turn,moves,ghosts,violets,millcarts;public string status="PASS_NATIVE_FIRST_ACTION",scope="Actual authored existing59 route first action; model metadata only.",kind,before,after,definitionSHA256,sourceManifestSHA256,rawTurnPath,rawTurnSHA256,checkpointSHA256;
  }
  static Report report;static MechanicFacts facts;static Cases coverage;static readonly List<CampaignReplay> routes=new List<CampaignReplay>();
  static void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
  static int Goal(BoardModel b,string f)=>b.Goals.TryGetValue(f,out int n)?n:0;
  static int Goal(BoardSnapshot b,string f)=>b.goals.FirstOrDefault(g=>g.family==f)?.count??0;
  static bool Connected(IEnumerable<Piece> pieces,int columns){var all=new HashSet<int>(pieces.Select(p=>p.y*columns+p.x));if(all.Count==0)return false;var seen=new HashSet<int>();var queue=new Queue<int>();queue.Enqueue(all.First());while(queue.Count>0){int k=queue.Dequeue();if(!seen.Add(k))continue;int x=k%columns,y=k/columns;foreach(var d in new[]{new Cell(-1,0),new Cell(1,0),new Cell(0,-1),new Cell(0,1)}){int nx=x+d.x,ny=y+d.y;if(nx<0||nx>=columns||ny<0)continue;int key=ny*columns+nx;if(all.Contains(key)&&!seen.Contains(key))queue.Enqueue(key);}}return seen.SetEquals(all);}
  static void Save(string path,object value)=>File.WriteAllText(path,JsonUtility.ToJson(value,true)+"\n");
  static TurnResult Apply(BoardModel b,ReplayMove a)=>a.kind=="tap"?b.Tap(a.ax,a.ay):b.Swap(a.ax,a.ay,a.bx,a.by);
  static ReplayMove CopyMove(ReplayMove a)=>new ReplayMove{kind=a.kind,ax=a.ax,ay=a.ay,bx=a.bx,by=a.by,before=a.before,after=a.after};
  static void Publish(){Save(Path.Combine(Native,"CurrentReplays.json"),new CampaignReplaySet{milestone="Full Turtle59 Waterkeepers' Steps",scope="Only existing saved native59 data; fixed configured seeds; exact normal model commands, no boosters or injected powers.",runs=routes.ToArray()});Save(Path.Combine(Native,"Coverage.json"),coverage);Save(Path.Combine(Native,"MechanicFacts.json"),facts);Save(Path.Combine(Native,"Verification.json"),report);}
  static void Conservation(BoardModel b){b.Validate();Check(Goal(b,"violet")==b.Pieces.Values.Count(p=>p.family=="violet"),"Grass goal/world cells differ.");Check(Goal(b,"millcart")==b.Pieces.Values.Count(p=>p.family=="millcart"),"Turtle goal/world identities differ.");Check((Goal(b,"ghost")==0)==!b.Pieces.Values.Any(p=>p.family=="ghostbox"),"Spirit Boxes must persist until the shared quota is exhausted.");Check(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>new[]{1,2,4,5}.Contains(p.color)),"Reserved regular palette color.");}
  static void Initial(LevelData l,int seed){
   var b=new BoardModel(l,(uint)seed);b.ValidateCampaignOpening();Conservation(b);
   Check(l.globalLevel==59&&l.id=="C02_L059"&&l.chapterTwoReferenceVersion==1&&l.turtleRollVersion==1&&l.millCartSweepVersion==1&&l.millCartEggSweep&&l.ghostReleaseLimitPerTurn==-1,"Full approved Turtle59 mechanics flags differ.");
   Check(b.Active.Count==l.activeCells.Length&&b.Pieces.Count==l.activeCells.Length&&b.Pieces.Values.Count(p=>p.family=="gem")==l.initialTiles.Length&&l.initialTiles.All(t=>b.At(t.x,t.y)?.family=="gem"&&b.At(t.x,t.y).color==t.color),"Exact existing opening occupancy/colors differ.");
   Check(new[]{"violet","ghostbox","millcart"}.All(f=>b.Pieces.Values.Count(p=>p.family==f)==l.obstacles.Count(o=>o.family==f)&&b.Pieces.Values.Where(p=>p.family==f).All(p=>p.hp==l.obstacles.Single(o=>o.family==f&&o.x==p.x&&o.y==p.y).hp)),"Existing obstacle actor positions/HP differ.");
   Check(l.initialPowerUps.Length==0&&l.goals.All(g=>Goal(b,g.family)==g.count)&&b.Moves==l.movesProposal,"Data-bound opening goals/budget/starters differ.");Save(Path.Combine(Native,"OpeningSnapshot_"+seed+".json"),b.Snapshot());
   string cp=JsonUtility.ToJson(b.Checkpoint());Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp)).Checkpoint())==cp,"Opening CP/RNG roundtrip differs.");Check(!b.Tap(-1,0).accepted&&JsonUtility.ToJson(b.Checkpoint())==cp,"Out-of-grid model tap consumed CP/RNG.");
   bool rejected=false;foreach(var p in b.Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.id)){foreach(var d in new[]{new Cell(1,0),new Cell(0,1)}){var q=b.At(p.x+d.x,p.y+d.y);if(q?.family!="gem")continue;var clone=BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp));if(!clone.Swap(p.x,p.y,q.x,q.y).accepted){Check(JsonUtility.ToJson(clone.Checkpoint())==cp,"Rejected swap changed CP/RNG.");rejected=true;break;}}if(rejected)break;}Check(rejected,"One actual rejected adjacent swap required.");var legal=b.LegalSwaps();Check(legal.Count>0,"A legal opening command is required.");report.openings.Add(new OpeningRow{seed=seed,legalSwaps=legal.Count});
  }
  static List<ReplayMove> Choices(BoardModel b,int branches)=>(List<ReplayMove>)typeof(ChapterTwoReferenceSolver).GetMethod("Choices",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{b,branches});
  sealed class Node {public BoardCheckpoint cp;public List<ReplayMove> path;public double score;}
  static double Score(BoardModel b,int policy){return -(Goal(b,"ghost")*(policy==1?140:100)+Goal(b,"violet")*(policy==2?140:100)+Goal(b,"millcart")*260)+b.Pieces.Values.Count(p=>p.family=="power")*10;}
  static CampaignReplay Archived(LevelData l,int seed){
   string path=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level059DeviceReview/TurtleReview/Native/CurrentReplays.json");var route=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(path)).runs.SingleOrDefault(r=>r.level==59&&r.seed==seed);if(route==null)return null;
   var b=new BoardModel(l,(uint)seed);foreach(var a in route.actions)if(!CampaignReplayRules.Apply(b,a,out var t,out string why)){report.diagnostics.Add("Prior full-Turtle route does not match render-only update: "+why);return null;}
   if(b.Status!="Won")return null;report.diagnostics.Add("Exact prior full-Turtle route replayed; prior route SHA="+HashFile(path));return route;
  }
  static CampaignReplay SearchOriginal(LevelData l,int seed,int milliseconds){
   var watch=System.Diagnostics.Stopwatch.StartNew();var opening=new BoardModel(l,(uint)seed);
   for(int policy=0;policy<3&&watch.ElapsedMilliseconds<milliseconds;policy++){
    var frontier=new List<Node>{new Node{cp=opening.Checkpoint(),path=new List<ReplayMove>(),score=Score(opening,policy)}};
    for(int depth=0;depth<l.movesProposal&&frontier.Count>0&&watch.ElapsedMilliseconds<milliseconds;depth++){
     var children=new Dictionary<string,Node>();
     foreach(var n in frontier){var source=BoardModel.FromCheckpoint(l,n.cp);foreach(var proposal in Choices(source,14)){
      if(watch.ElapsedMilliseconds>=milliseconds)break;var b=BoardModel.FromCheckpoint(l,n.cp);var m=CopyMove(proposal);m.before=CampaignReplayRules.Fingerprint(b);var turn=Apply(b,m);if(!turn.accepted)continue;b.Validate();m.after=CampaignReplayRules.Fingerprint(b);var path=new List<ReplayMove>(n.path){m};
      if(b.Status=="Won")return new CampaignReplay{level=59,seed=seed,budget=22,expectedStatus="Won",actions=path.ToArray()};if(b.Status!="Playing")continue;
      var cp=b.Checkpoint();string key=m.after+"/"+cp.random+"/"+cp.nextId;var child=new Node{cp=cp,path=path,score=Score(b,policy)};if(!children.TryGetValue(key,out var prior)||child.score>prior.score)children[key]=child;
     }}frontier=children.OrderByDescending(k=>k.Value.score).ThenBy(k=>k.Key,StringComparer.Ordinal).Take(6+policy*2).Select(k=>k.Value).ToList();
    }
   }return null;
  }
  sealed class Track {public BoardStep step;public float start,lead,holdAt,holdFor;}
  static IEnumerable<Track> Tracks(BoardStep s,float start=0,float lead=0,float holdAt=0,float holdFor=0){
   yield return new Track{step=s,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
   foreach(var t in s.playbackTracks??new List<PlaybackTrack>())foreach(var c in Tracks(t.step,start+BoardPlayback.ClockTime(t.start,lead,holdAt,holdFor),t.leadIn,t.holdAt,t.holdFor))yield return c;
  }
  static (Track track,int phase,float prefix) Owner(List<BoardStep> queue,BoardStep raw){
   var found=new List<(Track,int,float)>();float prefix=0;
   for(int p=0;p<queue.Count;p++){foreach(var t in Tracks(queue[p]).Where(t=>ReferenceEquals(t.step,raw)||t.step.kind==raw.kind&&ReferenceEquals(t.step.before,raw.before)&&ReferenceEquals(t.step.after,raw.after)&&ReferenceEquals(t.step.damage,raw.damage)))found.Add((t,p,prefix));prefix+=queue[p].duration;}
   Check(found.Count==1,"A stage source needs one immutable compiled owner: "+raw.kind);return found.Single();
  }
  static void Record(LevelData l,CampaignReplay replay){
   string fixture="Natural_"+replay.seed;var b=new BoardModel(l,(uint)replay.seed);var initialActors=new HashSet<int>(b.Pieces.Values.Where(p=>p.family=="millcart").Select(p=>p.id));var delivered=new HashSet<int>();
   for(int index=0;index<replay.actions.Length;index++){
    var a=replay.actions[index];string cp=JsonUtility.ToJson(b.Checkpoint());b=BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp));Check(JsonUtility.ToJson(b.Checkpoint())==cp&&CampaignReplayRules.Fingerprint(b)==a.before,"Before action CP/RNG/fingerprint differs.");int moves=b.Moves;Check(CampaignReplayRules.Apply(b,a,out var turn,out string error),error);Check(b.Moves==moves-1,"Accepted command must cost one move.");Conservation(b);
    string raw=JsonUtility.ToJson(turn),after=JsonUtility.ToJson(b.Checkpoint()),stem=fixture+"_A"+index;File.WriteAllText(Path.Combine(Native,"RawTurns",stem+".json"),raw);File.WriteAllText(Path.Combine(Native,"Checkpoints",stem+".json"),after);var queue=BoardPlayback.Build(turn.steps,l);Check(JsonUtility.ToJson(turn)==raw&&JsonUtility.ToJson(b.Checkpoint())==after,"Compiler changed raw/model/RNG.");SaveCompiled(stem,queue);
    for(int si=0;si<turn.steps.Count;si++){
     var step=turn.steps[si];if(step.kind=="power")facts.powerSteps++;int ghostDelta=Goal(step.before,"ghost")-Goal(step.after,"ghost");Check(ghostDelta>=0&&ghostDelta==step.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount),"Shared Spirit collection quota/conservation differs.");
     var ds=step.damage.Where(d=>d.family=="violet"||d.family=="ghostbox"||d.family=="millcart").ToArray();if(ds.Length>0){var owner=Owner(queue,step);foreach(var d in ds){Check(d.family=="violet"?d.beforeHP==1&&d.afterHP==0:d.beforeHP==1&&(d.afterHP==1||d.afterHP==0&&Goal(step.after,"ghost")==0),"Existing grass/Spirit/Turtle actor HP state differs.");facts.damage.Add(new Fact{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,rawDamageIndex=step.damage.IndexOf(d),kind=step.kind,family=d.family,activation=d.activation,rootId=d.id,x=d.x,y=d.y,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeCoverHP=d.beforeCoverHP,afterCoverHP=d.afterCoverHP,beforeColor=d.beforeColor,afterColor=d.afterColor,localTime=d.time,phaseIndex=owner.phase,phasePrefix=owner.prefix,trackStart=owner.prefix+owner.track.start,lead=owner.track.lead,holdAt=owner.track.holdAt,holdFor=owner.track.holdFor,contactGlobal=owner.prefix+owner.track.start+BoardPlayback.ClockTime(d.time,owner.track.lead,owner.track.holdAt,owner.track.holdFor)});}}
     foreach(var m in step.motion.Where(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY))){var prior=step.before.pieces.SingleOrDefault(p=>p.id==m.id&&p.family=="millcart");if(prior==null)continue;Check(initialActors.Contains(prior.id)&&prior.hp==1,"Legacy actor movement borrowed an unknown ID.");facts.cartMotions.Add(new CartLeg{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,kind=step.kind,id=prior.id,fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY});}
     var retired=step.removed.Where(r=>r.piece.family=="millcart").ToArray();Check(retired.Length==Goal(step.before,"millcart")-Goal(step.after,"millcart"),"Legacy actor delivery must conserve removal and goal decrement.");foreach(var r in retired){Check(initialActors.Contains(r.piece.id)&&delivered.Add(r.piece.id)&&r.piece.y==l.activeCells.Where(c=>c.x==r.piece.x).Min(c=>c.y),"Actor delivery must be at actual column bottom, exactly once for each initial ID.");facts.deliveries.Add(new Delivery{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,id=r.piece.id,x=r.piece.x,y=r.piece.y,cause=r.cause,time=r.time});}
    }
    var previous=JsonUtility.FromJson<Report>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level059DeviceReview/TurtleReview/Native/Verification.json"))).actions.Single(v=>v.seed==replay.seed&&v.actionIndex==index);
    Check(previous.before==a.before&&previous.after==a.after&&previous.checkpointSHA256==ProfileJson.Hash(after)&&previous.rawSHA256==ProfileJson.Hash(raw),"Presentation-only fix changed prior raw/model/checkpoint/RNG.");report.priorIdentityRows++;
    Observe(coverage.cases.Single(c=>c.seed==replay.seed),turn,queue,index);
    report.actions.Add(new ActionRow{seed=replay.seed,actionIndex=index,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,ghosts=Goal(b,"ghost"),violets=Goal(b,"violet"),millcarts=Goal(b,"millcart"),checkpointSHA256=ProfileJson.Hash(after),rawSHA256=ProfileJson.Hash(raw)});
    if(index==0&&replay.seed==l.tileSeed)Save(Path.Combine(Native,"FirstActionAudit.json"),new FirstAction{seed=replay.seed,kind=a.kind,ax=a.ax,ay=a.ay,bx=a.bx,by=a.by,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,ghosts=Goal(b,"ghost"),violets=Goal(b,"violet"),millcarts=Goal(b,"millcart"),definitionSHA256=DefinitionSHA,sourceManifestSHA256=report.sourceManifestSHA256,rawTurnPath="Verification/Campaign/Chapter2Draft/Level059DeviceReview/RenderFixReview/Native/RawTurns/"+stem+".json",rawTurnSHA256=ProfileJson.Hash(raw),checkpointSHA256=ProfileJson.Hash(after)});
   }Check(b.Status=="Won"&&b.Goals.Values.All(n=>n==0)&&delivered.SetEquals(initialActors),"Existing59 route must clear all goals and deliver every initial actor once.");
  }

  [Serializable] public class Expectation {
   public int actionIndex,actorId,row,direction,fromX,toX,rawRollStepIndex,rawSourceStepIndex,rollPhaseIndex,sourcePhaseIndex;
   public string sourceKind,sourceId,sourceActorScope="before",clockConvention="whole_turn";
   public bool requireTravel;public float rollTrackStart,sourceTrackStart,sourceContactLocalTime,sourceContactGlobal,rollPhasePrefix,sourcePhasePrefix,sourceLead,sourceHoldAt,sourceHoldFor;
   public string barrierFamily;public int barrierX,barrierY,barrierHpBefore,barrierHpAfter,blockerActorId;public bool barrierContact;
   public int[] grassIds;
  }
  [Serializable] public class ItemExpectation {
   public int actionIndex,actorId,row,direction,fromX,toX,itemId,itemKind,itemX,itemY,rawRollStepIndex,rawPowerStepIndex,priorTriggerOriginId;
   public string rollSourceId,triggerSourceId,clockConvention="whole_turn";public bool alreadyQueued;
   public float contactLocalTime,rollTrackStart,powerTrackStart,sourceLeadIn,sourceHoldAt,sourceHoldFor,priorTriggerTime,crossingGlobal;
  }
  [Serializable] public class CompiledTrack {public int phaseIndex;public float phasePrefix,start,lead,holdAt,holdFor;public BoardStep step;}
  [Serializable] public class CompiledDump {public List<BoardStep> phases;public List<CompiledTrack> tracks=new List<CompiledTrack>();}
  static void SaveCompiled(string stem,List<BoardStep> queue){var dump=new CompiledDump{phases=queue};float prefix=0;for(int p=0;p<queue.Count;p++){foreach(var t in Tracks(queue[p]))dump.tracks.Add(new CompiledTrack{phaseIndex=p,phasePrefix=prefix,start=t.start,lead=t.lead,holdAt=t.holdAt,holdFor=t.holdFor,step=t.step});prefix+=queue[p].duration;}Directory.CreateDirectory(Path.Combine(Native,"CompiledTurns"));Save(Path.Combine(Native,"CompiledTurns",stem+".json"),dump);}
  static void Observe(Case data,TurnResult turn,List<BoardStep> queue,int action){
   var rolls=turn.steps.Where(s=>s.turtleRoll!=null).ToArray();var unique=new HashSet<string>();
   foreach(var raw in rolls){var r=raw.turtleRoll;Check(unique.Add(r.actorId+"/"+r.sourceId),"An actor/source retriggered twice.");
    var sources=turn.steps.TakeWhile(s=>!ReferenceEquals(s,raw)).Where(s=>s.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+r.sourceId&&s.before.pieces.Any(p=>p.id==r.actorId&&p.family=="millcart"&&p.x==c.x&&p.y==c.y))).ToArray();
    Check(sources.Length==1,"Roll needs one exact preceding actor/source before snapshot: "+r.actorId+"/"+r.sourceId);var source=sources.Single();var contact=source.obstacleContacts.Single(c=>c.activation=="turtle_trigger/"+r.sourceId&&source.before.pieces.Any(p=>p.id==r.actorId&&p.family=="millcart"&&p.x==c.x&&p.y==c.y));
    var sourceActor=source.before.pieces.Single(p=>p.id==r.actorId);Check(sourceActor.family=="millcart"&&sourceActor.hp==1&&sourceActor.x==contact.x&&sourceActor.y==contact.y,"Source actor identity/HP/contact changed.");
    var owner=Owner(queue,source);var roll=Owner(queue,raw);float sourceGlobal=owner.prefix+owner.track.start+BoardPlayback.ClockTime(contact.time,owner.track.lead,owner.track.holdAt,owner.track.holdFor);float rollGlobal=roll.prefix+roll.track.start;
    Check(rollGlobal+.0002f>=sourceGlobal&&roll.track.lead==0,"Roll precedes its own source contact or has a rewritten local clock.");
    Check(raw.before.pieces.Count(p=>p.id==r.actorId&&p.family=="millcart"&&p.hp==1&&p.x==r.fromX&&p.y==r.row)==1&&raw.after.pieces.Count(p=>p.id==r.actorId&&p.family=="millcart"&&p.hp==1&&p.x==r.toX&&p.y==r.row)==1,"Roll endpoints lost exact current actor identity.");
    var e=new Expectation{actionIndex=action,actorId=r.actorId,row=r.row,direction=r.direction,fromX=r.fromX,toX=r.toX,sourceKind=r.sourceKind,sourceId=r.sourceId,requireTravel=r.fromX!=r.toX,rawRollStepIndex=turn.steps.IndexOf(raw),rawSourceStepIndex=turn.steps.IndexOf(source),rollPhaseIndex=roll.phase,sourcePhaseIndex=owner.phase,rollPhasePrefix=roll.prefix,sourcePhasePrefix=owner.prefix,rollTrackStart=rollGlobal,sourceTrackStart=owner.prefix+owner.track.start,sourceContactLocalTime=contact.time,sourceContactGlobal=sourceGlobal,sourceLead=owner.track.lead,sourceHoldAt=owner.track.holdAt,sourceHoldFor=owner.track.holdFor};
    foreach(var sibling in raw.before.pieces.Where(p=>p.family=="millcart"&&p.id!=r.actorId)){Check(raw.after.pieces.Count(p=>p.id==sibling.id&&p.hp==sibling.hp&&p.x==sibling.x&&p.y==sibling.y)==1&&!raw.damage.Any(d=>d.id==sibling.id)&&!raw.removed.Any(v=>v.piece.id==sibling.id),"A shell pushed, damaged or removed its sibling.");Check(sibling.y!=r.row||sibling.x<Math.Min(r.fromX,r.toX)||sibling.x>Math.Max(r.fromX,r.toX),"A shell crossed a sibling body.");if(sibling.y==r.row&&sibling.x==r.toX+r.direction){e.blockerActorId=sibling.id;report.siblingStops++;}}
    var grasses=raw.damage.Where(d=>d.family=="violet").ToArray();foreach(var d in grasses){Check(d.beforeHP==1&&d.afterHP==0&&raw.removed.Count(v=>v.piece.id==d.id)==1&&(d.x-r.fromX)*r.direction>0&&(r.toX-d.x)*r.direction>=0,"HP1 grass must retire once and allow this shell through its cell.");report.grassPasses++;}e.grassIds=grasses.Select(d=>d.id).ToArray();
    foreach(var d in raw.damage.Where(d=>d.family=="ghostbox")){Check(d.y==r.row&&r.toX==d.x-r.direction&&Goal(raw.before,"ghost")-Goal(raw.after,"ghost")==1&&raw.collections.Count(c=>c.family=="ghost"&&c.amount==1)==1,"Spirit strike must credit once and stop immediately before this source's blocker.");e.barrierFamily=d.family;e.barrierX=d.x;e.barrierY=d.y;e.barrierHpBefore=d.beforeHP;e.barrierHpAfter=d.afterHP;e.barrierContact=true;if(Goal(raw.after,"ghost")==0){Check(!raw.after.pieces.Any(p=>p.family=="ghostbox"),"Final shared Spirit credit must retire all emitters.");report.finalSpiritStops++;}else Check(raw.after.pieces.Any(p=>p.id==d.id&&p.hp==1),"Surviving Spirit Box identity/HP changed.");report.spiritStops++;}
    data.expectations.Add(e);report.actorSourceChecks++;
   }
   report.multiActorSources+=rolls.GroupBy(s=>s.turtleRoll.sourceId).Count(g=>g.Select(s=>s.turtleRoll.actorId).Distinct().Count()>1);
   foreach(var raw in turn.steps.Where(s=>s.turtlePowerContacts.Count>0))foreach(var item in raw.turtlePowerContacts){var powerSteps=turn.steps.Where(s=>s.powerActivationId==item.powerActivationId&&s.powerSourceSnapshot?.id==item.itemId).ToArray();Check(powerSteps.Length==1,"Consumed item needs one exact detached source owner.");var powerRaw=powerSteps.Single();var roll=Owner(queue,raw);var power=Owner(queue,powerRaw);float crossing=roll.prefix+roll.track.start+BoardPlayback.ClockTime(item.time,roll.track.lead,roll.track.holdAt,roll.track.holdFor),start=power.prefix+power.track.start;
    Check(item.alreadyQueued?power.track.lead==0&&start<=crossing+.0002f:power.track.lead>0&&Math.Abs(start-crossing)<.0002f,"A newly struck power must enter its launch sequence at the crossing. An already queued power retains its earlier full windup.");Check(powerRaw.powerSourceSnapshot.family=="power"&&powerRaw.powerSourceSnapshot.power==item.power&&powerRaw.powerSourceSnapshot.x==item.x&&powerRaw.powerSourceSnapshot.y==item.y,"Consumed source lost exact kind/cell.");Check(turn.steps.SelectMany(s=>s.removed).Count(v=>v.piece.id==item.itemId&&v.cause=="turtle_power")==1&&turn.steps.Count(s=>s.powerActivationId==item.powerActivationId)==1,"Power item fired or retired more than once.");
    data.itemExpectations.Add(new ItemExpectation{actionIndex=action,actorId=item.actorId,row=raw.turtleRoll.row,direction=raw.turtleRoll.direction,fromX=raw.turtleRoll.fromX,toX=raw.turtleRoll.toX,itemId=item.itemId,itemKind=item.power,itemX=item.x,itemY=item.y,rawRollStepIndex=turn.steps.IndexOf(raw),rawPowerStepIndex=turn.steps.IndexOf(powerRaw),rollSourceId=item.rollSourceId,triggerSourceId=item.powerActivationId,alreadyQueued=item.alreadyQueued,contactLocalTime=item.time,rollTrackStart=roll.prefix+roll.track.start,powerTrackStart=start,sourceLeadIn=power.track.lead,sourceHoldAt=power.track.holdAt,sourceHoldFor=power.track.holdFor,priorTriggerOriginId=powerRaw.triggerOriginId,priorTriggerTime=powerRaw.triggerTime,crossingGlobal=crossing});report.powerItemContacts++;
   }
   report.turtleFalls+=turn.steps.Sum(s=>s.motion.Count(m=>!m.spawned&&m.toY<m.fromY&&s.before.pieces.Any(p=>p.id==m.id&&p.family=="millcart")));
  }
  static void Approved54Regression(){
   string path=Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level54Review/Native/CurrentReplays.json");if(!File.Exists(path)){report.diagnostics.Add("Approved54 current replay path absent; no regression claim.");return;}var set=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(path));var route=set.runs.First();var level=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L054.json")));var board=new BoardModel(level,(uint)route.seed);int rolls=0;
   foreach(var move in route.actions){Check(CampaignReplayRules.Apply(board,move,out var turn,out string error),"Approved54 route: "+error);string raw=JsonUtility.ToJson(turn),cp=JsonUtility.ToJson(board.Checkpoint());var queue=BoardPlayback.Build(turn.steps,level);Check(raw==JsonUtility.ToJson(turn)&&cp==JsonUtility.ToJson(board.Checkpoint()),"Approved54 compiler mutated raw/model/RNG.");foreach(var s in turn.steps.Where(s=>s.turtleRoll!=null)){var r=s.turtleRoll;var sources=turn.steps.TakeWhile(v=>!ReferenceEquals(v,s)).Where(v=>v.obstacleContacts.Any(c=>c.activation=="turtle_trigger/"+r.sourceId&&v.before.pieces.Any(p=>p.id==r.actorId&&p.family=="millcart"&&p.x==c.x&&p.y==c.y))).ToArray();Check(sources.Length==1,"Approved54 independent actor/source regressed.");var a=Owner(queue,sources.Single());var own=Owner(queue,s);var contact=sources.Single().obstacleContacts.Single(c=>c.activation=="turtle_trigger/"+r.sourceId&&sources.Single().before.pieces.Any(p=>p.id==r.actorId&&p.x==c.x&&p.y==c.y));Check(own.prefix+own.track.start+.0002f>=a.prefix+a.track.start+BoardPlayback.ClockTime(contact.time,a.track.lead,a.track.holdAt,a.track.holdFor),"Approved54 roll preceded its own actor contact.");rolls++;}}
   Check(board.Status=="Won"&&rolls>0,"Approved54 exact route must clear with actor/source clocks.");report.diagnostics.Add("Actual approved54 model/replay regression: seed="+route.seed+",commands="+route.actions.Length+",actorSourceClocks="+rolls+",routeSHA="+HashFile(path));
  }
  public static void RunModel(){
   Directory.CreateDirectory(Native);Directory.CreateDirectory(Path.Combine(Native,"RawTurns"));Directory.CreateDirectory(Path.Combine(Native,"Checkpoints"));
   report=new Report{unity=Application.unityVersion,definitionSHA256=HashFile(DefinitionPath),sourceManifestSHA256=HashFile(Path.Combine(Review,"SourceManifest.json"))};facts=new MechanicFacts{definitionSHA256=DefinitionSHA};coverage=new Cases{definitionSHA256=DefinitionSHA};routes.Clear();int exit=1;
   try{
    Check(Application.unityVersion=="2022.3.62f3","Canonical2022 required.");Check(report.definitionSHA256==DefinitionSHA&&HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L059.json"))==DefinitionSHA,"Exact existing native59 bytes required.");
    var l=ReadLevel();Check(new[]{l.tileSeed}.Concat(l.retryOpeningSeeds).SequenceEqual(new[]{67723,167742,267756}),"Only configured original seeds permitted.");
    foreach(int seed in new[]{l.tileSeed}.Concat(l.retryOpeningSeeds)){
     Initial(l,seed);UnityEngine.Debug.Log("TURTLE59_SOLVE_START seed="+seed);
     var replay=Archived(l,seed);
     Check(replay!=null,"No verified Turtle59 clear for fixed seed "+seed);coverage.cases.Add(new Case{name="Natural_"+seed,seed=seed,route=replay});Record(l,replay);routes.Add(replay);Publish();UnityEngine.Debug.Log("TURTLE59_ROUTE_READY seed="+seed+" actions="+replay.actions.Length);
    }
    Check(report.priorIdentityRows==24,"All prior24 raw/checkpoint rows must remain exact.");Approved54Regression();Check(report.actorSourceChecks>0,"At least one current actor/source roll is required.");Check(facts.damage.Any(d=>d.family=="violet")&&facts.damage.Any(d=>d.family=="ghostbox")&&facts.deliveries.Count==12&&facts.cartMotions.Count>0&&facts.powerSteps>0,"Actual routes must exercise grass, reusable Spirit Boxes, four Turtle actors perseed, power and movement.");report.status="PASS_LEVEL59_RENDER_FIX_NATIVE_MODEL";exit=0;
   }catch(Exception e){report.status="FAIL_LEVEL59_RENDER_FIX_NATIVE_MODEL";report.error=e.ToString();UnityEngine.Debug.LogException(e);}finally{Publish();UnityEngine.Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);}
  }
 }
}
#endif

