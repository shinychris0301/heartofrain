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
 public static class OriginalLevel58Layout97Verification {
  public const string DefinitionSHA="769e378c860f55118afb3bf5fc206f38fd9443080bb643e4e39a14a00895df33";
  public static string Project=>Directory.GetParent(Application.dataPath).Parent.FullName;
  public static string Review=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level058DeviceReview/Layout97Review");
  public static string Native=>Path.Combine(Review,"Native");
  public static string DefinitionPath=>Path.Combine(Project,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L058.json");
  public static string HashFile(string path)=>ProfileJson.Hash(File.ReadAllText(path));
  public static LevelData ReadLevel()=>JsonUtility.FromJson<LevelData>(File.ReadAllText(DefinitionPath));
  [Serializable] public class Case {public string name,caseType="natural";public int seed;public bool component;public CampaignReplay route;}
  [Serializable] public class Cases {public int version=1,level=58;public string definitionSHA256;public List<Case> cases=new List<Case>();}
  [Serializable] public class ActionRow {public int seed,actionIndex,turn,moves,crates,emeralds,floor,coveredFloor;public string before,after,checkpointSHA256,rawSHA256;}
  [Serializable] public class OpeningRow {public int seed,legalSwaps;public string scope="Measured opening legal swaps; no alternate-route simulations.";}
  [Serializable] public class Fact {public string fixture,kind,family,activation;public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeCoverHP,afterCoverHP,beforeColor,afterColor,phaseIndex;public float localTime,contactGlobal,phasePrefix,trackStart,lead,holdAt,holdFor;}
  [Serializable] public class FloorFact {public string fixture,kind;public int seed,actionIndex,rawStepIndex,rawFloorIndex,x,y,phaseIndex;public float localTime,contactGlobal,phasePrefix,trackStart,lead,holdAt,holdFor;}
  [Serializable] public class Birth {public string fixture,family;public int seed,actionIndex,rawStepIndex,id,color,hp,highestEntry;public float fromX,fromY,toX,toY;}
  [Serializable] public class MechanicFacts {public int version=1,level=58;public string definitionSHA256,scope="Actual original58 raw/compiled crate/emerald damage and floor facts. Native clocks are provenance, not cross-platform float-byte requirements. Births are bounded raw identity witnesses, not separate physical proof.";public List<Fact> damage=new List<Fact>();public List<FloorFact> floor=new List<FloorFact>();public List<Birth> births=new List<Birth>();}
  [Serializable] public class Report {
   public string status="RUNNING_ORIGINAL_LEVEL58_LAYOUT97_NATIVE",error="",unity,definitionSHA256,sourceManifestSHA256,scope="Canonical Unity2022 actual original58 model, constrained or independently verified routes, CP/RNG/rejections and compiled source ownership. Solver lookahead is not human balance evidence. Worker execution, GameplayScreen, Android and owner approval are separate.";
   public int checks,workerJobs;public List<ActionRow> actions=new List<ActionRow>();public List<OpeningRow> openings=new List<OpeningRow>();public List<string> diagnostics=new List<string>();
  }
  [Serializable] public class FirstAction {
   public int level=58,seed,ax,ay,bx,by,turn,moves,crates,emeralds,floor,coveredFloor;public string status="PASS_NATIVE_FIRST_ACTION",scope="Actual authored original58 route first action; model metadata only.",kind,before,after,definitionSHA256,sourceManifestSHA256,rawTurnPath,rawTurnSHA256,checkpointSHA256;
  }
  [Serializable] class OpeningWitness {public string status="PASS_INTENDED_OPENING_MATCH",scope="Actual first match and whole accepted opening are distinguished; no guessed zero-contact clause.",definitionSHA256,before,after;public int seed,crateDamage,emeraldDamage,floorChanges,createdPowerCount;public TurnResult raw;}
  static Report report;static MechanicFacts facts;static Cases coverage;static readonly List<CampaignReplay> routes=new List<CampaignReplay>();
  static void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
  static int Goal(BoardModel b,string f)=>b.Goals.TryGetValue(f,out int n)?n:0;
  static int Goal(BoardSnapshot b,string f)=>b.goals.FirstOrDefault(g=>g.family==f)?.count??0;
  static bool Connected(IEnumerable<Piece> pieces,int columns){var all=new HashSet<int>(pieces.Select(p=>p.y*columns+p.x));if(all.Count==0)return false;var seen=new HashSet<int>();var queue=new Queue<int>();queue.Enqueue(all.First());while(queue.Count>0){int k=queue.Dequeue();if(!seen.Add(k))continue;int x=k%columns,y=k/columns;foreach(var d in new[]{new Cell(-1,0),new Cell(1,0),new Cell(0,-1),new Cell(0,1)}){int nx=x+d.x,ny=y+d.y;if(nx<0||nx>=columns||ny<0)continue;int key=ny*columns+nx;if(all.Contains(key)&&!seen.Contains(key))queue.Enqueue(key);}}return seen.SetEquals(all);}
  static void Save(string path,object value)=>File.WriteAllText(path,JsonUtility.ToJson(value,true)+"\n");
  static TurnResult Apply(BoardModel b,ReplayMove a)=>a.kind=="tap"?b.Tap(a.ax,a.ay):b.Swap(a.ax,a.ay,a.bx,a.by);
  static ReplayMove CopyMove(ReplayMove a)=>new ReplayMove{kind=a.kind,ax=a.ax,ay=a.ay,bx=a.bx,by=a.by,before=a.before,after=a.after};
  static void Publish(){Save(Path.Combine(Native,"CurrentReplays.json"),new CampaignReplaySet{milestone="Selected existing native Layout97 Level58",scope="Only selected as-saved native97cell Level58 data; fixed configured seeds; exact normal model commands, no boosters or injected powers.",runs=routes.ToArray()});Save(Path.Combine(Native,"Coverage.json"),coverage);Save(Path.Combine(Native,"MechanicFacts.json"),facts);Save(Path.Combine(Native,"Verification.json"),report);}
  static void Conservation(BoardModel b){
   b.Validate();Check(Goal(b,"crate")==b.Pieces.Values.Count(p=>p.family=="crate"),"Crate goal/world roots differ.");
   Check(Goal(b,"emerald")==b.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor),"Emerald goal/root conservation differs.");
   Check(Goal(b,"floor")==b.Active.Count-b.CoveredFloor.Count&&b.CoveredFloor.All(b.Active.Contains),"Floor complete-set conservation differs.");
   Check(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>new[]{1,2,4,5}.Contains(p.color)),"Reserved regular palette color.");
  }
  static void Initial(LevelData l,int seed){
   var b=new BoardModel(l,(uint)seed);b.ValidateCampaignOpening();Conservation(b);
   Check(l.globalLevel==58&&l.id=="C02_L058"&&l.chapterTwoReferenceVersion==1&&l.floorTransportVersion==3&&l.turtleRollVersion==0&&l.anchoredCrates,"Original58 mechanics scope/flags differ.");
   Save(Path.Combine(Native,"OpeningSnapshot_"+seed+".json"),b.Snapshot());
   var expectedOccupied=new HashSet<int>(l.initialTiles.Select(t=>t.y*l.columns+t.x));foreach(var o in l.obstacles)for(int n=0;n<(o.family=="emerald"?o.hp:1);n++){int direction=o.reverse?-1:1;expectedOccupied.Add((o.y+(o.family=="emerald"&&!o.horizontal?direction*n:0))*l.columns+o.x+(o.family=="emerald"&&o.horizontal?direction*n:0));}
   var expectedVacant=new HashSet<int>(b.Active.Except(expectedOccupied));Check(b.Active.Count==l.activeCells.Length&&expectedOccupied.SetEquals(b.Pieces.Keys)&&b.Pieces.Values.Count(p=>p.family=="gem")==l.initialTiles.Length&&l.initialTiles.All(t=>b.At(t.x,t.y)?.family=="gem"&&b.At(t.x,t.y).color==t.color),"Exact as-saved occupied cells/authored colors differ.");
   Check(expectedVacant.Count==4&&expectedVacant.SetEquals(l.coveredFloorCells.Select(c=>c.y*l.columns+c.x))&&expectedVacant.All(k=>b.At(k%l.columns,k/l.columns)==null),"The four as-saved blue floor pockets must remain empty in the opening.");
   Check(b.Pieces.Values.Count(p=>p.family=="crate")==l.obstacles.Count(o=>o.family=="crate")&&b.Pieces.Values.Where(p=>p.family=="crate").All(p=>p.hp==l.obstacles.Single(o=>o.family=="crate"&&o.x==p.x&&o.y==p.y).hp),"Authored crate positions/HP differ.");
   Check(b.Pieces.Values.Count(p=>p.family=="emerald")==l.obstacles.Where(o=>o.family=="emerald").Sum(o=>o.hp)&&b.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).All(p=>p.hp==l.obstacles.Single(o=>o.family=="emerald"&&o.x==p.x&&o.y==p.y).hp&&p.coverHP==l.emeraldSleeveLayers&&p.horizontal==l.obstacles.Single(o=>o.family=="emerald"&&o.x==p.x&&o.y==p.y).horizontal&&p.reverse==l.obstacles.Single(o=>o.family=="emerald"&&o.x==p.x&&o.y==p.y).reverse),"Authored emerald footprint/height/sleeves differ.");
   Check(l.initialPowerUps.Length==0&&l.goals.All(g=>Goal(b,g.family)==g.count)&&b.Moves==l.movesProposal,"Data-bound opening goals/budget/starters differ.");
   Save(Path.Combine(Native,"OpeningSnapshot_"+seed+".json"),b.Snapshot());
   string cp=JsonUtility.ToJson(b.Checkpoint());Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp)).Checkpoint())==cp,"Opening CP/RNG roundtrip differs.");
   var outside=Enumerable.Range(0,l.rows).SelectMany(y=>Enumerable.Range(0,l.columns).Select(x=>new Cell(x,y))).First(c=>!b.Inside(c.x,c.y));Check(!b.Tap(outside.x,outside.y).accepted&&JsonUtility.ToJson(b.Checkpoint())==cp,"Inactive tap consumed CP/RNG.");
   bool rejected=false;foreach(var p in b.Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.id)){foreach(var d in new[]{new Cell(1,0),new Cell(0,1)}){var q=b.At(p.x+d.x,p.y+d.y);if(q?.family!="gem")continue;var clone=BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp));if(!clone.Swap(p.x,p.y,q.x,q.y).accepted){Check(JsonUtility.ToJson(clone.Checkpoint())==cp,"Rejected swap changed CP/RNG.");rejected=true;break;}}if(rejected)break;}Check(rejected,"One actual rejected adjacent swap required.");
   var legal=b.LegalSwaps();Check(legal.Count>0,"A legal opening command is required.");report.openings.Add(new OpeningRow{seed=seed,legalSwaps=legal.Count});
  }
  static List<ReplayMove> Choices(BoardModel b,int branches)=>(List<ReplayMove>)typeof(ChapterTwoReferenceSolver).GetMethod("Choices",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{b,branches});
  sealed class Node {public BoardCheckpoint cp;public List<ReplayMove> path;public double score;}
  static double Score(BoardModel b,int policy){return -(Goal(b,"crate")*110+Goal(b,"emerald")*180+Goal(b,"floor")*(policy==1?90:60)+b.Pieces.Values.Where(p=>p.IsAnchor&&p.family=="emerald").Sum(p=>p.hp+p.coverHP)*18+b.Pieces.Values.Where(p=>p.family=="crate").Sum(p=>p.hp)*12)+b.Pieces.Values.Count(p=>p.family=="power")*10;}
  static CampaignReplay Archived(LevelData l,int seed){string path=Path.Combine(Project,"Verification/Campaign/Chapter2Draft/CheckedReplays.json");var route=JsonUtility.FromJson<CampaignReplaySet>(File.ReadAllText(path)).runs.SingleOrDefault(r=>r.level==58&&r.seed==seed);if(route==null)return null;var b=new BoardModel(l,(uint)seed);foreach(var a in route.actions)if(!CampaignReplayRules.Apply(b,a,out var turn,out string why)){report.diagnostics.Add("Stored route not current: "+why);return null;}if(b.Status!="Won")return null;report.diagnostics.Add("Exact stored native58 route replays under current runtime; archiveSHA="+HashFile(path));return route;}
  static CampaignReplay SearchOriginal(LevelData l,int seed,int milliseconds){
   var watch=System.Diagnostics.Stopwatch.StartNew();var opening=new BoardModel(l,(uint)seed);
   for(int policy=0;policy<3&&watch.ElapsedMilliseconds<milliseconds;policy++){
    var frontier=new List<Node>{new Node{cp=opening.Checkpoint(),path=new List<ReplayMove>(),score=Score(opening,policy)}};
    for(int depth=0;depth<l.movesProposal&&frontier.Count>0&&watch.ElapsedMilliseconds<milliseconds;depth++){
     var children=new Dictionary<string,Node>();
     foreach(var n in frontier){var source=BoardModel.FromCheckpoint(l,n.cp);foreach(var proposal in Choices(source,14)){
      if(watch.ElapsedMilliseconds>=milliseconds)break;var b=BoardModel.FromCheckpoint(l,n.cp);var m=CopyMove(proposal);m.before=CampaignReplayRules.Fingerprint(b);var turn=Apply(b,m);if(!turn.accepted)continue;b.Validate();m.after=CampaignReplayRules.Fingerprint(b);var path=new List<ReplayMove>(n.path){m};
      if(b.Status=="Won")return new CampaignReplay{level=58,seed=seed,budget=20,expectedStatus="Won",actions=path.ToArray()};if(b.Status!="Playing")continue;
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
   string fixture="Natural_"+replay.seed;var b=new BoardModel(l,(uint)replay.seed);bool selectedBirth=false;
   for(int index=0;index<replay.actions.Length;index++){
    var a=replay.actions[index];string cp=JsonUtility.ToJson(b.Checkpoint());b=BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp));Check(JsonUtility.ToJson(b.Checkpoint())==cp&&CampaignReplayRules.Fingerprint(b)==a.before,"Before action full CP/RNG/fingerprint differs.");
    int moves=b.Moves;Check(CampaignReplayRules.Apply(b,a,out var turn,out string error),error);Check(b.Moves==moves-1,"Accepted command must cost one move.");Conservation(b);string raw=JsonUtility.ToJson(turn),after=JsonUtility.ToJson(b.Checkpoint()),stem=fixture+"_A"+index;File.WriteAllText(Path.Combine(Native,"RawTurns",stem+".json"),raw);File.WriteAllText(Path.Combine(Native,"Checkpoints",stem+".json"),after);
    var queue=BoardPlayback.Build(turn.steps,l);Check(JsonUtility.ToJson(turn)==raw&&JsonUtility.ToJson(b.Checkpoint())==after,"Compiler changed raw/model/RNG.");
    for(int si=0;si<turn.steps.Count;si++){
     var s=turn.steps[si];var ds=s.damage.Where(d=>d.family=="crate"||d.family=="emerald").ToArray();
     if(ds.Length>0||s.floorChanges.Count>0){var owner=Owner(queue,s);Check(ds.GroupBy(d=>d.id+"/"+d.activation).All(g=>g.Count()==1),"One source activation damaged a shared root twice.");
      foreach(var d in ds){Check(d.family=="crate"?d.afterHP==d.beforeHP-1:d.beforeCoverHP>0?d.afterCoverHP==d.beforeCoverHP-1&&d.afterHP==d.beforeHP:d.afterCoverHP==0&&d.afterHP==d.beforeHP-1,"Actual ordered crate/sleeve/core state transition differs.");facts.damage.Add(new Fact{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,rawDamageIndex=s.damage.IndexOf(d),kind=s.kind,family=d.family,activation=d.activation,rootId=d.id,x=d.x,y=d.y,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeCoverHP=d.beforeCoverHP,afterCoverHP=d.afterCoverHP,beforeColor=d.beforeColor,afterColor=d.afterColor,localTime=d.time,phaseIndex=owner.phase,phasePrefix=owner.prefix,trackStart=owner.prefix+owner.track.start,lead=owner.track.lead,holdAt=owner.track.holdAt,holdFor=owner.track.holdFor,contactGlobal=owner.prefix+owner.track.start+BoardPlayback.ClockTime(d.time,owner.track.lead,owner.track.holdAt,owner.track.holdFor)});}
      foreach(var group in ds.Where(d=>d.family=="emerald").GroupBy(d=>d.id)){var last=group.Last();var members=s.after.pieces.Where(p=>p.family=="emerald"&&(p.id==last.id||p.ownerId==last.id)).ToArray();Check(members.Length==last.afterHP&&members.All(p=>p.hp==last.afterHP&&p.coverHP==last.afterCoverHP),"Final shared emerald members/height/cover diverged.");}
      for(int fi=0;fi<s.floorChanges.Count;fi++){var f=s.floorChanges[fi];facts.floor.Add(new FloorFact{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,rawFloorIndex=fi,kind=s.kind,x=f.x,y=f.y,localTime=f.time,phaseIndex=owner.phase,phasePrefix=owner.prefix,trackStart=owner.prefix+owner.track.start,lead=owner.track.lead,holdAt=owner.track.holdAt,holdFor=owner.track.holdFor,contactGlobal=owner.prefix+owner.track.start+BoardPlayback.ClockTime(f.time,owner.track.lead,owner.track.holdAt,owner.track.holdFor)});}
     }
     if(!selectedBirth)foreach(var m in s.motion.Where(m=>m.spawned&&m.fromX==m.toX)){var p=s.after.pieces.SingleOrDefault(p=>p.id==m.id&&p.family=="gem");if(p==null||s.before.pieces.Any(p=>p.id==m.id))continue;int entry=l.activeCells.Where(c=>c.x==p.x).Max(c=>c.y);if(m.fromY<=entry)continue;Check(m.fromY>entry&&m.toY<m.fromY&&!b.Inside((int)m.fromX,(int)m.fromY),"Selected birth must originate above the actual column entry.");facts.births.Add(new Birth{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,id=p.id,family=p.family,hp=p.hp,color=p.color,highestEntry=entry,fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY});selectedBirth=true;break;}
    }
    var expected=facts.floor.Where(f=>f.seed==replay.seed&&f.actionIndex==index).GroupBy(f=>f.y*l.columns+f.x).ToDictionary(g=>g.Key,g=>g.Min(f=>f.contactGlobal));var actual=new Dictionary<int,float>();float prefix=0;foreach(var phase in queue){foreach(var f in phase.floorChanges){int key=f.y*l.columns+f.x;float at=prefix+f.time;if(!actual.ContainsKey(key)||at<actual[key])actual[key]=at;}prefix+=phase.duration;}Check(expected.Keys.OrderBy(k=>k).SequenceEqual(actual.Keys.OrderBy(k=>k))&&expected.All(k=>Math.Abs(k.Value-actual[k.Key])<.0002f),"Actual top-level floor carrier earliest clocks differ from source-owner dates.");
    report.actions.Add(new ActionRow{seed=replay.seed,actionIndex=index,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,crates=Goal(b,"crate"),emeralds=Goal(b,"emerald"),floor=Goal(b,"floor"),coveredFloor=b.CoveredFloor.Count,checkpointSHA256=ProfileJson.Hash(after),rawSHA256=ProfileJson.Hash(raw)});
    if(index==0&&replay.seed==l.tileSeed)Save(Path.Combine(Native,"FirstActionAudit.json"),new FirstAction{seed=replay.seed,kind=a.kind,ax=a.ax,ay=a.ay,bx=a.bx,by=a.by,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,crates=Goal(b,"crate"),emeralds=Goal(b,"emerald"),floor=Goal(b,"floor"),coveredFloor=b.CoveredFloor.Count,definitionSHA256=DefinitionSHA,sourceManifestSHA256=report.sourceManifestSHA256,rawTurnPath="Verification/Campaign/Chapter2Draft/Level058DeviceReview/Layout97Review/Native/RawTurns/"+stem+".json",rawTurnSHA256=ProfileJson.Hash(raw),checkpointSHA256=ProfileJson.Hash(after)});
   }Check(b.Status=="Won"&&b.Goals.Values.All(n=>n==0)&&b.CoveredFloor.Count==b.Active.Count,"Original58 route must clear all objectives and cover the complete board.");
  }
  public static void RunModel(){
   Directory.CreateDirectory(Native);Directory.CreateDirectory(Path.Combine(Native,"RawTurns"));Directory.CreateDirectory(Path.Combine(Native,"Checkpoints"));
   report=new Report{unity=Application.unityVersion,definitionSHA256=HashFile(DefinitionPath),sourceManifestSHA256=HashFile(Path.Combine(Review,"SourceManifest.json"))};facts=new MechanicFacts{definitionSHA256=DefinitionSHA};coverage=new Cases{definitionSHA256=DefinitionSHA};routes.Clear();int exit=1;
   try{
    Check(Application.unityVersion=="2022.3.62f3","Canonical2022 required.");Check(report.definitionSHA256==DefinitionSHA&&HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L058.json"))==DefinitionSHA,"Exact selected as-saved97cell Level58 bytes required.");
    var l=ReadLevel();Check(new[]{l.tileSeed}.Concat(l.retryOpeningSeeds).SequenceEqual(new[]{67626,167645,267659}),"Only configured original seeds permitted.");
    foreach(int seed in new[]{l.tileSeed}.Concat(l.retryOpeningSeeds)){
     Initial(l,seed);UnityEngine.Debug.Log("ORIGINAL58LAYOUT97_SOLVE_START seed="+seed);
     var replay=Archived(l,seed)??SearchOriginal(l,seed,14000);
     if(replay==null){replay=ChapterTwoReferenceSolver.FindVerifiedRoute(l,seed,14000,out string diagnostic);report.diagnostics.Add(diagnostic);}
     Check(replay!=null,"No verified original clear for fixed seed "+seed);Record(l,replay);routes.Add(replay);coverage.cases.Add(new Case{name="Natural_"+seed,seed=seed,route=replay});Publish();UnityEngine.Debug.Log("ORIGINAL58LAYOUT97_ROUTE_READY seed="+seed+" actions="+replay.actions.Length);
    }
    Check(facts.damage.Any(d=>d.family=="crate"&&d.beforeHP==3&&d.afterHP==2)&&facts.damage.Any(d=>d.family=="crate"&&d.afterHP==0)&&facts.damage.Any(d=>d.family=="emerald"&&d.beforeCoverHP==2)&&facts.damage.Any(d=>d.family=="emerald"&&d.beforeCoverHP==1)&&facts.damage.Any(d=>d.family=="emerald"&&d.afterHP==0)&&facts.floor.Count>0&&facts.births.Count==3,"All actual routes must exercise crate damage, both sleeves, core retirement, floor growth and selected top births.");report.status="PASS_ORIGINAL_LEVEL58_LAYOUT97_NATIVE_MODEL";exit=0;
   }catch(Exception e){report.status="FAIL_ORIGINAL_LEVEL58_LAYOUT97_NATIVE_MODEL";report.error=e.ToString();UnityEngine.Debug.LogException(e);}finally{Publish();UnityEngine.Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);}
  }
 }
}
#endif

