#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HeartOfTheRain.M46;
using HeartOfTheRain.M47;
using UnityEngine;
namespace HeartOfTheRain.Verification {
    public sealed class ObstacleDeviceReview401:MonoBehaviour {
        public GameplayUIAssets uiAssets;public TextAsset checkedRoutes,eggCandidate,laserCandidate,eggRoute;
        [Serializable] public class Move {public string kind;public int ax,ay,bx,by;}
        [Serializable] public class Route {public int level,seed;public Move[] actions;}
        [Serializable] public class Routes {public Route[] levels;}
        [Serializable] public class EggRoute {public int seed;public Move[] path;}
        [Serializable] public class Row {public string name,status="OPEN",error="";public int actions,damage,eggMotions,laserInterceptions,shellPoses,beamPoses,remainingGoals;public string[] screenshots;}
        [Serializable] public class Report {public string status="RUNNING",device,unity,scope="Isolated normal-speed GameplayScreen obstacle samples and controlled candidate rules. No real profile, service transactions, human balance or complete visual parity certification.";public int errors,exceptions;public List<Row> rows=new List<Row>();}
        static readonly MethodInfo Tap=typeof(GameplayScreen).GetMethod("PlayerTap",BindingFlags.Instance|BindingFlags.NonPublic),Swap=typeof(GameplayScreen).GetMethod("PlayerSwap",BindingFlags.Instance|BindingFlags.NonPublic);
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        GameplayScreen game;Report report;Row row;bool capturing,captured;List<string> shots;
        string PathTo(string name)=>Path.Combine(Application.persistentDataPath,name);
        void Save()=>File.WriteAllText(PathTo("Review401_Device.json"),JsonUtility.ToJson(report,true));
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string stack,LogType kind){if(report==null)return;if(kind==LogType.Exception)report.exceptions++;else if(kind==LogType.Error||kind==LogType.Assert)report.errors++;else return;if(row!=null&&row.error.Length==0)row.error=kind+": "+message;if(game!=null)game.enabled=false;Save();}
        void Shot(string suffix){string name=row.name+"_"+suffix+".png";ScreenCapture.CaptureScreenshot(name);shots.Add(name);}
        IEnumerator Ready(){float until=Time.realtimeSinceStartup+100;while(row.error.Length==0&&game!=null&&(game.Model==null||!game.InitializationComplete||game.Busy||!game.ReviewInputBlocked&&game.Model.Status=="Playing"&&(!game.CanAct||game.Model.OpeningRamPending||game.Model.OpeningAxePending))&&Time.realtimeSinceStartup<until)yield return null;if(row.error.Length==0&&(game==null||game.Model==null||!game.InitializationComplete||game.Busy))row.error="Gameplay readiness timeout";}
        void Accepted(TurnResult action){
            row.actions++;row.damage+=action.steps.Sum(s=>s.damage.Count);
            row.eggMotions+=action.steps.Sum(s=>s.motion.Count(m=>s.before.pieces.Any(p=>p.id==m.id&&p.family=="egg")&&m.fromY!=m.toY));
            row.laserInterceptions+=action.steps.Sum(s=>s.laserInterceptions.Count);
            game.Model.Validate();if(game.Model.Active.Count!=game.Model.Pieces.Count)row.error="Unfilled active cells";
        }
        void Started(BoardStep step){if(captured||capturing||step.damage.Count==0&&step.laserInterceptions.Count==0)return;captured=true;StartCoroutine(EffectShots());}
        IEnumerator EffectShots(){
            capturing=true;float elapsed=0;
            foreach(float at in new[]{.08f,.18f,.36f,.68f}){
                yield return new WaitForSecondsRealtime(at-elapsed);elapsed=at;yield return new WaitForEndOfFrame();
                var presentation=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Private).GetValue(game);
                var active=(BoardStep)typeof(GameplayScreen).GetField("current",Private).GetValue(game);
                var idle=(BoardSnapshot)typeof(GameplayScreen).GetField("idle",Private).GetValue(game);
                float clock=(float)typeof(GameplayScreen).GetField("clock",Private).GetValue(game),start=(float)typeof(GameplayScreen).GetField("started",Private).GetValue(game);
                var draws=presentation.Sample(active,idle,clock,start);
                row.shellPoses+=draws.Count(d=>d.key!=null&&d.key.StartsWith("eggShell401_",StringComparison.Ordinal));row.beamPoses+=draws.Count(d=>d.bank=="primitive");
                Shot("Effect"+Mathf.RoundToInt(at*100).ToString("D2"));
            }capturing=false;
        }
        IEnumerator Open(string name,int level,uint seed,LevelData definition=null){
            if(game!=null){Destroy(game.gameObject);game=null;yield return null;yield return null;}
            row=new Row{name=name};report.rows.Add(row);shots=new List<string>();captured=capturing=false;Save();
            var host=new GameObject(name);game=host.AddComponent<GameplayScreen>();game.enabled=false;game.uiAssets=uiAssets;game.initialLevel=level;game.initialSeed=seed;game.VerificationLevelOverride=definition;
            game.showLevelIntro=false;game.HintsEnabled=false;game.DeferTerminalPresentation=true;game.ReviewInputBlocked=true;game.playbackSpeed=1;
            game.ModelTurnAccepted+=Accepted;game.StepStarted+=Started;game.enabled=true;yield return Ready();if(row.error.Length>0)yield break;
            yield return new WaitForEndOfFrame();HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;yield return new WaitForEndOfFrame();Shot("Opening");game.ReviewInputBlocked=false;yield return null;yield return Ready();
        }
        IEnumerator Act(Move move){yield return Ready();if(row.error.Length>0)yield break;int before=row.actions;try{if(move.kind=="tap")Tap.Invoke(game,new object[]{move.ax,move.ay});else Swap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});}catch(Exception e){row.error=e.ToString();}yield return Ready();if(row.actions!=before+1)row.error="Checked action was not accepted once";}
        IEnumerator CloseRow(){while(capturing)yield return null;yield return new WaitForSecondsRealtime(.9f);yield return new WaitForEndOfFrame();Shot("Settled");row.remainingGoals=game.Model.Goals.Values.Sum();row.status=row.error.Length>0?"FAILED":game.Model.Status;row.screenshots=shots.ToArray();Save();}
        IEnumerator Start(){
            report=new Report{device=SystemInfo.deviceModel,unity=Application.unityVersion};Save();Application.targetFrameRate=60;
            var routes=JsonUtility.FromJson<Routes>(checkedRoutes.text);
            foreach(int level in new[]{3,7,10,11,16,23,30,41}){
                var route=routes.levels.Single(r=>r.level==level);yield return Open("L"+level.ToString("D3")+"_Current",level,(uint)route.seed);
                if(row.error.Length==0)foreach(var action in route.actions.Take(3)){yield return Act(action);if(row.error.Length>0||game.Model.Status!="Playing")break;}
                yield return CloseRow();
            }
            var egg=JsonUtility.FromJson<LevelData>(eggCandidate.text);var path=JsonUtility.FromJson<EggRoute>(eggRoute.text);
            yield return Open("L041_FallingEgg",41,(uint)path.seed,egg);
            if(row.error.Length==0)foreach(var action in path.path){yield return Act(action);if(row.error.Length>0)break;}
            if(row.error.Length==0&&(game.Model.Status!="Won"||row.eggMotions==0))row.error="Falling-egg route did not win with actual egg movement";
            yield return CloseRow();
            var laser=JsonUtility.FromJson<LevelData>(laserCandidate.text);yield return Open("L030_LaserCandidate",30,(uint)laser.tileSeed,laser);yield return CloseRow();
            // The rule fixture uses a full 9x10 mask and one controlled Rocket.
            yield return Open("Laser_CrossingFixture",42,401,ObstacleFixtures401.Laser());
            if(row.error.Length==0){game.UseBooster(BoosterKind.Hammer,1,1);yield return Ready();if(row.laserInterceptions!=1||row.beamPoses==0)row.error="Laser crossing or rendered beam missing";}yield return CloseRow();
            report.status=report.rows.Any(r=>r.error.Length>0)||report.errors>0||report.exceptions>0?"FAIL_OBSTACLE_DEVICE401":"PASS_OBSTACLE_DEVICE401";Save();Debug.Log(report.status);
        }
    }
}
#endif
