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

namespace HeartOfTheRain.Verification {
 public sealed class FourTileDeviceReview424:MonoBehaviour {
  public GameplayUIAssets uiAssets;public TextAsset checkedRoutes;
  [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
  [Serializable] public sealed class Row {public int moves,crates,ghosts,boxes;}
  [Serializable] public sealed class Route {public int level,seed,movesLeft;public Move[] actions;public Row expectedFirst;}
  [Serializable] public sealed class Routes {public Route[] levels;}
  [Serializable] public sealed class Report {
   public string status="INITIALIZING",mode,device,unity,error="",scope="Separate Level 17: Android selects the free Ram, rejects a wrong row, clears the highlighted row, then plays an ordinary gesture and a checked-handler full clear at normal speed. Covers reinforcement, spirits, debris, refill, goal timing and retry. No main profile, wallet, stock spend or hosted catalog changes. Manual mode has no auto input or timeout.";
   public int errors,exceptions,frames,forbiddenDraws,hudMismatchFrames,boundsViolations,openFrames,spiritFrames,retireFrames,reinforcedFrames,plainFrames,crateDebrisFrames,ramFrames,released,boxesRemoved,cratesRemoved,reinforcements,maxGhostsInTurn,ramActions,toolX,toolY,targetX,targetY,wrongX,wrongY,firstFromX,firstFromY,firstToX,firstToY;
   public float largestSpirit;public string firstKind;public bool wrongTargetPassed,finalWon,retryPassed;public Row postRam,firstOrdinary;public List<Row> actions=new List<Row>();public List<string> screenshots=new List<string>();
  }
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Tap=typeof(GameplayScreen).GetMethod("PlayerTap",Private),Swap=typeof(GameplayScreen).GetMethod("PlayerSwap",Private),Position=typeof(GameplayScreen).GetMethod("Position",Private);
  GameplayScreen game;Report report;Route route;bool manual,opening;readonly HashSet<string> shots=new HashSet<string>();
  string At(string name)=>Path.Combine(Application.persistentDataPath,name);
  void Save()=>File.WriteAllText(At(manual?"Review424_Manual.json":"Review424_Device.json"),JsonUtility.ToJson(report,true));
  void Need(bool value,string why){if(!value&&report.error.Length==0)report.error=why;}
  void OnEnable()=>Application.logMessageReceived+=Log;void OnDisable()=>Application.logMessageReceived-=Log;
  void Log(string message,string stack,LogType type){if(report==null)return;if(type==LogType.Exception)report.exceptions++;else if(type==LogType.Error||type==LogType.Assert)report.errors++;else return;if(report.error.Length==0)report.error=message;report.status="FAIL_LEVEL17_DEVICE424";Save();}
  void Shot(string name){if(manual||!shots.Add(name))return;ScreenCapture.CaptureScreenshot(name);report.screenshots.Add(name);Save();}
  bool Stock(){var s=(BoosterInventory)typeof(GameplayScreen).GetField("inventory",Private).GetValue(game);return s.hammer==3&&s.axe==3&&s.ram==3&&s.atlas==3;}
  Row State()=>new Row{moves=game.Model.Moves,crates=game.Model.Goals["crate"],ghosts=game.Model.Goals["ghost"],boxes=game.Model.Pieces.Values.Count(p=>p.family=="ghostbox")};
  void Accepted(TurnResult turn){
   bool free=report.ramActions==0&&game.Model.Moves==30&&turn.steps.Any(s=>s.booster!=null&&s.booster.kind==BoosterKind.Ram);var row=State();if(free){report.ramActions++;report.postRam=row;Need(report.ramActions==1&&row.crates==20&&row.ghosts==36,"Free Ram checkpoint or one-shot mismatch");}else{if(report.actions.Count==0)report.firstOrdinary=row;report.actions.Add(row);}
   game.Model.Validate();Need(game.Model.Pieces.Count==90&&game.Model.Pieces.Values.All(p=>game.Model.Inside(p.x,p.y)),"Empty or outside active cell after settlement");int ghosts=turn.steps.Sum(s=>s.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount));report.released+=ghosts;report.maxGhostsInTurn=Math.Max(report.maxGhostsInTurn,ghosts);report.boxesRemoved+=turn.steps.Sum(s=>s.removed.Count(v=>v.cause=="ghost_release"));report.cratesRemoved+=turn.steps.Sum(s=>s.removed.Count(v=>v.piece.family=="crate"));report.reinforcements+=turn.steps.Sum(s=>s.damage.Count(d=>d.family=="crate"&&d.beforeHP==2&&d.afterHP==1));if(!manual)Need(Stock(),"Free Ram or ordinary input spent player stock");Save();
  }
  IEnumerator Ready(){float end=Time.realtimeSinceStartup+100;bool Busy()=>!game||game.Model==null||!game.InitializationComplete||game.Busy||!game.ReviewInputBlocked&&game.Model.Status=="Playing"&&!game.CanAct;while(report.error.Length==0&&Busy()&&Time.realtimeSinceStartup<end)yield return null;Need(!Busy(),"Level 17 readiness timeout");}
  IEnumerator Open(){
   opening=true;if(game){Destroy(game.gameObject);game=null;yield return null;yield return null;}
   game=new GameObject("Level 17 free Ram and Spirit Boxes").AddComponent<GameplayScreen>();game.enabled=false;game.uiAssets=uiAssets;game.initialLevel=17;game.initialSeed=(uint)route.seed;game.showLevelIntro=false;game.HintsEnabled=manual;game.DeferTerminalPresentation=true;game.ReviewInputBlocked=true;game.playbackSpeed=1;game.ModelTurnAccepted+=Accepted;game.enabled=true;yield return Ready();if(report.error.Length>0)yield break;
   Need(game.CurrentLevel==17&&game.Model.Active.Count==90&&game.Model.Pieces.Count==72&&game.Model.GuidedOpeningRamPending,"Exact pending tutorial opening");Need(game.Model.Level.initialTiles.All(t=>game.Model.At(t.x,t.y).family=="gem"&&game.Model.At(t.x,t.y).color==t.color),"Authored eighteen opening colors were recolored");yield return new WaitForEndOfFrame();HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;game.ReviewInputBlocked=false;yield return Ready();opening=false;yield return null;
  }
  Vector3 Point(int x,int y){var cam=(Camera)typeof(GameplayScreen).GetField("view",Private).GetValue(game);var root=(Transform)typeof(GameplayScreen).GetField("root",Private).GetValue(game);return cam.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)x,(float)y})));}
  void LateUpdate(){
   if(!game||!game.InitializationComplete||report==null||report.error.Length>0)return;report.frames++;var hud=game.GetComponent<GameplayHUD>();if(hud.IsBlocking)return;
   var view=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Private).GetValue(game);var step=(BoardStep)typeof(GameplayScreen).GetField("current",Private).GetValue(game);var idle=(BoardSnapshot)typeof(GameplayScreen).GetField("idle",Private).GetValue(game);float clock=(float)typeof(GameplayScreen).GetField("clock",Private).GetValue(game),start=(float)typeof(GameplayScreen).GetField("started",Private).GetValue(game);var draws=view.Sample(step,idle,clock,start);
   report.forbiddenDraws+=draws.Count(d=>d.key=="tile0"||d.key=="tile3");foreach(var d in draws.Where(d=>d.bank=="body"&&(d.key=="ghostbox_1"||d.key=="ghostbox_open"||d.key=="crate_1"||d.key=="crate_2")&&d.order==10))if(d.x<-.01f||d.x>8.01f||d.y<-.01f||d.y>9.01f)report.boundsViolations++;
   if(draws.Any(d=>d.key=="crate_2"&&d.order==10))report.reinforcedFrames++;if(draws.Any(d=>d.key=="crate_1"&&d.order==10))report.plainFrames++;
   if(draws.Any(d=>d.bank=="obstacle"&&d.key.StartsWith("crate/",StringComparison.Ordinal)&&d.order==43)){report.crateDebrisFrames++;Shot("CrateDebris.png");}
   if(step!=null&&(step.booster!=null&&step.booster.kind==BoosterKind.Ram||step.playbackTracks!=null&&step.playbackTracks.Any(t=>t.step.booster!=null&&t.step.booster.kind==BoosterKind.Ram))){report.ramFrames++;Shot("FreeRamEffect.png");}
   if(draws.Any(d=>d.key=="ghostbox_open"&&d.order==10)){report.openFrames++;Shot("OpenBoxes.png");}var spirits=draws.Where(d=>d.key=="ghostSpirit325"&&d.alpha>0).ToArray();if(spirits.Length>0){report.spiritFrames++;report.largestSpirit=Math.Max(report.largestSpirit,spirits.Max(d=>d.sx));Shot("RisingSpirits.png");}if(draws.Any(d=>d.key=="ghostbox_open"&&d.order==42)){report.retireFrames++;Shot("RetiringBoxes.png");}
   var goals=view.DisplayGoalsLive(step,idle,clock-start,clock);var counters=(List<UnityEngine.UI.Text>)typeof(GameplayHUD).GetField("goalCounters",Private).GetValue(hud);if(counters.Count!=2||goals.Length!=2)report.hudMismatchFrames++;else for(int i=0;i<2;i++)if(counters[i].text!=(goals[i].count==0?"\u2713":goals[i].count.ToString()))report.hudMismatchFrames++;
  }
  void OnGUI(){if(!manual||!game||report==null)return;float top=Screen.height-Screen.safeArea.yMax+10;GUI.skin.button.fontSize=20;GUI.skin.label.fontSize=18;GUI.Label(new Rect(12,top,260,38),"Тест · Уровень 17");GUI.enabled=!opening&&!game.Busy&&!game.GetComponent<GameplayHUD>().IsBlocking;if(GUI.Button(new Rect(Screen.width-232,top,220,44),"Начать заново"))StartCoroutine(Restart());GUI.enabled=true;}
  IEnumerator Restart(){report=new Report{mode="manual",device=SystemInfo.deviceModel,unity=Application.unityVersion};yield return Open();report.status=report.error.Length==0?"MANUAL_LEVEL17_READY":"FAIL_LEVEL17_DEVICE424";Save();}
  IEnumerator Start(){
   manual=!File.Exists(At("Mode424.txt"))||File.ReadAllText(At("Mode424.txt")).Trim()!="auto";report=new Report{mode=manual?"manual":"auto",device=SystemInfo.deviceModel,unity=Application.unityVersion};Save();Application.targetFrameRate=60;if(!manual)Screen.sleepTimeout=SleepTimeout.NeverSleep;
   var routes=JsonUtility.FromJson<Routes>(checkedRoutes.text);Need(routes.levels.Length==1&&routes.levels[0].level==17,"Exactly Level 17 in build");route=routes.levels[0];yield return Open();if(report.error.Length>0)yield break;
   if(manual){report.status="MANUAL_LEVEL17_READY";Save();yield break;}
   yield return new WaitForSecondsRealtime(.5f);yield return new WaitForEndOfFrame();var hud=game.GetComponent<GameplayHUD>();Need(hud.OpeningRamGuideVisible424&&!hud.OpeningRamRowSelected424,"Select-free-Ram guide visible before any automatic action");Shot("Opening.png");var tool=hud.OpeningRamButtonPoint424;var target=Point(4,7);var wrong=Point(4,6);report.toolX=Mathf.RoundToInt(tool.x);report.toolY=Screen.height-Mathf.RoundToInt(tool.y);report.targetX=Mathf.RoundToInt(target.x);report.targetY=Screen.height-Mathf.RoundToInt(target.y);report.wrongX=Mathf.RoundToInt(wrong.x);report.wrongY=Screen.height-Mathf.RoundToInt(wrong.y);report.status="WAITING_ANDROID_RAM_SELECT";Save();float end=Time.realtimeSinceStartup+180;
   while(!hud.OpeningRamRowSelected424&&report.error.Length==0&&Time.realtimeSinceStartup<end)yield return null;Need(hud.OpeningRamRowSelected424&&game.Model.GuidedOpeningRamPending&&Stock(),"Ram selection must not activate or spend it");yield return new WaitForEndOfFrame();Shot("SelectedFreeRam.png");report.status="WAITING_ANDROID_WRONG_TARGET";Save();end=Time.realtimeSinceStartup+30;while(!File.Exists(At("WrongTarget424.txt"))&&Time.realtimeSinceStartup<end)yield return null;Need(File.Exists(At("WrongTarget424.txt")),"Wrong-target Android receipt missing");yield return new WaitForSecondsRealtime(.5f);report.wrongTargetPassed=report.ramActions==0&&game.Model.GuidedOpeningRamPending&&Stock();Need(report.wrongTargetPassed,"Wrong row used the free Ram");report.status="WAITING_ANDROID_RAM_TARGET";Save();end=Time.realtimeSinceStartup+180;
   while(report.ramActions==0&&report.error.Length==0&&Time.realtimeSinceStartup<end)yield return null;yield return Ready();Need(report.ramActions==1&&report.postRam!=null&&report.postRam.moves==30&&report.postRam.crates==20&&report.postRam.ghosts==36&&!hud.OpeningRamGuideVisible424,"Free Ram must settle exactly once at the reference counters");yield return new WaitForEndOfFrame();Shot("AfterFreeRam.png");
   var first=route.actions[0];var a=Point(first.ax,first.ay);var b=Point(first.bx,first.by);report.firstKind=first.kind;report.firstFromX=Mathf.RoundToInt(a.x);report.firstFromY=Screen.height-Mathf.RoundToInt(a.y);report.firstToX=Mathf.RoundToInt(b.x);report.firstToY=Screen.height-Mathf.RoundToInt(b.y);report.status="WAITING_ANDROID_FIRST";Save();end=Time.realtimeSinceStartup+180;
   while(report.firstOrdinary==null&&report.error.Length==0&&Time.realtimeSinceStartup<end)yield return null;yield return Ready();Need(report.firstOrdinary!=null&&JsonUtility.ToJson(report.firstOrdinary)==JsonUtility.ToJson(route.expectedFirst),"Android ordinary gesture differs from native model");yield return new WaitForEndOfFrame();Shot("AfterAndroidFirst.png");report.status="PLAYING_LEVEL17";Save();
   foreach(var move in route.actions.Skip(1)){if(report.error.Length>0)break;yield return Ready();int before=report.actions.Count;try{if(move.kind=="tap")Tap.Invoke(game,new object[]{move.ax,move.ay});else Swap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});}catch(Exception e){report.error=e.ToString();}yield return Ready();Need(report.actions.Count==before+1,"Checked input accepted once");yield return new WaitForSecondsRealtime(.35f);yield return new WaitForEndOfFrame();Shot("AfterAction"+report.actions.Count+".png");}
   yield return new WaitForSecondsRealtime(1);report.finalWon=game.Model.Status=="Won"&&game.Model.Goals.Values.All(v=>v==0)&&game.Model.Pieces.Count==90&&game.Model.Moves==route.movesLeft;
   Need(report.finalWon&&report.released==36&&report.cratesRemoved==29&&report.reinforcements==20&&report.boxesRemoved==25&&report.ramActions==1&&Stock(),"Exact free-Ram, crate-stage, spirit and full-clear totals");Need(report.openFrames>0&&report.spiritFrames>0&&report.retireFrames>0&&report.reinforcedFrames>0&&report.plainFrames>0&&report.crateDebrisFrames>0&&report.ramFrames>0&&report.largestSpirit>1,"Required tool/stage/debris/spirit phase missing");Need(report.errors==0&&report.exceptions==0&&report.forbiddenDraws==0&&report.hudMismatchFrames==0&&report.boundsViolations==0,"Runtime, old tile, bounds or goal mismatch");yield return new WaitForEndOfFrame();Shot("Final.png");yield return null;yield return new WaitForSecondsRealtime(.25f);
   if(report.error.Length==0){game.GetComponent<GameplayHUD>().RetryPressed();yield return Ready();yield return new WaitForSecondsRealtime(.3f);report.retryPassed=game.Model.Moves==30&&game.Model.Goals["crate"]==29&&game.Model.Goals["ghost"]==36&&game.Model.GuidedOpeningRamPending&&game.Model.Pieces.Count==72&&hud.OpeningRamGuideVisible424&&Stock();Need(report.retryPassed,"Retry did not restore the pending free-Ram opening");Shot("RetryOpening.png");}
   report.status=report.error.Length==0?"PASS_LEVEL17_DEVICE424":"FAIL_LEVEL17_DEVICE424";Save();
  }
 }
}
#endif
