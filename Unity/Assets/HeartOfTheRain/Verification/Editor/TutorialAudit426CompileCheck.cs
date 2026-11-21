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
 [Serializable] public sealed class TutorialCase426 {
  public int level,seed,ax=-1,ay=-1,bx=-1,by=-1,wrongX,wrongY,wrongToX,wrongToY,expectedMoves;
  public string kind,referenceScope;public string[] introductions;
 }
 [Serializable] public sealed class TutorialCases426 {public TutorialCase426[] levels;}
 public sealed class TutorialAudit426:MonoBehaviour {
  public GameplayUIAssets uiAssets;public TextAsset checkedRoutes;
  [Serializable] public sealed class Result {
   public int level,movesBefore,movesAfter,stockBefore,stockAfter,turnAfterWrong,frames;public string kind,error="",guidance,toolLabel;
   public bool introDisplayed,introBlocked,introFinished,guideDisplayed,wrongAccepted,firstAccepted,freeChargeCorrect,seekerPromptDisplayed;
   public string[] introFamilies;public List<string> captures=new List<string>();
  }
  [Serializable] public sealed class Report {
   public string status="INITIALIZING",error="",device,unity,scope="Isolated live M47 levels 1-16 and the same ObstacleIntroductionRules planner used by HomeLevelFlow. No main profile or purchase operations. Android OS dispatches opening/wrong inputs; all other actions are observation and temporary level loads. Missing guidance is an audit finding, not a harness PASS for tutorial correctness.";
   public int errors,exceptions,forbiddenDraws,level,fromX,fromY,toX,toY;public string input;public List<Result> levels=new List<Result>();public List<string> gaps=new List<string>();
  }
  const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
  static readonly MethodInfo Position=typeof(GameplayScreen).GetMethod("Position",Private);
  GameplayScreen game;Report report;Result row;int accepted;string Root=>Application.persistentDataPath;
  void Save()=>File.WriteAllText(Path.Combine(Root,"TutorialAudit426.json"),JsonUtility.ToJson(report,true));
  void Need(bool ok,string why){if(!ok){if(report.error.Length==0)report.error=why;if(row!=null&&row.error.Length==0)row.error=why;}}
  void Log(string message,string stack,LogType type){if(report==null)return;if(type==LogType.Error||type==LogType.Assert)report.errors++;else if(type==LogType.Exception)report.exceptions++;else return;Need(false,message);Save();}
  void OnEnable()=>Application.logMessageReceived+=Log;void OnDisable()=>Application.logMessageReceived-=Log;
  void Shot(string suffix){string name="L"+row.level.ToString("00")+"_"+suffix+".png";ScreenCapture.CaptureScreenshot(name);row.captures.Add(name);Save();}
  int Stock()=>game.SharedToolInventory==null?12:game.SharedToolInventory.hammer+game.SharedToolInventory.axe+game.SharedToolInventory.ram+game.SharedToolInventory.atlas;
  IEnumerator Ready(){float end=Time.realtimeSinceStartup+90;while((!game||!game.InitializationComplete||game.Busy||!game.ReviewInputBlocked&&!game.CanAct)&&report.error.Length==0&&Time.realtimeSinceStartup<end)yield return null;Need(game&&game.InitializationComplete&&!game.Busy,"Readiness timeout");}
  IEnumerator Open(TutorialCase426 c){if(game){Destroy(game.gameObject);game=null;yield return null;yield return null;}accepted=0;game=new GameObject("Tutorial audit level "+c.level).AddComponent<GameplayScreen>();game.enabled=false;game.uiAssets=uiAssets;game.initialLevel=c.level;game.initialSeed=(uint)c.seed;game.showLevelIntro=false;game.DeferTerminalPresentation=true;game.HintsEnabled=false;game.ReviewInputBlocked=true;game.SharedToolInventory=new BoosterInventory();game.ModelTurnAccepted+=_=>accepted++;game.enabled=true;yield return Ready();yield return new WaitForEndOfFrame();HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;game.ReviewInputBlocked=false;yield return Ready();yield return null;}
  Vector3 Point(int x,int y){var camera=(Camera)typeof(GameplayScreen).GetField("view",Private).GetValue(game);var root=(Transform)typeof(GameplayScreen).GetField("root",Private).GetValue(game);return camera.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)x,(float)y})));}
  IEnumerator Input(string status,string kind,int x,int y,int tx,int ty){var a=Point(x,y);var b=Point(tx,ty);report.input=kind;report.fromX=Mathf.RoundToInt(a.x);report.fromY=Screen.height-Mathf.RoundToInt(a.y);report.toX=Mathf.RoundToInt(b.x);report.toY=Screen.height-Mathf.RoundToInt(b.y);report.status=status;Save();string ack=Path.Combine(Root,"Input426.txt");float end=Time.realtimeSinceStartup+100;while(!File.Exists(ack)&&report.error.Length==0&&Time.realtimeSinceStartup<end)yield return null;Need(File.Exists(ack),"Android input receipt missing");if(File.Exists(ack))File.Delete(ack);yield return new WaitForSecondsRealtime(.5f);yield return Ready();}
  void LateUpdate(){if(row!=null)row.frames++;if(!game||!game.InitializationComplete||report==null)return;var p=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Private).GetValue(game);var step=(BoardStep)typeof(GameplayScreen).GetField("current",Private).GetValue(game);var idle=(BoardSnapshot)typeof(GameplayScreen).GetField("idle",Private).GetValue(game);float clock=(float)typeof(GameplayScreen).GetField("clock",Private).GetValue(game),start=(float)typeof(GameplayScreen).GetField("started",Private).GetValue(game);report.forbiddenDraws+=p.Sample(step,idle,clock,start).Count(d=>d.key=="tile0"||d.key=="tile3");}
  IEnumerator Start(){Screen.sleepTimeout=SleepTimeout.NeverSleep;report=new Report{device=SystemInfo.deviceModel,unity=Application.unityVersion};var cases=JsonUtility.FromJson<TutorialCases426>(checkedRoutes.text);Save();
   foreach(var c in cases.levels){if(report.error.Length>0)break;row=new Result{level=c.level,kind=c.kind,introFamilies=c.introductions};report.level=c.level;report.levels.Add(row);report.status="LOADING";Save();yield return Open(c);if(report.error.Length>0)break;var hud=game.GetComponent<GameplayHUD>();
    var cards=ObstacleIntroductionRules.Plan(game.Model.Level,c.level-1,false,false);Need(cards.Select(v=>v.Family).SequenceEqual(c.introductions),"Native/device intro planner mismatch");
    foreach(var card in cards){bool dismissed=false;int turn=game.Model.Turn;hud.ShowObstacleIntroduction(card,()=>dismissed=true,game.ObstacleIntroductionSprite(card.ArtKey));yield return new WaitForSecondsRealtime(.3f);row.introDisplayed|=hud.ObstacleIntroductionVisible;row.introBlocked|=hud.IsBlocking&&!game.CanAct;yield return new WaitForEndOfFrame();Shot("Intro_"+card.Family);float end=Time.realtimeSinceStartup+15;while(!dismissed&&Time.realtimeSinceStartup<end)yield return null;row.introFinished=dismissed;Need(dismissed&&game.Model.Turn==turn,"Introduction did not finish without a move");hud.Close(true);yield return Ready();}
    row.movesBefore=game.Model.Moves;row.stockBefore=Stock();row.guideDisplayed=hud.OpeningHammerGuideVisible418||hud.OpeningRamGuideVisible424;row.guidance=hud.OpeningHammerGuideVisible418?"Minimal Hammer frame and caption":hud.OpeningRamGuideVisible424?"Ram guide":"No automatic guided overlay";
    yield return new WaitForEndOfFrame();Shot("Opening");yield return new WaitForSecondsRealtime(.25f);
    if(c.kind=="guided-match"||c.kind=="guided-square"){
     yield return Input("WAITING_WRONG","swap",c.wrongX,c.wrongY,c.wrongToX,c.wrongToY);row.wrongAccepted=accepted>0;row.turnAfterWrong=game.Model.Turn;yield return new WaitForEndOfFrame();Shot("AfterWrong");yield return Open(c);hud=game.GetComponent<GameplayHUD>();
     yield return Input("WAITING_FIRST","swap",c.ax,c.ay,c.bx,c.by);row.firstAccepted=accepted==1;Need(row.firstAccepted,"Observed opening swap not accepted");row.movesAfter=game.Model.Moves;Need(row.movesAfter==c.expectedMoves,"Native/device opening move mismatch");yield return new WaitForEndOfFrame();Shot("AfterFirst");
     if(c.kind=="guided-square"){row.seekerPromptDisplayed=hud.IsBlocking||hud.OpeningRamGuideVisible424||hud.OpeningHammerGuideVisible418;var power=game.Model.Pieces.Values.FirstOrDefault(p=>p.family=="power"&&p.power==11);Need(power!=null,"Opening square did not create a Rain Seeker");if(power!=null){yield return Input("WAITING_SECOND","tap",power.x,power.y,power.x,power.y);Need(accepted==2,"Seeker tap not accepted");yield return new WaitForEndOfFrame();Shot("AfterSeeker");}}
     if(!row.guideDisplayed||row.wrongAccepted)report.gaps.Add("Level "+c.level+": missing guided overlay/gesture restriction" );if(c.kind=="guided-square"&&!row.seekerPromptDisplayed)report.gaps.Add("Level 5: missing created-seeker explanation and forced tap");
    }else if(c.kind=="free-hammer"){
     row.toolLabel="No Discover/Explain stages or Free stock badge";yield return Input("WAITING_WRONG","tap",0,6,0,6);row.wrongAccepted=accepted>0;Need(!row.wrongAccepted&&game.Model.OpeningHammerPending,"Wrong Hammer target consumed the free grant");
     yield return Input("WAITING_FIRST","tap",c.ax,c.ay,c.ax,c.ay);row.firstAccepted=accepted==1;row.movesAfter=game.Model.Moves;row.freeChargeCorrect=row.firstAccepted&&row.movesAfter==row.movesBefore&&Stock()==row.stockBefore&&!game.Model.OpeningHammerPending;Need(row.freeChargeCorrect,"Free Hammer accounting failed");yield return new WaitForEndOfFrame();Shot("AfterFreeHammer");report.gaps.Add("Level 12: free action works; Discover/Explain/Free badge selection sequence missing");
    }
    row.stockAfter=Stock();Need(row.stockBefore==row.stockAfter,"Tutorial test spent stock");game.Model.Validate();Save();yield return new WaitForSecondsRealtime(.2f);
   }
   Need(report.levels.Count==16,"All sixteen levels required");Need(report.errors==0&&report.exceptions==0&&report.forbiddenDraws==0,"Runtime or retired-tile rendering error");report.status=report.error.Length>0?"FAIL_TUTORIAL_AUDIT426":"COMPLETE_AUDIT_WITH_GAPS426";Save();
  }
 }
}
#endif
