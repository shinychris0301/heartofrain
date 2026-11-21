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
    public sealed class FourTileDeviceReview402:MonoBehaviour {
        public GameplayUIAssets uiAssets;public TextAsset checkedRoutes;
        [Serializable] public class Move{public string kind;public int ax,ay,bx,by;}
        [Serializable] public class Route{public int level,seed;public Move[] actions;}
        [Serializable] public class Routes{public Route[] levels;}
        [Serializable] public class Row{public int level,actions,frames,forbiddenDraws,forbiddenPieces;public string status="OPEN",error="";public string[] screenshots;}
        [Serializable] public class Report{public string status="RUNNING",device,unity,scope="Isolated Android GameplayScreen: fifty openings and up to three normal actions per board, four regular types across live model/phase snapshots and rendered draw poses. No real profile, server settlement or human balance certification.";public int errors,exceptions;public List<Row> levels=new List<Row>();}
        static readonly MethodInfo Tap=typeof(GameplayScreen).GetMethod("PlayerTap",BindingFlags.Instance|BindingFlags.NonPublic),Swap=typeof(GameplayScreen).GetMethod("PlayerSwap",BindingFlags.Instance|BindingFlags.NonPublic);
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        GameplayScreen game;Report report;Row row;List<string> shots;
        string FileAt(string name)=>Path.Combine(Application.persistentDataPath,name);
        bool Curated=>new[]{1,9,18,35,41,50}.Contains(row.level);
        void Save()=>File.WriteAllText(FileAt("Review402_Device.json"),JsonUtility.ToJson(report,true));
        void OnEnable()=>Application.logMessageReceived+=Log;
        void OnDisable()=>Application.logMessageReceived-=Log;
        void Log(string message,string stack,LogType kind){if(report==null)return;if(kind==LogType.Exception)report.exceptions++;else if(kind==LogType.Error||kind==LogType.Assert)report.errors++;else return;if(row!=null&&row.error.Length==0)row.error=kind+": "+message;if(game!=null)game.enabled=false;Save();}
        void Need(bool yes,string why){if(!yes&&row.error.Length==0)row.error=why;}
        void Check(BoardSnapshot snapshot){row.forbiddenPieces+=snapshot.pieces.Count(p=>p.family=="gem"&&!RegularTiles402.Contains(p.color));}
        void Accepted(TurnResult result){row.actions++;foreach(var phase in result.steps){Check(phase.before);Check(phase.after);}Check(game.Model.Snapshot());game.Model.Validate();}
        IEnumerator Ready(){float until=Time.realtimeSinceStartup+100;bool Busy()=>game==null||game.Model==null||!game.InitializationComplete||game.Busy||!game.ReviewInputBlocked&&game.Model.Status=="Playing"&&(!game.CanAct||game.Model.OpeningRamPending||game.Model.OpeningAxePending);while(row.error.Length==0&&Busy()&&Time.realtimeSinceStartup<until)yield return null;if(row.error.Length==0&&Busy())row.error="Readiness timeout";}
        void Shot(string phase){if(!Curated)return;string name="L"+row.level.ToString("D3")+"_"+phase+".png";ScreenCapture.CaptureScreenshot(name);shots.Add(name);}
        void LateUpdate(){
            if(game==null||!game.InitializationComplete||row==null||row.error.Length>0)return;
            var view=(BoardPresentation)typeof(GameplayScreen).GetField("presentation",Private).GetValue(game);var active=(BoardStep)typeof(GameplayScreen).GetField("current",Private).GetValue(game);var idle=(BoardSnapshot)typeof(GameplayScreen).GetField("idle",Private).GetValue(game);
            float clock=(float)typeof(GameplayScreen).GetField("clock",Private).GetValue(game),start=(float)typeof(GameplayScreen).GetField("started",Private).GetValue(game);
            var draws=view.Sample(active,idle,clock,start);row.frames++;row.forbiddenDraws+=draws.Count(d=>d.key=="tile0"||d.key=="tile3"||d.key=="Tile_Lantern_Break"||d.key=="Tile_Amethyst_Break");
        }
        IEnumerator Open(Route route){
            if(game!=null){Destroy(game.gameObject);game=null;yield return null;yield return null;}
            row=new Row{level=route.level};report.levels.Add(row);shots=new List<string>();Save();
            var host=new GameObject("Four-tile level "+route.level);game=host.AddComponent<GameplayScreen>();game.enabled=false;game.uiAssets=uiAssets;game.initialLevel=route.level;game.initialSeed=(uint)route.seed;game.showLevelIntro=false;game.HintsEnabled=false;game.DeferTerminalPresentation=true;game.ReviewInputBlocked=true;game.playbackSpeed=2;game.ModelTurnAccepted+=Accepted;game.enabled=true;
            yield return Ready();if(row.error.Length>0)yield break;Need(game.Model.Level.activeColors.Length==4&&game.Model.Level.activeColors.All(RegularTiles402.Contains),"Palette is not the approved four types");Check(game.Model.Snapshot());
            yield return new WaitForEndOfFrame();HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();yield return null;yield return new WaitForEndOfFrame();Shot("Opening");game.ReviewInputBlocked=false;yield return null;yield return Ready();
        }
        IEnumerator Start(){
            report=new Report{device=SystemInfo.deviceModel,unity=Application.unityVersion};Save();Application.targetFrameRate=60;var routes=JsonUtility.FromJson<Routes>(checkedRoutes.text);
            foreach(var route in routes.levels){
                yield return Open(route);if(row.error.Length==0)foreach(var move in route.actions.Take(3)){
                    yield return Ready();if(row.error.Length>0||game.Model.Status!="Playing")break;int before=row.actions;
                    try{if(move.kind=="tap")Tap.Invoke(game,new object[]{move.ax,move.ay});else Swap.Invoke(game,new object[]{move.ax,move.ay,move.bx,move.by});}catch(Exception e){row.error=e.ToString();}
                    yield return Ready();Need(row.actions==before+1,"Checked action was not accepted exactly once");
                }
                yield return new WaitForSecondsRealtime(.6f);yield return new WaitForEndOfFrame();Shot("Settled");Need(row.forbiddenDraws==0&&row.forbiddenPieces==0,"Removed tile was observed");Need(row.frames>0,"No rendered poses sampled");row.status=row.error.Length==0?"PASS":"FAILED";row.screenshots=shots.ToArray();Save();Debug.Log("Review402 L"+row.level+" "+row.status+" actions="+row.actions+" frames="+row.frames);
            }
            report.status=report.levels.Count==50&&report.levels.All(r=>r.status=="PASS")&&report.errors==0&&report.exceptions==0?"PASS_FOUR_TILES_DEVICE402":"FAIL_FOUR_TILES_DEVICE402";Save();Debug.Log(report.status);
        }
    }
}
#endif
