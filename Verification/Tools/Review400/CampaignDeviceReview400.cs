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
    public sealed class CampaignDeviceReview400:MonoBehaviour {
        public GameplayUIAssets uiAssets; public TextAsset checkedRoutes;
        [Serializable] public sealed class Move {public string kind;public int ax,ay,bx,by;}
        [Serializable] public sealed class Route {public int level,seed;public string origin;public Move[] actions;}
        [Serializable] public sealed class Routes {public Route[] levels;}
        [Serializable] sealed class Command {public int id,level;public string mode;}
        [Serializable] sealed class Row {
            public int level,seed,moves,acceptedActions,remainingMoves,remainingGoals,maxVacancies;
            public string status="OPENING",error="",routeOrigin;public string[] introductions;
            public int errors,exceptions;
        }
        [Serializable] sealed class Report {
            public string status="RUNNING",scope="Isolated Android GameplayScreen opening and checked normal-action playback; no real profile, inventory, service, human-balance or touch-delivery certification. Batch playback is accelerated 2x; manual mode is normal speed.";
            public string device,unity;public int levelsComplete,errors,exceptions;public List<Row> levels=new List<Row>();
        }
        static readonly MethodInfo PlayerSwap=typeof(GameplayScreen).GetMethod("PlayerSwap",BindingFlags.Instance|BindingFlags.NonPublic);
        static readonly MethodInfo PlayerTap=typeof(GameplayScreen).GetMethod("PlayerTap",BindingFlags.Instance|BindingFlags.NonPublic);
        GameplayScreen game;Report report;Routes routes;bool busy;int lastCommand;float nextPoll;Row active;
        float suspendedSeconds,focusLost=-1;
        float ForegroundTime=>Time.realtimeSinceStartup-suspendedSeconds-(focusLost<0?0:Time.realtimeSinceStartup-focusLost);
        void OnApplicationFocus(bool focused){
            if(!focused&&focusLost<0)focusLost=Time.realtimeSinceStartup;
            else if(focused&&focusLost>=0){suspendedSeconds+=Time.realtimeSinceStartup-focusLost;focusLost=-1;}
        }
        string FilePath(string name)=>Path.Combine(Application.persistentDataPath,name);
        void Save(){File.WriteAllText(FilePath("Review400_Device.json"),JsonUtility.ToJson(report,true));}
        void Shot(string name){ScreenCapture.CaptureScreenshot(name+".png");}
        void OnEnable(){Application.logMessageReceived+=Log;}
        void OnDisable(){Application.logMessageReceived-=Log;}
        void Log(string message,string stack,LogType kind){
            if(report==null)return;
            if(kind==LogType.Exception){report.exceptions++;if(active!=null)active.exceptions++;}
            if(kind==LogType.Error||kind==LogType.Assert){report.errors++;if(active!=null)active.errors++;}
        }
        IEnumerator Start(){
            routes=JsonUtility.FromJson<Routes>(checkedRoutes.text);
            Command initial=null;
            if(File.Exists(FilePath("Review400_Command.json")))initial=JsonUtility.FromJson<Command>(File.ReadAllText(FilePath("Review400_Command.json")));
            int first=1;
            if(initial!=null&&initial.mode=="resume"&&initial.level>1&&initial.level<=50){
                report=JsonUtility.FromJson<Report>(File.ReadAllText(FilePath("Review400_Device.json")));
                if(report==null||report.levels==null||report.device!=SystemInfo.deviceModel)throw new InvalidOperationException("Resume needs prior native results from the same device");
                report.levels=report.levels.Where(r=>r.level<initial.level).ToList();
                if(report.levels.Count!=initial.level-1||report.levels.Select(r=>r.level).Distinct().Count()!=initial.level-1||
                    report.levels.Any(r=>r.status!="Won"||r.error.Length>0||r.errors>0||r.exceptions>0))
                    throw new InvalidOperationException("Resume prefix must have a clean result for every previous level");
                first=initial.level;report.levelsComplete=report.levels.Count;report.errors=0;report.exceptions=0;report.status="RUNNING";
            }else {
                report=new Report{device=SystemInfo.deviceModel,unity=Application.unityVersion};
                if(initial!=null&&initial.mode=="range"&&initial.level>1&&initial.level<=50){
                    first=initial.level;report.scope+=" Requested range: "+first+"-50; previous levels are not claimed on this device.";
                }
            }
            if(initial!=null)lastCommand=initial.id;
            Application.targetFrameRate=60;
            Save();
            if(initial!=null&&initial.mode=="manual"&&initial.level>=1&&initial.level<=50)yield return Manual(initial.level);
            else yield return Batch(first);
        }
        void Update(){
            if(busy||report==null||Time.realtimeSinceStartup<nextPoll)return;
            nextPoll=Time.realtimeSinceStartup+.3f;
            string path=FilePath("Review400_Command.json");if(!File.Exists(path))return;
            try{
                var command=JsonUtility.FromJson<Command>(File.ReadAllText(path));
                if(command==null||command.id<=lastCommand||command.level<1||command.level>50)return;
                lastCommand=command.id;
                StartCoroutine(command.mode=="batch"?Batch():Manual(command.level));
            }catch(Exception e){Debug.LogWarning("Review400 command: "+e.GetType().Name);}
        }
        IEnumerator Open(int level,uint seed,bool accelerated){
            if(game!=null){Destroy(game.gameObject);game=null;yield return null;}
            var node=new GameObject("Review400 isolated level "+level);node.transform.SetParent(transform,false);
            game=node.AddComponent<GameplayScreen>();game.enabled=false;
            game.uiAssets=uiAssets;game.initialLevel=level;game.initialSeed=seed;
            game.showLevelIntro=false;game.HintsEnabled=!accelerated;game.DeferTerminalPresentation=true;
            game.ReviewInputBlocked=true;game.playbackSpeed=accelerated?2:1;game.enabled=true;
            float until=ForegroundTime+90;
            while((game.Model==null||!game.InitializationComplete||game.Busy)&&ForegroundTime<until)yield return null;
            if(game.Model==null||!game.InitializationComplete||game.Busy){active.error="Opening readiness timeout";yield break;}
            active.moves=game.Model.Moves;active.maxVacancies=game.Model.Active.Count-game.Model.Pieces.Count;
            active.introductions=HeartOfTheRain.App.PreLevel.ObstacleIntroductionRules.Plan(game.Model.Level,level-1,false,false).Select(c=>c.Family).ToArray();
            yield return new WaitForEndOfFrame();Shot("L"+level.ToString("D3")+"_Opening");
            // This isolated scene bypasses LaunchPage. Release the same native
            // curtain only after the actual gameplay frame has been submitted.
            HeartOfTheRain.App.Launch.StartupMilestones99.SubmitLogoFrame();
            yield return null;
        }
        IEnumerator WaitReady(){
            float until=ForegroundTime+90;
            while(game!=null&&(game.Busy||!game.InitializationComplete||game.Model.Status=="Playing"&&!game.CanAct)&&ForegroundTime<until)yield return null;
            if(game==null||game.Busy||!game.InitializationComplete||game.Model.Status=="Playing"&&!game.CanAct)active.error="Turn readiness timeout";
        }
        IEnumerator IntroCards(int level){
            var hud=game.GetComponent<GameplayHUD>();
            var cards=HeartOfTheRain.App.PreLevel.ObstacleIntroductionRules.Plan(game.Model.Level,level-1,false,false);
            foreach(var card in cards){
                bool dismissed=false;hud.ShowObstacleIntroduction(card,()=>dismissed=true,game.ObstacleIntroductionSprite(card.ArtKey));
                yield return new WaitForSecondsRealtime(.35f);
                yield return new WaitForEndOfFrame();Shot("L"+level.ToString("D3")+"_Intro_"+card.Family);
                float until=ForegroundTime+10;
                while(!dismissed&&ForegroundTime<until)yield return null;
                if(!dismissed){active.error="Introduction did not complete: "+card.Family;yield break;}
            }
            // Match HomeLevelFlow: dismissing the final card precedes start.
            hud.Close(true);
        }
        IEnumerator Batch(int first=1){
            busy=true;
            foreach(int level in Enumerable.Range(first,51-first)){
                var route=routes.levels.FirstOrDefault(r=>r.level==level);
                var data=JsonUtility.FromJson<LevelData>(uiAssets.boards.levels[level-1].text);
                active=new Row{level=level,seed=route?.seed??data.tileSeed,routeOrigin=route?.origin??"no checked win route"};
                report.levels.Add(active);
                yield return Open(level,(uint)active.seed,true);
                if(active.error.Length==0)yield return IntroCards(level);
                if(active.error.Length==0){
                    game.ReviewInputBlocked=false;yield return null;yield return WaitReady();
                    if(route!=null&&route.actions!=null)foreach(var action in route.actions){
                        if(active.error.Length>0)break;
                        int before=game.Model.Moves;
                        try{
                            if(action.kind=="tap")PlayerTap.Invoke(game,new object[]{action.ax,action.ay});
                            else PlayerSwap.Invoke(game,new object[]{action.ax,action.ay,action.bx,action.by});
                        }catch(Exception e){active.error=e.ToString();break;}
                        yield return WaitReady();
                        if(game.Model.Moves!=before-1){active.error="Checked action was not accepted exactly once";break;}
                        active.acceptedActions++;
                        active.maxVacancies=Math.Max(active.maxVacancies,game.Model.Active.Count-game.Model.Pieces.Count);
                    }
                    active.status=game.Model.Status;active.remainingMoves=game.Model.Moves;active.remainingGoals=game.Model.Goals.Values.Sum();
                    if(route!=null&&active.error.Length==0&&(active.status!="Won"||active.remainingGoals!=0))active.error="Checked route did not clear all goals on GameplayScreen";
                    yield return new WaitForEndOfFrame();Shot("L"+level.ToString("D3")+"_Terminal");
                }
                if(active.error.Length>0)active.status="FAILED";
                report.levelsComplete++;Save();
                Debug.Log("Review400 level "+level+" "+active.status+" actions="+active.acceptedActions+" "+active.error);
            }
            report.status=report.levels.Any(r=>r.error.Length>0)||report.errors>0||report.exceptions>0?"FAILED_NATIVE_GAMEPLAY":report.levels.Count==50?"COMPLETE_NATIVE_GAMEPLAY":"COMPLETE_NATIVE_RANGE";
            Save();busy=false;
        }
        IEnumerator Manual(int level){
            busy=true;active=new Row{level=level,routeOrigin="manual normal-speed player input"};
            yield return Open(level,0,false);
            if(active.error.Length==0)yield return IntroCards(level);
            game.ReviewInputBlocked=false;busy=false;
            File.WriteAllText(FilePath("Review400_Manual.json"),JsonUtility.ToJson(active,true));
        }
    }
}
#endif
