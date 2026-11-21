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
    public sealed class FourTileDeviceReview405:MonoBehaviour {
        public GameplayUIAssets uiAssets;public TextAsset checkedRoutes;
        [Serializable] public class Move{public string kind;public int ax,ay,bx,by;}
        [Serializable] public class Route{public int level,seed;public Move[] actions;}
        [Serializable] public class Routes{public Route[] levels;}
        [Serializable] public class ActionRow{public int action,moves,crates,crateHits,crateRemovals,crateFalls,reinforcementHits,hp1Remaining,hp2Remaining;public string input;public string[] phases;}
        [Serializable] public class Report{public string status="INITIALIZING",device,unity,error="",scope="Level 3 only. Normal-speed GameplayScreen, first action through Android touch, remaining checked actions through the real gameplay handlers. Separate package/profile; no economy, release or server mutation.";public int errors,exceptions,frames,forbiddenDraws,forbiddenPieces,reinforcedBodyFrames,plainBodyFrames,strapDebrisFrames,woodDebrisFrames;public bool finalWon;public int firstFromX,firstFromY,firstToX,firstToY;public List<ActionRow> actions=new List<ActionRow>();public List<string> screenshots=new List<string>();}
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static readonly MethodInfo Tap=typeof(GameplayScreen).GetMethod("PlayerTap",Private),Swap=typeof(GameplayScreen).GetMethod("PlayerSwap",Private),Position=typeof(GameplayScreen).GetMethod("Position",Private);
        GameplayScreen game;Report report;HashSet<string> effectShots=new HashSet<string>();int firstReinforcementTurn=-1;
        string FileAt(string name)=>Path.Combine(Application.persistentDataPath,name);
        void Save()=>File.WriteAllText(FileAt("Review405_Device.json"),JsonUtility.ToJson(report,true));
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string stack,LogType kind){if(report==null)return;if(kind==LogType.Exception)report.exceptions++;else if(kind==LogType.Error||kind==LogType.Assert)report.errors++;else return;if(report.error.Length==0)report.error=kind+": "+message;Save();}
        void Need(bool ok,string why){if(!ok&&report.error.Length==0)report.error=why;}
        void Shot(string name){if(report.screenshots.Contains(name))return;ScreenCapture.CaptureScreenshot(name);report.screenshots.Add(name);Save();}
        void Accepted(TurnResult result){
            var row=new ActionRow{action=report.actions.Count+1,moves=game.Model.Moves,crates=game.Model.Goals["crate"],input=report.actions.Count==0?"Android OS swipe":"GameplayScreen handler",phases=result.steps.Select(s=>s.kind).ToArray()};
            foreach(var phase in result.steps){row.crateHits+=phase.damage.Count(d=>d.family=="crate");row.reinforcementHits+=phase.damage.Count(d=>d.family=="crate"&&d.beforeHP==2&&d.afterHP==1);row.crateRemovals+=phase.removed.Count(r=>r.piece.family=="crate");var ids=new HashSet<int>(phase.before.pieces.Where(p=>p.family=="crate").Select(p=>p.id));row.crateFalls+=phase.motion.Count(m=>ids.Contains(m.id));foreach(var p in phase.after.pieces)if(p.family=="gem"&&!RegularTiles402.Contains(p.color))report.forbiddenPieces++;}
            row.hp1Remaining=game.Model.Pieces.Values.Count(p=>p.family=="crate"&&p.hp==1);row.hp2Remaining=game.Model.Pieces.Values.Count(p=>p.family=="crate"&&p.hp==2);
            game.Model.Validate();report.actions.Add(row);Save();
        }
        IEnumerator Ready(){float until=Time.realtimeSinceStartup+100;bool Busy()=>game==null||game.Model==null||!game.InitializationComplete||game.Busy||!game.ReviewInputBlocked&&game.Model.Status=="Playing"&&!game.CanAct;while(report.error.Length==0&&Busy()&&Time.realtimeSinceStartup<until)yield return null;if(Busy())Need(false,"Gameplay readiness timeout");}
        void LateUpdate(){
            if(game==null||!game.InitializationComplete||report==null||report.error.Length>0)return;
            var view=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Private).GetValue(game);var active=(BoardStep)typeof(GameplayScreen).GetField("current",Private).GetValue(game);var idle=(BoardSnapshot)typeof(GameplayScreen).GetField("idle",Private).GetValue(game);
            float clock=(float)typeof(GameplayScreen).GetField("clock",Private).GetValue(game),start=(float)typeof(GameplayScreen).GetField("started",Private).GetValue(game);
            var draws=view.Sample(active,idle,clock,start);report.frames++;report.forbiddenDraws+=draws.Count(d=>d.key=="tile0"||d.key=="tile3");
            if(draws.Any(d=>d.key=="crate_2"))report.reinforcedBodyFrames++;if(draws.Any(d=>d.key=="crate_1"))report.plainBodyFrames++;
            if(draws.Any(d=>d.key.StartsWith("crate/Strap_Tumble_",StringComparison.Ordinal)))report.strapDebrisFrames++;if(draws.Any(d=>d.key.StartsWith("crate/Wood_Tumble_",StringComparison.Ordinal)))report.woodDebrisFrames++;
            if(active!=null&&active.damage.Any(d=>d.family=="crate"&&d.beforeHP==2)&&firstReinforcementTurn<0)firstReinforcementTurn=report.actions.Count;
            if(active!=null&&active.damage.Any(d=>d.family=="crate"&&d.beforeHP==2)&&firstReinforcementTurn==report.actions.Count){float age=clock-start;foreach(float threshold in new[]{.08f,.24f,.48f})if(age>=threshold){string key="Reinforcement_A"+report.actions.Count+"_"+threshold.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);if(effectShots.Add(key))Shot(key+".png");}}
            if((report.actions.Count==1||report.actions.Count==4)&&active!=null&&active.removed.Any(r=>r.piece.family=="crate")){
                float age=clock-start;foreach(float threshold in new[]{.08f,.24f,.48f})if(age>=threshold){string key="A"+report.actions.Count+"_"+threshold.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);if(effectShots.Add(key))Shot("Effect_"+key+".png");}
            }
        }
        IEnumerator Start(){
            report=new Report{device=SystemInfo.deviceModel,unity=Application.unityVersion};Save();Application.targetFrameRate=60;
            var routes=JsonUtility.FromJson<Routes>(checkedRoutes.text);Need(routes.levels.Length==1&&routes.levels[0].level==3,"Only reviewed Level 3 may run");if(report.error.Length>0)yield break;var route=routes.levels[0];
            game=new GameObject("Level 3 obstacle review").AddComponent<GameplayScreen>();game.enabled=false;game.uiAssets=uiAssets;game.initialLevel=3;game.initialSeed=(uint)route.seed;game.showLevelIntro=false;game.HintsEnabled=false;game.DeferTerminalPresentation=true;game.ReviewInputBlocked=true;game.playbackSpeed=1;game.ModelTurnAccepted+=Accepted;game.enabled=true;
            yield return Ready();if(report.error.Length>0)yield break;yield return new WaitForEndOfFrame();HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;yield return new WaitForEndOfFrame();Shot("Opening.png");
            var first=route.actions[0];var cam=(Camera)typeof(GameplayScreen).GetField("view",Private).GetValue(game);var root=(Transform)typeof(GameplayScreen).GetField("root",Private).GetValue(game);
            Vector3 ScreenPoint(int x,int y)=>cam.WorldToScreenPoint(root.TransformPoint((Vector3)Position.Invoke(game,new object[]{(float)x,(float)y})));
            var a=ScreenPoint(first.ax,first.ay);var b=ScreenPoint(first.bx,first.by);report.firstFromX=Mathf.RoundToInt(a.x);report.firstFromY=Screen.height-Mathf.RoundToInt(a.y);report.firstToX=Mathf.RoundToInt(b.x);report.firstToY=Screen.height-Mathf.RoundToInt(b.y);
            game.ReviewInputBlocked=false;yield return Ready();report.status="WAITING_ANDROID_SWIPE";Save();float limit=Time.realtimeSinceStartup+240;
            while(report.actions.Count==0&&report.error.Length==0&&Time.realtimeSinceStartup<limit)yield return null;Need(report.actions.Count==1,"First Android gesture was not accepted");yield return Ready();Shot("AfterFirst.png");
            report.status="PLAYING_LEVEL3";Save();yield return new WaitForSecondsRealtime(2);
            foreach(var move in route.actions.Skip(1)){
                if(report.error.Length>0)break;yield return Ready();if(game.Model.Status!="Playing")break;int before=report.actions.Count;
                try{if(move.kind=="tap")Tap.Invoke(game,new object[]{move.ax,move.ay});else Swap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});}catch(Exception e){report.error=e.ToString();}
                yield return Ready();Need(report.actions.Count==before+1,"Checked route action rejected");yield return new WaitForEndOfFrame();if(new[]{2,4,7,11}.Contains(report.actions.Count))Shot("AfterAction"+report.actions.Count+".png");yield return new WaitForSecondsRealtime(.7f);
            }
            yield return new WaitForSecondsRealtime(2);report.finalWon=game.Model.Status=="Won"&&game.Model.Goals["crate"]==0;Need(report.finalWon,"Level 3 did not clear");Need(report.actions.Sum(a=>a.reinforcementHits)==20&&report.actions.Sum(a=>a.crateRemovals)==40,"All 20 reinforcements and 40 crates must be removed exactly once");Need(report.reinforcedBodyFrames>0&&report.plainBodyFrames>0&&report.strapDebrisFrames>0&&report.woodDebrisFrames>0,"Both crate stages and both debris types must be sampled in the live presentation");Need(report.forbiddenPieces==0&&report.forbiddenDraws==0,"Unexpected regular tile");Shot("Final.png");report.status=report.error.Length==0&&report.errors==0&&report.exceptions==0?"PASS_LEVEL3_DEVICE405":"FAIL_LEVEL3_DEVICE405";Save();Debug.Log(report.status);
        }
    }
}
#endif
