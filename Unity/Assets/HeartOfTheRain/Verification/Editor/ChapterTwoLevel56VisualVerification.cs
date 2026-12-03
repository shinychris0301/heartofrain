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
using Model=HeartOfTheRain.Verification.ChapterTwoLevel56Verification;
using Windows=HeartOfTheRain.Verification.ChapterTwoLevel56StageWindows;
using Motion=HeartOfTheRain.M46.Motion;

namespace HeartOfTheRain.Verification {
 public static partial class ChapterTwoLevel56VisualVerification {
  public const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic;
  public static string Project=>Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
  public static string Native=>Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level56Review/Native");
  public static string Output=>Environment.GetEnvironmentVariable("HOTR_LEVEL56_VISUAL_OUTPUT")??Path.Combine(Project,"Verification/Campaign/Chapter2Reference/Level56Review/Visual");
  public static string Hash(string p){using(var h=SHA256.Create())return Hex(h.ComputeHash(File.ReadAllBytes(p)));}
  public static string TextHash(string s){using(var h=SHA256.Create())return Hex(h.ComputeHash(Encoding.UTF8.GetBytes(s)));}
  static string Hex(byte[] b)=>BitConverter.ToString(b).Replace("-","").ToLowerInvariant();
  [Serializable] public sealed class Report {
   public string status="RUNNING",error="",unity,definitionSHA256,sourceManifestSHA256,stageCoverageSHA256,windowsSHA256;
   public string scope="Actual native Unity GPU or real GameplayScreen proof, explicitly separated by entry. Immutable raw/compiled sources, aggregate actual mesh windows, and selected dated moving bodies only; no private RNG/human balance/store claim.";
   public int checks,clears,cases,actions,sources,damageFacts,floorFacts,windowsBefore,windowsAfter,gpuFrames,screenFrames,meshSamples,motionWitnesses,birthEntries;
   public List<Frame> frames=new List<Frame>();public List<CaseCompletion> completions=new List<CaseCompletion>();
  }
  [Serializable] public sealed class Frame {public string name,fixture,role;public int seed,actionIndex,rootId,phaseIndex;public float wholeTurn,phaseAge;}
  [Serializable] public sealed class CaseCompletion {public string name,actualFingerprint,expectedFingerprint,checkpointSHA256,status;public int seed,actions,moves;public bool exactCheckpoint;}
  [Serializable] sealed class Signature {public List<Damage> damage;public List<Removed> removed;public List<FloorCover> floorChanges;public List<Piece> created;public List<GoalCollection> collections;}
  public sealed class Track {public BoardStep step;public float start,lead,holdAt,holdFor;}
  public static IEnumerable<Track> Tracks(BoardStep s,float start=0,float lead=0,float holdAt=0,float holdFor=0){
   yield return new Track{step=s,start=start,lead=lead,holdAt=holdAt,holdFor=holdFor};
   foreach(var c in s.playbackTracks??new List<PlaybackTrack>())foreach(var t in Tracks(c.step,start+BoardPlayback.ClockTime(c.start,lead,holdAt,holdFor),c.leadIn,c.holdAt,c.holdFor))yield return t;
  }
  public static Model.CurrentCase[] cases;public static Model.StagePacket facts;public static Windows.WindowPacket windows;public static LevelData authored;
  public static Report NewReport(){Load();return new Report{unity=Application.unityVersion,definitionSHA256=facts.definitionSHA256,sourceManifestSHA256=facts.sourceManifestSHA256,stageCoverageSHA256=Hash(Path.Combine(Native,"StageCoverage.json")),windowsSHA256=Hash(Path.Combine(Native,"StageRenderWindows.json"))};}
  public static void Need(Report r,bool ok,string why){r.checks++;if(!ok)throw new InvalidOperationException(why);}
  static void Near(Report r,float a,float b,string why)=>Need(r,!float.IsNaN(a)&&!float.IsInfinity(a)&&Math.Abs(a-b)<.0002f,why+" "+a+" != "+b);
  public static void Load(){
   authored=JsonUtility.FromJson<LevelData>(File.ReadAllText(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L056.json")));
   cases=JsonUtility.FromJson<Model.CurrentCases>(File.ReadAllText(Path.Combine(Native,"Coverage.json"))).cases.Concat(JsonUtility.FromJson<Model.CurrentCases>(File.ReadAllText(Path.Combine(Native,"ComponentScenarios.json"))).cases).ToArray();
   facts=JsonUtility.FromJson<Model.StagePacket>(File.ReadAllText(Path.Combine(Native,"StageCoverage.json")));windows=JsonUtility.FromJson<Windows.WindowPacket>(File.ReadAllText(Path.Combine(Native,"StageRenderWindows.json")));
   if(facts.level!=56||windows.level!=56||facts.definitionSHA256!=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/C02_L056.json"))||windows.definitionSHA256!=facts.definitionSHA256||windows.stageCoverageSHA256!=Hash(Path.Combine(Native,"StageCoverage.json"))||!facts.declaredCases.SequenceEqual(cases.Select(c=>c.name))||!windows.declaredCases.SequenceEqual(facts.declaredCases)||facts.sourceManifestSHA256!=windows.sourceManifestSHA256||facts.sourceManifestSHA256!=Hash(Path.Combine(Project,"Verification/Campaign/Chapter2Draft/Level056DeviceReview/SourceManifest.json")))throw new InvalidOperationException("Exact current56 stage/window/case/source bindings required.");
   LoadMotions();
  }
  public static LevelData Definition(Model.CurrentCase c)=>c.component?JsonUtility.FromJson<LevelData>(c.definitionJson):authored;
  public static BoardModel Board(Model.CurrentCase c){var l=Definition(c);if(c.component&&(TextHash(c.definitionJson)!=c.definitionSHA256||TextHash(c.initialCheckpointJson)!=c.initialCheckpointSHA256))throw new InvalidOperationException("Component definition/initial checkpoint differs.");return c.component?BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(c.initialCheckpointJson)):new BoardModel(l,(uint)c.seed);}
  public static BoardPresentation View(LevelData l)=>new BoardPresentation{columns=l.columns,rows=l.rows,bottom=-1.1f,left=-1,right=l.columns,ReferenceEmeraldVisual417=true,EmeraldColumns417=true,GrassViolets413=true,FlowerGrass447=true};
  public static void VerifyTurn(Report report,Model.CurrentCase c,int action,TurnResult turn,IList<BoardStep> queue){
   Need(report,queue.Count>0,"No actual prepared phases.");var sources=facts.sources.Select((s,i)=>new{s,i}).Where(p=>p.s.fixture==c.name&&p.s.seed==c.seed&&p.s.actionIndex==action).ToArray();
   var eligible=turn.steps.Select((s,i)=>new{s,i}).Where(p=>p.s.damage.Any(d=>d.family=="emerald"||d.family=="violet")||p.s.floorChanges.Count>0).ToArray();
   Need(report,sources.Select(p=>p.s.rawStepIndex).SequenceEqual(eligible.Select(p=>p.i)),"Stage source loader omitted/added a real raw source.");
   foreach(var row in sources){var s=row.s;var raw=turn.steps[s.rawStepIndex];
    Need(report,s.clockConvention=="whole_turn"&&raw.kind==s.kind&&TextHash(JsonUtility.ToJson(raw.before))==s.beforeSHA256&&TextHash(JsonUtility.ToJson(raw.after))==s.afterSHA256&&TextHash(JsonUtility.ToJson(new Signature{damage=raw.damage,removed=raw.removed,floorChanges=raw.floorChanges,created=raw.created,collections=raw.collections}))==s.eventSHA256&&(raw.powerPlan==null?"":TextHash(JsonUtility.ToJson(raw.powerPlan)))==s.planSHA256,"Raw immutable source signature differs.");
    Need(report,s.phaseIndex>=0&&s.phaseIndex<queue.Count,"Prepared source phase missing.");float prefix=queue.Take(s.phaseIndex).Sum(p=>p.duration);Near(report,prefix,s.phasePrefix,"Source phase prefix differs.");
    var owners=Tracks(queue[s.phaseIndex]).Where(t=>t.step.kind==s.kind&&TextHash(JsonUtility.ToJson(t.step.before))==s.beforeSHA256&&TextHash(JsonUtility.ToJson(t.step.after))==s.afterSHA256&&Math.Abs(prefix+t.start-s.trackStart)<.0002f&&Math.Abs(t.lead-s.lead)<.0002f&&Math.Abs(t.holdAt-s.holdAt)<.0002f&&Math.Abs(t.holdFor-s.holdFor)<.0002f&&TextHash(JsonUtility.ToJson(new Signature{damage=t.step.damage,removed=t.step.removed,floorChanges=t.step.floorChanges,created=t.step.created,collections=t.step.collections}))==s.eventSHA256).ToArray();Need(report,owners.Length==1,"Each stage source needs one unique compiled immutable owner.");
    var hits=facts.damageFacts.Where(f=>f.sourceIndex==row.i).ToArray();Need(report,hits.Select(f=>f.rawDamageIndex).SequenceEqual(raw.damage.Select((d,i)=>new{d,i}).Where(p=>p.d.family=="emerald"||p.d.family=="violet").Select(p=>p.i)),"Ordered damage ordinals differ.");
    foreach(var f in hits){var d=raw.damage[f.rawDamageIndex];Need(report,d.id==f.rootId&&d.family==f.family&&d.beforeHP==f.beforeHP&&d.afterHP==f.afterHP&&d.beforeCoverHP==f.beforeCoverHP&&d.afterCoverHP==f.afterCoverHP&&d.activation==f.activation&&d.x==f.x&&d.y==f.y,"Root stage/contact identity differs.");Near(report,d.time,f.localTime,"Damage local date differs.");Near(report,s.trackStart+BoardPlayback.ClockTime(d.time,s.lead,s.holdAt,s.holdFor),f.contactGlobal,"Damage global date differs.");report.damageFacts++;}
    var floors=facts.floorFacts.Where(f=>f.sourceIndex==row.i).ToArray();Need(report,floors.Select(f=>f.rawFloorIndex).SequenceEqual(Enumerable.Range(0,raw.floorChanges.Count)),"Floor loader omitted/added raw contributors.");foreach(var f in floors){var d=raw.floorChanges[f.rawFloorIndex];Need(report,d.x==f.x&&d.y==f.y,"Floor contributor cell differs.");Near(report,d.time,f.localTime,"Floor local date differs.");Near(report,s.trackStart+BoardPlayback.ClockTime(d.time,s.lead,s.holdAt,s.holdFor),f.contactGlobal,"Floor global date differs.");report.floorFacts++;}report.sources++;
   }
   // Actual M47.UpdateFloor consumes top-level prepared phase.floorChanges,
   // not the source leaf. Bind its first visible cell clocks independently.
   var ownSources=new HashSet<int>(sources.Select(p=>p.i));
   var wantedFloor=facts.floorFacts.Where(f=>ownSources.Contains(f.sourceIndex)&&f.earliestForCell).ToArray();
   Need(report,wantedFloor.Select(f=>f.x+","+f.y).Distinct().Count()==wantedFloor.Length,"Earliest floor cell facts must be unique within the current action.");
   var actualFloor=new Dictionary<string,float>();float floorPrefix=0;
   foreach(var phase in queue){foreach(var f in phase.floorChanges){string key=f.x+","+f.y;float time=floorPrefix+f.time;if(!actualFloor.ContainsKey(key)||time<actualFloor[key])actualFloor[key]=time;}floorPrefix+=phase.duration;}
   Need(report,actualFloor.Keys.OrderBy(k=>k).SequenceEqual(wantedFloor.Select(f=>f.x+","+f.y).OrderBy(k=>k)),"Rendered top-level floor cell set differs from exact source contributors.");
   foreach(var f in wantedFloor)Near(report,actualFloor[f.x+","+f.y],f.contactGlobal,"Rendered earliest top-level floor clock differs from its immutable source.");
   foreach(var w in ActionWindows(c,action)){Need(report,w.clockConvention=="whole_turn"&&w.beforePreInputAllowed&&w.requiredBefore&&w.requiredAfter&&w.afterObservationIdle&&w.afterObservationPhaseIndex==-1,"Window owner/required flags differ.");Near(report,w.afterObservationPhasePrefix,queue.Sum(p=>p.duration),"Idle queue boundary differs.");Near(report,w.afterClockAnchorPrefix,queue.Take(queue.Count-1).Sum(p=>p.duration),"Idle retained-clock anchor differs.");Need(report,w.afterStart>=w.queueEnd&&w.afterStart>=w.transitionDoneGlobal&&w.afterEnd>w.afterStart,"Stable after window precedes its transitions.");foreach(int i in w.damageIndices??Array.Empty<int>()){var f=facts.damageFacts[i];var s=facts.sources[f.sourceIndex];Need(report,w.family==f.family&&s.fixture==c.name&&s.seed==c.seed&&s.actionIndex==action&&f.rootId==w.rootId,"Aggregate window borrows damage facts.");}foreach(int i in w.floorIndices??Array.Empty<int>()){var f=facts.floorFacts[i];var s=facts.sources[f.sourceIndex];Need(report,w.family=="floor"&&s.fixture==c.name&&s.seed==c.seed&&s.actionIndex==action,"Floor window borrows contributor facts.");}}
  }
  public static Windows.StageWindow[] ActionWindows(Model.CurrentCase c,int action)=>windows.windows.Where(w=>w.fixture==c.name&&w.seed==c.seed&&w.actionIndex==action).ToArray();
  public static Cell[] FloorAt(BoardStep phase,float age,BoardSnapshot idle,int cols){var snapshot=phase==null?idle:phase.before;return (snapshot.coveredFloorCells??Array.Empty<Cell>()).Concat(phase==null?Array.Empty<Cell>():phase.floorChanges.Where(f=>f.time<=age+.00001f).Select(f=>new Cell(f.x,f.y))).GroupBy(c=>c.y*cols+c.x).OrderBy(g=>g.Key).Select(g=>new Cell(g.Key%cols,g.Key/cols)).ToArray();}
  public static void CheckWindow(Report report,Windows.StageWindow w,bool after,IEnumerable<DrawSprite> draws,Cell[] floor){
   if(w.family=="floor"){var expected=after?w.afterCoveredCells:w.beforeCoveredCells;Need(report,floor.Select(c=>c.x+","+c.y).OrderBy(s=>s).SequenceEqual(expected.Select(c=>c.x+","+c.y).OrderBy(s=>s)),"Actual full floor cell set differs.");return;}
   int hp=after?w.afterHP:w.beforeHP,cover=after?w.afterCoverHP:w.beforeCoverHP;var a=draws.Where(d=>d.pieceId==w.rootId&&d.bank=="body"&&d.alpha>.001f).ToArray();
   if(w.family=="emerald"){Need(report,a.Count(d=>d.key=="emeraldRod417")== (hp>0?1:0)&&a.Count(d=>d.key=="emeraldBase417")== (hp>0?1:0)&&a.Count(d=>d.key=="emeraldSleeve419")== (hp>0&&cover>0?1:0),"Actual root components/retirement differ.");if(hp>0){var r=a.Single(d=>d.key=="emeraldRod417");Near(report,r.sy,hp-.37f,"Actual rod length differs.");Near(report,r.y,w.y-.15f+(hp-.37f)*.5f,"Actual rod center differs.");Near(report,r.x,w.x,"Actual rod actor position differs.");if(cover>0)Need(report,a.Single(d=>d.key=="emeraldSleeve419").atlas==cover,"Actual sleeve phase differs.");}}
   else{var b=a.Where(d=>d.key=="flowerBed447"||d.key=="violet_1").ToArray();Need(report,b.Length==(hp>0?1:0)&&(hp<=0||b[0].key==(hp>1?"flowerBed447":"violet_1")),"Actual flower/grass stage or retirement differs.");}
  }
  public static void Complete(Report report,Model.CurrentCase c,BoardModel board){var l=Definition(c);string cp=JsonUtility.ToJson(board.Checkpoint());var restored=BoardModel.FromCheckpoint(l,JsonUtility.FromJson<BoardCheckpoint>(cp));Need(report,JsonUtility.ToJson(restored.Checkpoint())==cp&&CampaignReplayRules.Fingerprint(board)==c.route.actions.Last().after&&board.Status==c.route.expectedStatus,"Completed real case checkpoint/RNG/fingerprint differs.");report.completions.Add(new CaseCompletion{name=c.name,seed=c.seed,actions=c.route.actions.Length,moves=board.Moves,status=board.Status,expectedFingerprint=c.route.actions.Last().after,actualFingerprint=CampaignReplayRules.Fingerprint(board),checkpointSHA256=TextHash(cp),exactCheckpoint=true});report.cases++;if(!c.component){Need(report,board.Status=="Won"&&board.Goals.Values.All(v=>v==0),"Natural must clear all retained goals.");report.clears++;}}
  static M46Assets assets;static M46AtlasBank bank;static GameObject gpuRoot,boardRoot;static Camera camera;static RenderTexture target;static Material spriteMaterial;
  static readonly HashSet<string> savedStages=new HashSet<string>();
  static EmeraldColumnVisual417 emerald;static ConnectedGrassBed413 grass;static ConnectedFloorSurface407 floor;static readonly List<GameObject> sprites=new List<GameObject>();
  static void GpuBegin(LevelData level){
   GpuEnd();assets=AssetDatabase.LoadAssetAtPath<M46Assets>("Assets/HeartOfTheRain/M48/M48Chapter01Boards.asset");bank=new M46AtlasBank(assets,true);bank.ConfigureChapterTwoReference(true);
   gpuRoot=new GameObject("Level56 actual approved mesh GPU");boardRoot=new GameObject("Board");boardRoot.transform.SetParent(gpuRoot.transform,false);
   emerald=new EmeraldColumnVisual417(level,boardRoot.transform);grass=new ConnectedGrassBed413(level,boardRoot.transform);floor=new ConnectedFloorSurface407(level,boardRoot.transform);
   foreach(var t in boardRoot.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
   camera=new GameObject("Level56 GPU camera").AddComponent<Camera>();camera.transform.SetParent(gpuRoot.transform,false);camera.orthographic=true;camera.orthographicSize=6.15f;camera.transform.localPosition=new Vector3(0,0,-10);camera.backgroundColor=new Color(.12f,.18f,.24f,1);camera.clearFlags=CameraClearFlags.SolidColor;camera.cullingMask=1<<30;
   target=new RenderTexture(900,1100,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;spriteMaterial=new Material(Shader.Find("Sprites/Default"));
  }
  static void GpuEnd(){foreach(var g in sprites)if(g)UnityEngine.Object.DestroyImmediate(g);sprites.Clear();emerald?.Dispose();grass?.Dispose();floor?.Dispose();emerald=null;grass=null;floor=null;bank?.Dispose();bank=null;if(target){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(spriteMaterial)UnityEngine.Object.DestroyImmediate(spriteMaterial);if(gpuRoot)UnityEngine.Object.DestroyImmediate(gpuRoot);}
  public static void RenderGpu(Report report,LevelData level,Model.CurrentCase c,int action,BoardPresentation view,BoardStep phase,BoardSnapshot idle,float whole,float start,string role,int id=0,bool save=true){
   foreach(var go in sprites)UnityEngine.Object.DestroyImmediate(go);sprites.Clear();var draws=view.Sample(phase,idle,whole,start);emerald.SetPoses(draws);grass.SetPoses(draws);
   var covered=FloorAt(phase,whole-start,idle,level.columns);floor.SetCoverage(covered.Select(v=>v.y*level.columns+v.x),whole-ConnectedFloorSurface407.RevealSeconds-.01f);floor.Tick(whole);
   foreach(var d in draws){if(d.alpha<=0||EmeraldColumnVisual417.MeshKey(d.key)||(d.order==10&&(d.key=="flowerBed447"||d.key=="violet_1")))continue;var s=d.bank=="body"&&d.key=="emeraldChip417"?emerald.Icon:d.bank=="body"&&d.key=="emeraldSleeveChip419"?emerald.SleeveChip:d.bank=="body"&&d.key=="violet_1"?grass.Icon:bank.Get(d);if(!s)continue;var go=new GameObject(d.key);go.layer=30;go.transform.SetParent(boardRoot.transform,false);go.transform.localPosition=new Vector3(d.x-(level.columns-1)*.5f,d.y-(level.rows-1)*.5f);go.transform.localScale=new Vector3(d.sx,d.sy,1);go.transform.localRotation=Quaternion.Euler(0,0,d.angle);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=s;sr.sharedMaterial=spriteMaterial;sr.sortingOrder=d.order;sr.color=new Color(d.red,d.green,d.blue,d.alpha);sprites.Add(go);}
   ChapterTwoLevel56MeshProof.Check(boardRoot,level,draws,(ok,msg)=>Need(report,ok,msg));ChapterTwoLevel56MeshProof.CheckFloor(boardRoot,level,covered,(ok,msg)=>Need(report,ok,msg));report.meshSamples++;if(!save)return;camera.Render();var previous=RenderTexture.active;var image=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
   var row=new Frame{name=c.name+"_A"+action+"_"+role,fixture=c.name,seed=c.seed,actionIndex=action,rootId=id,wholeTurn=whole,phaseAge=whole-start,role=role};
   try{RenderTexture.active=target;image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();Need(report,image.GetPixels32().Select(v=>v.r+v.g+v.b).Distinct().Count()>32,"GPU image lacks nonempty geometry.");File.WriteAllBytes(Path.Combine(Output,"GPU",row.name+".png"),image.EncodeToPNG());}finally{RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);}report.gpuFrames++;report.frames.Add(row);
  }
  public static void RunGpu(){RunCore(false);}public static void RunGapRepro(){RunCore(true);}
  static void RunCore(bool gapOnly){
   Directory.CreateDirectory(Path.Combine(Output,"GPU"));Report report=null;int code=1;
   try{report=NewReport();savedStages.Clear();Need(report,Application.unityVersion=="2022.3.62f3"&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null,"Actual canonical graphics device required.");foreach(var c in cases.Where(c=>!gapOnly||HasGap(c)).Take(gapOnly?1:int.MaxValue)){var l=Definition(c);GpuBegin(l);var board=Board(c);var view=View(l);RenderGpu(report,l,c,-1,view,null,board.Snapshot(),0,0,"Opening");
    for(int action=0;action<c.route.actions.Length;action++){Need(report,CampaignReplayRules.Fingerprint(board)==c.route.actions[action].before,"GPU replay initial fingerprint differs.");Need(report,CampaignReplayRules.Apply(board,c.route.actions[action],out var turn,out string error),error);var queue=BoardPlayback.Build(turn.steps,l);VerifyTurn(report,c,action,turn,queue);view=View(l);float start=0;foreach(var p in queue){view.Add(p,start);start+=p.duration;}
     if(!gapOnly)foreach(var w in ActionWindows(c,action)){foreach(bool after in new[]{false,true}){float whole=after?(w.afterStart+w.afterEnd)*.5f:(w.beforeStart+w.beforeEnd)*.5f;var phase=after?null:queue[0];var idle=after?turn.steps.Last().after:turn.steps.First().before;var covered=FloorAt(phase,whole,idle,l.columns);CheckWindow(report,w,after,view.Sample(phase,idle,whole,0),covered);bool save=savedStages.Add(StageKey(c,w,after));RenderGpu(report,l,c,action,view,phase,idle,whole,0,(after?"After_":"Before_")+w.family+"_"+w.rootId,w.rootId,save);if(after)report.windowsAfter++;else report.windowsBefore++;}}
     CheckGpuMotions(report,c,action,turn,queue,view,l,gapOnly);report.actions++;
    }Complete(report,c,board);
   }Need(report,gapOnly?report.birthEntries>0:report.cases==cases.Length&&report.clears==cases.Count(c=>!c.component)&&report.sources==facts.sources.Count&&report.damageFacts==facts.damageFacts.Count&&report.floorFacts==facts.floorFacts.Count&&report.windowsBefore==windows.windows.Count&&report.windowsAfter==windows.windows.Count,"GPU completeness failed.");report.status=gapOnly?"PASS_LEVEL56_SELECTED_GAP_ENTRY_GPU":"PASS_LEVEL56_NATIVE_GPU";code=0;}
   catch(Exception e){if(report==null)report=new Report();report.status=gapOnly?"FAIL_LEVEL56_SELECTED_GAP_ENTRY_GPU":"FAIL_LEVEL56_NATIVE_GPU";report.error=e.ToString();Debug.LogException(e);}finally{GpuEnd();}
   File.WriteAllText(Path.Combine(Output,"GPU","Verification.json"),JsonUtility.ToJson(report,true));Debug.Log(report.status+" checks="+report.checks);EditorApplication.Exit(code);
  }
  public static string StageKey(Model.CurrentCase c,Windows.StageWindow w,bool after)=>c.name+"/"+w.family+"/"+(after?w.afterHP:w.beforeHP)+"/"+(after?w.afterCoverHP:w.beforeCoverHP)+"/"+(after?"after":"before");
  public static Model.MotionPacket56 motions;
  public sealed class MotionOwner {public Track track;public Motion motion;public BoardStep phase;}
  public static void LoadMotions(){motions=JsonUtility.FromJson<Model.MotionPacket56>(File.ReadAllText(Path.Combine(Native,"MotionCoverage.json")));if(motions.level!=56||motions.definitionSHA256!=facts.definitionSHA256||motions.sourceManifestSHA256!=facts.sourceManifestSHA256||motions.stageCoverageSHA256!=Hash(Path.Combine(Native,"StageCoverage.json"))||motions.coverageSHA256!=Hash(Path.Combine(Native,"Coverage.json"))||motions.componentScenariosSHA256!=Hash(Path.Combine(Native,"ComponentScenarios.json"))||!motions.cases.Select(c=>c.name).SequenceEqual(cases.Select(c=>c.name))||motions.cases.Any(c=>c.motionExpectations==null||c.birthExpectations==null||c.motionSelection!="bounded_native_selected"))throw new InvalidOperationException("Actual complete selected56 motion packet required; no silent empty-channel defaults.");}
  public static Model.MotionWitness56[] Motions(Model.CurrentCase c,int action)=>motions.cases.Single(m=>m.name==c.name).motionExpectations.Concat(motions.cases.Single(m=>m.name==c.name).birthExpectations).Where(w=>w.actionIndex==action).ToArray();
  static bool HasGap(Model.CurrentCase c)=>motions.cases.Single(m=>m.name==c.name).birthExpectations.Any(e=>e.crossesMaskGap&&e.upperEntryBeforeOwnerId==0);
  public static MotionOwner BindMotion(Report r,Model.MotionWitness56 e,TurnResult raw,IList<BoardStep> queue){
   Need(r,e.clockConvention=="whole_turn"&&e.rawStepIndex>=0&&e.rawStepIndex<raw.steps.Count&&e.compiledLegs.Count>0,"Selected exact raw/dates required.");var step=raw.steps[e.rawStepIndex];var b=step.before.pieces.SingleOrDefault(p=>p.id==e.id);var a=step.after.pieces.SingleOrDefault(p=>p.id==e.id);
   Need(r,(e.spawned?b==null:b!=null&&b.family==e.family&&b.hp==e.hpBefore&&b.color==e.color&&b.power==e.power)&&a!=null&&a.family==e.family&&a.color==e.color&&a.power==e.power&&a.hp==e.hpAfter&&step.motion.Any(m=>m.id==e.id&&m.spawned==e.spawned&&m.fromX==e.fromX&&m.fromY==e.fromY&&m.toX==e.toX&&m.toY==e.toY),"Selected raw identity/motion differs.");
   Need(r,e.phaseIndex>=0&&e.phaseIndex<queue.Count,"Selected phase missing.");float prefix=queue.Take(e.phaseIndex).Sum(s=>s.duration);Near(r,prefix,e.phasePrefix,"Motion phase prefix differs.");var candidates=new List<MotionOwner>();
   foreach(var t in Tracks(queue[e.phaseIndex]).Where(t=>Math.Abs(prefix+t.start-e.ownerTrackStart)<.0002f&&Math.Abs(t.lead-e.motionLead)<.0002f&&Math.Abs(t.holdAt-e.motionHoldAt)<.0002f&&Math.Abs(t.holdFor-e.motionHoldFor)<.0002f))foreach(var m in t.step.motion.Where(m=>m.id==e.id&&m.spawned==e.compiledSpawned&&m.clipSpawn==e.clipSpawn&&Math.Abs(m.spawnTop-e.actualCompiledSpawnTop)<.0002f)){
    var legs=m.path??new List<FallLeg>{new FallLeg{fromX=m.fromX,fromY=m.fromY,toX=m.toX,toY=m.toY,delay=m.delay,seconds=m.seconds}};
    for(int first=0;first+e.compiledLegs.Count<=legs.Count;first++){bool equal=true;for(int i=0;i<e.compiledLegs.Count;i++){var l=legs[first+i];var w=e.compiledLegs[i];equal&=l.fromX==w.fromX&&l.fromY==w.fromY&&l.toX==w.toX&&l.toY==w.toY&&Math.Abs(prefix+t.start+BoardPlayback.ClockTime(l.delay,t.lead,t.holdAt,t.holdFor)-w.start)<.0002f&&Math.Abs(prefix+t.start+BoardPlayback.ClockTime(l.delay+l.seconds,t.lead,t.holdAt,t.holdFor)-w.end)<.0002f;}if(equal)candidates.Add(new MotionOwner{track=t,motion=m,phase=queue[e.phaseIndex]});}
   }
   var gravity=candidates.Where(o=>o.track.step.kind=="gravity").ToArray();if(gravity.Length>0)candidates=gravity.ToList();Need(r,candidates.Count==1,"One exact dated compiled selected-motion owner required.");return candidates.Single();
  }
  public static float MotionAge(Model.MotionWitness56 e,float whole)=>BoardPlayback.ClockAge(whole-e.ownerTrackStart,e.motionLead,e.motionHoldAt,e.motionHoldFor);
  public static DrawSprite Body(IEnumerable<DrawSprite> draws,Model.MotionWitness56 e)=>draws.SingleOrDefault(d=>d.pieceId==e.id&&d.alpha>.1f&&(d.order==9||d.order==10)&&(e.family=="power"?d.bank=="originalPower"&&d.atlas==BoardPresentation.PowerAtlas(e.power):d.bank=="body"&&d.key=="tile"+e.color));
  public static float TimeAtY(Model.MotionWitness56 e,MotionOwner o,float y){float lo=e.motionStart,hi=e.motionEnd;for(int i=0;i<32;i++){float mid=(lo+hi)*.5f;TileFall.Position(o.motion,MotionAge(e,mid),out float x,out float py);if(py>y)lo=mid;else hi=mid;}return (lo+hi)*.5f;}
  [Serializable] sealed class GapDump {public string fixture;public int actionIndex,upperBodyCount,lowerBodyCount;public Model.MotionWitness56 expected;public TurnResult raw;public BoardStep phase;public List<Track> tracks;public DrawSprite[] upperDraws,lowerDraws;public float upperTime,lowerTime;public bool inOuterBefore,inOuterAfter,hasRemoved;}
  static void CheckGpuMotions(Report r,Model.CurrentCase c,int action,TurnResult raw,IList<BoardStep> queue,BoardPresentation view,LevelData level,bool gapOnly){
   foreach(var e in Motions(c,action).Where(e=>!gapOnly||e.spawned&&e.crossesMaskGap&&e.upperEntryBeforeOwnerId==0).Take(gapOnly?1:int.MaxValue)){
    var owner=BindMotion(r,e,raw,queue);float time=e.spawned?TimeAtY(e,owner,e.highestActive-.25f):(e.compiledLegs[0].start+e.compiledLegs[0].end)*.5f;float start=e.phasePrefix;
    var upper=view.Sample(owner.phase,owner.phase.before,time,start);var body=Body(upper,e);RenderGpu(r,level,c,action,view,owner.phase,owner.phase.before,time,start,(e.spawned?"BirthUpper_":"Moving_")+e.id+"_Raw"+e.rawStepIndex,e.id);
    if(e.spawned){float lower=TimeAtY(e,owner,e.toY+.35f);var lowerDraws=view.Sample(owner.phase,owner.phase.before,lower,start);var lowerBody=Body(lowerDraws,e);RenderGpu(r,level,c,action,view,owner.phase,owner.phase.before,lower,start,"BirthLower_"+e.id+"_Raw"+e.rawStepIndex,e.id);
     File.WriteAllText(Path.Combine(Output,"GPU",c.name+"_A"+action+"_Gap"+e.id+".json"),JsonUtility.ToJson(new GapDump{fixture=c.name,actionIndex=action,expected=e,raw=raw,phase=owner.phase,tracks=Tracks(owner.phase).ToList(),upperTime=time,lowerTime=lower,upperBodyCount=body==null?0:1,lowerBodyCount=lowerBody==null?0:1,upperDraws=upper.ToArray(),lowerDraws=lowerDraws.ToArray(),inOuterBefore=owner.phase.before.pieces.Any(p=>p.id==e.id),inOuterAfter=owner.phase.after.pieces.Any(p=>p.id==e.id),hasRemoved=owner.phase.removed.Any(p=>p.piece.id==e.id)},true));
     Need(r,body!=null&&lowerBody!=null,"Selected born body must visibly enter its actual free highest active source cell and lower path, not appear only below the gap. id="+e.id);r.birthEntries++;
    }else Need(r,body!=null,"Selected existing moving body lacks its own draw.");
    TileFall.Position(owner.motion,MotionAge(e,time),out float x,out float y);Need(r,body!=null&&Math.Abs(body.x-x)<.015f&&Math.Abs(body.y-y)<.015f&&TileFall.Moving(owner.motion,MotionAge(e,time)),"Selected body does not follow its own moving dated path.");r.motionWitnesses++;
   }
  }
 }
}
#endif
