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
 public static class ExistingLevel59Verification {
  public const string DefinitionSHA="1583d980a0d4e0cbb316890fa5ba608a32bdb826d825d402873d0ba3f4aa23e4";
  public static string Project=>Directory.GetParent(Application.dataPath).Parent.FullName;
  public static string Review=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level059DeviceReview");
  public static string Native=>Path.Combine(Review,"Native");
  public static string DefinitionPath=>Path.Combine(Project,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L059.json");
  public static string HashFile(string path)=>ProfileJson.Hash(File.ReadAllText(path));
  public static LevelData ReadLevel()=>JsonUtility.FromJson<LevelData>(File.ReadAllText(DefinitionPath));
  [Serializable] public class Case {public string name,caseType="natural";public int seed;public bool component;public CampaignReplay route;}
  [Serializable] public class Cases {public int version=1,level=59;public string definitionSHA256;public List<Case> cases=new List<Case>();}
  [Serializable] public class ActionRow {public int seed,actionIndex,turn,moves,ghosts,violets,millcarts;public string before,after,checkpointSHA256,rawSHA256;}
  [Serializable] public class OpeningRow {public int seed,legalSwaps;public string scope="Measured opening legal swaps; no alternate-route simulations.";}
  [Serializable] public class Fact {public string fixture,kind,family,activation;public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP,beforeColor,afterColor,phaseIndex;public float localTime,contactGlobal,phasePrefix,trackStart,lead,holdAt,holdFor;}
  [Serializable] public class CartLeg {public string fixture,kind;public int seed,actionIndex,rawStepIndex,id;public float fromX,fromY,toX,toY;}
  [Serializable] public class Delivery {public string fixture,cause;public int seed,actionIndex,rawStepIndex,id,x,y;public float time;}
  [Serializable] public class MechanicFacts {public int version=1,level=59;public string definitionSHA256,scope="Existing59 source-owned grass/Spirit Box/cart damage plus raw legacy Armadillo motions/deliveries. Native dates are provenance; no Turtle-opt-in, per-leg physical or external reconstruction claim.";public List<Fact> damage=new List<Fact>();public List<CartLeg> cartMotions=new List<CartLeg>();public List<Delivery> deliveries=new List<Delivery>();public int powerSteps;}
  [Serializable] public class Report {
   public string status="RUNNING_EXISTING_LEVEL59_NATIVE",error="",unity,definitionSHA256,sourceManifestSHA256,scope="Canonical Unity2022 actual existing59 model, constrained or independently verified routes, CP/RNG/rejections and compiled source ownership. Solver lookahead is not human balance evidence. Worker execution, GameplayScreen, Android and owner approval are separate.";
   public int checks,workerJobs;public List<ActionRow> actions=new List<ActionRow>();public List<OpeningRow> openings=new List<OpeningRow>();public List<string> diagnostics=new List<string>();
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
  static void Publish(){Save(Path.Combine(Native,"CurrentReplays.json"),new CampaignReplaySet{milestone="Existing Level59 Waterkeepers' Steps",scope="Only existing saved native59 data; fixed configured seeds; exact normal model commands, no boosters or injected powers.",runs=routes.ToArray()});Save(Path.Combine(Native,"Coverage.json"),coverage);Save(Path.Combine(Native,"MechanicFacts.json"),facts);Save(Path.Combine(Native,"Verification.json"),report);}
  static void Conservation(BoardModel b){b.Validate();Check(Goal(b,"violet")==b.Pieces.Values.Count(p=>p.family=="violet"),"Grass goal/world cells differ.");Check(Goal(b,"millcart")==b.Pieces.Values.Count(p=>p.family=="millcart"),"Legacy Armadillo goal/world identities differ.");Check((Goal(b,"ghost")==0)==!b.Pieces.Values.Any(p=>p.family=="ghostbox"),"Spirit Boxes must persist until the shared quota is exhausted.");Check(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>new[]{1,2,4,5}.Contains(p.color)),"Reserved regular palette color.");}
  static void Initial(LevelData l,int seed){
   var b=new BoardModel(l,(uint)seed);b.ValidateCampaignOpening();Conservation(b);
   Check(l.globalLevel==59&&l.id=="C02_L059"&&l.chapterTwoReferenceVersion==1&&l.turtleRollVersion==0&&l.millCartSweepVersion==1&&l.millCartEggSweep&&l.ghostReleaseLimitPerTurn==-1,"Existing legacy59 mechanics flags differ.");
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
   string path=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level059DeviceReview/BeforeUpdatedObstacleDesigns/ExecutionEvidence/Native/CurrentReplays.json");var route=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(path)).runs.SingleOrDefault(r=>r.level==59&&r.seed==seed);if(route==null)return null;
   var b=new BoardModel(l,(uint)seed);foreach(var a in route.actions)if(!CampaignReplayRules.Apply(b,a,out var t,out string why)){report.diagnostics.Add("Historical route does not match current runtime: "+why);return null;}
   if(b.Status!="Won")return null;report.diagnostics.Add("Exact historical existing59 route replayed successfully under current runtime; original archive SHA="+HashFile(path));return route;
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
    string raw=JsonUtility.ToJson(turn),after=JsonUtility.ToJson(b.Checkpoint()),stem=fixture+"_A"+index;File.WriteAllText(Path.Combine(Native,"RawTurns",stem+".json"),raw);File.WriteAllText(Path.Combine(Native,"Checkpoints",stem+".json"),after);var queue=BoardPlayback.Build(turn.steps,l);Check(JsonUtility.ToJson(turn)==raw&&JsonUtility.ToJson(b.Checkpoint())==after,"Compiler changed raw/model/RNG.");
    for(int si=0;si<turn.steps.Count;si++){
     var step=turn.steps[si];if(step.kind=="power")facts.powerSteps++;int ghostDelta=Goal(step.before,"ghost")-Goal(step.after,"ghost");Check(ghostDelta>=0&&ghostDelta==step.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount),"Shared Spirit collection quota/conservation differs.");
     var ds=step.damage.Where(d=>d.family=="violet"||d.family=="ghostbox"||d.family=="millcart").ToArray();if(ds.Length>0){var owner=Owner(queue,step);foreach(var d in ds){Check(d.family=="violet"?d.beforeHP==1&&d.afterHP==0:d.beforeHP==1&&(d.afterHP==1||d.afterHP==0&&Goal(step.after,"ghost")==0),"Existing grass/Spirit/legacy actor HP state differs.");facts.damage.Add(new Fact{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,rawDamageIndex=step.damage.IndexOf(d),kind=step.kind,family=d.family,activation=d.activation,rootId=d.id,x=d.x,y=d.y,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeCoverHP=d.beforeCoverHP,afterCoverHP=d.afterCoverHP,beforeColor=d.beforeColor,afterColor=d.afterColor,localTime=d.time,phaseIndex=owner.phase,phasePrefix=owner.prefix,trackStart=owner.prefix+owner.track.start,lead=owner.track.lead,holdAt=owner.track.holdAt,holdFor=owner.track.holdFor,contactGlobal=owner.prefix+owner.track.start+BoardPlayback.ClockTime(d.time,owner.track.lead,owner.track.holdAt,owner.track.holdFor)});}}
     foreach(var m in step.motion.Where(m=>!m.spawned&&(m.fromX!=m.toX||m.fromY!=m.toY))){var prior=step.before.pieces.SingleOrDefault(p=>p.id==m.id&&p.family=="millcart");if(prior==null)continue;Check(initialActors.Contains(prior.id)&&prior.hp==1,"Legacy actor movement borrowed an unknown ID.");facts.cartMotions.Add(new CartLeg{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,kind=step.kind,id=prior.id,fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY});}
     var retired=step.removed.Where(r=>r.piece.family=="millcart").ToArray();Check(retired.Length==Goal(step.before,"millcart")-Goal(step.after,"millcart"),"Legacy actor delivery must conserve removal and goal decrement.");foreach(var r in retired){Check(initialActors.Contains(r.piece.id)&&delivered.Add(r.piece.id)&&r.piece.y==l.activeCells.Where(c=>c.x==r.piece.x).Min(c=>c.y),"Actor delivery must be at actual column bottom, exactly once for each initial ID.");facts.deliveries.Add(new Delivery{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,id=r.piece.id,x=r.piece.x,y=r.piece.y,cause=r.cause,time=r.time});}
    }
    var baselineReport=JsonUtility.FromJson<Report>(File.ReadAllText(Path.Combine(Review,"BeforeUpdatedObstacleDesigns/ExecutionEvidence/Native/Verification.json")));var baselineRow=baselineReport.actions.Single(r=>r.seed==replay.seed&&r.actionIndex==index);Check(baselineRow.before==a.before&&baselineRow.after==a.after&&baselineRow.checkpointSHA256==ProfileJson.Hash(after)&&baselineRow.rawSHA256==ProfileJson.Hash(raw),"Art-only update changed full raw turn, checkpoint/RNG or route fingerprints.");
    report.actions.Add(new ActionRow{seed=replay.seed,actionIndex=index,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,ghosts=Goal(b,"ghost"),violets=Goal(b,"violet"),millcarts=Goal(b,"millcart"),checkpointSHA256=ProfileJson.Hash(after),rawSHA256=ProfileJson.Hash(raw)});
    if(index==0&&replay.seed==l.tileSeed)Save(Path.Combine(Native,"FirstActionAudit.json"),new FirstAction{seed=replay.seed,kind=a.kind,ax=a.ax,ay=a.ay,bx=a.bx,by=a.by,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,ghosts=Goal(b,"ghost"),violets=Goal(b,"violet"),millcarts=Goal(b,"millcart"),definitionSHA256=DefinitionSHA,sourceManifestSHA256=report.sourceManifestSHA256,rawTurnPath="Verification/Campaign/Chapter2Draft/Level059DeviceReview/Native/RawTurns/"+stem+".json",rawTurnSHA256=ProfileJson.Hash(raw),checkpointSHA256=ProfileJson.Hash(after)});
   }Check(b.Status=="Won"&&b.Goals.Values.All(n=>n==0)&&delivered.SetEquals(initialActors),"Existing59 route must clear all goals and deliver every initial actor once.");
  }
  public static void RunModel(){
   Directory.CreateDirectory(Native);Directory.CreateDirectory(Path.Combine(Native,"RawTurns"));Directory.CreateDirectory(Path.Combine(Native,"Checkpoints"));
   report=new Report{unity=Application.unityVersion,definitionSHA256=HashFile(DefinitionPath),sourceManifestSHA256=HashFile(Path.Combine(Review,"SourceManifest.json"))};facts=new MechanicFacts{definitionSHA256=DefinitionSHA};coverage=new Cases{definitionSHA256=DefinitionSHA};routes.Clear();int exit=1;
   try{
    Check(Application.unityVersion=="2022.3.62f3","Canonical2022 required.");Check(report.definitionSHA256==DefinitionSHA&&HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L059.json"))==DefinitionSHA,"Exact existing native59 bytes required.");
    var l=ReadLevel();Check(new[]{l.tileSeed}.Concat(l.retryOpeningSeeds).SequenceEqual(new[]{67723,167742,267756}),"Only configured original seeds permitted.");
    foreach(int seed in new[]{l.tileSeed}.Concat(l.retryOpeningSeeds)){
     Initial(l,seed);UnityEngine.Debug.Log("EXISTING59_SOLVE_START seed="+seed);
     var replay=Archived(l,seed);
     
     Check(replay!=null,"No verified original clear for fixed seed "+seed);Record(l,replay);routes.Add(replay);coverage.cases.Add(new Case{name="Natural_"+seed,seed=seed,route=replay});Publish();UnityEngine.Debug.Log("EXISTING59_ROUTE_READY seed="+seed+" actions="+replay.actions.Length);
    }
    Check(facts.damage.Any(d=>d.family=="violet")&&facts.damage.Any(d=>d.family=="ghostbox")&&facts.deliveries.Count==12&&facts.cartMotions.Count>0&&facts.powerSteps>0,"Actual routes must exercise grass, reusable Spirit Boxes, four legacy actors perseed, power and movement.");report.status="PASS_EXISTING_LEVEL59_NATIVE_MODEL";exit=0;
   }catch(Exception e){report.status="FAIL_EXISTING_LEVEL59_NATIVE_MODEL";report.error=e.ToString();UnityEngine.Debug.LogException(e);}finally{Publish();UnityEngine.Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);}
  }
 }
}
#endif

