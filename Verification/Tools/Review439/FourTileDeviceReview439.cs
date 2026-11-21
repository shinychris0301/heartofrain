#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using HeartOfTheRain.App.PreLevel;

namespace HeartOfTheRain.Verification {
 public sealed class FourTileDeviceReview439:MonoBehaviour {
  public GameplayUIAssets uiAssets;public TextAsset checkedRoutes;
  [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
  [Serializable] public sealed class Row {public int moves,ghosts,violets,boxes;}
  [Serializable] public sealed class Route {public int level,seed,movesLeft;public Move[] actions;public Row expectedFirst;}
  [Serializable] public sealed class Routes {public Route[] levels;}
  [Serializable] public sealed class Report {
   public string status="INITIALIZING",mode,device,unity,error="",scope="Separate Level 27: ordinary Android gesture, connected top-fed refill, checked-handler clear at normal speed, emitter opening/rising spirits/goal flights/retirement and retry. Main app/profile, wallet, tools and hosted catalog are untouched. Manual mode has no automatic input or timeout.";
   public int upperTilesMoved,spawned,internalSpawns,diagonalMotions,coveredMotions,upperFallFrames,topEntryFrames,lowerArrivalFrames;public int errors,exceptions,frames,forbiddenDraws,legacyFrames,hudMismatchFrames,boundsViolations,openFrames,spiritFrames,retireFrames,released,boxesRemoved,maxGhostsInTurn,bedsRemoved,grassFrames,leafFrames,bedMismatchFrames,firstFromX,firstFromY,firstToX,firstToY;
   public float largestSpirit;public string firstKind;public bool finalWon,retryPassed,introPassed;public Row firstOrdinary;public List<Row> actions=new List<Row>();public List<string> screenshots=new List<string>();
  }
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Tap=typeof(GameplayScreen).GetMethod("PlayerTap",Private),Swap=typeof(GameplayScreen).GetMethod("PlayerSwap",Private),Position=typeof(GameplayScreen).GetMethod("Position",Private);
  readonly HashSet<int> upperIds=new HashSet<int>(),movedUpper=new HashSet<int>(),spawnIds=new HashSet<int>();GameplayScreen game;Report report;Route route;bool manual,opening,routePhase;readonly HashSet<string> shots=new HashSet<string>();readonly Queue<string> captures=new Queue<string>();
  string At(string name)=>Path.Combine(Application.persistentDataPath,name);
  void Save()=>File.WriteAllText(At(manual?"Review439_Manual.json":"Review439_Device.json"),JsonUtility.ToJson(report,true));
  void Need(bool good,string why){if(!good&&report.error.Length==0)report.error=why;}
  void OnEnable()=>Application.logMessageReceived+=Log;void OnDisable()=>Application.logMessageReceived-=Log;
  void Log(string message,string stack,LogType type){if(report==null)return;if(type==LogType.Exception)report.exceptions++;else if(type==LogType.Error||type==LogType.Assert)report.errors++;else return;if(report.error.Length==0)report.error=message;report.status="FAIL_LEVEL27_DEVICE439";Save();}
  void Shot(string name){if(manual||!shots.Add(name))return;captures.Enqueue(name);}
  IEnumerator CaptureShots(){while(true){yield return new WaitForEndOfFrame();if(captures.Count==0)continue;string name=captures.Dequeue();var texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(At(name),texture.EncodeToPNG());Destroy(texture);report.screenshots.Add(name);Save();}}
  bool Stock(){var s=(BoosterInventory)typeof(GameplayScreen).GetField("inventory",Private).GetValue(game);return s.hammer==3&&s.axe==3&&s.ram==3&&s.atlas==3;}
  Row State()=>new Row{moves=game.Model.Moves,ghosts=game.Model.Goals["ghost"],violets=game.Model.Goals["violet"],boxes=game.Model.Pieces.Values.Count(p=>p.family=="ghostbox")};
  void Accepted(TurnResult turn){
   if(routePhase)foreach(var m in turn.steps.SelectMany(step=>step.motion)){if(upperIds.Contains(m.id)&&(m.fromX!=m.toX||m.fromY!=m.toY))movedUpper.Add(m.id);if(m.spawned){report.spawned++;spawnIds.Add(m.id);if(m.fromY<11)report.internalSpawns++;}if(m.fromX!=m.toX)report.diagonalMotions++;if(m.path!=null)report.coveredMotions++;}report.upperTilesMoved=movedUpper.Count;Need(report.internalSpawns==0,"Tile born below the authored top edge");
   var row=State();if(report.actions.Count==0)report.firstOrdinary=row;report.actions.Add(row);
   game.Model.Validate();Need(game.Model.Pieces.Count==99&&game.Model.Pieces.Values.All(p=>game.Model.Inside(p.x,p.y)),"Empty or outside active cell after settlement");
   if(routePhase){int count=turn.steps.Sum(s=>s.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount));report.released+=count;report.bedsRemoved+=turn.steps.Sum(s=>s.removed.Count(v=>v.piece.family=="violet"));report.maxGhostsInTurn=Math.Max(report.maxGhostsInTurn,count);report.boxesRemoved+=turn.steps.Sum(s=>s.removed.Count(v=>v.cause=="ghost_release"));Need(row.ghosts==0?row.boxes==0:row.boxes==14,"Emitters retired at an incorrect quota");}Save();
  }
  IEnumerator Ready(){float end=Time.realtimeSinceStartup+100;bool Busy()=>!game||game.Model==null||!game.InitializationComplete||game.Busy||!game.ReviewInputBlocked&&game.Model.Status=="Playing"&&!game.CanAct;while(report.error.Length==0&&Busy()&&Time.realtimeSinceStartup<end)yield return null;Need(!Busy(),"Level 27 readiness timeout");}
  IEnumerator Open(){
   opening=true;if(game){Destroy(game.gameObject);game=null;yield return null;yield return null;}
   game=new GameObject("Level 27 Spirit Boxes").AddComponent<GameplayScreen>();game.enabled=false;game.uiAssets=uiAssets;game.initialLevel=27;game.initialSeed=(uint)route.seed;game.showLevelIntro=false;game.HintsEnabled=manual;game.DeferTerminalPresentation=true;game.ReviewInputBlocked=true;game.playbackSpeed=1;game.ModelTurnAccepted+=Accepted;game.enabled=true;yield return Ready();if(report.error.Length>0)yield break;
   upperIds.Clear();foreach(var p in game.Model.Pieces.Values.Where(p=>p.family=="gem"&&p.y>=8))upperIds.Add(p.id);Need(game.Model.Level.spiritRefillVersion==1&&!game.Model.Level.refillBelowFixedObstacles,"Top-fed rule enabled in the installed board");Need(game.CurrentLevel==27&&game.Model.Active.Count==99,"Exactly reviewed Level 27 configured");Need(game.Model.Level.initialTiles.All(t=>game.Model.At(t.x,t.y).family=="gem"&&game.Model.At(t.x,t.y).color==t.color),"Authored opening was recolored by palette repair");yield return new WaitForEndOfFrame();HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;game.ReviewInputBlocked=false;yield return Ready();opening=false;yield return null;
  }
  IEnumerator Introduction(){report.introPassed=ObstacleIntroductionRules.Plan(game.Model.Level,26,false,false).Length==0;Need(report.introPassed,"No repeated first-obstacle tutorial on Level 27");yield break;}
  Vector3 Point(int x,int y){var cam=(Camera)typeof(GameplayScreen).GetField("view",Private).GetValue(game);var root=(Transform)typeof(GameplayScreen).GetField("root",Private).GetValue(game);return cam.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)x,(float)y})));}
  void LateUpdate(){
   if(!game||!game.InitializationComplete||report==null||report.error.Length>0)return;report.frames++;var hud=game.GetComponent<GameplayHUD>();if(hud.IsBlocking)return;
   var view=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Private).GetValue(game);var step=(BoardStep)typeof(GameplayScreen).GetField("current",Private).GetValue(game);var idle=(BoardSnapshot)typeof(GameplayScreen).GetField("idle",Private).GetValue(game);float clock=(float)typeof(GameplayScreen).GetField("clock",Private).GetValue(game),start=(float)typeof(GameplayScreen).GetField("started",Private).GetValue(game);var draws=view.Sample(step,idle,clock,start);
   if(step!=null&&(step.kind=="gravity"||step.kind=="powerFall")){var falling=step.motion.Where(m=>TileFall.Moving(m,clock-start)).Select(m=>m.id).ToHashSet();if(draws.Any(d=>d.order==9&&falling.Contains(d.pieceId)&&upperIds.Contains(d.pieceId)&&d.y>=8)){report.upperFallFrames++;Shot("UpperTilesFalling.png");}if(draws.Any(d=>d.order==9&&falling.Contains(d.pieceId)&&spawnIds.Contains(d.pieceId)&&d.y>=9.5f&&d.y<=10.5f)){report.topEntryFrames++;Shot("TopSpawnEntry.png");}if(draws.Any(d=>d.order==9&&falling.Contains(d.pieceId)&&upperIds.Contains(d.pieceId)&&d.y<2)){report.lowerArrivalFrames++;Shot("UpperTileBelowGrass.png");}}
   report.forbiddenDraws+=draws.Count(d=>d.key=="tile0"||d.key=="tile3");report.legacyFrames+=draws.Count(d=>d.key=="ghostBoxBurst324"||d.key=="waterSpirit"||d.key=="violetPetals324");
   foreach(var d in draws.Where(d=>d.bank=="body"&&(d.key=="ghostbox_1"||d.key=="ghostbox_open")&&d.order==10))if(!game.Model.Inside(Mathf.RoundToInt(d.x),Mathf.RoundToInt(d.y)))report.boundsViolations++;
   if(draws.Any(d=>d.key=="ghostbox_open"&&d.order==10)){report.openFrames++;Shot("OpenBoxes.png");}
   var spirits=draws.Where(d=>d.key=="ghostSpirit325"&&d.alpha>0).ToArray();if(spirits.Length>0){report.spiritFrames++;report.largestSpirit=Math.Max(report.largestSpirit,spirits.Max(d=>d.sx));if(spirits.Any(d=>d.sx>1))Shot("RisingSpirits.png");}
   if(draws.Any(d=>d.key=="ghostbox_open"&&d.order==42)){report.retireFrames++;Shot("RetiringBoxes.png");}
   var goals=view.DisplayGoalsLive(step,idle,clock-start,clock);var counters=(List<UnityEngine.UI.Text>)typeof(GameplayHUD).GetField("goalCounters",Private).GetValue(hud);if(counters.Count!=2||goals.Length!=2)report.hudMismatchFrames++;else for(int i=0;i<2;i++)if(counters[i].text!=(goals[i].count==0?"\u2713":goals[i].count.ToString()))report.hudMismatchFrames++;
   if(!opening){var bed=(ConnectedGrassBed413)typeof(GameplayScreen).GetField("grassBed",Private).GetValue(game);if(bed==null||bed.VisibleCells!=draws.Count(d=>d.key=="violet_1"&&d.order==10)||hud.VioletGoalIcon==null)report.bedMismatchFrames++;else if(bed.VisibleCells>0){report.grassFrames++;Shot("JoinedGrassBeds.png");}if(draws.Any(d=>d.key=="grassLeaf413"&&d.masked&&d.alpha>0)){report.leafFrames++;Shot("FallingLeaves.png");}}
  }
  void OnGUI(){if(!manual||!game||report==null)return;float top=Screen.height-Screen.safeArea.yMax+10;GUI.skin.button.fontSize=20;GUI.skin.label.fontSize=18;GUI.Label(new Rect(12,top,260,38),"Тест · Уровень 27");GUI.enabled=!opening&&!game.Busy&&!game.GetComponent<GameplayHUD>().IsBlocking;if(GUI.Button(new Rect(Screen.width-232,top,220,44),"Начать заново"))StartCoroutine(Restart());GUI.enabled=true;}
  IEnumerator Restart(){report=new Report{mode="manual",device=SystemInfo.deviceModel,unity=Application.unityVersion};yield return Open();report.status=report.error.Length==0?"MANUAL_LEVEL27_READY":"FAIL_LEVEL27_DEVICE439";Save();}
  IEnumerator Start(){
   manual=!File.Exists(At("Mode439.txt"))||File.ReadAllText(At("Mode439.txt")).Trim()!="auto";report=new Report{mode=manual?"manual":"auto",device=SystemInfo.deviceModel,unity=Application.unityVersion};Save();StartCoroutine(CaptureShots());Application.targetFrameRate=60;if(!manual)Screen.sleepTimeout=SleepTimeout.NeverSleep;
   var routes=JsonUtility.FromJson<Routes>(checkedRoutes.text);Need(routes.levels.Length==1&&routes.levels[0].level==27,"Exactly Level 27 in build");route=routes.levels[0];routePhase=!manual;yield return Open();if(report.error.Length>0)yield break;if(manual){yield return Introduction();report.status=report.error.Length==0?"MANUAL_LEVEL27_READY":"FAIL_LEVEL27_DEVICE439";Save();yield break;}
   yield return Introduction();yield return new WaitForEndOfFrame();Shot("Opening.png");var first=route.actions[0];var a=Point(first.ax,first.ay);var b=Point(first.bx,first.by);report.firstKind=first.kind;report.firstFromX=Mathf.RoundToInt(a.x);report.firstFromY=Screen.height-Mathf.RoundToInt(a.y);report.firstToX=Mathf.RoundToInt(b.x);report.firstToY=Screen.height-Mathf.RoundToInt(b.y);report.status="WAITING_ANDROID_FIRST";Save();
   float end=Time.realtimeSinceStartup+180;while(report.firstOrdinary==null&&report.error.Length==0&&Time.realtimeSinceStartup<end)yield return null;yield return Ready();Need(report.firstOrdinary!=null&&JsonUtility.ToJson(report.firstOrdinary)==JsonUtility.ToJson(route.expectedFirst),"Android gesture differs from native model");yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();Shot("AfterAndroidFirst.png");yield return null;
   report.status="PLAYING_LEVEL27";Save();foreach(var move in route.actions.Skip(1)){if(report.error.Length>0)break;yield return Ready();int before=report.actions.Count;try{if(move.kind=="tap")Tap.Invoke(game,new object[]{move.ax,move.ay});else Swap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});}catch(Exception e){report.error=e.ToString();}yield return Ready();Need(report.actions.Count==before+1,"Checked input accepted once");yield return new WaitForSecondsRealtime(.35f);yield return new WaitForEndOfFrame();Shot("AfterAction"+report.actions.Count+".png");}
   yield return new WaitForSecondsRealtime(1);report.finalWon=game.Model.Status=="Won"&&game.Model.Goals["ghost"]==0&&game.Model.Goals["violet"]==0&&game.Model.Pieces.Count==99&&game.Model.Moves==route.movesLeft;
   Need(report.finalWon&&report.released==45&&report.boxesRemoved==14&&report.bedsRemoved==54&&report.maxGhostsInTurn>6,"Exact quota, final retirement and uncapped ordinary chain");Need(Stock(),"Ordinary play changed tool stock");Need(report.upperTilesMoved==13&&report.spawned>0&&report.internalSpawns==0&&report.diagonalMotions>0&&report.coveredMotions>0&&report.upperFallFrames>0&&report.topEntryFrames>0&&report.lowerArrivalFrames>0,"Actual top-fed refill or visible transit phase was absent");Need(report.grassFrames>0&&report.leafFrames>0&&report.bedMismatchFrames==0&&report.openFrames>0&&report.spiritFrames>0&&report.retireFrames>0&&report.largestSpirit>1,"A required box reaction or prominent spirit phase was absent");Need(report.errors==0&&report.exceptions==0&&report.forbiddenDraws==0&&report.legacyFrames==0&&report.hudMismatchFrames==0&&report.boundsViolations==0,"Runtime, obsolete artwork, bounds or goal mismatch");yield return new WaitForEndOfFrame();Shot("Final.png");yield return null;yield return new WaitForSecondsRealtime(.25f);
   if(report.error.Length==0){game.GetComponent<GameplayHUD>().RetryPressed();yield return Ready();yield return new WaitForEndOfFrame();report.retryPassed=game.Model.Moves==16&&game.Model.Goals["ghost"]==45&&game.Model.Goals["violet"]==54&&game.Model.Pieces.Values.Count(p=>p.family=="ghostbox")==14&&Stock();Need(report.retryPassed,"Retry did not restore the complete Spirit Box opening");Shot("RetryOpening.png");}
   while(captures.Count>0)yield return new WaitForEndOfFrame();report.status=report.error.Length==0?"PASS_LEVEL27_DEVICE439":"FAIL_LEVEL27_DEVICE439";Save();game.ReviewInputBlocked=true;
  }
 }
}
#endif
