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
 public sealed class FourTileDeviceReview429:MonoBehaviour {
  public GameplayUIAssets uiAssets;public TextAsset checkedRoutes;
  [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
  [Serializable] public sealed class Row {public int moves,ghosts,emeralds,pillars;}
  [Serializable] public sealed class Route {public int level,seed,movesLeft;public Move[] actions;public Row expectedFirst;}
  [Serializable] public sealed class Routes {public Route[] levels;}
  [Serializable] public sealed class Report {
   public string status="INITIALIZING",mode,device,unity,error="",scope="Separate Level 19: ordinary Android gesture, fresh checked-handler clear at normal speed, emitter opening/rising spirits/goal flights/retirement and retry. Main app/profile, wallet, tools and hosted catalog are untouched. Manual mode has no automatic input or timeout.";
   public int errors,exceptions,frames,forbiddenDraws,legacyFrames,hudMismatchFrames,boundsViolations,openFrames,spiritFrames,retireFrames,released,boxesRemoved,maxGhostsInTurn,pillarsRemoved,coverLosses,sectionsRemoved,sealedFrames,crackedFrames,openCoreFrames,stoneFrames,coreChipFrames,meshMismatchFrames,firstFromX,firstFromY,firstToX,firstToY;
   public float largestSpirit;public string firstKind;public bool finalWon,retryPassed,introPassed,purpleMaterialPassed;public Row firstOrdinary;public List<Row> actions=new List<Row>();public List<string> screenshots=new List<string>();
  }
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Tap=typeof(GameplayScreen).GetMethod("PlayerTap",Private),Swap=typeof(GameplayScreen).GetMethod("PlayerSwap",Private),Position=typeof(GameplayScreen).GetMethod("Position",Private);
  GameplayScreen game;Report report;Route route;bool manual,opening,routePhase;readonly HashSet<string> shots=new HashSet<string>();
  string At(string name)=>Path.Combine(Application.persistentDataPath,name);
  void Save()=>File.WriteAllText(At(manual?"Review429_Manual.json":"Review429_Device.json"),JsonUtility.ToJson(report,true));
  void Need(bool good,string why){if(!good&&report.error.Length==0)report.error=why;}
  void OnEnable()=>Application.logMessageReceived+=Log;void OnDisable()=>Application.logMessageReceived-=Log;
  void Log(string message,string stack,LogType type){if(report==null)return;if(type==LogType.Exception)report.exceptions++;else if(type==LogType.Error||type==LogType.Assert)report.errors++;else return;if(report.error.Length==0)report.error=message;report.status="FAIL_LEVEL19_DEVICE429";Save();}
  void Shot(string name){if(manual||!shots.Add(name))return;ScreenCapture.CaptureScreenshot(name);report.screenshots.Add(name);Save();}
  bool Stock(){var s=(BoosterInventory)typeof(GameplayScreen).GetField("inventory",Private).GetValue(game);return s.hammer==3&&s.axe==3&&s.ram==3&&s.atlas==3;}
  Row State()=>new Row{moves=game.Model.Moves,ghosts=game.Model.Goals["ghost"],emeralds=game.Model.Goals["emerald"],pillars=game.Model.Pieces.Values.Count(p=>p.family=="emerald"&&p.IsAnchor)};
  void Accepted(TurnResult turn){
   var row=State();if(manual||routePhase)report.actions.Add(row);else report.firstOrdinary=row;
   game.Model.Validate();Need(game.Model.Pieces.Count==95&&game.Model.Pieces.Values.All(p=>game.Model.Inside(p.x,p.y)),"All 95 cells settle inside the mask");
   if(routePhase){int count=turn.steps.Sum(s=>s.collections.Where(c=>c.family=="ghost").Sum(c=>c.amount));report.released+=count;report.maxGhostsInTurn=Math.Max(report.maxGhostsInTurn,count);report.boxesRemoved+=turn.steps.Sum(s=>s.removed.Count(p=>p.cause=="ghost_release"));report.pillarsRemoved+=turn.steps.Sum(s=>s.removed.Count(p=>p.piece.family=="emerald"));report.coverLosses+=turn.steps.Sum(s=>s.damage.Count(d=>d.family=="emerald"&&d.beforeCoverHP>d.afterCoverHP));report.sectionsRemoved+=turn.steps.Sum(s=>s.damage.Where(d=>d.family=="emerald").Sum(d=>Math.Max(0,d.beforeHP-d.afterHP)));Need(game.Model.Pieces.Values.Count(p=>p.family=="ghostbox")== (row.ghosts==0?0:33),"Emitters retire only at the shared quota");}Save();
  }
  IEnumerator Ready(){float end=Time.realtimeSinceStartup+100;bool Busy()=>!game||game.Model==null||!game.InitializationComplete||game.Busy||!game.ReviewInputBlocked&&game.Model.Status=="Playing"&&!game.CanAct;while(report.error.Length==0&&Busy()&&Time.realtimeSinceStartup<end)yield return null;Need(!Busy(),"Level 19 readiness timeout");}
  IEnumerator Open(){
   opening=true;if(game){Destroy(game.gameObject);game=null;yield return null;yield return null;}
   game=new GameObject("Level 19 Spirit Boxes").AddComponent<GameplayScreen>();game.enabled=false;game.uiAssets=uiAssets;game.initialLevel=19;game.initialSeed=(uint)route.seed;game.showLevelIntro=false;game.HintsEnabled=manual;game.DeferTerminalPresentation=true;game.ReviewInputBlocked=true;game.playbackSpeed=1;game.ModelTurnAccepted+=Accepted;game.enabled=true;yield return Ready();if(report.error.Length>0)yield break;
   Need(game.CurrentLevel==19&&game.Model.Active.Count==95,"Exactly reviewed Level 19 configured");Need(game.Model.Level.initialTiles.All(t=>game.Model.At(t.x,t.y).family=="gem"&&game.Model.At(t.x,t.y).color==t.color),"Authored opening was recolored by palette repair");
   var visual=(EmeraldColumnVisual417)typeof(GameplayScreen).GetField("emeraldVisual",Private).GetValue(game);var material=visual==null?null:(Material)typeof(EmeraldColumnVisual417).GetField("sleeveMaterial",Private).GetValue(visual);report.purpleMaterialPassed=material&&material.GetFloat("_SlateAmount")==0&&material.mainTexture==Resources.Load<Texture2D>("HOTR_Sleeve419/Sleeve")&&visual.SlateChipMaterial428&&visual.SlateChipMaterial428.GetFloat("_SlateAmount")==0;Need(report.purpleMaterialPassed,"Body and casing debris must retain Level13 purple colors");
   yield return new WaitForEndOfFrame();HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;game.ReviewInputBlocked=false;yield return Ready();opening=false;yield return null;
  }
  IEnumerator Introduction(){report.introPassed=ObstacleIntroductionRules.Plan(game.Model.Level,18,false,false).Length==0;Need(report.introPassed,"No repeated first-obstacle tutorial on Level 19");yield break;}
  Vector3 Point(int x,int y){var cam=(Camera)typeof(GameplayScreen).GetField("view",Private).GetValue(game);var root=(Transform)typeof(GameplayScreen).GetField("root",Private).GetValue(game);return cam.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)x,(float)y})));}
  void LateUpdate(){
   if(!game||!game.InitializationComplete||report==null||report.error.Length>0)return;report.frames++;var hud=game.GetComponent<GameplayHUD>();if(hud.IsBlocking)return;
   var view=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Private).GetValue(game);var step=(BoardStep)typeof(GameplayScreen).GetField("current",Private).GetValue(game);var idle=(BoardSnapshot)typeof(GameplayScreen).GetField("idle",Private).GetValue(game);float clock=(float)typeof(GameplayScreen).GetField("clock",Private).GetValue(game),start=(float)typeof(GameplayScreen).GetField("started",Private).GetValue(game);var draws=view.Sample(step,idle,clock,start);
   report.forbiddenDraws+=draws.Count(d=>d.key=="tile0"||d.key=="tile3");report.legacyFrames+=draws.Count(d=>d.key=="ghostBoxBurst324"||d.key=="waterSpirit"||d.key=="amethystMiddle"||d.key=="amethystTop"||d.key=="emeraldMiddle"||d.key=="emeraldTop"||d.key=="emeraldShaft417");
   foreach(var d in draws.Where(d=>d.bank=="body"&&(d.key=="ghostbox_1"||d.key=="ghostbox_open")&&d.order==10))if(!game.Model.Inside(Mathf.RoundToInt(d.x),Mathf.RoundToInt(d.y)))report.boundsViolations++;
   if(draws.Any(d=>d.key=="ghostbox_open"&&d.order==10)){report.openFrames++;Shot("OpenBoxes.png");}var spirits=draws.Where(d=>d.key=="ghostSpirit325"&&d.alpha>0).ToArray();if(spirits.Length>0){report.spiritFrames++;report.largestSpirit=Math.Max(report.largestSpirit,spirits.Max(d=>d.sx));Shot("RisingSpirits.png");}if(draws.Any(d=>d.key=="ghostbox_open"&&d.order==42)){report.retireFrames++;Shot("RetiringBoxes.png");}
   var shells=draws.Where(d=>d.key=="emeraldSleeve419"&&d.alpha>0).ToArray();if(shells.Any(d=>d.atlas==2)){report.sealedFrames++;Shot("SealedPurple.png");}if(shells.Any(d=>d.atlas==1)){report.crackedFrames++;Shot("CrackedPurple.png");}if(draws.Any(d=>d.key=="emeraldRod417"&&d.alpha>0&&!shells.Any(s=>s.pieceId==d.pieceId))){report.openCoreFrames++;Shot("GreenCore.png");}if(draws.Any(d=>d.key=="emeraldSleeveChip419"&&d.alpha>0)){report.stoneFrames++;Shot("StoneChips.png");}if(draws.Any(d=>d.key=="emeraldChip417"&&d.alpha>0)){report.coreChipFrames++;Shot("GrinderChips.png");}
   if(!opening){var visual=(EmeraldColumnVisual417)typeof(GameplayScreen).GetField("emeraldVisual",Private).GetValue(game);if(visual==null||visual.VisibleQuads!=draws.Count(d=>d.bank=="body"&&EmeraldColumnVisual417.MeshKey(d.key)&&d.alpha>0)||hud.EmeraldGoalIcon==null)report.meshMismatchFrames++;}foreach(var d in draws.Where(d=>EmeraldColumnVisual417.MeshKey(d.key)))if(d.y-d.sy*.5f<-.5f||d.y+d.sy*.5f>6.51f||d.x<-.01f||d.x>8.01f)report.boundsViolations++;
   var goals=view.DisplayGoalsLive(step,idle,clock-start,clock);var counters=(List<UnityEngine.UI.Text>)typeof(GameplayHUD).GetField("goalCounters",Private).GetValue(hud);if(counters.Count!=2||goals.Length!=2||goals[0].family!="emerald"||goals[1].family!="ghost")report.hudMismatchFrames++;else for(int i=0;i<2;i++)if(counters[i].text!=(goals[i].count==0?"\u2713":goals[i].count.ToString()))report.hudMismatchFrames++;
  }
  void OnGUI(){if(!manual||!game||report==null)return;float top=Screen.height-Screen.safeArea.yMax+10;GUI.skin.button.fontSize=20;GUI.skin.label.fontSize=18;GUI.Label(new Rect(12,top,260,38),"Тест · Уровень 19");GUI.enabled=!opening&&!game.Busy&&!game.GetComponent<GameplayHUD>().IsBlocking;if(GUI.Button(new Rect(Screen.width-232,top,220,44),"Начать заново"))StartCoroutine(Restart());GUI.enabled=true;}
  IEnumerator Restart(){report=new Report{mode="manual",device=SystemInfo.deviceModel,unity=Application.unityVersion};yield return Open();report.status=report.error.Length==0?"MANUAL_LEVEL19_READY":"FAIL_LEVEL19_DEVICE429";Save();}
  IEnumerator Start(){
   manual=!File.Exists(At("Mode429.txt"))||File.ReadAllText(At("Mode429.txt")).Trim()!="auto";report=new Report{mode=manual?"manual":"auto",device=SystemInfo.deviceModel,unity=Application.unityVersion};Save();Application.targetFrameRate=60;if(!manual)Screen.sleepTimeout=SleepTimeout.NeverSleep;
   var routes=JsonUtility.FromJson<Routes>(checkedRoutes.text);Need(routes.levels.Length==1&&routes.levels[0].level==19,"Exactly Level 19 in build");route=routes.levels[0];yield return Open();if(report.error.Length>0)yield break;if(manual){yield return Introduction();report.status=report.error.Length==0?"MANUAL_LEVEL19_READY":"FAIL_LEVEL19_DEVICE429";Save();yield break;}
   yield return Introduction();yield return new WaitForEndOfFrame();Shot("Opening.png");var first=route.actions[0];var a=Point(first.ax,first.ay);var b=Point(first.bx,first.by);report.firstKind=first.kind;report.firstFromX=Mathf.RoundToInt(a.x);report.firstFromY=Screen.height-Mathf.RoundToInt(a.y);report.firstToX=Mathf.RoundToInt(b.x);report.firstToY=Screen.height-Mathf.RoundToInt(b.y);report.status="WAITING_ANDROID_FIRST";Save();
   float end=Time.realtimeSinceStartup+180;while(report.firstOrdinary==null&&report.error.Length==0&&Time.realtimeSinceStartup<end)yield return null;yield return Ready();Need(report.firstOrdinary!=null&&JsonUtility.ToJson(report.firstOrdinary)==JsonUtility.ToJson(route.expectedFirst),"Android gesture differs from native model");yield return new WaitForSecondsRealtime(.3f);yield return new WaitForEndOfFrame();Shot("AfterAndroidFirst.png");yield return null;
   routePhase=true;yield return Open();report.status="PLAYING_LEVEL19";Save();foreach(var move in route.actions){if(report.error.Length>0)break;yield return Ready();int before=report.actions.Count;try{if(move.kind=="tap")Tap.Invoke(game,new object[]{move.ax,move.ay});else Swap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});}catch(Exception e){report.error=e.ToString();}yield return Ready();Need(report.actions.Count==before+1,"Checked input accepted once");yield return new WaitForSecondsRealtime(.35f);yield return new WaitForEndOfFrame();Shot("AfterAction"+report.actions.Count+".png");}
   yield return new WaitForSecondsRealtime(1);report.finalWon=game.Model.Status=="Won"&&game.Model.Goals["ghost"]==0&&game.Model.Goals["emerald"]==0&&game.Model.Pieces.Count==95&&game.Model.Moves==route.movesLeft;
   Need(report.finalWon&&report.released==30&&report.boxesRemoved==33&&report.pillarsRemoved==5&&report.coverLosses==10&&report.sectionsRemoved==35&&report.maxGhostsInTurn>6,"Exact quota, final retirement and uncapped ordinary chain");Need(Stock(),"Ordinary play changed tool stock");Need(report.sealedFrames>0&&report.crackedFrames>0&&report.openCoreFrames>0&&report.stoneFrames>0&&report.coreChipFrames>0&&report.meshMismatchFrames==0&&report.openFrames>0&&report.spiritFrames>0&&report.retireFrames>0&&report.largestSpirit>1,"A required box reaction or prominent spirit phase was absent");Need(report.errors==0&&report.exceptions==0&&report.forbiddenDraws==0&&report.legacyFrames==0&&report.hudMismatchFrames==0&&report.boundsViolations==0,"Runtime, obsolete artwork, bounds or goal mismatch");yield return new WaitForEndOfFrame();Shot("Final.png");yield return null;yield return new WaitForSecondsRealtime(.25f);
   if(report.error.Length==0){game.GetComponent<GameplayHUD>().RetryPressed();yield return Ready();yield return new WaitForEndOfFrame();report.retryPassed=game.Model.Moves==29&&game.Model.Goals["ghost"]==30&&game.Model.Goals["emerald"]==5&&game.Model.Pieces.Values.Count(p=>p.family=="ghostbox")==33&&game.Model.Pieces.Values.Where(p=>p.family=="emerald"&&p.IsAnchor).All(p=>p.coverHP==2&&p.hp==7)&&Stock();Need(report.retryPassed,"Retry did not restore the complete Spirit Box opening");Shot("RetryOpening.png");}
   report.status=report.error.Length==0?"PASS_LEVEL19_DEVICE429":"FAIL_LEVEL19_DEVICE429";Save();
  }
 }
}
#endif
