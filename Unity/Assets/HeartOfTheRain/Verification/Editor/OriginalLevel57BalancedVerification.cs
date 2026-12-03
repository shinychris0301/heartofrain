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
 public static class OriginalLevel57BalancedVerification {
  public const string DefinitionSHA="525c8800390e87fef28eaecffaaa8d4dd03ff562bbe5b8ae19e2e22e92671b7c";
  public static string Project=>Directory.GetParent(Application.dataPath).Parent.FullName;
  public static string Review=>Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level057BalancedReview");
  public static string Native=>Path.Combine(Review,"Native");
  public static string DefinitionPath=>Path.Combine(Project,"Unity/Assets/HeartOfTheRain/M47/Data/Levels/C02_L057.json");
  public static string HashFile(string path)=>ProfileJson.Hash(File.ReadAllText(path));
  public static LevelData ReadLevel()=>JsonUtility.FromJson<LevelData>(File.ReadAllText(DefinitionPath));
  [Serializable] public class Case {public string name,caseType="natural";public int seed;public bool component;public CampaignReplay route;}
  [Serializable] public class Cases {public int version=1,level=57;public string definitionSHA256;public List<Case> cases=new List<Case>();}
  [Serializable] public class ActionRow {public int seed,actionIndex,turn,moves,rainlights,ghosts,eggs;public string before,after,checkpointSHA256,rawSHA256;}
  [Serializable] public class OpeningRow {public int seed,legalSwaps;public string scope="Measured opening legal swaps; no alternate-route simulations.";}
  [Serializable] public class Fact {public string fixture,kind,family,activation;public int seed,actionIndex,rawStepIndex,rawDamageIndex,rootId,x,y,beforeHP,afterHP,beforeColor,afterColor,phaseIndex;public float localTime,contactGlobal,phasePrefix,trackStart,lead,holdAt,holdFor;}
  [Serializable] public class EggLeg {public string fixture,family="egg";public int seed,actionIndex,rawStepIndex,id,hp;public float fromX,fromY,toX,toY;public bool spawned;}
  [Serializable] public class MechanicFacts {public int version=1,level=57;public string definitionSHA256,scope="Actual original57 raw/compiled damage facts and surviving raw egg legs. Times are native provenance, not cross-platform byte-hash requirements. No individual intermediate stage visibility is claimed.";public List<Fact> damage=new List<Fact>();public List<EggLeg> eggLegs=new List<EggLeg>();}
  [Serializable] public class Report {
   public string status="RUNNING_ORIGINAL_LEVEL57_BALANCED_NATIVE",error="",unity,definitionSHA256,sourceManifestSHA256,scope="Canonical Unity2022 actual original57 model, constrained or independently verified routes, CP/RNG/rejections and compiled source ownership. Solver lookahead is not human balance evidence. Worker execution, GameplayScreen, Android and owner approval are separate.";
   public int checks,workerJobs,openingControlCabinets,openingControlEggLegs;public List<ActionRow> actions=new List<ActionRow>();public List<OpeningRow> openings=new List<OpeningRow>();public List<string> diagnostics=new List<string>();
  }
  [Serializable] public class FirstAction {
   public int level=57,seed,ax,ay,bx,by,turn,moves,rainlights,ghosts,eggs;public string status="PASS_NATIVE_FIRST_ACTION",scope="Actual authored original57 route first action; model metadata only.",kind,before,after,definitionSHA256,sourceManifestSHA256,rawTurnPath,rawTurnSHA256,checkpointSHA256;
  }
  [Serializable] class OpeningWitness {public string status="PASS_INTENDED_OPENING_MATCH",scope="Exact balanced first match phase, distinct from later cascades and settled turn.",definitionSHA256,before,after;public int seed,closedCabinetsOpened,firstMatchLightsBefore,firstMatchLightsAfter,firstMatchEggHits,firstMatchGhostHits,createdOpeningPowerCount,survivingEggLegs;public TurnResult raw;}
  static Report report;static MechanicFacts facts;static Cases coverage;static readonly List<CampaignReplay> routes=new List<CampaignReplay>();
  static void Check(bool ok,string why){report.checks++;if(!ok)throw new InvalidOperationException(why);}
  static int Goal(BoardModel b,string f)=>b.Goals.TryGetValue(f,out int n)?n:0;
  static int Goal(BoardSnapshot b,string f)=>b.goals.FirstOrDefault(g=>g.family==f)?.count??0;
  static bool Connected(IEnumerable<Piece> pieces,int columns){var all=new HashSet<int>(pieces.Select(p=>p.y*columns+p.x));if(all.Count==0)return false;var seen=new HashSet<int>();var queue=new Queue<int>();queue.Enqueue(all.First());while(queue.Count>0){int k=queue.Dequeue();if(!seen.Add(k))continue;int x=k%columns,y=k/columns;foreach(var d in new[]{new Cell(-1,0),new Cell(1,0),new Cell(0,-1),new Cell(0,1)}){int nx=x+d.x,ny=y+d.y;if(nx<0||nx>=columns||ny<0)continue;int key=ny*columns+nx;if(all.Contains(key)&&!seen.Contains(key))queue.Enqueue(key);}}return seen.SetEquals(all);}
  static void Save(string path,object value)=>File.WriteAllText(path,JsonUtility.ToJson(value,true)+"\n");
  static TurnResult Apply(BoardModel b,ReplayMove a)=>a.kind=="tap"?b.Tap(a.ax,a.ay):b.Swap(a.ax,a.ay,a.bx,a.by);
  static ReplayMove CopyMove(ReplayMove a)=>new ReplayMove{kind=a.kind,ax=a.ax,ay=a.ay,bx=a.bx,by=a.by,before=a.before,after=a.after};
  static void Publish(){Save(Path.Combine(Native,"CurrentReplays.json"),new CampaignReplaySet{milestone="Original balanced Level57 Willow Lantern Court",scope="Only newly authored original57 data; fixed configured seeds; exact normal model commands, no boosters or injected powers.",runs=routes.ToArray()});Save(Path.Combine(Native,"Coverage.json"),coverage);Save(Path.Combine(Native,"MechanicFacts.json"),facts);Save(Path.Combine(Native,"Verification.json"),report);}
  static void Conservation(BoardModel b){
   b.Validate();Check(b.Goals["egg"]==b.Pieces.Values.Count(p=>p.family=="egg"),"Egg goal/world IDs differ.");
   Check(b.Goals["rainlight"]==b.Pieces.Values.Where(p=>p.IsAnchor&&p.family=="cabinet").Sum(BoardModel.GoalUnits),"Light goal/remaining cabinet units differ.");
   Check((b.Goals["ghost"]==0)==!b.Pieces.Values.Any(p=>p.family=="ghostbox"),"Ghost emitters must remain until shared quota reaches zero.");
   Check(b.Pieces.Values.Where(p=>p.family=="gem").All(p=>new[]{1,2,4,5}.Contains(p.color)),"Reserved regular palette color.");
  }
  static void Initial(LevelData l,int seed){
   var b=new BoardModel(l,(uint)seed);b.ValidateCampaignOpening();Conservation(b);
   Check(l.globalLevel==57&&l.id=="C02_L057"&&l.columns==8&&l.rows==9&&l.movesProposal==23&&l.chapterTwoReferenceVersion==1&&l.cabinetColorVersion==1&&l.fallingEggs,"Original57 scope/flags differ.");
   Check(b.Active.Count==66&&b.Pieces.Values.Count(p=>p.family=="gem")==30&&b.Pieces.Values.Count(p=>p.family=="egg")==16&&b.Pieces.Values.Count(p=>p.family=="ghostbox")==8&&b.Pieces.Values.Count(p=>p.family=="cabinet")==12&&b.Pieces.Values.Count(p=>p.family=="cabinet"&&p.IsAnchor)==3,"Authored original opening occupancy differs.");
   Check(l.initialPowerUps.Length==0&&Goal(b,"rainlight")==12&&Goal(b,"ghost")==12&&Goal(b,"egg")==16,"Authored original counts/powers differ.");
   Check(new[]{"egg","ghostbox","cabinet"}.All(f=>Connected(b.Pieces.Values.Where(p=>p.family==f),l.columns)),"Each balanced obstacle family must form one cardinally connected opening group.");
   Check(b.Pieces.Values.Where(p=>p.family=="egg").Average(p=>p.y)>b.Pieces.Values.Where(p=>p.family=="ghostbox").Average(p=>p.y)&&b.Pieces.Values.Where(p=>p.family=="ghostbox").Average(p=>p.y)>b.Pieces.Values.Where(p=>p.family=="cabinet").Average(p=>p.y),"Balanced opening order must place eggs above Spirits above cabinets.");
   Check(b.Active.All(k=>b.Inside(l.columns-1-(k%l.columns),k/l.columns)),"Balanced active mask must mirror across the vertical center.");
   Check(new[]{"egg","ghostbox","cabinet"}.All(f=>b.Pieces.Values.Where(p=>p.family==f).All(p=>b.At(l.columns-1-p.x,p.y)?.family==f)),"Each balanced obstacle family must mirror across the vertical center.");
   Check(b.Pieces.Values.Where(p=>p.family=="cabinet"&&p.IsAnchor).Select(p=>p.x+","+p.y).OrderBy(x=>x).SequenceEqual(new[]{"1,0","3,0","5,0"}),"All three equal cabinets must sit side by side on the same bottom row.");
   string cp=JsonUtility.ToJson(b.Checkpoint());Check(JsonUtility.ToJson(BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp)).Checkpoint())==cp,"Opening CP/RNG roundtrip differs.");
   var outside=Enumerable.Range(0,l.rows).SelectMany(y=>Enumerable.Range(0,l.columns).Select(x=>new Cell(x,y))).First(c=>!b.Inside(c.x,c.y));
   Check(!b.Tap(outside.x,outside.y).accepted&&JsonUtility.ToJson(b.Checkpoint())==cp,"Inactive tap consumed cost/state/RNG.");
   bool rejected=false;
   foreach(var p in b.Pieces.Values.Where(p=>p.family=="gem").OrderBy(p=>p.id)){
    foreach(var d in new[]{new Cell(1,0),new Cell(0,1)}){var q=b.At(p.x+d.x,p.y+d.y);if(q?.family!="gem")continue;var clone=BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp));var turn=clone.Swap(p.x,p.y,q.x,q.y);if(!turn.accepted){Check(JsonUtility.ToJson(clone.Checkpoint())==cp,"Rejected ordinary swap changed full CP/RNG.");rejected=true;break;}}
    if(rejected)break;
   }Check(rejected,"One actual rejected adjacent ordinary swap required.");
   var legal=b.LegalSwaps();Check(legal.Count==3,"Balanced57 must have exactly three actual ordinary legal opening swaps.");report.openings.Add(new OpeningRow{seed=seed,legalSwaps=legal.Count});
  }
  static List<ReplayMove> Choices(BoardModel b,int branches)=>(List<ReplayMove>)typeof(ChapterTwoReferenceSolver).GetMethod("Choices",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{b,branches});
  sealed class Node {public BoardCheckpoint cp;public List<ReplayMove> path;public double score;}
  static double Score(BoardModel b,int policy){
   double lights=Goal(b,"rainlight"),ghost=Goal(b,"ghost"),eggs=Goal(b,"egg"),doors=b.Pieces.Values.Count(p=>p.IsAnchor&&p.family=="cabinet"&&p.hp==5);
   return -(lights*(policy==1?125:105)+ghost*(policy==2?125:100)+eggs*90+doors*48)+b.Pieces.Values.Count(p=>p.family=="power")*8;
  }
  static CampaignReplay Constrained(LevelData l,int seed,int milliseconds){
   var watch=System.Diagnostics.Stopwatch.StartNew();var opening=new BoardModel(l,(uint)seed);var first=new ReplayMove{kind="swap",ax=1,ay=4,bx=1,by=5,before=CampaignReplayRules.Fingerprint(opening)};
   var ft=Apply(opening,first);if(!ft.accepted)return null;first.after=CampaignReplayRules.Fingerprint(opening);
   for(int policy=0;policy<3&&watch.ElapsedMilliseconds<milliseconds;policy++){
    var frontier=new List<Node>{new Node{cp=opening.Checkpoint(),path=new List<ReplayMove>{first},score=Score(opening,policy)}};
    for(int depth=1;depth<l.movesProposal&&frontier.Count>0&&watch.ElapsedMilliseconds<milliseconds;depth++){
     var children=new Dictionary<string,Node>();
     foreach(var n in frontier){var source=BoardModel.FromCheckpoint(l,n.cp);foreach(var proposal in Choices(source,14)){
      if(watch.ElapsedMilliseconds>=milliseconds)break;var b=BoardModel.FromCheckpoint(l,n.cp);var m=CopyMove(proposal);m.before=CampaignReplayRules.Fingerprint(b);var turn=Apply(b,m);if(!turn.accepted)continue;b.Validate();m.after=CampaignReplayRules.Fingerprint(b);var path=new List<ReplayMove>(n.path){m};
      if(b.Status=="Won")return new CampaignReplay{level=57,seed=seed,budget=23,expectedStatus="Won",actions=path.ToArray()};if(b.Status!="Playing")continue;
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
  static int EggLegs(TurnResult turn)=>turn.steps.Sum(s=>s.motion.Count(m=>!m.spawned&&s.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")&&s.after.pieces.Any(p=>p.id==m.id&&p.family=="egg")&&(m.fromX!=m.toX||m.fromY!=m.toY)));
  static void OpeningControl(LevelData l,int seed){
   var b=new BoardModel(l,(uint)seed);string before=CampaignReplayRules.Fingerprint(b);var turn=b.Swap(1,4,1,5);Check(turn.accepted,"Authored intended opening must be accepted.");
   Save(Path.Combine(Native,"OpeningRaw_"+seed+".json"),turn);var match=turn.steps.First(s=>s.kind=="match");var ds=match.damage.Where(d=>d.family=="cabinet").ToArray();
   Check(ds.Length==1&&ds[0].x==1&&ds[0].y==0&&ds[0].beforeHP==5&&ds[0].afterHP==4&&ds[0].beforeColor==15&&ds[0].afterColor==15&&!match.collections.Any(c=>c.family=="rainlight"),"Balanced first match must open only the left cabinet via secondary Sun match, without collecting its lights.");
   Check(match.damage.Any(d=>d.family=="egg")&&match.damage.Any(d=>d.family=="ghostbox"),"Balanced opening must actually contact an egg and a Spirit Box.");
   Check(match.after.pieces.Count(p=>p.family=="cabinet"&&p.IsAnchor&&p.hp==5)==2,"The other two bottom cabinets must remain closed in the first match phase.");
   Check(match.created.Any(p=>p.family=="power"&&(p.power==4||p.power==5)),"The authored four-Leaf opening must create an earned Rocket.");
   Check(Goal(match.before,"rainlight")==12&&Goal(match.after,"rainlight")==12,"Opening doors may not decrement light goal.");
   var witness=new OpeningWitness{definitionSHA256=DefinitionSHA,seed=seed,before=before,after=CampaignReplayRules.Fingerprint(b),closedCabinetsOpened=ds.Length,firstMatchLightsBefore=12,firstMatchLightsAfter=12,firstMatchEggHits=match.damage.Count(d=>d.family=="egg"),firstMatchGhostHits=match.damage.Count(d=>d.family=="ghostbox"),createdOpeningPowerCount=match.created.Count(p=>p.family=="power"),survivingEggLegs=EggLegs(turn),raw=turn};
   report.openingControlCabinets+=ds.Length;report.openingControlEggLegs+=witness.survivingEggLegs;Save(Path.Combine(Native,"OpeningControl_"+seed+".json"),witness);
  }
  static void Record(LevelData l,CampaignReplay replay){
   string fixture="Natural_"+replay.seed;var b=new BoardModel(l,(uint)replay.seed);
   for(int index=0;index<replay.actions.Length;index++){
    var a=replay.actions[index];string cp=JsonUtility.ToJson(b.Checkpoint());b=BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp));Check(JsonUtility.ToJson(b.Checkpoint())==cp&&CampaignReplayRules.Fingerprint(b)==a.before,"Native action before CP/RNG/fingerprint differs.");
    int moves=b.Moves;Check(CampaignReplayRules.Apply(b,a,out var turn,out string error),error);Check(b.Moves==moves-1,"Accepted command must cost exactly one move.");Conservation(b);
    string raw=JsonUtility.ToJson(turn),after=JsonUtility.ToJson(b.Checkpoint());string stem=fixture+"_A"+index;File.WriteAllText(Path.Combine(Native,"RawTurns",stem+".json"),raw);File.WriteAllText(Path.Combine(Native,"Checkpoints",stem+".json"),after);
    var queue=BoardPlayback.Build(turn.steps,l);Check(JsonUtility.ToJson(turn)==raw&&JsonUtility.ToJson(b.Checkpoint())==after,"Compiler changed raw/model/RNG.");
    int ghostCollections=turn.steps.SelectMany(s=>s.collections).Where(c=>c.family=="ghost").Sum(c=>c.amount);int limit=l.ghostReleaseLimitPerTurn<0?int.MaxValue:l.ghostReleaseLimitPerTurn>0?l.ghostReleaseLimitPerTurn:6;Check(ghostCollections<=limit,"Ghost per-command quota exceeded.");
    for(int si=0;si<turn.steps.Count;si++){var s=turn.steps[si];var damage=s.damage.Where(d=>d.family=="cabinet"||d.family=="ghostbox"||d.family=="egg").ToArray();if(damage.Length>0){
     var owner=Owner(queue,s);Check(damage.GroupBy(d=>d.id+"/"+d.activation).All(g=>g.Count()==1),"Same source/activation damaged a shared root twice.");
     foreach(var d in damage){if(d.family=="cabinet"){
      Check(d.beforeHP==5?d.afterHP==4&&d.beforeColor==15&&d.afterColor==15:d.afterHP==d.beforeHP-1&&BoardModel.CabinetLights431(d.afterColor)==d.afterHP&&(d.beforeColor&d.afterColor)==d.afterColor,"Cabinet ordered mask/HP transition differs.");
     }else if(d.family=="ghostbox")Check(d.beforeHP==1&&d.afterHP==1,"Spirit emitters release quota without HP retirement.");else Check(d.beforeHP==1&&d.afterHP==0,"Authored eggs must retire on one hit.");
     facts.damage.Add(new Fact{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,rawDamageIndex=s.damage.IndexOf(d),kind=s.kind,family=d.family,activation=d.activation,rootId=d.id,x=d.x,y=d.y,beforeHP=d.beforeHP,afterHP=d.afterHP,beforeColor=d.beforeColor,afterColor=d.afterColor,localTime=d.time,phaseIndex=owner.phase,phasePrefix=owner.prefix,trackStart=owner.prefix+owner.track.start,lead=owner.track.lead,holdAt=owner.track.holdAt,holdFor=owner.track.holdFor,contactGlobal=owner.prefix+owner.track.start+BoardPlayback.ClockTime(d.time,owner.track.lead,owner.track.holdAt,owner.track.holdFor)});
     }
    }
    foreach(var m in s.motion.Where(m=>!m.spawned)){var p=s.before.pieces.SingleOrDefault(p=>p.id==m.id&&p.family=="egg");var q=s.after.pieces.SingleOrDefault(p=>p.id==m.id&&p.family=="egg");if(p==null||q==null||m.fromX==m.toX&&m.fromY==m.toY)continue;Check(p.hp==1&&q.hp==1,"Existing egg fall changed identity/HP.");facts.eggLegs.Add(new EggLeg{fixture=fixture,seed=replay.seed,actionIndex=index,rawStepIndex=si,id=m.id,hp=1,fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY});}
    }
    report.actions.Add(new ActionRow{seed=replay.seed,actionIndex=index,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,rainlights=Goal(b,"rainlight"),ghosts=Goal(b,"ghost"),eggs=Goal(b,"egg"),checkpointSHA256=ProfileJson.Hash(after),rawSHA256=ProfileJson.Hash(raw)});
    if(index==0&&replay.seed==l.tileSeed)Save(Path.Combine(Native,"FirstActionAudit.json"),new FirstAction{seed=replay.seed,kind=a.kind,ax=a.ax,ay=a.ay,bx=a.bx,by=a.by,before=a.before,after=a.after,turn=b.Turn,moves=b.Moves,rainlights=Goal(b,"rainlight"),ghosts=Goal(b,"ghost"),eggs=Goal(b,"egg"),definitionSHA256=DefinitionSHA,sourceManifestSHA256=report.sourceManifestSHA256,rawTurnPath="Verification/Campaign/Chapter2Draft/Level057BalancedReview/Native/RawTurns/"+stem+".json",rawTurnSHA256=ProfileJson.Hash(raw),checkpointSHA256=ProfileJson.Hash(after)});
   }Check(b.Status=="Won"&&b.Goals.Values.All(n=>n==0),"Original route did not clear every objective.");
  }
  public static void RunModel(){
   Directory.CreateDirectory(Native);Directory.CreateDirectory(Path.Combine(Native,"RawTurns"));Directory.CreateDirectory(Path.Combine(Native,"Checkpoints"));
   report=new Report{unity=Application.unityVersion,definitionSHA256=HashFile(DefinitionPath),sourceManifestSHA256=HashFile(Path.Combine(Review,"SourceManifest.json"))};facts=new MechanicFacts{definitionSHA256=DefinitionSHA};coverage=new Cases{definitionSHA256=DefinitionSHA};routes.Clear();int exit=1;
   try{
    Check(Application.unityVersion=="2022.3.62f3","Canonical2022 required.");Check(report.definitionSHA256==DefinitionSHA&&HashFile(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L057.json"))==DefinitionSHA,"Exact newly authored original57 bytes required.");
    var l=ReadLevel();Check(new[]{l.tileSeed}.Concat(l.retryOpeningSeeds).SequenceEqual(new[]{213571,313579,413581}),"Only configured original seeds permitted.");
    foreach(int seed in new[]{l.tileSeed}.Concat(l.retryOpeningSeeds)){
     Initial(l,seed);OpeningControl(l,seed);UnityEngine.Debug.Log("ORIGINAL57BALANCED_SOLVE_START seed="+seed);
     var replay=Constrained(l,seed,14000);
     if(replay==null){replay=ChapterTwoReferenceSolver.FindVerifiedRoute(l,seed,14000,out string diagnostic);report.diagnostics.Add(diagnostic);}
     Check(replay!=null,"No verified original clear for fixed seed "+seed);Record(l,replay);routes.Add(replay);coverage.cases.Add(new Case{name="Natural_"+seed,seed=seed,route=replay});Publish();UnityEngine.Debug.Log("ORIGINAL57BALANCED_ROUTE_READY seed="+seed+" actions="+replay.actions.Length);
    }
    Check(facts.damage.Any(d=>d.family=="cabinet"&&d.beforeHP==5)&&facts.damage.Any(d=>d.family=="cabinet"&&d.afterHP==0)&&facts.damage.Any(d=>d.family=="ghostbox")&&facts.damage.Any(d=>d.family=="egg"),"Actual original routes must exercise all three mechanic families.");report.status="PASS_ORIGINAL_LEVEL57_BALANCED_NATIVE_MODEL";exit=0;
   }catch(Exception e){report.status="FAIL_ORIGINAL_LEVEL57_BALANCED_NATIVE_MODEL";report.error=e.ToString();UnityEngine.Debug.LogException(e);}finally{Publish();UnityEngine.Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(exit);}
  }
 }
}
#endif

